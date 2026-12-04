import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { describe, expect, it, beforeEach, afterEach } from 'vitest';
import { RewardCategoryService } from './reward-category.service';
import { ApiClientService } from '../api/api-client.service';
import { resolveApiBaseUrl } from '@core/interceptors/shared/api-url';
import { RewardCategoryStatus } from '@models/reward-category';

const apiBaseUrl = resolveApiBaseUrl();

describe('RewardCategoryService', () => {
  let service: RewardCategoryService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        RewardCategoryService,
        ApiClientService,
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(RewardCategoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should fetch active categories by default', () => {
    service.getCategories().subscribe((cats) => {
      expect(cats.length).toBe(1);
      expect(cats[0].categoryId).toBe(1);
      expect(cats[0].status).toBe(RewardCategoryStatus.Active);
    });

    const req = httpMock.expectOne(`${apiBaseUrl}/admin/catalog/categories`);
    expect(req.request.method).toBe('GET');
    req.flush({
      success: true,
      data: [{ categoryId: 1, name: 'Groceries', status: 'active', logoUrl: null }],
    });
  });

  it('should pass includeArchived=true when requested', () => {
    service.getCategories(true).subscribe((cats) => {
      expect(cats.length).toBe(2);
      expect(cats[1].status).toBe(RewardCategoryStatus.Archived);
    });

    const req = httpMock.expectOne(
      `${apiBaseUrl}/admin/catalog/categories?includeArchived=true`
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      success: true,
      data: [
        { categoryId: 1, name: 'Groceries', status: 'active', logoUrl: null },
        { categoryId: 2, name: 'Legacy', status: 'archived', logoUrl: null },
      ],
    });
  });

  it('should create, update, archive, and unarchive a reward category', () => {
    service
      .createCategory({ name: 'Eco Goods', logoUrl: 'https://cdn.ecobin.com/categories/eco.png' })
      .subscribe((cat) => {
        expect(cat.categoryId).toBe(5);
      });
    const createReq = httpMock.expectOne(`${apiBaseUrl}/admin/catalog/categories`);
    expect(createReq.request.method).toBe('POST');
    expect(createReq.request.body).toEqual({
      name: 'Eco Goods',
      logoUrl: 'https://cdn.ecobin.com/categories/eco.png',
    });
    createReq.flush({
      success: true,
      data: {
        categoryId: 5,
        name: 'Eco Goods',
        status: 'active',
        logoUrl: 'https://cdn.ecobin.com/categories/eco.png',
      },
    });

    service.updateCategory(5, { name: 'Eco Lifestyle', logoUrl: null }).subscribe((cat) => {
      expect(cat.name).toBe('Eco Lifestyle');
    });
    const updateReq = httpMock.expectOne(`${apiBaseUrl}/admin/catalog/categories/5`);
    expect(updateReq.request.method).toBe('PUT');
    expect(updateReq.request.body).toEqual({ name: 'Eco Lifestyle', logoUrl: null });
    updateReq.flush({
      success: true,
      data: { categoryId: 5, name: 'Eco Lifestyle', status: 'active', logoUrl: null },
    });

    service.archiveCategory(5).subscribe((res) => {
      expect(res.status).toBe(RewardCategoryStatus.Archived);
    });
    const archiveReq = httpMock.expectOne(`${apiBaseUrl}/admin/catalog/categories/5/archive`);
    expect(archiveReq.request.method).toBe('POST');
    archiveReq.flush({
      success: true,
      data: { categoryId: 5, status: 'archived', archivedAt: '2026-12-04T00:00:00Z' },
    });

    service.unarchiveCategory(5).subscribe((res) => {
      expect(res.status).toBe(RewardCategoryStatus.Active);
    });
    const unarchiveReq = httpMock.expectOne(`${apiBaseUrl}/admin/catalog/categories/5/unarchive`);
    expect(unarchiveReq.request.method).toBe('POST');
    unarchiveReq.flush({
      success: true,
      data: { categoryId: 5, status: 'active' },
    });
  });

  it('should upload category logo with folder=categories query parameter', () => {
    const file = new File(['logo'], 'logo.png', { type: 'image/png' });
    service.uploadLogo(file).subscribe((res) => {
      expect(res.imageUrl).toBe('https://cdn.ecobin.com/categories/logo.png');
    });

    const req = httpMock.expectOne(`${apiBaseUrl}/admin/catalog/upload-image?folder=categories`);
    expect(req.request.method).toBe('POST');
    req.flush({
      success: true,
      data: { imageUrl: 'https://cdn.ecobin.com/categories/logo.png' },
    });
  });
});
