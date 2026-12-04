import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RewardCategoryService } from '@services/reward-category/reward-category.service';
import { ToastService } from '@services/toast/toast.service';
import { getErrorMessage, getFieldErrors } from '@core/errors/error-message';
import { trimmedRequired, maxLen } from '@shared/validators';
import {
  CreateRewardCategoryRequest,
  RewardCategoryItem,
  RewardCategoryStatus,
  UpdateRewardCategoryRequest,
} from '@models/reward-category';
import { Button } from '@shared/components/button/button';
import { Badge, BadgeVariant } from '@shared/components/badge/badge';
import { Icon } from '@shared/components/icon/icon';
import { SearchInput } from '@shared/components/form/search-input/search-input';
import { Select } from '@shared/components/form/select/select';
import { Input } from '@shared/components/form/input/input';
import { FileUpload } from '@shared/components/form/file-upload/file-upload';
import { DataTable } from '@shared/components/table/data-table/data-table';
import { CellTemplateDirective } from '@shared/components/table/data-table/cell-template.directive';
import { MonoIdCell } from '@shared/components/table/cells/mono-id-cell/mono-id-cell';
import { ResourceState } from '@shared/components/resource-state/resource-state';
import { ErrorState } from '@shared/components/error-state/error-state';
import { Skeleton } from '@shared/components/skeleton/skeleton';
import { Drawer } from '@shared/components/overlay/drawer/drawer';
import { ConfirmDialog } from '@shared/components/overlay/confirm-dialog/confirm-dialog';
import {
  CATEGORY_STATUS_FILTER_OPTIONS,
  CATEGORY_TABLE_ACTIONS,
  CATEGORY_TABLE_COLUMNS,
  getCategoryStatusBadgeVariant,
  getCategoryStatusLabel,
} from './reward-categories.config';

