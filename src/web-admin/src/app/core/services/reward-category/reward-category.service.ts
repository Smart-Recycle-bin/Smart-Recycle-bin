import { inject, Injectable } from '@angular/core';
import { HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { REQUEST_TIMEOUT } from '@core/interceptors/shared/http-context-tokens';
import { ApiClientService } from '../api/api-client.service';
import { API_ENDPOINTS } from '../api/api-endpoints';
import { Id } from '@models/common/id.model';
import {
  CategoryArchiveStatusResponse,
  CreateRewardCategoryRequest,
  RewardCategoryItem,
  UpdateRewardCategoryRequest,
} from '@models/reward-category';

@Injectable({
  providedIn: 'root',
})
export class RewardCategoryService {
  private readonly apiClient = inject(ApiClientService);

  /**
   * Retrieves reward categories.
   * Defaults to active categories only; pass includeArchived=true for admin management.
   */
  getCategories(includeArchived = false): Observable<RewardCategoryItem[]> {
    return this.apiClient.get<RewardCategoryItem[]>(API_ENDPOINTS.rewardCategory.list, {
      params: includeArchived ? { includeArchived: true } : undefined,
    });
  }

  /**
   * Creates a new reward category.
   */
  createCategory(req: CreateRewardCategoryRequest): Observable<RewardCategoryItem> {
    return this.apiClient.post<RewardCategoryItem>(API_ENDPOINTS.rewardCategory.create, req);
  }

  /**
   * Updates an existing reward category.
   */
  updateCategory(
    categoryId: Id,
    req: UpdateRewardCategoryRequest
  ): Observable<RewardCategoryItem> {
    return this.apiClient.put<RewardCategoryItem>(
      API_ENDPOINTS.rewardCategory.update(categoryId),
      req
    );
  }

  /**
   * Archives a reward category.
   */
  archiveCategory(categoryId: Id): Observable<CategoryArchiveStatusResponse> {
    return this.apiClient.post<CategoryArchiveStatusResponse>(
      API_ENDPOINTS.rewardCategory.archive(categoryId),
      {}
    );
  }

  /**
   * Restores an archived reward category to active status.
   */
  unarchiveCategory(categoryId: Id): Observable<CategoryArchiveStatusResponse> {
    return this.apiClient.post<CategoryArchiveStatusResponse>(
      API_ENDPOINTS.rewardCategory.unarchive(categoryId),
      {}
    );
  }

  /**
   * Uploads a reward category logo asset using the existing R2 upload endpoint (folder=categories).
   */
  uploadLogo(file: File): Observable<{ imageUrl: string }> {
    const formData = new FormData();
    formData.append('file', file);
    const context = new HttpContext().set(REQUEST_TIMEOUT, 120_000);
    return this.apiClient.post<{ imageUrl: string }>(
      API_ENDPOINTS.rewardCategory.uploadLogo,
      formData,
      {
        params: { folder: 'categories' },
        context,
      }
    );
  }
}
