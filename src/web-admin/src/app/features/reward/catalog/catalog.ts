import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { DecimalPipe } from '@angular/common';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
} from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CatalogService } from '@services/reward/catalog.service';
import { RewardCategoryService } from '@services/reward-category/reward-category.service';
import { ToastService } from '@services/toast/toast.service';
import { Id } from '@models/common/id.model';
import {
  AdminRewardItem,
  RewardQuery,
} from '@models/reward/reward.view-model';
import {
  RewardStatus,
  REWARD_STATUS_LABELS,
} from '@models/reward/reward-status.enum';
import {
  RewardCategory,
  REWARD_CATEGORY_LABELS,
} from '@models/reward/reward-category.enum';
import {
  VoucherCodeType,
  VOUCHER_CODE_TYPE_LABELS,
} from '@models/reward/voucher-code-type.enum';
import { pluralize } from '@shared/utils/format';
import {
  CreateRewardRequest,
  UpdateRewardRequest,
} from '@models/reward/reward.dto';
import { RewardCategoryItem } from '@models/reward-category';
import { PageHeader } from '@shared/components/page-header/page-header';
import { Tabs, TabItem } from '@shared/components/tabs/tabs';
import { RewardCategories } from '../categories/reward-categories';
import { Button } from '@shared/components/button/button';
import { IconButton } from '@shared/components/button/icon-button/icon-button';
import { Icon } from '@shared/components/icon/icon';
import { Badge, BadgeVariant } from '@shared/components/badge/badge';
import { SegmentedControl } from '@shared/components/segmented-control/segmented-control';
import { Select, SelectOption } from '@shared/components/form/select/select';
import { Input } from '@shared/components/form/input/input';
import { Textarea } from '@shared/components/form/textarea/textarea';
import { NumberInput } from '@shared/components/form/number-input/number-input';
import { DateInput } from '@shared/components/form/date-input/date-input';
import { FileUpload } from '@shared/components/form/file-upload/file-upload';
import { Drawer } from '@shared/components/overlay/drawer/drawer';
import { ConfirmDialog } from '@shared/components/overlay/confirm-dialog/confirm-dialog';
import { DataTable } from '@shared/components/table/data-table/data-table';
import { CellTemplateDirective } from '@shared/components/table/data-table/cell-template.directive';
import { Pagination } from '@shared/components/table/pagination/pagination';
import { ResourceState } from '@shared/components/resource-state/resource-state';
import { formatDate } from '@shared/utils/datetime';
import { createPagedList } from '@shared/utils/paged-list';
import { Skeleton } from '@shared/components/skeleton/skeleton';
import { getErrorMessage, getFieldErrors } from '@core/errors/error-message';
import {
  trimmedRequired,
  maxLen,
  positiveInt,
  nonNegativeInt,
  dateOrder,
} from '@shared/validators';
import {
  CatalogViewMode,
  REWARD_STATUS_BADGE_VARIANTS,
  REWARD_TABLE_ACTIONS,
  REWARD_TABLE_COLUMNS,
  STATUS_FILTER_OPTIONS,
  VIEW_MODE_OPTIONS,
  VOUCHER_CODE_TYPE_OPTIONS,
  getRewardCuratedGradient,
  resolveRewardImageUrl,
} from './catalog.config';