@Component({
  selector: 'app-reward-categories',
  imports: [
    ReactiveFormsModule,
    Button,
    Badge,
    Icon,
    SearchInput,
    Select,
    Input,
    FileUpload,
    DataTable,
    CellTemplateDirective,
    MonoIdCell,
    ResourceState,
    ErrorState,
    Skeleton,
    Drawer,
    ConfirmDialog,
  ],
  templateUrl: './reward-categories.html',
  styleUrl: './reward-categories.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RewardCategories implements OnInit {
  private readonly rewardCategoryService = inject(RewardCategoryService);
  private readonly toastService = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  readonly categoriesChanged = output<void>();

  readonly statusFilterOptions = CATEGORY_STATUS_FILTER_OPTIONS;
  readonly tableColumns = CATEGORY_TABLE_COLUMNS;
  readonly tableActions = CATEGORY_TABLE_ACTIONS;
  readonly RewardCategoryStatus = RewardCategoryStatus;
  readonly maxLogoSizeBytes = 4 * 1024 * 1024;

  // Collection state
  readonly categories = signal<RewardCategoryItem[]>([]);
  readonly isLoading = signal<boolean>(true);
  readonly error = signal<string | null>(null);
  readonly isForbidden = signal<boolean>(false);

  // Filters
  readonly searchTerm = signal<string>('');
  readonly selectedStatus = signal<RewardCategoryStatus | ''>('');

  readonly filteredCategories = computed<RewardCategoryItem[]>(() => {
    const term = this.searchTerm().trim().toLowerCase();
    const status = this.selectedStatus();

    return this.categories().filter((cat) => {
      if (status && cat.status !== status) {
        return false;
      }
      if (term) {
        const matchesName = cat.name.toLowerCase().includes(term);
        const matchesId = String(cat.categoryId).includes(term);
        return matchesName || matchesId;
      }
      return true;
    });
  });

  // Drawer state
  readonly isDrawerOpen = signal<boolean>(false);
  readonly editingCategory = signal<RewardCategoryItem | null>(null);
  readonly isSubmitting = signal<boolean>(false);
  readonly isUploadingLogo = signal<boolean>(false);
  readonly uploadedLogoUrl = signal<string | null>(null);
  readonly logoError = signal<string>('');
  readonly formServerError = signal<string>('');

  // Archive / Unarchive confirm dialog state
  readonly categoryToToggle = signal<RewardCategoryItem | null>(null);
  readonly confirmActionType = signal<'archive' | 'unarchive' | null>(null);
  readonly isTogglingArchive = signal<boolean>(false);

  readonly categoryForm: FormGroup = this.fb.group({
    name: ['', [trimmedRequired, maxLen(100)]],
  });

  readonly getRowId = (row: RewardCategoryItem): string => String(row.categoryId);

  ngOnInit(): void {
    this.loadCategories();
  }

  loadCategories(): void {
    this.isLoading.set(true);
    this.error.set(null);
    this.isForbidden.set(false);

    this.rewardCategoryService
      .getCategories(true)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (cats) => {
          this.categories.set(cats);
          this.isLoading.set(false);
        },
        error: (err) => {
          this.isLoading.set(false);
          const status = this.extractStatusCode(err);
          this.isForbidden.set(status === 403);
          this.error.set(getErrorMessage(err, 'Failed to load reward categories.'));
        },
      });
  }

  handleSearchChange(term: string): void {
    this.searchTerm.set(term);
  }

  handleStatusChange(status: string | number): void {
    this.selectedStatus.set((status as RewardCategoryStatus | '') || '');
  }

  openNewCategoryDrawer(): void {
    this.editingCategory.set(null);
    this.uploadedLogoUrl.set(null);
    this.logoError.set('');
    this.formServerError.set('');
    this.categoryForm.reset({ name: '' });
    this.isDrawerOpen.set(true);
  }

  openEditCategoryDrawer(category: RewardCategoryItem): void {
    this.editingCategory.set(category);
    this.uploadedLogoUrl.set(category.logoUrl ?? null);
    this.logoError.set('');
    this.formServerError.set('');
    this.categoryForm.reset({ name: category.name });
    this.isDrawerOpen.set(true);
  }

  closeDrawer(): void {
    if (this.isSubmitting() || this.isUploadingLogo()) return;
    this.isDrawerOpen.set(false);
    this.editingCategory.set(null);
    this.uploadedLogoUrl.set(null);
    this.logoError.set('');
    this.formServerError.set('');
    this.categoryForm.reset({ name: '' });
  }

  removeLogo(): void {
    this.uploadedLogoUrl.set(null);
    this.logoError.set('');
  }

  onLogoSelected(file: File | null): void {
    this.logoError.set('');
    if (!file) {
      return;
    }

    const allowedTypes = new Set(['image/png', 'image/jpeg', 'image/jpg', 'image/webp']);
    const ext = file.name.split('.').pop()?.toLowerCase() ?? '';
    const allowedExts = new Set(['png', 'jpg', 'jpeg', 'webp']);
    const validType = file.type
      ? allowedTypes.has(file.type.toLowerCase())
      : allowedExts.has(ext);

    if (!validType) {
      this.logoError.set('Logo must be a PNG, JPG, or WEBP file');
      return;
    }

    if (file.size > this.maxLogoSizeBytes) {
      this.logoError.set('Logo file size must be 4 MB or less');
      return;
    }

    this.isUploadingLogo.set(true);
    this.rewardCategoryService
      .uploadLogo(file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.uploadedLogoUrl.set(res.imageUrl);
          this.isUploadingLogo.set(false);
          this.toastService.success('Category logo uploaded');
        },
        error: (err) => {
          this.isUploadingLogo.set(false);
          const msg = getErrorMessage(err, 'Failed to upload category logo');
          this.logoError.set(msg);
          const status = this.extractStatusCode(err);
          if (status !== 401 && status !== 403) {
            this.toastService.error(msg);
          }
        },
      });
  }

  submitDrawerForm(): void {
    if (this.categoryForm.invalid || this.isSubmitting() || this.isUploadingLogo()) {
      this.categoryForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.formServerError.set('');
    const trimmedName = String(this.categoryForm.getRawValue().name ?? '').trim();
    const editing = this.editingCategory();

    if (editing) {
      const req: UpdateRewardCategoryRequest = {
        name: trimmedName,
        logoUrl: this.uploadedLogoUrl(),
      };

      this.rewardCategoryService
        .updateCategory(editing.categoryId, req)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.isSubmitting.set(false);
            this.toastService.success(`Category "${trimmedName}" updated`);
            this.closeDrawer();
            this.loadCategories();
            this.categoriesChanged.emit();
          },
          error: (err) => this.handleSaveError(err, 'Failed to update category'),
        });
    } else {
      const req: CreateRewardCategoryRequest = {
        name: trimmedName,
        logoUrl: this.uploadedLogoUrl(),
      };

      this.rewardCategoryService
        .createCategory(req)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.isSubmitting.set(false);
            this.toastService.success(`Category "${trimmedName}" created`);
            this.closeDrawer();
            this.loadCategories();
            this.categoriesChanged.emit();
          },
          error: (err) => this.handleSaveError(err, 'Failed to create category'),
        });
    }
  }

  private handleSaveError(err: unknown, fallbackMessage: string): void {
    this.isSubmitting.set(false);
    const fieldErrors = getFieldErrors(err);
    if (fieldErrors) {
      Object.entries(fieldErrors).forEach(([field, msg]) => {
        const ctrl = this.categoryForm.get(field);
        if (ctrl) {
          ctrl.setErrors({ serverError: msg });
          ctrl.markAsTouched();
        }
      });
      return;
    }

    const status = this.extractStatusCode(err);
    const msg = getErrorMessage(err, fallbackMessage);
    if (status === 409) {
      this.formServerError.set(msg);
    }
    if (status !== 401 && status !== 403) {
      this.toastService.error(msg);
    }
  }

  handleTableAction(event: { action: string; row: RewardCategoryItem }): void {
    if (event.action === 'edit') {
      this.openEditCategoryDrawer(event.row);
    } else if (event.action === 'archive') {
      this.openArchiveConfirm(event.row);
    } else if (event.action === 'unarchive') {
      this.openUnarchiveConfirm(event.row);
    }
  }

  openArchiveConfirm(category: RewardCategoryItem): void {
    if (category.status === RewardCategoryStatus.Archived) return;
    this.categoryToToggle.set(category);
    this.confirmActionType.set('archive');
  }

  openUnarchiveConfirm(category: RewardCategoryItem): void {
    if (category.status === RewardCategoryStatus.Active) return;
    this.categoryToToggle.set(category);
    this.confirmActionType.set('unarchive');
  }

  closeConfirmDialog(): void {
    if (this.isTogglingArchive()) return;
    this.categoryToToggle.set(null);
    this.confirmActionType.set(null);
  }

  confirmArchiveToggle(): void {
    const category = this.categoryToToggle();
    const action = this.confirmActionType();
    if (!category || !action || this.isTogglingArchive()) return;

    this.isTogglingArchive.set(true);

    const request$ =
      action === 'archive'
        ? this.rewardCategoryService.archiveCategory(category.categoryId)
        : this.rewardCategoryService.unarchiveCategory(category.categoryId);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.isTogglingArchive.set(false);
        this.toastService.success(
          action === 'archive'
            ? `Category "${category.name}" archived`
            : `Category "${category.name}" restored`
        );
        this.closeConfirmDialog();
        this.loadCategories();
        this.categoriesChanged.emit();
      },
      error: (err) => {
        this.isTogglingArchive.set(false);
        const status = this.extractStatusCode(err);
        if (status !== 401 && status !== 403) {
          this.toastService.error(
            getErrorMessage(
              err,
              action === 'archive'
                ? 'Failed to archive category'
                : 'Failed to unarchive category'
            )
          );
        }
      },
    });
  }

  getStatusBadgeVariant(status: RewardCategoryStatus): BadgeVariant {
    return getCategoryStatusBadgeVariant(status);
  }

  getStatusLabel(status: RewardCategoryStatus | string): string {
    return getCategoryStatusLabel(status);
  }

  private extractStatusCode(err: unknown): number | undefined {
    return (err as { status?: number } | null)?.status;
  }
}
