import { TableAction, TableColumn } from '@shared/components/table/data-table/data-table';
import { RecyclerListItem } from '@models/user/recycler.view-model';
import { AccountStatus, ACCOUNT_STATUS_LABELS } from '@models/user/account-status.enum';
import { BadgeVariant } from '@shared/components/badge/badge';
import { SelectOption } from '@shared/components/form/select/select';

export const RECYCLER_TABLE_COLUMNS: TableColumn<RecyclerListItem>[] = [
  {
    key: 'name',
    label: 'User',
    sortable: true,
    width: '18.5%',
  },
  {
    key: 'email',
    label: 'Email',
    sortable: true,
    width: '20%',
  },
  {
    key: 'availablePoints',
    label: 'Available Points',
    sortable: true,
    align: 'right',
    width: '11.5%',
  },
  {
    key: 'lifetimePoints',
    label: 'Lifetime Points',
    sortable: true,
    align: 'right',
    width: '11.5%',
  },
  {
    key: 'totalSessions',
    label: 'Sessions',
    sortable: true,
    align: 'right',
    width: '9%',
  },
  {
    key: 'status',
    label: 'Status',
    sortable: true,
    width: '11%',
  },
  {
    key: 'joinedAt',
    label: 'Joined',
    sortable: true,
    value: (row) => (row.joinedAt ? new Date(row.joinedAt).getTime() : 0),
    width: '9%',
  },
];

export const RECYCLER_SORT_OPTIONS: SelectOption[] = [
  { label: 'Default order', value: '' },
  ...RECYCLER_TABLE_COLUMNS.filter((col) => col.sortable).map((col) => ({
    label: col.label,
    value: col.key,
  })),
];

export function getRecyclerMobileActionLabel(actionId: string): string {
  switch (actionId) {
    case 'view':
      return 'View';
    case 'suspend':
      return 'Suspend';
    case 'unsuspend':
      return 'Reactivate';
    default:
      return actionId;
  }
}

export const RECYCLER_TABLE_ACTIONS: TableAction<RecyclerListItem>[] = [
  {
    id: 'view',
    icon: 'eye',
    label: 'View details (Coming soon)',
    disabled: () => true,
    visible: () => true,
  },
  {
    id: 'suspend',
    icon: 'ban',
    label: 'Suspend recycler',
    variant: 'danger',
    visible: (row: RecyclerListItem) => row.status === AccountStatus.Active,
  },
  {
    id: 'unsuspend',
    icon: 'refresh',
    label: 'Unsuspend recycler',
    variant: 'ghost',
    visible: (row: RecyclerListItem) => row.status === AccountStatus.Suspended,
  },
];

export const RECYCLER_STATUS_OPTIONS: SelectOption[] = [
  { label: 'All statuses', value: '' },
  { label: ACCOUNT_STATUS_LABELS[AccountStatus.Active], value: AccountStatus.Active },
  { label: ACCOUNT_STATUS_LABELS[AccountStatus.Suspended], value: AccountStatus.Suspended },
  { label: ACCOUNT_STATUS_LABELS[AccountStatus.Banned], value: AccountStatus.Banned },
];

export function getRecyclerStatusBadgeVariant(status: unknown): BadgeVariant {
  switch (status) {
    case AccountStatus.Active:
      return 'success';
    case AccountStatus.Suspended:
      return 'warning';
    case AccountStatus.Banned:
      return 'danger';
    case AccountStatus.Inactive:
    default:
      return 'neutral';
  }
}

export function getRecyclerStatusLabel(status: unknown): string {
  if (typeof status === 'string' && Object.prototype.hasOwnProperty.call(ACCOUNT_STATUS_LABELS, status)) {
    return ACCOUNT_STATUS_LABELS[status as AccountStatus];
  }
  return String(status ?? '');
}
