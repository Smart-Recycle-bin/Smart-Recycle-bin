import { TableAction, TableColumn } from '@shared/components/table/data-table/data-table';
import { BadgeVariant } from '@shared/components/badge/badge';
import { SelectOption } from '@shared/components/form/select/select';
import {
  AdminSupportTicketItem,
  SUPPORT_TICKET_CATEGORY_LABELS,
  SUPPORT_TICKET_STATUS_LABELS,
  SupportTicketCategory,
  SupportTicketStatus,
} from '@models/support';

export const SUPPORT_TICKET_STATUS_OPTIONS: SelectOption[] = [
  { label: 'All statuses', value: '' },
  { label: 'Open', value: SupportTicketStatus.Open },
  { label: 'In Progress', value: SupportTicketStatus.InProgress },
  { label: 'Resolved', value: SupportTicketStatus.Resolved },
  { label: 'Closed', value: SupportTicketStatus.Closed },
];

export const SUPPORT_TICKET_UPDATE_STATUS_OPTIONS: SelectOption[] = [
  { label: 'Open', value: SupportTicketStatus.Open },
  { label: 'In Progress', value: SupportTicketStatus.InProgress },
  { label: 'Resolved', value: SupportTicketStatus.Resolved },
  { label: 'Closed', value: SupportTicketStatus.Closed },
];

export const SUPPORT_TICKET_CATEGORY_OPTIONS: SelectOption[] = [
  { label: 'All categories', value: '' },
  { label: 'General inquiry', value: SupportTicketCategory.GeneralInquiry },
  { label: 'Bin issue', value: SupportTicketCategory.BinIssue },
  { label: 'Points issue', value: SupportTicketCategory.PointsIssue },
  { label: 'Voucher issue', value: SupportTicketCategory.VoucherIssue },
];

export const SUPPORT_TICKET_STATUS_BADGE_VARIANTS: Record<SupportTicketStatus, BadgeVariant> = {
  [SupportTicketStatus.Open]: 'warning',
  [SupportTicketStatus.InProgress]: 'info',
  [SupportTicketStatus.Resolved]: 'success',
  [SupportTicketStatus.Closed]: 'neutral',
};

export const SUPPORT_TICKET_TABLE_COLUMNS: TableColumn<AdminSupportTicketItem>[] = [
  {
    key: 'ticketId',
    label: 'Ticket ID',
    sortable: true,
    width: '14%',
    tabletWidth: '15%',
    mobileRole: 'primary',
  },
  {
    key: 'category',
    label: 'Category',
    sortable: true,
    width: '14%',
    tabletWidth: '13.5%',
    mobileRole: 'secondary',
  },
  {
    key: 'description',
    label: 'Description',
    sortable: false,
    width: '21%',
    tabletWidth: '19%',
  },
  {
    key: 'userDisplayName',
    label: 'Reporter',
    sortable: false,
    width: '18%',
    tabletWidth: '18%',
  },
  {
    key: 'status',
    label: 'Status',
    sortable: true,
    align: 'center',
    width: '12%',
    tabletWidth: '13.5%',
    mobileRole: 'badge',
  },
  {
    key: 'createdAt',
    label: 'Submitted',
    sortable: true,
    width: '13%',
    tabletWidth: '12%',
    mobileRole: 'metric',
  },
];

export const SUPPORT_TICKET_TABLE_ACTIONS: TableAction<AdminSupportTicketItem>[] = [
  {
    id: 'manage',
    icon: 'eye',
    label: 'View & manage ticket',
    variant: 'ghost',
  },
];

export function getSupportTicketStatusBadgeVariant(status: SupportTicketStatus): BadgeVariant {
  return SUPPORT_TICKET_STATUS_BADGE_VARIANTS[status] ?? 'neutral';
}

export function getSupportTicketStatusLabel(status: SupportTicketStatus | string): string {
  return SUPPORT_TICKET_STATUS_LABELS[status as SupportTicketStatus] ?? status;
}

export function getSupportTicketCategoryLabel(category: string): string {
  const known = SUPPORT_TICKET_CATEGORY_LABELS[category as SupportTicketCategory];
  if (known) {
    return known;
  }
  return category
    .split('_')
    .filter(Boolean)
    .map((part) => part.charAt(0).toUpperCase() + part.slice(1))
    .join(' ');
}
