import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, expect, it, vi, beforeEach, afterEach } from 'vitest';
import { SupportTickets } from './support-tickets';
import { SupportTicketsService } from '@services/support/support-tickets.service';
import { ToastService } from '@services/toast/toast.service';
import { Page } from '@models/common/page.model';
import {
  AdminSupportTicketItem,
  SupportTicketCategory,
  SupportTicketStatus,
} from '@models/support';
import { ApiError } from '@core/errors/api-error';

const SAMPLE_TICKETS: AdminSupportTicketItem[] = [
  {
    ticketId: 'TICK-8F3A9C12',
    category: SupportTicketCategory.BinIssue,
    description: 'Bin lid did not open after scanning QR code.',
    sessionId: 'sess-101',
    status: SupportTicketStatus.Open,
    createdAt: '2026-12-03T10:15:00Z',
    userId: 15,
    userDisplayName: 'Farida Hassan',
    userEmail: 'farida@ecobin.com',
  },
  {
    ticketId: 'TICK-2B4D7E90',
    category: SupportTicketCategory.GeneralInquiry,
    description: 'Anonymous question about drop-off hours.',
    sessionId: null,
    status: SupportTicketStatus.InProgress,
    createdAt: '2026-12-02T09:00:00Z',
    userId: null,
    userDisplayName: null,
    userEmail: null,
  },
];

function makePage(
  items: AdminSupportTicketItem[],
  page = 1,
  pageSize = 10,
  totalItems = items.length
): Page<AdminSupportTicketItem> {
  return {
    items,
    page,
    pageSize,
    totalItems,
    totalPages: totalItems === 0 ? 0 : Math.ceil(totalItems / pageSize),
  };
}

