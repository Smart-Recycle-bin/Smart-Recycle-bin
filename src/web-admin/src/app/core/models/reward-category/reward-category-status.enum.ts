export const RewardCategoryStatus = {
  Active: 'active',
  Archived: 'archived',
} as const;

export type RewardCategoryStatus =
  (typeof RewardCategoryStatus)[keyof typeof RewardCategoryStatus];

export const REWARD_CATEGORY_STATUS_LABELS: Record<RewardCategoryStatus, string> = {
  [RewardCategoryStatus.Active]: 'Active',
  [RewardCategoryStatus.Archived]: 'Archived',
};
