import { Id } from '../common/id.model';
import { SupportTicketStatus } from './support-ticket-status.enum';

/**
 * Administrative support ticket record returned by GET /api/v1/admin/support/tickets
 * and GET /api/v1/admin/support/tickets/{ticketCode}.
 */
export interface AdminSupportTicketItem {
  ticketId: string;
  category: string;
  description: string;
  sessionId?: string | null;
  status: SupportTicketStatus;
  createdAt: string;
  userId?: Id | null;
  userDisplayName?: string | null;
  userEmail?: string | null;
}

/**
 * Request payload for PATCH /api/v1/admin/support/tickets/{ticketCode}/status.
 */
export interface UpdateSupportTicketStatusRequest {
  status: SupportTicketStatus;
}
