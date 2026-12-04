import { Id } from '../common/id.model';
import { RewardCategoryStatus } from './reward-category-status.enum';

/**
 * Reward category item returned by GET /api/v1/admin/catalog/categories.
 */
export interface RewardCategoryItem {
  categoryId: Id;
  name: string;
  status: RewardCategoryStatus;
  logoUrl?: string | null;
}

/**
 * Request payload for POST /api/v1/admin/catalog/categories.
 */
export interface CreateRewardCategoryRequest {
  name: string;
  logoUrl?: string | null;
}

/**
 * Request payload for PUT /api/v1/admin/catalog/categories/{categoryId}.
 */
export interface UpdateRewardCategoryRequest {
  name: string;
  logoUrl?: string | null;
}

/**
 * Response data for POST /api/v1/admin/catalog/categories/{categoryId}/archive
 * and POST /api/v1/admin/catalog/categories/{categoryId}/unarchive.
 */
export interface CategoryArchiveStatusResponse {
  categoryId: Id;
  status: RewardCategoryStatus;
  archivedAt?: string | null;
}
