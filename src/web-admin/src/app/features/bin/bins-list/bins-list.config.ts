import { TableAction, TableColumn } from '@shared/components/table/data-table/data-table';
import { BinListItem } from '@models/bin/bin.view-model';
import { BinStatus, BIN_STATUS_LABELS } from '@models/bin/bin-status.enum';
import { BadgeVariant } from '@shared/components/badge/badge';

export const BIN_TABLE_COLUMNS: TableColumn<BinListItem>[] = [
  {
    key: 'binId',
    label: 'Bin ID',
    sortable: true,
    width: '9%',
    tabletWidth: '10.5%',
  },
  {
    key: 'name',
    label: 'Name & Area',
    sortable: true,
    width: '18%',
    tabletWidth: '15.5%',
    mobileRole: 'primary',
  },
  {
    key: 'district',
    label: 'District',
    sortable: true,
    width: '10%',
    tabletWidth: '10%',
    mobileRole: 'secondary',
  },
  {
    key: 'fillLevel',
    label: 'Fill Level',
    sortable: true,
    width: '14%',
    tabletWidth: '13.5%',
    mobileRole: 'metric',
  },
  {
    key: 'status',
    label: 'Status',
    sortable: true,
    width: '14%',
    tabletWidth: '14.5%',
    mobileRole: 'badge',
  },
  {
    key: 'collectorName',
    label: 'Collector',
    sortable: true,
    width: '15%',
    tabletWidth: '15%',
  },
  {
    key: 'lastServicedAt',
    label: 'Last Serviced',
    sortable: true,
    value: (row) => (row.lastServicedAt ? new Date(row.lastServicedAt).getTime() : 0),
    width: '12%',
    tabletWidth: '12.5%',
  },
];

export const BIN_TABLE_ACTIONS: TableAction<BinListItem>[] = [
  {
    id: 'edit',
    icon: 'pencil',
    label: 'Edit bin metadata',
    ariaLabel: (row) => `Edit ${row.name}`,
    variant: 'ghost',
    visible: () => true,
  },
];

export function getBinStatusBadgeVariant(status: unknown): BadgeVariant {
  switch (status) {
    case BinStatus.Available:
      return 'success';
    case BinStatus.EightyPercentFull:
      return 'warning';
    case BinStatus.NeedsServicing:
      return 'danger';
    case BinStatus.Offline:
    default:
      return 'neutral';
  }
}

export function getBinStatusLabel(status: unknown): string {
  if (typeof status === 'string' && Object.prototype.hasOwnProperty.call(BIN_STATUS_LABELS, status)) {
    return BIN_STATUS_LABELS[status as BinStatus];
  }
  return String(status ?? '');
}
