import { TableAction, TableColumn } from '@shared/components/table/data-table/data-table';
import { CollectorListItem } from '@models/collector/collector.view-model';
import { AccountStatus, ACCOUNT_STATUS_LABELS } from '@models/user/account-status.enum';
import { BadgeVariant } from '@shared/components/badge/badge';
import { CollectorCredentialsMode } from '@models/collector/collector-credentials-mode.enum';
import { SegmentedOption } from '@shared/components/segmented-control/segmented-control';

export const COLLECTOR_TABLE_COLUMNS: TableColumn<CollectorListItem>[] = [
  {
    key: 'name',
    label: 'Collector',
    sortable: true,
    width: '19%',
    tabletWidth: '17%',
    mobileRole: 'primary',
  },
  {
    key: 'email',
    label: 'Email',
    sortable: true,
    width: '20%',
    tabletWidth: '17%',
  },
  {
    key: 'phone',
    label: 'Phone',
    sortable: true,
    width: '14%',
    tabletWidth: '13%',
  },
  {
    key: 'assignedBinsCount',
    label: 'Assigned Bins',
    sortable: true,
    align: 'center',
    width: '11%',
    tabletWidth: '12%',
    mobileRole: 'metric',
  },
  {
    key: 'status',
    label: 'Status',
    sortable: true,
    width: '11%',
    tabletWidth: '12.5%',
    mobileRole: 'badge',
  },
  {
    key: 'lastActiveAt',
    label: 'Last Active',
    sortable: true,
    value: (row) => (row.lastActiveAt ? new Date(row.lastActiveAt).getTime() : 0),
    width: '13%',
    tabletWidth: '13.5%',
  },
];

export const COLLECTOR_TABLE_ACTIONS: TableAction<CollectorListItem>[] = [
  {
    id: 'edit',
    icon: 'pencil',
    label: 'Edit collector details',
    variant: 'ghost',
    visible: () => true,
  },
  {
    id: 'assign',
    icon: 'truck',
    label: 'Assign smart bin',
    variant: 'ghost',
    visible: () => true,
  },
  {
    id: 'deactivate',
    icon: 'ban',
    label: 'Deactivate collector',
    variant: 'danger',
    visible: (row: CollectorListItem) => row.status === AccountStatus.Active,
  },
];

export const CREDENTIALS_MODE_OPTIONS: SegmentedOption<CollectorCredentialsMode>[] = [
  { label: 'Invite link', value: CollectorCredentialsMode.InviteLink },
  { label: 'Temporary password', value: CollectorCredentialsMode.TemporaryPassword },
];

export function getCollectorStatusBadgeVariant(status: unknown): BadgeVariant {
  switch (status) {
    case AccountStatus.Active:
      return 'success';
    case AccountStatus.Inactive:
    case AccountStatus.Suspended:
    default:
      return 'neutral';
  }
}

export function getCollectorStatusLabel(status: unknown): string {
  if (status === AccountStatus.Inactive || status === AccountStatus.Suspended || status === 'suspended') {
    return 'Inactive';
  }
  if (typeof status === 'string' && Object.prototype.hasOwnProperty.call(ACCOUNT_STATUS_LABELS, status)) {
    return ACCOUNT_STATUS_LABELS[status as AccountStatus];
  }
  return String(status ?? '');
}
