import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, tap, throwError } from 'rxjs';
import { SupportTicketsService } from '@services/support/support-tickets.service';
import { ToastService } from '@services/toast/toast.service';
import { getErrorMessage, getFieldErrors } from '@core/errors/error-message';
import { pluralize } from '@shared/utils/format';
import { createPagedList } from '@shared/utils/paged-list';
import { trimmedRequired } from '@shared/validators';
import {
  AdminSupportTicketItem,
  SupportTicketQuery,
  SupportTicketStatus,
} from '@models/support';
import { PageHeader } from '@shared/components/page-header/page-header';
import { SearchInput } from '@shared/components/form/search-input/search-input';
import { Select } from '@shared/components/form/select/select';
import { Button } from '@shared/components/button/button';
import { Badge, BadgeVariant } from '@shared/components/badge/badge';
import { DataTable } from '@shared/components/table/data-table/data-table';
import { CellTemplateDirective } from '@shared/components/table/data-table/cell-template.directive';
import { MonoIdCell } from '@shared/components/table/cells/mono-id-cell/mono-id-cell';
import { ResourceState } from '@shared/components/resource-state/resource-state';
import { ErrorState } from '@shared/components/error-state/error-state';
import { Skeleton } from '@shared/components/skeleton/skeleton';
import { Drawer } from '@shared/components/overlay/drawer/drawer';
import { DateTimePipe } from '@shared/pipes';
import {
  SUPPORT_TICKET_CATEGORY_OPTIONS,
  SUPPORT_TICKET_STATUS_OPTIONS,
  SUPPORT_TICKET_TABLE_ACTIONS,
  SUPPORT_TICKET_TABLE_COLUMNS,
  SUPPORT_TICKET_UPDATE_STATUS_OPTIONS,
  getSupportTicketCategoryLabel,
  getSupportTicketStatusBadgeVariant,
  getSupportTicketStatusLabel,
} from './support-tickets.config';

