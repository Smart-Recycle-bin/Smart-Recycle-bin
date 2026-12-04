import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiClientService } from '../api/api-client.service';
import { API_ENDPOINTS } from '../api/api-endpoints';
import { Page } from '@models/common/page.model';
import {
  AdminSupportTicketItem,
  SupportTicketQuery,
  UpdateSupportTicketStatusRequest,
} from '@models/support';

@Injectable({
  providedIn: 'root',
})
export class SupportTicketsService {
  private readonly apiClient = inject(ApiClientService);

  /**
   * Retrieves paginated support tickets for administrative management.
   */
  getTickets(query?: SupportTicketQuery): Observable<Page<AdminSupportTicketItem>> {
    return this.apiClient.getPaged<AdminSupportTicketItem>(API_ENDPOINTS.support.list, query);
  }

  /**
   * Retrieves a single support ticket by its public ticket code.
   */
  getTicketByCode(ticketCode: string): Observable<AdminSupportTicketItem> {
    return this.apiClient.get<AdminSupportTicketItem>(API_ENDPOINTS.support.detail(ticketCode));
  }

  /**
   * Updates the workflow status of a support ticket.
   */
  updateTicketStatus(
    ticketCode: string,
    req: UpdateSupportTicketStatusRequest
  ): Observable<AdminSupportTicketItem> {
    return this.apiClient.patch<AdminSupportTicketItem>(
      API_ENDPOINTS.support.updateStatus(ticketCode),
      req
    );
  }
}
