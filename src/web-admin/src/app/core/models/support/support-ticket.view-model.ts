import { PageQuery } from '../common/page.model';
import { SupportTicketStatus } from './support-ticket-status.enum';

/**
 * Filter and pagination query parameters for GET /api/v1/admin/support/tickets.
 */
export interface SupportTicketQuery extends PageQuery {
  status?: SupportTicketStatus;
  category?: string;
  search?: string;
}