describe('SupportTickets', () => {
  let component: SupportTickets;
  let fixture: ComponentFixture<SupportTickets>;
  let supportTicketsServiceMock: {
    getTickets: ReturnType<typeof vi.fn>;
    getTicketByCode: ReturnType<typeof vi.fn>;
    updateTicketStatus: ReturnType<typeof vi.fn>;
  };
  let toastServiceMock: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    supportTicketsServiceMock = {
      getTickets: vi.fn().mockReturnValue(of(makePage(structuredClone(SAMPLE_TICKETS)))),
      getTicketByCode: vi.fn().mockImplementation((code: string) => {
        const match = SAMPLE_TICKETS.find((t) => t.ticketId === code) ?? SAMPLE_TICKETS[0];
        return of(structuredClone(match));
      }),
      updateTicketStatus: vi.fn().mockImplementation((code: string, req) =>
        of({
          ...SAMPLE_TICKETS[0],
          ticketId: code,
          status: req.status,
        })
      ),
    };

    toastServiceMock = {
      success: vi.fn(),
      error: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [SupportTickets],
      providers: [
        { provide: SupportTicketsService, useValue: supportTicketsServiceMock },
        { provide: ToastService, useValue: toastServiceMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SupportTickets);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('loads paginated support tickets with default pageSize 10 and createdAt desc sorting', () => {
    expect(supportTicketsServiceMock.getTickets).toHaveBeenCalledWith({
      page: 1,
      pageSize: 10,
      sortBy: 'createdAt',
      sortDir: 'desc',
    });
    expect(component.tickets().length).toBe(2);
    expect(component.subtitle()).toBe('2 tickets · review and update support request status');
    expect(component.getReporterDisplay(SAMPLE_TICKETS[0])).toBe('Farida Hassan');
    expect(component.getReporterDisplay(SAMPLE_TICKETS[1])).toBe('Anonymous submission');
  });

  it('renders empty state when no tickets match filters', () => {
    supportTicketsServiceMock.getTickets.mockReturnValueOnce(of(makePage([])));
    component.reloadTickets();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-empty-state')).toBeTruthy();
    expect(compiled.textContent).toContain('No support tickets found');
  });

  it('renders error state and allows retry on API failure', () => {
    supportTicketsServiceMock.getTickets.mockReturnValueOnce(
      throwError(() => new Error('Backend unavailable'))
    );
    component.reloadTickets();
    fixture.detectChanges();

    expect(component.isForbidden()).toBe(false);
    expect(component.error()).toBe('Backend unavailable');
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('app-error-state')).toBeTruthy();

    supportTicketsServiceMock.getTickets.mockReturnValueOnce(
      of(makePage(structuredClone(SAMPLE_TICKETS)))
    );
    component.reloadTickets();
    fixture.detectChanges();

    expect(component.error()).toBeNull();
    expect(component.tickets().length).toBe(2);
  });

  it('renders restricted forbidden state on 403 error without retry', () => {
    const forbiddenErr = new ApiError({
      status: 403,
      code: 'FORBIDDEN',
      message: 'You do not have permission to access this resource.',
      requestUrl: '/api/v1/admin/support/tickets',
    });
    supportTicketsServiceMock.getTickets.mockReturnValueOnce(throwError(() => forbiddenErr));

    component.reloadTickets();
    fixture.detectChanges();

    expect(component.isForbidden()).toBe(true);
    const compiled = fixture.nativeElement as HTMLElement;
    const forbiddenEl = compiled.querySelector('[data-testid="support-forbidden-state"]');
    expect(forbiddenEl).toBeTruthy();
    expect(forbiddenEl?.textContent).toContain('Access restricted');
  });

  it('reloads tickets when status, category, or debounced search filters change', () => {
    vi.useFakeTimers();

    component.handleStatusFilterChange(SupportTicketStatus.Open);
    expect(supportTicketsServiceMock.getTickets).toHaveBeenLastCalledWith(
      expect.objectContaining({
        page: 1,
        pageSize: 10,
        status: SupportTicketStatus.Open,
      })
    );

    component.handleCategoryFilterChange(SupportTicketCategory.BinIssue);
    expect(supportTicketsServiceMock.getTickets).toHaveBeenLastCalledWith(
      expect.objectContaining({
        page: 1,
        pageSize: 10,
        status: SupportTicketStatus.Open,
        category: SupportTicketCategory.BinIssue,
      })
    );

    component.handleSearch('lid');
    vi.advanceTimersByTime(300);
    expect(supportTicketsServiceMock.getTickets).toHaveBeenLastCalledWith(
      expect.objectContaining({
        page: 1,
        pageSize: 10,
        status: SupportTicketStatus.Open,
        category: SupportTicketCategory.BinIssue,
        search: 'lid',
      })
    );
  });

  it('opens detail drawer, fetches latest ticket, and updates status', () => {
    component.openTicketDrawer(SAMPLE_TICKETS[0]);
    expect(component.isDrawerOpen()).toBe(true);
    expect(supportTicketsServiceMock.getTicketByCode).toHaveBeenCalledWith('TICK-8F3A9C12');
    expect(component.statusForm.controls.status.value).toBe(SupportTicketStatus.Open);

    component.statusForm.patchValue({ status: SupportTicketStatus.Resolved });
    component.submitStatusUpdate();

    expect(supportTicketsServiceMock.updateTicketStatus).toHaveBeenCalledWith(
      'TICK-8F3A9C12',
      { status: SupportTicketStatus.Resolved }
    );
    expect(toastServiceMock.success).toHaveBeenCalledWith(
      'Ticket TICK-8F3A9C12 marked as Resolved'
    );
    expect(component.isDrawerOpen()).toBe(false);
    expect(supportTicketsServiceMock.getTickets).toHaveBeenCalledTimes(2);
  });

  it('surfaces validation field errors returned when updating ticket status', () => {
    component.openTicketDrawer(SAMPLE_TICKETS[0]);
    supportTicketsServiceMock.updateTicketStatus.mockReturnValueOnce(
      throwError(
        () =>
          new ApiError({
            status: 400,
            code: 'VALIDATION_ERROR',
            message: 'Invalid status value.',
            details: [{ field: 'status', message: 'Must be open, in_progress, resolved, or closed.' }],
            requestUrl: '/api/v1/admin/support/tickets/TICK-8F3A9C12/status',
          })
      )
    );

    component.statusForm.patchValue({ status: SupportTicketStatus.Closed });
    component.submitStatusUpdate();

    expect(component.isSavingStatus()).toBe(false);
    expect(component.statusForm.controls.status.errors).toEqual({
      serverError: 'Must be open, in_progress, resolved, or closed.',
    });
    expect(component.isDrawerOpen()).toBe(true);
  });
});