@Component({
  selector: 'app-support-tickets',
  imports: [
    ReactiveFormsModule,
    PageHeader,
    SearchInput,
    Select,
    Button,
    Badge,
    DataTable,
    CellTemplateDirective,
    MonoIdCell,
    ResourceState,
    ErrorState,
    Skeleton,
    Drawer,
    DateTimePipe,
  ],
  templateUrl: './support-tickets.html',
  styleUrl: './support-tickets.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SupportTickets {
  private readonly supportTicketsService = inject(SupportTicketsService);
  private readonly toastService = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  readonly columns = SUPPORT_TICKET_TABLE_COLUMNS;
  readonly tableActions = SUPPORT_TICKET_TABLE_ACTIONS;
  readonly statusOptions = SUPPORT_TICKET_STATUS_OPTIONS;
  readonly updateStatusOptions = SUPPORT_TICKET_UPDATE_STATUS_OPTIONS;
  readonly categoryOptions = SUPPORT_TICKET_CATEGORY_OPTIONS;

  readonly isForbidden = signal<boolean>(false);

  readonly pagedList = createPagedList<AdminSupportTicketItem, SupportTicketQuery>({
    fetch: (query) =>
      this.supportTicketsService.getTickets(query).pipe(
        tap(() => this.isForbidden.set(false)),
        catchError((err) => {
          this.isForbidden.set(this.extractStatusCode(err) === 403);
          return throwError(() => err);
        })
      ),
    initial: {
      pageSize: 10,
      sortBy: 'createdAt',
      sortDir: 'desc',
    },
    debounceKeys: ['search'],
    debounceMs: 300,
  });

  readonly tickets = this.pagedList.items;
  readonly isLoading = this.pagedList.loading;
  readonly error = this.pagedList.error;

  readonly subtitle = computed(
    () => `${pluralize(this.pagedList.total(), 'ticket')} · review and update support request status`
  );

  // Drawer state
  readonly isDrawerOpen = signal<boolean>(false);
  readonly selectedTicket = signal<AdminSupportTicketItem | null>(null);
  readonly isLoadingDetail = signal<boolean>(false);
  readonly detailError = signal<string | null>(null);
  readonly isSavingStatus = signal<boolean>(false);

  readonly statusForm = this.fb.group({
    status: [SupportTicketStatus.Open as SupportTicketStatus, [trimmedRequired]],
  });

  readonly getRowId = (row: AdminSupportTicketItem): string => row.ticketId;

  handleSearch(search: string): void {
    this.pagedList.patchFilters({ search: search || undefined });
  }

  handleStatusFilterChange(status: string | number): void {
    this.pagedList.patchFilters({
      status: status ? (status as SupportTicketStatus) : undefined,
    });
  }

  handleCategoryFilterChange(category: string | number): void {
    this.pagedList.patchFilters({
      category: category ? String(category) : undefined,
    });
  }

  reloadTickets(): void {
    this.pagedList.reload();
  }

  handleTableAction(event: { action: string; row: AdminSupportTicketItem }): void {
    if (event.action === 'manage') {
      this.openTicketDrawer(event.row);
    }
  }

  openTicketDrawer(ticket: AdminSupportTicketItem): void {
    this.selectedTicket.set(ticket);
    this.detailError.set(null);
    this.statusForm.reset({ status: ticket.status });
    this.isDrawerOpen.set(true);
    this.fetchTicketDetail(ticket.ticketId);
  }

  private fetchTicketDetail(ticketCode: string): void {
    this.isLoadingDetail.set(true);
    this.supportTicketsService
      .getTicketByCode(ticketCode)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.selectedTicket.set(detail);
          this.statusForm.patchValue({ status: detail.status });
          this.isLoadingDetail.set(false);
        },
        error: (err) => {
          this.isLoadingDetail.set(false);
          const status = this.extractStatusCode(err);
          if (status !== 401 && status !== 403) {
            this.detailError.set(getErrorMessage(err, 'Failed to refresh ticket details.'));
          }
        },
      });
  }

  closeDrawer(): void {
    if (this.isSavingStatus()) return;
    this.isDrawerOpen.set(false);
    this.selectedTicket.set(null);
    this.detailError.set(null);
    this.isLoadingDetail.set(false);
  }

  submitStatusUpdate(): void {
    const ticket = this.selectedTicket();
    if (!ticket || this.statusForm.invalid || this.isSavingStatus()) {
      this.statusForm.markAllAsTouched();
      return;
    }

    const nextStatus = this.statusForm.controls.status.value;
    if (!nextStatus) return;

    this.isSavingStatus.set(true);
    this.supportTicketsService
      .updateTicketStatus(ticket.ticketId, { status: nextStatus })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.isSavingStatus.set(false);
          this.selectedTicket.set(updated);
          this.statusForm.patchValue({ status: updated.status });
          this.toastService.success(
            `Ticket ${updated.ticketId} marked as ${this.getStatusLabel(updated.status)}`
          );
          this.closeDrawer();
          this.pagedList.reload();
        },
        error: (err) => {
          this.isSavingStatus.set(false);
          const fieldErrors = getFieldErrors(err);
          if (fieldErrors?.['status']) {
            this.statusForm.controls.status.setErrors({ serverError: fieldErrors['status'] });
            this.statusForm.controls.status.markAsTouched();
            return;
          }

          const status = this.extractStatusCode(err);
          if (status !== 401 && status !== 403) {
            this.toastService.error(getErrorMessage(err, 'Failed to update ticket status.'));
          }
        },
      });
  }

  getStatusBadgeVariant(status: SupportTicketStatus): BadgeVariant {
    return getSupportTicketStatusBadgeVariant(status);
  }

  getStatusLabel(status: SupportTicketStatus | string): string {
    return getSupportTicketStatusLabel(status);
  }

  getCategoryLabel(category: string): string {
    return getSupportTicketCategoryLabel(category);
  }

  getReporterDisplay(ticket: AdminSupportTicketItem): string {
    if (ticket.userDisplayName && ticket.userDisplayName.trim().length > 0) {
      return ticket.userDisplayName;
    }
    if (ticket.userEmail && ticket.userEmail.trim().length > 0) {
      return ticket.userEmail;
    }
    if (ticket.userId != null) {
      return `User #${ticket.userId}`;
    }
    return 'Anonymous submission';
  }

  private extractStatusCode(err: unknown): number | undefined {
    return (err as { status?: number } | null)?.status;
  }
}
