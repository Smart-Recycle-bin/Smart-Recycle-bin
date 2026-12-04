export const SupportTicketCategory = {
  GeneralInquiry: 'general_inquiry',
  BinIssue: 'bin_issue',
  PointsIssue: 'points_issue',
  VoucherIssue: 'voucher_issue',
} as const;

export type SupportTicketCategory =
  (typeof SupportTicketCategory)[keyof typeof SupportTicketCategory];

export const SUPPORT_TICKET_CATEGORY_LABELS: Record<SupportTicketCategory, string> = {
  [SupportTicketCategory.GeneralInquiry]: 'General inquiry',
  [SupportTicketCategory.BinIssue]: 'Bin issue',
  [SupportTicketCategory.PointsIssue]: 'Points issue',
  [SupportTicketCategory.VoucherIssue]: 'Voucher issue',
};