@Component({
  selector: 'app-catalog',
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    PageHeader,
    Tabs,
    RewardCategories,
    Button,
    IconButton,
    Icon,
    Badge,
    SegmentedControl,
    Select,
    Input,
    Textarea,
    NumberInput,
    DateInput,
    FileUpload,
    Drawer,
    ConfirmDialog,
    DataTable,
    CellTemplateDirective,
    Pagination,
    ResourceState,
    Skeleton,
  ],
  templateUrl: './catalog.html',
  styleUrl: './catalog.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Catalog implements OnInit {
  private readonly catalogService = inject(CatalogService);
  private readonly rewardCategoryService = inject(RewardCategoryService);
  private readonly toastService = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  readonly catalogTabs: TabItem[] = [
    { id: 'rewards', label: 'Rewards' },
    { id: 'categories', label: 'Categories' },
  ];
  readonly activeTab = signal<'rewards' | 'categories'>('rewards');

  readonly viewModeOptions = VIEW_MODE_OPTIONS;
  readonly statusFilterOptions = STATUS_FILTER_OPTIONS;
  readonly voucherCodeTypeOptions = VOUCHER_CODE_TYPE_OPTIONS;
  readonly tableColumns = REWARD_TABLE_COLUMNS;
  readonly tableActions = REWARD_TABLE_ACTIONS;
  readonly RewardStatus = RewardStatus;
  readonly getRewardGradient = getRewardCuratedGradient;
  readonly maxImageSizeBytes = 4 * 1024 * 1024;

  readonly pagedList = createPagedList<AdminRewardItem, RewardQuery>({
    fetch: (query) => this.catalogService.getRewards(query),
    initial: { pageSize: 10 },
    debounceKeys: ['search'],
    debounceMs: 300,
  });

  readonly rewards = this.pagedList.items;
  readonly isLoading = this.pagedList.loading;
  readonly error = this.pagedList.error;

  readonly categories = signal<RewardCategoryItem[]>([]);
  readonly categoryOptions = computed<SelectOption[]>(() =>
    this.categories().map((cat) => ({
      label: cat.name,
      value: cat.categoryId,
    }))
  );
  readonly categoryFilterOptions = computed<SelectOption[]>(() => [
    { label: 'All categories', value: '' },
    ...this.categoryOptions(),
  ]);

  // Client-only view toggle ('grid' | 'table')
  readonly viewMode = signal<CatalogViewMode>('grid');

  // Filter queries
  readonly selectedStatus = signal<RewardStatus | ''>('');
  readonly selectedCategoryId = signal<Id | ''>('');

  // Drawer state
  readonly isDrawerOpen = signal<boolean>(false);
  readonly editingReward = signal<AdminRewardItem | null>(null);
  readonly isSubmitting = signal<boolean>(false);
  readonly isUploadingImage = signal<boolean>(false);
  readonly uploadedImageUrl = signal<string | null>(null);
  readonly imageError = signal<string>('');
  readonly drawerCategoryId = signal<Id | null>(null);
  readonly failedImageUrls = signal<ReadonlySet<string>>(new Set());

  readonly categoryLogoById = computed<ReadonlyMap<string, string>>(() => {
    const map = new Map<string, string>();
    for (const cat of this.categories()) {
      const logo = cat.logoUrl?.trim();
      if (logo) {
        map.set(String(cat.categoryId), logo);
      }
    }
    return map;
  });

  readonly drawerCategoryLogoUrl = computed<string | null>(() => {
    const catId = this.drawerCategoryId();
    if (catId === null || catId === undefined) {
      return null;
    }
    const fromCategories = this.categoryLogoById().get(String(catId));
    if (fromCategories) {
      return fromCategories;
    }
    const editing = this.editingReward();
    if (editing && String(editing.categoryId) === String(catId)) {
      const editingCatLogo = editing.categoryLogoUrl?.trim();
      return editingCatLogo ? editingCatLogo : null;
    }
    return null;
  });

  readonly drawerDisplayImageUrl = computed<string | null>(() =>
    resolveRewardImageUrl({
      rewardImageUrl: this.uploadedImageUrl(),
      categoryLogoUrl: this.drawerCategoryLogoUrl(),
      failedUrls: this.failedImageUrls(),
    })
  );

  readonly isDrawerUsingCategoryFallback = computed<boolean>(() => {
    const displayUrl = this.drawerDisplayImageUrl();
    if (!displayUrl) return false;
    const ownUrl = this.uploadedImageUrl()?.trim() ?? '';
    return ownUrl.length === 0 || this.failedImageUrls().has(ownUrl);
  });

  // Archive confirm dialog state
  readonly isConfirmArchiveOpen = signal<boolean>(false);
  readonly rewardToArchive = signal<AdminRewardItem | null>(null);
  readonly isArchiving = signal<boolean>(false);

  // Derived subtitle per p12
  readonly subtitle = computed(
    () => `${pluralize(this.pagedList.total(), 'item')} · stock reaching zero is flagged automatically`
  );

  readonly pageSubtitle = computed(() =>
    this.activeTab() === 'rewards'
      ? this.subtitle()
      : 'Manage active and archived reward categories'
  );

  readonly rewardForm: FormGroup = this.fb.group(
    {
      title: ['', [trimmedRequired, maxLen(100)]],
      description: ['', [maxLen(500)]],
      categoryId: [null as Id | null, [trimmedRequired, positiveInt]],
      voucherCodeType: [VoucherCodeType.Code, [trimmedRequired]],
      pointsCost: [null, [trimmedRequired, positiveInt]],
      stock: [null, [trimmedRequired, nonNegativeInt]],
      validFrom: [''],
      validUntil: [''],
    },
    { validators: [dateOrder('validFrom', 'validUntil')] }
  );

  private computeDefaultDates(): { validFrom: string; validUntil: string } {
    const now = new Date();
    const validFrom = formatDate(now);
    const nextYear = new Date(now.getTime());
    nextYear.setFullYear(nextYear.getFullYear() + 1);
    const validUntil = formatDate(nextYear);
    return { validFrom, validUntil };
  }

  ngOnInit(): void {
    this.rewardForm.controls['categoryId'].valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((val) => {
        this.drawerCategoryId.set(
          val === '' || val === undefined || val === null ? null : (val as Id)
        );
      });
    this.loadCategories();
  }

  loadCategories(): void {
    this.rewardCategoryService
      .getCategories(false)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (cats) => {
          this.categories.set(cats);
          const selected = this.selectedCategoryId();
          if (selected !== '' && !cats.some((c) => c.categoryId === selected)) {
            this.handleCategoryChange('');
          }
          const ctrl = this.rewardForm.controls['categoryId'];
          if (ctrl && ctrl.value == null && cats.length > 0 && this.isDrawerOpen() && !this.editingReward()) {
            ctrl.setValue(cats[0].categoryId);
            this.drawerCategoryId.set(cats[0].categoryId);
          }
        },
        error: (err) => {
          const status = (err as { status?: number })?.status;
          if (!status || (status >= 400 && status < 500 && status !== 401 && status !== 403)) {
            this.toastService.error(getErrorMessage(err, 'Failed to load reward categories'));
          }
        },
      });
  }

  handleTabChange(tabId: string): void {
    this.activeTab.set(tabId === 'categories' ? 'categories' : 'rewards');
  }

  handleCategoriesChanged(): void {
    this.failedImageUrls.set(new Set());
    this.loadCategories();
    this.pagedList.reload();
  }

  loadRewards(): void {
    this.failedImageUrls.set(new Set());
    this.pagedList.reload();
  }

  handleViewModeChange(mode: string | number): void {
    this.viewMode.set(mode as CatalogViewMode);
  }

  handleStatusChange(status: string | number): void {
    const normalized = status as RewardStatus | '';
    this.selectedStatus.set(normalized);
    this.pagedList.patchFilters({ status: normalized ? normalized : undefined });
  }

  handleCategoryChange(categoryId: string | number): void {
    const parsed = categoryId === '' || categoryId === null || categoryId === undefined
      ? ''
      : Number(categoryId);
    this.selectedCategoryId.set(parsed);
    this.pagedList.patchFilters({
      categoryId: typeof parsed === 'number' && !Number.isNaN(parsed) && parsed > 0 ? parsed : undefined,
    });
  }

  openNewItemDrawer(): void {
    this.editingReward.set(null);
    this.uploadedImageUrl.set(null);
    this.imageError.set('');
    this.failedImageUrls.set(new Set());
    if (this.categories().length === 0) {
      this.loadCategories();
    }
    const defaultCategoryId = this.categories()[0]?.categoryId ?? null;
    this.drawerCategoryId.set(defaultCategoryId);
    const { validFrom, validUntil } = this.computeDefaultDates();
    this.rewardForm.reset({
      title: '',
      description: '',
      categoryId: defaultCategoryId,
      voucherCodeType: VoucherCodeType.Code,
      pointsCost: null,
      stock: null,
      validFrom,
      validUntil,
    });
    this.isDrawerOpen.set(true);
  }

  openEditDrawer(item: AdminRewardItem): void {
    this.editingReward.set(item);
    this.uploadedImageUrl.set(item.imageUrl ?? null);
    this.imageError.set('');
    this.failedImageUrls.set(new Set());
    this.drawerCategoryId.set(item.categoryId ?? null);
    if (this.categories().length === 0) {
      this.loadCategories();
    }
    const { validFrom, validUntil } = this.computeDefaultDates();
    this.rewardForm.reset({
      title: item.title,
      description: item.description ?? '',
      categoryId: item.categoryId,
      voucherCodeType: item.voucherCodeType ?? VoucherCodeType.Code,
      pointsCost: item.pointsCost,
      stock: item.stock,
      validFrom: item.validFrom ? formatDate(item.validFrom) : validFrom,
      validUntil: item.validUntil ? formatDate(item.validUntil) : validUntil,
    });
    this.isDrawerOpen.set(true);
  }

  closeDrawer(): void {
    this.isDrawerOpen.set(false);
    this.editingReward.set(null);
    this.uploadedImageUrl.set(null);
    this.drawerCategoryId.set(null);
    this.imageError.set('');
    this.rewardForm.reset();
  }

  async onFileSelected(file: File | null): Promise<void> {
    this.imageError.set('');
    if (!file) {
      this.uploadedImageUrl.set(null);
      return;
    }

    const allowedTypes = new Set(['image/png', 'image/jpeg', 'image/webp']);
    const ext = file.name.split('.').pop()?.toLowerCase() ?? '';
    const allowedExts = new Set(['png', 'jpg', 'jpeg', 'webp']);
    const validType = file.type
      ? allowedTypes.has(file.type.toLowerCase())
      : allowedExts.has(ext);

    if (!validType) {
      this.uploadedImageUrl.set(null);
      this.imageError.set('Image must be a PNG, JPG, or WEBP file');
      return;
    }

    if (file.size > this.maxImageSizeBytes) {
      this.uploadedImageUrl.set(null);
      this.imageError.set('Image file size must be 4 MB or less');
      return;
    }

    try {
      const dimensions = await this.getImageDimensions(file);
      if (dimensions.width < 800 || dimensions.height < 600) {
        this.uploadedImageUrl.set(null);
        this.imageError.set(
          `Image dimensions must be at least 800×600 pixels (uploaded: ${dimensions.width}×${dimensions.height})`
        );
        return;
      }
      if (dimensions.width > 4096 || dimensions.height > 4096) {
        this.uploadedImageUrl.set(null);
        this.imageError.set(
          `Image dimensions must not exceed 4096×4096 pixels (uploaded: ${dimensions.width}×${dimensions.height})`
        );
        return;
      }
    } catch {
      this.uploadedImageUrl.set(null);
      this.imageError.set('Failed to read image dimensions');
      return;
    }

    this.isUploadingImage.set(true);
    this.catalogService
      .uploadImage(file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.uploadedImageUrl.set(res.imageUrl);
          this.isUploadingImage.set(false);
          this.toastService.success('Reward image uploaded');
        },
        error: (err) => {
          this.isUploadingImage.set(false);
          const msg = getErrorMessage(err, 'Failed to upload image asset');
          this.imageError.set(msg);
          this.toastService.error(msg);
        },
      });
  }

  private async getImageDimensions(file: File): Promise<{ width: number; height: number }> {
    if (typeof createImageBitmap === 'function') {
      const bitmap = await createImageBitmap(file);
      const width = bitmap.width;
      const height = bitmap.height;
      if (typeof bitmap.close === 'function') {
        bitmap.close();
      }
      return { width, height };
    }
    return new Promise((resolve, reject) => {
      const img = new Image();
      const url = URL.createObjectURL(file);
      img.onload = () => {
        URL.revokeObjectURL(url);
        resolve({ width: img.naturalWidth, height: img.naturalHeight });
      };
      img.onerror = (err) => {
        URL.revokeObjectURL(url);
        reject(err);
      };
      img.src = url;
    });
  }

  submitDrawerForm(): void {
    if (this.rewardForm.invalid) {
      this.rewardForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    const formVal = this.rewardForm.getRawValue();

    const editing = this.editingReward();
    if (editing) {
      const updateReq: UpdateRewardRequest = {
        title: formVal.title.trim(),
        description: formVal.description ? formVal.description.trim() : undefined,
        categoryId: Number(formVal.categoryId),
        voucherCodeType: formVal.voucherCodeType,
        pointsCost: Number(formVal.pointsCost),
        stock: Number(formVal.stock),
        validFrom: formVal.validFrom || undefined,
        validUntil: formVal.validUntil || undefined,
        imageUrl: this.uploadedImageUrl() ?? (editing.imageUrl ? '' : undefined),
      };

      this.catalogService
        .updateReward(editing.itemId, updateReq)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.isSubmitting.set(false);
            this.toastService.success('Reward item updated successfully');
            this.closeDrawer();
            this.pagedList.reload();
          },
          error: (err) => this.handleSaveRewardError(err, 'Failed to update reward item'),
        });
    } else {
      const createReq: CreateRewardRequest = {
        title: formVal.title.trim(),
        description: formVal.description ? formVal.description.trim() : undefined,
        categoryId: Number(formVal.categoryId),
        voucherCodeType: formVal.voucherCodeType,
        pointsCost: Number(formVal.pointsCost),
        stock: Number(formVal.stock),
        validFrom: formVal.validFrom || undefined,
        validUntil: formVal.validUntil || undefined,
        imageUrl: this.uploadedImageUrl() ?? undefined,
      };

      this.catalogService
        .createReward(createReq)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.isSubmitting.set(false);
            this.toastService.success('Reward item created successfully');
            this.closeDrawer();
            this.pagedList.reload();
          },
          error: (err) => this.handleSaveRewardError(err, 'Failed to create reward item'),
        });
    }
  }

  private handleSaveRewardError(err: unknown, fallbackMessage: string): void {
    this.isSubmitting.set(false);
    const fieldErrors = getFieldErrors(err);
    if (fieldErrors) {
      Object.entries(fieldErrors).forEach(([field, msg]) => {
        const ctrl = this.rewardForm.get(field);
        if (ctrl) {
          ctrl.setErrors({ serverError: msg });
          ctrl.markAsTouched();
        }
      });
    } else {
      this.toastService.error(getErrorMessage(err) || fallbackMessage);
    }
  }

  openArchiveDialog(item: AdminRewardItem): void {
    if (item.status === RewardStatus.Archived) return;
    this.rewardToArchive.set(item);
    this.isConfirmArchiveOpen.set(true);
  }

  closeArchiveDialog(): void {
    this.isConfirmArchiveOpen.set(false);
    this.rewardToArchive.set(null);
  }

  confirmArchive(): void {
    const item = this.rewardToArchive();
    if (!item) return;

    this.isArchiving.set(true);
    this.catalogService
      .archiveReward(item.itemId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.isArchiving.set(false);
          this.toastService.success(`"${item.title}" archived`);
          this.closeArchiveDialog();
          this.pagedList.reload();
        },
        error: (err) => {
          this.isArchiving.set(false);
          this.toastService.error(getErrorMessage(err, 'Failed to archive reward item'));
        },
      });
  }

  handleTableAction(event: { action: string; row: AdminRewardItem }): void {
    if (event.action === 'edit') {
      this.openEditDrawer(event.row);
    } else if (event.action === 'archive') {
      this.openArchiveDialog(event.row);
    }
  }

  readonly getRowId = (row: AdminRewardItem): string => String(row.itemId);

  getItemCode(item: AdminRewardItem): string {
    if (item.code && item.code.trim().length > 0) {
      return item.code;
    }
    return `RWD-${String(item.itemId).padStart(3, '0')}`;
  }

  getCategoryLogoUrl(item: AdminRewardItem): string | null {
    const dtoLogo = item.categoryLogoUrl?.trim();
    if (dtoLogo) {
      return dtoLogo;
    }
    return this.categoryLogoById().get(String(item.categoryId)) ?? null;
  }

  getRewardCardImageUrl(item: AdminRewardItem): string | null {
    return resolveRewardImageUrl({
      rewardImageUrl: item.imageUrl,
      categoryLogoUrl: this.getCategoryLogoUrl(item),
      failedUrls: this.failedImageUrls(),
    });
  }

  markImageFailed(url: string | null | undefined): void {
    const normalized = url?.trim();
    if (!normalized) return;
    const current = this.failedImageUrls();
    if (current.has(normalized)) return;
    const next = new Set(current);
    next.add(normalized);
    this.failedImageUrls.set(next);
  }

  getCategoryDisplay(item: AdminRewardItem): string {
    if (item.categoryName && item.categoryName.trim().length > 0) {
      return item.categoryName;
    }
    return this.getCategoryLabel(item.category ?? '');
  }

  getStatusBadgeVariant(status: RewardStatus): BadgeVariant {
    return REWARD_STATUS_BADGE_VARIANTS[status] ?? 'neutral';
  }

  getStatusLabel(status: RewardStatus): string {
    return REWARD_STATUS_LABELS[status] ?? status;
  }

  getCategoryLabel(category: RewardCategory | string): string {
    return REWARD_CATEGORY_LABELS[category as RewardCategory] ?? category;
  }

  getCodeTypeLabel(type: VoucherCodeType | string | null): string {
    if (!type) return '';
    return VOUCHER_CODE_TYPE_LABELS[type as VoucherCodeType] ?? type;
  }
}
