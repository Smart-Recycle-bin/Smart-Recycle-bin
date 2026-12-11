import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi, beforeEach, afterEach } from 'vitest';
import { Catalog } from './catalog';
import { CatalogService } from '@services/reward/catalog.service';
import { RewardCategoryService } from '@services/reward-category/reward-category.service';
import { ToastService } from '@services/toast/toast.service';
import { MOCK_REWARDS } from '@core/mock/data/reward/reward.mock';
import { formatDate } from '@shared/utils/datetime';
import { RewardStatus } from '@models/reward/reward-status.enum';
import { VoucherCodeType } from '@models/reward/voucher-code-type.enum';
import { RewardCategoryItem, RewardCategoryStatus } from '@models/reward-category';
import { Page } from '@models/common/page.model';
import { AdminRewardItem } from '@models/reward/reward.view-model';

const MOCK_CATEGORIES: RewardCategoryItem[] = [
  { categoryId: 1, name: 'Groceries', status: RewardCategoryStatus.Active, logoUrl: null },
  { categoryId: 2, name: 'Food delivery', status: RewardCategoryStatus.Active, logoUrl: null },
];

function makePage(items: AdminRewardItem[], page = 1, pageSize = 10, totalItems = items.length): Page<AdminRewardItem> {
  return {
    items,
    page,
    pageSize,
    totalItems,
    totalPages: Math.max(1, Math.ceil(totalItems / pageSize)),
  };
}

