import { TableAction, TableColumn } from '@shared/components/table/data-table/data-table';
import { BadgeVariant } from '@shared/components/badge/badge';
import { SelectOption } from '@shared/components/form/select/select';
import {
  REWARD_CATEGORY_STATUS_LABELS,
  RewardCategoryItem,
  RewardCategoryStatus,
} from '@models/reward-category';

export const CATEGORY_STATUS_FILTER_OPTIONS: SelectOption[] = [
  { label: 'All statuses', value: '' },
  { label: 'Active', value: RewardCategoryStatus.Active },
  { label: 'Archived', value: RewardCategoryStatus.Archived },
];

export const CATEGORY_STATUS_BADGE_VARIANTS: Record<RewardCategoryStatus, BadgeVariant> = {
  [RewardCategoryStatus.Active]: 'success',
  [RewardCategoryStatus.Archived]: 'neutral',
};

export const CATEGORY_TABLE_COLUMNS: TableColumn<RewardCategoryItem>[] = [
  {
    key: 'name',
    label: 'Category',
    sortable: true,
    width: '46%',
    mobileRole: 'primary',
  },
  {
    key: 'categoryId',
    label: 'ID',
    sortable: true,
    width: '18%',
    mobileRole: 'secondary',
  },
  {
    key: 'status',
    label: 'Status',
    sortable: true,
    align: 'center',
    width: '20%',
    mobileRole: 'badge',
  },
];

export const CATEGORY_TABLE_ACTIONS: TableAction<RewardCategoryItem>[] = [
  {
    id: 'edit',
    icon: 'pencil',
    label: 'Edit category',
    variant: 'ghost',
  },
  {
    id: 'archive',
    icon: 'archive',
    label: 'Archive category',
    variant: 'danger',
    visible: (row) => row.status !== RewardCategoryStatus.Archived,
  },
  {
    id: 'unarchive',
    icon: 'refresh',
    label: 'Unarchive category',
    variant: 'primary',
    visible: (row) => row.status === RewardCategoryStatus.Archived,
  },
];

export function getCategoryStatusBadgeVariant(status: RewardCategoryStatus): BadgeVariant {
  return CATEGORY_STATUS_BADGE_VARIANTS[status] ?? 'neutral';
}

export function getCategoryStatusLabel(status: RewardCategoryStatus | string): string {
  return REWARD_CATEGORY_STATUS_LABELS[status as RewardCategoryStatus] ?? status;
}
