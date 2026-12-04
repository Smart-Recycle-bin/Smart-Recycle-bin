import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { describe, expect, it, beforeEach, afterEach } from 'vitest';
import { SupportTicketsService } from './support-tickets.service';
import { ApiClientService } from '../api/api-client.service';
import { resolveApiBaseUrl } from '@core/interceptors/shared/api-url';
import { SupportTicketStatus } from '@models/support';

const apiBaseUrl = resolveApiBaseUrl();

describe('SupportTicketsService', () => {
  let service: SupportTicketsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        SupportTicketsService,
        ApiClientService,
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(SupportTicketsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should fetch paginated support tickets with filters', () => {
    service
      .getTickets({
        status: SupportTicketStatus.Open,
        category: 'bin_issue',
        search: 'TICK-1',
        page: 2,
        pageSize: 10,
      })
      .subscribe((page) => {
        expect(page.items.length).toBe(1);
        expect(page.items[0].ticketId).toBe('TICK-1001ABCD');
        expect(page.page).toBe(2);
        expect(page.totalItems).toBe(11);
        expect(page.totalPages).toBe(2);
      });

    const req = httpMock.expectOne(
      `${apiBaseUrl}/admin/support/tickets?status=open&category=bin_issue&search=TICK-1&page=2&pageSize=10`
    );
    expect(req.request.method).toBe('GET');
    req.flush({
      success: true,
      data: [
        {
          ticketId: 'TICK-1001ABCD',
          category: 'bin_issue',
          description: 'Bin lid stuck',
          sessionId: null,
          status: 'open',
          createdAt: '2026-12-03T10:00:00Z',
          userId: 42,
          userDisplayName: 'Farida',
          userEmail: 'farida@ecobin.com',
        },
      ],
      meta: { page: 2, pageSize: 10, totalItems: 11, totalPages: 2 },
    });
  });

  it('should fetch a single ticket by code', () => {
    service.getTicketByCode('TICK-8F3A9C12').subscribe((ticket) => {
      expect(ticket.ticketId).toBe('TICK-8F3A9C12');
      expect(ticket.status).toBe(SupportTicketStatus.InProgress);
    });

    const req = httpMock.expectOne(`${apiBaseUrl}/admin/support/tickets/TICK-8F3A9C12`);
    expect(req.request.method).toBe('GET');
    req.flush({
      success: true,
      data: {
        ticketId: 'TICK-8F3A9C12',
        category: 'general_inquiry',
        description: 'Need help',
        sessionId: null,
        status: 'in_progress',
        createdAt: '2026-12-03T10:00:00Z',
        userId: null,
        userDisplayName: null,
        userEmail: null,
      },
    });
  });

  it('should update ticket status via PATCH', () => {
    service
      .updateTicketStatus('TICK-8F3A9C12', { status: SupportTicketStatus.Resolved })
      .subscribe((ticket) => {
        expect(ticket.status).toBe(SupportTicketStatus.Resolved);
      });

    const req = httpMock.expectOne(`${apiBaseUrl}/admin/support/tickets/TICK-8F3A9C12/status`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({ status: 'resolved' });
    req.flush({
      success: true,
      data: {
        ticketId: 'TICK-8F3A9C12',
        category: 'bin_issue',
        description: 'Lid issue fixed',
        sessionId: null,
        status: 'resolved',
        createdAt: '2026-12-03T10:00:00Z',
        userId: 12,
        userDisplayName: 'Omar',
        userEmail: 'omar@ecobin.com',
      },
    });
  });
});
