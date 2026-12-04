export const SupportTicketStatus = {
  Open: 'open',
  InProgress: 'in_progress',
  Resolved: 'resolved',
  Closed: 'closed',
} as const;

export type SupportTicketStatus =
  (typeof SupportTicketStatus)[keyof typeof SupportTicketStatus];

export const SUPPORT_TICKET_STATUS_LABELS: Record<SupportTicketStatus, string> = {
  [SupportTicketStatus.Open]: 'Open',
  [SupportTicketStatus.InProgress]: 'In Progress',
  [SupportTicketStatus.Resolved]: 'Resolved',
  [SupportTicketStatus.Closed]: 'Closed',
};
