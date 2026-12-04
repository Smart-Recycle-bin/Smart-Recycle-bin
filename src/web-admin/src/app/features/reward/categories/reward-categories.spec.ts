import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import { RewardCategories } from './reward-categories';
import { RewardCategoryService } from '@services/reward-category/reward-category.service';
import { ToastService } from '@services/toast/toast.service';
import { RewardCategoryItem, RewardCategoryStatus } from '@models/reward-category';
import { ApiError } from '@core/errors/api-error';

const SAMPLE_CATEGORIES: RewardCategoryItem[] = [
  { categoryId: 1, name: 'Groceries', status: RewardCategoryStatus.Active, logoUrl: null },
  {
    categoryId: 2,
    name: 'Food delivery',
    status: RewardCategoryStatus.Active,
    logoUrl: 'https://cdn.ecobin.com/categories/food.png',
  },
  { categoryId: 3, name: 'Seasonal', status: RewardCategoryStatus.Archived, logoUrl: null },
];

describe('RewardCategories', () => {
  let component: RewardCategories;
  let fixture: ComponentFixture<RewardCategories>;
  let categoryServiceMock: {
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
    categoryServiceMock = {
      getCategories: vi.fn().mockReturnValue(of(structuredClone(SAMPLE_CATEGORIES))),
      createCategory: vi.fn().mockImplementation((req) =>
        of({
          categoryId: 10,
          name: req.name,
          status: RewardCategoryStatus.Active,
          logoUrl: req.logoUrl ?? null,
        })
      ),
      updateCategory: vi.fn().mockImplementation((id, req) =>
        of({
          categoryId: id,
          name: req.name,
          status: RewardCategoryStatus.Active,
          logoUrl: req.logoUrl ?? null,
        })
      ),
      archiveCategory: vi.fn().mockImplementation((id) =>
        of({ categoryId: id, status: RewardCategoryStatus.Archived })
      ),
      unarchiveCategory: vi.fn().mockImplementation((id) =>
        of({ categoryId: id, status: RewardCategoryStatus.Active })
      ),
      uploadLogo: vi.fn().mockReturnValue(
        of({ imageUrl: 'https://cdn.ecobin.com/categories/uploaded.png' })
      ),
    };

    toastServiceMock = {
      success: vi.fn(),
      error: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [RewardCategories],
      providers: [
        { provide: RewardCategoryService, useValue: categoryServiceMock },
        { provide: ToastService, useValue: toastServiceMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RewardCategories);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads both active and archived categories on init', () => {
    expect(categoryServiceMock.getCategories).toHaveBeenCalledWith(true);
    expect(component.categories().length).toBe(3);
    expect(component.filteredCategories().length).toBe(3);
  });

  it('filters categories by status and search term', () => {
    component.handleStatusChange(RewardCategoryStatus.Archived);
    expect(component.filteredCategories().map((c) => c.name)).toEqual(['Seasonal']);

    component.handleStatusChange(RewardCategoryStatus.Active);
    component.handleSearchChange('food');
    expect(component.filteredCategories().map((c) => c.name)).toEqual(['Food delivery']);
  });

  it('uploads logo and creates category while emitting categoriesChanged', () => {
    const changedSpy = vi.fn();
    component.categoriesChanged.subscribe(changedSpy);

    component.openNewCategoryDrawer();
    const logoFile = new File(['img'], 'eco.png', { type: 'image/png' });
    component.onLogoSelected(logoFile);

    expect(categoryServiceMock.uploadLogo).toHaveBeenCalledWith(logoFile);
    expect(component.uploadedLogoUrl()).toBe('https://cdn.ecobin.com/categories/uploaded.png');

    component.categoryForm.patchValue({ name: '  Eco Goods  ' });
    component.submitDrawerForm();

    expect(categoryServiceMock.createCategory).toHaveBeenCalledWith({
      name: 'Eco Goods',
      logoUrl: 'https://cdn.ecobin.com/categories/uploaded.png',
    });
    expect(toastServiceMock.success).toHaveBeenCalledWith('Category "Eco Goods" created');
    expect(component.isDrawerOpen()).toBe(false);
    expect(changedSpy).toHaveBeenCalledTimes(1);
  });

  it('edits category and allows removing existing logo', () => {
    const changedSpy = vi.fn();
    component.categoriesChanged.subscribe(changedSpy);

    component.openEditCategoryDrawer(SAMPLE_CATEGORIES[1]);
    expect(component.uploadedLogoUrl()).toBe('https://cdn.ecobin.com/categories/food.png');

    component.removeLogo();
    expect(component.uploadedLogoUrl()).toBeNull();

    component.categoryForm.patchValue({ name: 'Food & Dining' });
    component.submitDrawerForm();

    expect(categoryServiceMock.updateCategory).toHaveBeenCalledWith(2, {
      name: 'Food & Dining',
      logoUrl: null,
    });
    expect(changedSpy).toHaveBeenCalledTimes(1);
  });

  it('displays server conflict message when duplicate name is submitted', () => {
    categoryServiceMock.createCategory.mockReturnValueOnce(
      throwError(
        () =>
          new ApiError({
            status: 409,
            code: 'CONFLICT',
            message: 'A category with this name already exists.',
            requestUrl: '/api/v1/admin/catalog/categories',
          })
      )
    );

    component.openNewCategoryDrawer();
    component.categoryForm.patchValue({ name: 'Groceries' });
    component.submitDrawerForm();

    expect(component.isSubmitting()).toBe(false);
    expect(component.formServerError()).toBe('A category with this name already exists.');
    expect(toastServiceMock.error).toHaveBeenCalledWith(
      'A category with this name already exists.'
    );
  });

  it('archives and unarchives categories and surfaces active-rewards conflict', () => {
    const changedSpy = vi.fn();
    component.categoriesChanged.subscribe(changedSpy);

    component.openArchiveConfirm(SAMPLE_CATEGORIES[0]);
    expect(component.confirmActionType()).toBe('archive');
    component.confirmArchiveToggle();

    expect(categoryServiceMock.archiveCategory).toHaveBeenCalledWith(1);
    expect(changedSpy).toHaveBeenCalledTimes(1);

    component.openUnarchiveConfirm(SAMPLE_CATEGORIES[2]);
    expect(component.confirmActionType()).toBe('unarchive');
    component.confirmArchiveToggle();

    expect(categoryServiceMock.unarchiveCategory).toHaveBeenCalledWith(3);
    expect(changedSpy).toHaveBeenCalledTimes(2);

    categoryServiceMock.archiveCategory.mockReturnValueOnce(
      throwError(
        () =>
          new ApiError({
            status: 409,
            code: 'CONFLICT',
            message: 'Cannot archive category because it has active rewards.',
            requestUrl: '/api/v1/admin/catalog/categories/2/archive',
          })
      )
    );

    component.openArchiveConfirm(SAMPLE_CATEGORIES[1]);
    component.confirmArchiveToggle();
    expect(component.isTogglingArchive()).toBe(false);
    expect(toastServiceMock.error).toHaveBeenCalledWith(
      'Cannot archive category because it has active rewards.'
    );
  });

  it('renders error and forbidden states cleanly', () => {
    categoryServiceMock.getCategories.mockReturnValueOnce(
      throwError(() => new Error('Load error'))
    );
    component.loadCategories();
    fixture.detectChanges();

    expect(component.error()).toBe('Load error');
    expect(component.isForbidden()).toBe(false);
    expect((fixture.nativeElement as HTMLElement).querySelector('app-error-state')).toBeTruthy();

    categoryServiceMock.getCategories.mockReturnValueOnce(
      throwError(
        () =>
          new ApiError({
            status: 403,
            code: 'FORBIDDEN',
            message: 'Forbidden',
            requestUrl: '/api/v1/admin/catalog/categories',
          })
      )
    );
    component.loadCategories();
    fixture.detectChanges();

    expect(component.isForbidden()).toBe(true);
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[data-testid="categories-forbidden-state"]')
    ).toBeTruthy();
  });
});