describe('Catalog', () => {
  let component: Catalog;
  let fixture: ComponentFixture<Catalog>;
  let catalogServiceMock: {
    getRewards: ReturnType<typeof vi.fn>;
    createReward: ReturnType<typeof vi.fn>;
    updateReward: ReturnType<typeof vi.fn>;
    archiveReward: ReturnType<typeof vi.fn>;
    uploadImage: ReturnType<typeof vi.fn>;
  };
  let rewardCategoryServiceMock: {
    getCategories: ReturnType<typeof vi.fn>;
    createCategory: ReturnType<typeof vi.fn>;
    updateCategory: ReturnType<typeof vi.fn>;
    archiveCategory: ReturnType<typeof vi.fn>;
    unarchiveCategory: ReturnType<typeof vi.fn>;
    uploadLogo: ReturnType<typeof vi.fn>;
  };
  let toastServiceMock: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    (globalThis as any).createImageBitmap = vi.fn().mockResolvedValue({
      width: 800,
      height: 600,
      close: vi.fn(),
    });

    catalogServiceMock = {
      getRewards: vi.fn().mockReturnValue(of(makePage(structuredClone(MOCK_REWARDS)))),
      createReward: vi.fn().mockImplementation((req) =>
        of({
          ...req,
          itemId: 99,
          code: 'RWD-099',
          categoryName: 'Groceries',
          redemptionsCount: 0,
          status: req.stock > 0 ? RewardStatus.InStock : RewardStatus.OutOfStock,
        })
      ),
      updateReward: vi.fn().mockImplementation((id, req) =>
        of({
          ...MOCK_REWARDS[0],
          ...req,
          itemId: id,
        })
      ),
      archiveReward: vi.fn().mockReturnValue(
        of({
          itemId: 1,
          status: RewardStatus.Archived,
          message: 'Reward item archived successfully',
        })
      ),
      uploadImage: vi.fn().mockReturnValue(
        of({ imageUrl: 'https://storage.ecobin.com/rewards/uploaded_test.png' })
      ),
    };

    rewardCategoryServiceMock = {
      getCategories: vi.fn().mockReturnValue(of(MOCK_CATEGORIES)),
      createCategory: vi.fn(),
      updateCategory: vi.fn(),
      archiveCategory: vi.fn(),
      unarchiveCategory: vi.fn(),
      uploadLogo: vi.fn(),
    };

    toastServiceMock = {
      success: vi.fn(),
      error: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [Catalog],
      providers: [
        {
          provide: CatalogService,
          useValue: catalogServiceMock,
        },
        {
          provide: RewardCategoryService,
          useValue: rewardCategoryServiceMock,
        },
        {
          provide: ToastService,
          useValue: toastServiceMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Catalog);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should compute default dates, default categoryId, and empty price/stock at drawer open time', () => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-03-15T12:00:00Z'));

    component.openNewItemDrawer();

    const formVal = component.rewardForm.value;
    expect(formVal.validFrom).toBe('2026-03-15');
    expect(formVal.validUntil).toBe('2027-03-15');
    expect(formVal.categoryId).toBe(1);
    expect(formVal.pointsCost).toBeNull();
    expect(formVal.stock).toBeNull();
  });

  it('should create and load catalog items and categories with dynamic subtitle', () => {
    expect(component).toBeTruthy();
    expect(catalogServiceMock.getRewards).toHaveBeenCalledTimes(1);
    expect(rewardCategoryServiceMock.getCategories).toHaveBeenCalledWith(false);
    expect(component.rewards().length).toBe(8);
    expect(component.subtitle()).toBe('8 items · stock reaching zero is flagged automatically');
    expect(component.isLoading()).toBe(false);

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeTruthy();
  });

  it('renders curated gradients and centered gift icons on reward cards in grid view', () => {
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    const cards = compiled.querySelectorAll('.reward-card');
    expect(cards.length).toBe(8);

    const firstBanner = cards[0].querySelector('.card-banner') as HTMLElement;
    expect(firstBanner).toBeTruthy();
    expect(firstBanner.style.background).toContain('linear-gradient');
    expect(firstBanner.querySelector('.banner-gift-icon')).toBeTruthy();
  });

  it('should toggle between grid and table view while preserving loaded data', () => {
    expect(component.viewMode()).toBe('grid');
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="rewards-table"]')).toBeFalsy();

    component.handleViewModeChange('table');
    fixture.detectChanges();

    expect(component.viewMode()).toBe('table');
    expect(component.rewards().length).toBe(8);
    expect(compiled.querySelector('[data-testid="rewards-table"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeFalsy();

    component.handleViewModeChange('grid');
    fixture.detectChanges();

    expect(component.viewMode()).toBe('grid');
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeTruthy();
  });

  it('should reload rewards when status or categoryId filter changes', () => {
    component.handleStatusChange(RewardStatus.InStock);
    expect(component.selectedStatus()).toBe(RewardStatus.InStock);
    expect(catalogServiceMock.getRewards).toHaveBeenLastCalledWith(
      expect.objectContaining({
        page: 1,
        pageSize: 10,
        status: RewardStatus.InStock,
      })
    );

    component.handleCategoryChange(2);
    expect(component.selectedCategoryId()).toBe(2);
    expect(catalogServiceMock.getRewards).toHaveBeenLastCalledWith(
      expect.objectContaining({
        page: 1,
        pageSize: 10,
        status: RewardStatus.InStock,
        categoryId: 2,
      })
    );

    component.handleStatusChange('');
    component.handleCategoryChange('');
    expect(component.selectedStatus()).toBe('');
    expect(component.selectedCategoryId()).toBe('');
  });

  it('supports server pagination in grid view when total exceeds pageSize', () => {
    catalogServiceMock.getRewards.mockReturnValue(
      of(makePage(structuredClone(MOCK_REWARDS), 1, 10, 22))
    );
    component.loadRewards();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-pagination')).toBeTruthy();

    component.pagedList.setPage(2);
    expect(catalogServiceMock.getRewards).toHaveBeenLastCalledWith(
      expect.objectContaining({ page: 2, pageSize: 10 })
    );
  });

  describe('Create and Edit Validation', () => {
    it('should validate title as required and reject negative price and negative stock', () => {
      component.openNewItemDrawer();
      expect(component.isDrawerOpen()).toBe(true);
      expect(component.editingReward()).toBeNull();

      const form = component.rewardForm;

      form.patchValue({
        title: 'Discount Coupon',
        pointsCost: -50,
        stock: 10,
      });
      expect(form.get('pointsCost')?.valid).toBe(false);
      expect(form.get('pointsCost')?.hasError('positiveInt')).toBe(true);

      form.patchValue({ pointsCost: 0 });
      expect(form.get('pointsCost')?.hasError('positiveInt')).toBe(true);

      form.patchValue({
        pointsCost: 500,
        stock: -1,
      });
      expect(form.get('stock')?.valid).toBe(false);
      expect(form.get('stock')?.hasError('nonNegativeInt')).toBe(true);

      form.patchValue({ stock: 0 });
      expect(form.get('stock')?.valid).toBe(true);

      form.patchValue({ title: '' });
      component.submitDrawerForm();
      expect(catalogServiceMock.createReward).not.toHaveBeenCalled();
    });

    it('should prefill form with categoryId when editing an existing reward', () => {
      const itemToEdit = MOCK_REWARDS[0];
      component.openEditDrawer(itemToEdit);

      expect(component.isDrawerOpen()).toBe(true);
      expect(component.editingReward()).toBe(itemToEdit);
      expect(component.uploadedImageUrl()).toBe(itemToEdit.imageUrl ?? null);

      const formVal = component.rewardForm.value;
      expect(formVal.title).toBe(itemToEdit.title);
      expect(formVal.categoryId).toBe(itemToEdit.categoryId);
      expect(formVal.voucherCodeType).toBe(itemToEdit.voucherCodeType);
      expect(formVal.pointsCost).toBe(itemToEdit.pointsCost);
      expect(formVal.stock).toBe(itemToEdit.stock);
      expect(formVal.validFrom).toBe(formatDate(itemToEdit.validFrom));
      expect(formVal.validUntil).toBe(formatDate(itemToEdit.validUntil));
    });
  });

  describe('Image upload and submission with imageUrl', () => {
    it('should upload image asset and include imageUrl and categoryId in create payload', async () => {
      component.openNewItemDrawer();
      const mockFile = new File(['content'], 'voucher.png', { type: 'image/png' });

      await component.onFileSelected(mockFile);
      expect(catalogServiceMock.uploadImage).toHaveBeenCalledWith(mockFile);
      expect(component.uploadedImageUrl()).toBe(
        'https://storage.ecobin.com/rewards/uploaded_test.png'
      );
      expect(toastServiceMock.success).toHaveBeenCalledWith('Reward image uploaded');

      component.rewardForm.patchValue({
        title: '   Metro Market EGP 100   ',
        description: '   Groceries credit voucher   ',
        categoryId: 1,
        voucherCodeType: VoucherCodeType.Qr,
        pointsCost: 1800,
        stock: 30,
        validFrom: '2025-07-01',
        validUntil: '2025-12-31',
      });

      component.submitDrawerForm();

      expect(catalogServiceMock.createReward).toHaveBeenCalledWith({
        title: 'Metro Market EGP 100',
        description: 'Groceries credit voucher',
        categoryId: 1,
        voucherCodeType: VoucherCodeType.Qr,
        pointsCost: 1800,
        stock: 30,
        validFrom: '2025-07-01',
        validUntil: '2025-12-31',
        imageUrl: 'https://storage.ecobin.com/rewards/uploaded_test.png',
      });

      expect(toastServiceMock.success).toHaveBeenCalledWith('Reward item created successfully');
      expect(component.isDrawerOpen()).toBe(false);
    });

    it('should include updated imageUrl and categoryId in update payload when editing', async () => {
      const itemToEdit = MOCK_REWARDS[1];
      component.openEditDrawer(itemToEdit);

      const mockFile = new File(['new-img'], 'talabat_updated.png', { type: 'image/png' });
      await component.onFileSelected(mockFile);

      component.rewardForm.patchValue({
        title: 'Talabat Credit EGP 150',
        categoryId: 2,
        pointsCost: 2500,
      });

      component.submitDrawerForm();

      expect(catalogServiceMock.updateReward).toHaveBeenCalledWith(
        itemToEdit.itemId,
        expect.objectContaining({
          title: 'Talabat Credit EGP 150',
          categoryId: 2,
          pointsCost: 2500,
          imageUrl: 'https://storage.ecobin.com/rewards/uploaded_test.png',
        })
      );
      expect(toastServiceMock.success).toHaveBeenCalledWith('Reward item updated successfully');
      expect(component.isDrawerOpen()).toBe(false);
    });

    it('rejects image files with invalid mime types', async () => {
      component.openNewItemDrawer();
      const textFile = new File(['hello'], 'document.txt', { type: 'text/plain' });
      await component.onFileSelected(textFile);

      expect(catalogServiceMock.uploadImage).not.toHaveBeenCalled();
      expect(component.uploadedImageUrl()).toBeNull();
      expect(component.imageError()).toContain('Image must be a PNG, JPG, or WEBP file');
    });

    it('rejects image files exceeding 4 MB', async () => {
      component.openNewItemDrawer();
      const bigFile = new File([''], 'big.png', { type: 'image/png' });
      Object.defineProperty(bigFile, 'size', { value: 5 * 1024 * 1024 });

      await component.onFileSelected(bigFile);

      expect(catalogServiceMock.uploadImage).not.toHaveBeenCalled();
      expect(component.uploadedImageUrl()).toBeNull();
      expect(component.imageError()).toContain('4 MB or less');
    });

    it('rejects image files with dimensions smaller than 800x600', async () => {
      component.openNewItemDrawer();
      (globalThis as any).createImageBitmap = vi.fn().mockResolvedValue({
        width: 400,
        height: 300,
        close: vi.fn(),
      });

      const smallImg = new File(['content'], 'small.png', { type: 'image/png' });
      await component.onFileSelected(smallImg);

      expect(catalogServiceMock.uploadImage).not.toHaveBeenCalled();
      expect(component.uploadedImageUrl()).toBeNull();
      expect(component.imageError()).toContain('at least 800×600');
    });
  });

  describe('Form Validation & Server Field Error Handling', () => {
    it('validates dateOrder when validUntil is earlier than validFrom', () => {
      component.openNewItemDrawer();
      component.rewardForm.patchValue({
        validFrom: '2026-10-15',
        validUntil: '2026-05-10',
      });

      expect(component.rewardForm.invalid).toBe(true);
      expect(component.rewardForm.errors).toHaveProperty('dateOrder');
    });

    it('validates positiveInt for points price and nonNegativeInt for stock', () => {
      component.openNewItemDrawer();
      const pointsCost = component.rewardForm.controls['pointsCost'];
      const stock = component.rewardForm.controls['stock'];

      pointsCost.setValue(-10);
      expect(pointsCost.invalid).toBe(true);
      expect(pointsCost.errors).toHaveProperty('positiveInt');

      pointsCost.setValue(0);
      expect(pointsCost.invalid).toBe(true);
      expect(pointsCost.errors).toHaveProperty('positiveInt');

      pointsCost.setValue(1.5);
      expect(pointsCost.invalid).toBe(true);
      expect(pointsCost.errors).toHaveProperty('positiveInt');

      pointsCost.setValue(100);
      expect(pointsCost.valid).toBe(true);

      stock.setValue(-5);
      expect(stock.invalid).toBe(true);
      expect(stock.errors).toHaveProperty('nonNegativeInt');

      stock.setValue(0);
      expect(stock.valid).toBe(true);
    });

    it('maps server field errors onto form controls upon creation failure', () => {
      catalogServiceMock.createReward.mockReturnValueOnce(
        throwError(() => ({
          status: 400,
          error: {
            success: false,
            code: 'VALIDATION_ERROR',
            message: 'Validation failed',
            details: [{ field: 'title', message: 'Reward title already exists' }],
          },
        }))
      );

      component.openNewItemDrawer();
      component.rewardForm.patchValue({
        title: 'Duplicate Title',
        categoryId: 1,
        voucherCodeType: VoucherCodeType.Code,
        pointsCost: 500,
        stock: 10,
        validFrom: '2026-01-01',
        validUntil: '2026-12-31',
      });

      component.submitDrawerForm();

      expect(component.isSubmitting()).toBe(false);
      expect(component.rewardForm.controls['title'].errors).toEqual({
        serverError: 'Reward title already exists',
      });
    });
  });

  describe('Archive confirm dialog', () => {
    it('should open confirm dialog for active item and archive on confirm', () => {
      const itemToArchive = MOCK_REWARDS[0];
      component.openArchiveDialog(itemToArchive);

      expect(component.isConfirmArchiveOpen()).toBe(true);
      expect(component.rewardToArchive()).toBe(itemToArchive);

      component.confirmArchive();

      expect(catalogServiceMock.archiveReward).toHaveBeenCalledWith(itemToArchive.itemId);
      expect(toastServiceMock.success).toHaveBeenCalledWith(`"${itemToArchive.title}" archived`);
      expect(component.isConfirmArchiveOpen()).toBe(false);
      expect(component.rewardToArchive()).toBeNull();
    });

    it('should not allow opening archive dialog for already archived item', () => {
      const archivedItem = MOCK_REWARDS.find((r) => r.status === RewardStatus.Archived);
      expect(archivedItem).toBeDefined();

      component.openArchiveDialog(archivedItem!);
      expect(component.isConfirmArchiveOpen()).toBe(false);
      expect(component.rewardToArchive()).toBeNull();
    });
  });

  describe('Out of Stock Presentation', () => {
    it('should display red "No stock" label when stock is 0 in grid view', () => {
      component.viewMode.set('grid');
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const outOfStockCard = compiled.querySelector('[data-testid="reward-card-3"]');
      expect(outOfStockCard).toBeTruthy();

      const outOfStockLabel = outOfStockCard?.querySelector('[data-testid="out-of-stock-label"]');
      expect(outOfStockLabel).toBeTruthy();
      expect(outOfStockLabel?.textContent?.trim()).toBe('No stock');
    });

    it('should display red "No stock" label when stock is 0 in table view', () => {
      component.viewMode.set('table');
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const outOfStockCells = compiled.querySelectorAll('[data-testid="table-out-of-stock"]');
      expect(outOfStockCells.length).toBeGreaterThan(0);
      expect(outOfStockCells[0].textContent?.trim()).toBe('No stock');
    });
  });

  it('should render error state and allow retrying data load', () => {
    catalogServiceMock.getRewards.mockReturnValue(throwError(() => new Error('Network error')));
    component.loadRewards();
    fixture.detectChanges();

    expect(component.isLoading()).toBe(false);
    expect(component.error()).toBeTruthy();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-error-state')).toBeTruthy();

    catalogServiceMock.getRewards.mockReturnValue(of(makePage(structuredClone(MOCK_REWARDS))));
    component.loadRewards();
    fixture.detectChanges();

    expect(component.error()).toBeNull();
    expect(component.rewards().length).toBe(8);
    expect(compiled.querySelector('app-error-state')).toBeFalsy();
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeTruthy();
  });

  it('switches between Rewards and Categories tabs and refreshes active categories on change', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(component.activeTab()).toBe('rewards');
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="reward-categories-tab"]')).toBeFalsy();

    component.handleTabChange('categories');
    fixture.detectChanges();

    expect(component.activeTab()).toBe('categories');
    expect(rewardCategoryServiceMock.getCategories).toHaveBeenCalledWith(true);
    expect(compiled.querySelector('[data-testid="reward-categories-tab"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeFalsy();

    component.handleCategoriesChanged();
    expect(rewardCategoryServiceMock.getCategories).toHaveBeenCalledWith(false);
    expect(catalogServiceMock.getRewards).toHaveBeenCalledTimes(2);

    component.handleTabChange('rewards');
    fixture.detectChanges();
    expect(component.activeTab()).toBe('rewards');
    expect(compiled.querySelector('[data-testid="rewards-grid"]')).toBeTruthy();
  });

  describe('Reward image fallback mechanism', () => {
    it('displays own image when valid, category logo when missing/blank, and icon fallback when neither is available', () => {
      const catWithLogo: RewardCategoryItem = {
        categoryId: 1,
        name: 'Groceries',
        status: RewardCategoryStatus.Active,
        logoUrl: 'https://cdn.ecobin.com/categories/groceries.png',
      };
      const catWithoutLogo: RewardCategoryItem = {
        categoryId: 2,
        name: 'Food delivery',
        status: RewardCategoryStatus.Active,
        logoUrl: null,
      };
      rewardCategoryServiceMock.getCategories.mockReturnValue(of([catWithLogo, catWithoutLogo]));

      const rewards: AdminRewardItem[] = [
        {
          ...MOCK_REWARDS[0],
          itemId: 101,
          categoryId: 1,
          imageUrl: 'https://cdn.ecobin.com/rewards/own.png',
          categoryLogoUrl: 'https://cdn.ecobin.com/categories/groceries.png',
        },
        {
          ...MOCK_REWARDS[0],
          itemId: 102,
          categoryId: 1,
          imageUrl: null,
          categoryLogoUrl: null, // tests fallback via categories() lookup
        },
        {
          ...MOCK_REWARDS[0],
          itemId: 103,
          categoryId: 99, // archived category not in active categories list, uses DTO categoryLogoUrl
          imageUrl: '   ',
          categoryLogoUrl: 'https://cdn.ecobin.com/categories/archived-cat.png',
        },
        {
          ...MOCK_REWARDS[1],
          itemId: 104,
          categoryId: 2,
          imageUrl: '',
          categoryLogoUrl: null,
        },
      ];
      catalogServiceMock.getRewards.mockReturnValue(of(makePage(rewards)));

      component.loadCategories();
      component.loadRewards();
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;

      const img101 = compiled.querySelector('[data-testid="reward-card-101"] img.banner-image') as HTMLImageElement;
      expect(img101).toBeTruthy();
      expect(img101.getAttribute('src')).toBe('https://cdn.ecobin.com/rewards/own.png');

      const img102 = compiled.querySelector('[data-testid="reward-card-102"] img.banner-image') as HTMLImageElement;
      expect(img102).toBeTruthy();
      expect(img102.getAttribute('src')).toBe('https://cdn.ecobin.com/categories/groceries.png');

      const img103 = compiled.querySelector('[data-testid="reward-card-103"] img.banner-image') as HTMLImageElement;
      expect(img103).toBeTruthy();
      expect(img103.getAttribute('src')).toBe('https://cdn.ecobin.com/categories/archived-cat.png');

      const card104 = compiled.querySelector('[data-testid="reward-card-104"]') as HTMLElement;
      expect(card104.querySelector('img.banner-image')).toBeNull();
      expect(card104.querySelector('.banner-gift-icon')).toBeTruthy();
    });

    it('falls back from failed reward image to category logo, then to default gift icon if category logo also fails', () => {
      const catWithLogo: RewardCategoryItem = {
        categoryId: 1,
        name: 'Groceries',
        status: RewardCategoryStatus.Active,
        logoUrl: 'https://cdn.ecobin.com/categories/fallback.png',
      };
      rewardCategoryServiceMock.getCategories.mockReturnValue(of([catWithLogo]));

      const rewards: AdminRewardItem[] = [
        {
          ...MOCK_REWARDS[0],
          itemId: 201,
          categoryId: 1,
          imageUrl: 'https://cdn.ecobin.com/rewards/broken.png',
          categoryLogoUrl: 'https://cdn.ecobin.com/categories/fallback.png',
        },
      ];
      catalogServiceMock.getRewards.mockReturnValue(of(makePage(rewards)));

      component.loadCategories();
      component.loadRewards();
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const card = compiled.querySelector('[data-testid="reward-card-201"]') as HTMLElement;
      const img = card.querySelector('img.banner-image') as HTMLImageElement;
      expect(img.getAttribute('src')).toBe('https://cdn.ecobin.com/rewards/broken.png');

      // 1st error: reward image fails -> falls back to category logo
      img.dispatchEvent(new Event('error'));
      fixture.detectChanges();

      const fallbackImg = card.querySelector('img.banner-image') as HTMLImageElement;
      expect(fallbackImg).toBeTruthy();
      expect(fallbackImg.getAttribute('src')).toBe('https://cdn.ecobin.com/categories/fallback.png');

      // 2nd error: category logo also fails -> falls back to default gift icon
      fallbackImg.dispatchEvent(new Event('error'));
      fixture.detectChanges();

      expect(card.querySelector('img.banner-image')).toBeNull();
      expect(card.querySelector('.banner-gift-icon')).toBeTruthy();
    });

    it('does not loop when reward and category share the same failing URL', () => {
      const sharedBrokenUrl = 'https://cdn.ecobin.com/shared-broken.png';
      const rewards: AdminRewardItem[] = [
        {
          ...MOCK_REWARDS[0],
          itemId: 301,
          categoryId: 1,
          imageUrl: sharedBrokenUrl,
          categoryLogoUrl: sharedBrokenUrl,
        },
      ];
      catalogServiceMock.getRewards.mockReturnValue(of(makePage(rewards)));
      component.loadRewards();
      fixture.detectChanges();

      const card = fixture.nativeElement.querySelector('[data-testid="reward-card-301"]') as HTMLElement;
      const img = card.querySelector('img.banner-image') as HTMLImageElement;
      img.dispatchEvent(new Event('error'));
      fixture.detectChanges();

      expect(card.querySelector('img.banner-image')).toBeNull();
      expect(card.querySelector('.banner-gift-icon')).toBeTruthy();
    });

    it('shows category fallback preview in edit drawer without writing category logoUrl into uploadedImageUrl or submit payload', () => {
      const catWithLogo: RewardCategoryItem = {
        categoryId: 1,
        name: 'Groceries',
        status: RewardCategoryStatus.Active,
        logoUrl: 'https://cdn.ecobin.com/categories/groceries.png',
      };
      rewardCategoryServiceMock.getCategories.mockReturnValue(of([catWithLogo]));
      component.loadCategories();

      const itemWithoutImage: AdminRewardItem = {
        ...MOCK_REWARDS[0],
        itemId: 401,
        categoryId: 1,
        imageUrl: null,
        categoryLogoUrl: 'https://cdn.ecobin.com/categories/groceries.png',
      };

      component.openEditDrawer(itemWithoutImage);
      fixture.detectChanges();

      expect(component.uploadedImageUrl()).toBeNull();
      expect(component.drawerDisplayImageUrl()).toBe('https://cdn.ecobin.com/categories/groceries.png');
      expect(component.isDrawerUsingCategoryFallback()).toBe(true);

      const preview = fixture.nativeElement.querySelector('[data-testid="reward-drawer-image-preview"]') as HTMLElement;
      expect(preview).toBeTruthy();
      expect(preview.textContent).toContain('Category default image:');
      expect(preview.querySelector('img.preview-thumbnail')?.getAttribute('src')).toBe(
        'https://cdn.ecobin.com/categories/groceries.png'
      );

      component.submitDrawerForm();
      expect(catalogServiceMock.updateReward).toHaveBeenCalledWith(
        401,
        expect.objectContaining({
          imageUrl: undefined,
        })
      );
    });
  });
});
