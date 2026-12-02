import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnDestroy, signal } from '@angular/core';
import { Router } from '@angular/router';
import { debounceTime, Subject, Subscription } from 'rxjs';
import { Customer } from '../../core/models/customer.model';
import { ConfirmationService } from '../../core/services/confirmation.service';
import { DatasetState } from '../../core/models/dataset-state.model';
import { CustomerApiService } from '../../core/services/customer-api.service';
import { NotificationService } from '../../core/services/notification.service';
import {
  CustomerFilter,
  CustomerFilterField,
  CustomerFilterOperator,
} from '../../core/models/customer.model';
import { ColumnFilter, SortIcon, TableLazyLoadEvent, TableModule } from 'primeng/table';
import {
  ActionBarAction,
  ActionBarComponent,
} from '../../shared/components/action-bar/action-bar.component';

@Component({
  selector: 'app-customers',
  imports: [ActionBarComponent, TableModule, SortIcon, ColumnFilter],
  templateUrl: './customers.component.html',
  styleUrl: './customers.component.scss',
})
export class CustomersComponent implements OnDestroy {
  private readonly api = inject(CustomerApiService);
  private readonly confirmations = inject(ConfirmationService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  private pendingCustomerSaveMessage = this.notifications.takePendingCustomerSave();
  private saveRefreshFailed = false;

  protected readonly customers = signal<DatasetState<Customer>>({
    status: 'loading',
  });
  protected readonly selectedIds = signal<ReadonlySet<string>>(new Set());
  protected readonly selectedCount = computed(() => this.selectedIds().size);
  protected readonly selectedCustomerId = computed(() => {
    const [id] = this.selectedIds();
    return this.selectedIds().size === 1 ? id : null;
  });
  protected readonly allSelected = computed(() => {
    const current = this.customers();
    return (
      current.status === 'success' &&
      current.data.length > 0 &&
      current.data.every((customer) => this.selectedIds().has(customer.id))
    );
  });
  protected readonly deleteInProgress = signal(false);
  protected readonly deleteError = signal<string | null>(null);
  private gridRequestSubscription: Subscription | null = null;
  private filterRequestSubscription: Subscription | null = null;
  private readonly filterRequest = new Subject<void>();
  private lastGridRequestKey: string | null = null;
  protected readonly page = signal(1);
  protected readonly pageSize = signal(10);
  protected readonly totalRecords = signal(0);
  protected readonly sortField = signal<CustomerFilterField>('name');
  protected readonly sortDirection = signal<'asc' | 'desc'>('asc');
  protected readonly activeFilters = signal<readonly CustomerFilter[]>([]);
  private lastFilterKey: string = JSON.stringify([]);

  protected get actionBarActions(): readonly ActionBarAction[] {
    return [
      {
        id: 'add',
        label: 'Add New',
        variant: 'primary',
        disabled: false,
        onClick: () => void this.router.navigate(['/customers/new']),
      },
      {
        id: 'edit',
        label: 'Edit',
        variant: 'secondary',
        disabled: this.selectedCustomerId() === null || this.deleteInProgress(),
        onClick: () => this.editSelected(),
      },
      {
        id: 'delete',
        label: this.deleteInProgress() ? 'Deleting…' : 'Delete',
        variant: 'danger',
        disabled: this.selectedCount() === 0 || this.deleteInProgress(),
        busy: this.deleteInProgress(),
        onClick: () => void this.deleteSelected(),
      },
    ];
  }

  constructor() {
    this.filterRequestSubscription = this.filterRequest
      .pipe(debounceTime(300))
      .subscribe(() => this.loadPagedCustomers());
    this.loadPagedCustomers();
  }

  ngOnDestroy(): void {
    this.gridRequestSubscription?.unsubscribe();
    this.filterRequestSubscription?.unsubscribe();
    this.filterRequest.complete();
  }

  protected loadPagedCustomers(explicitRefresh = false): void {
    const filters = this.getActiveFilters();
    const requestKey = JSON.stringify({
      page: this.page(),
      pageSize: this.pageSize(),
      sortField: this.sortField(),
      sortDirection: this.sortDirection(),
      filters,
    });
    if (!explicitRefresh && this.lastGridRequestKey === requestKey) {
      return;
    }
    this.lastGridRequestKey = requestKey;

    this.gridRequestSubscription?.unsubscribe();
    const requestSubscription = this.api
      .getPagedCustomers(
        {
          page: this.page(),
          pageSize: this.pageSize(),
          sortField: this.sortField(),
          sortDirection: this.sortDirection(),
          filters,
        },
        {
          successMessage: explicitRefresh ? 'Customer list refreshed.' : undefined,
          suppressErrorNotification: true,
        },
      )
      .subscribe({
        next: (result) => {
          this.page.set(result.page);
          this.pageSize.set(result.pageSize);
          this.totalRecords.set(result.totalCount);
          this.customers.set({ status: 'success', data: result.items });
          const availableIds = new Set(result.items.map((customer) => customer.id));
          this.selectedIds.update(
            (selected) => new Set([...selected].filter((id) => availableIds.has(id))),
          );
          this.deleteError.set(null);
          this.pendingCustomerSaveMessage = null;
          this.saveRefreshFailed = false;
        },
        error: () => {
          this.customers.set({
            status: 'error',
            message: 'Unable to load customers. Check the API connection and try again.',
          });
          if (this.pendingCustomerSaveMessage) {
            this.notifications.showWarning(
              `${this.pendingCustomerSaveMessage} However, the customer list could not be refreshed. Retry to load the latest data.`,
            );
            this.pendingCustomerSaveMessage = null;
            this.saveRefreshFailed = true;
          } else if (this.saveRefreshFailed) {
            this.notifications.showWarning(
              'The customer was saved, but the list is still unavailable. Retry to load the latest data.',
            );
          }
        },
      });
    this.gridRequestSubscription = requestSubscription;
  }

  private getActiveFilters(): CustomerFilter[] {
    return [...this.activeFilters()];
  }

  protected onLazyLoad(event: TableLazyLoadEvent): void {
    const pageSize = event.rows ?? 10;
    const page = Math.floor((event.first ?? 0) / pageSize) + 1;

    this.page.set(page);
    this.pageSize.set(pageSize);
    if (this.isCustomerFilterField(event.sortField)) {
      this.sortField.set(event.sortField);
    }
    if (event.sortOrder === 1) {
      this.sortDirection.set('asc');
    } else if (event.sortOrder === -1) {
      this.sortDirection.set('desc');
    }

    const filters = this.parseLazyFilters(event.filters);
    const filterKey = JSON.stringify(filters);
    const filterChanged = this.lastFilterKey !== filterKey;
    this.lastFilterKey = filterKey;
    this.activeFilters.set(filters);

    if (filterChanged) {
      this.page.set(1);
      this.filterRequest.next();
    } else {
      this.loadPagedCustomers();
    }
  }

  private isCustomerFilterField(value: unknown): value is CustomerFilterField {
    return typeof value === 'string' &&
      [
        'name',
        'email',
        'phone',
        'company',
        'jobTitle',
        'addressLine',
        'city',
        'stateOrProvince',
        'postalCode',
        'country',
      ].includes(value);
  }

  private parseLazyFilters(
    filters: unknown,
  ): readonly CustomerFilter[] {
    if (typeof filters !== 'object' || filters === null) {
      return [];
    }

    const result: CustomerFilter[] = [];
    for (const [field, metadata] of Object.entries(filters)) {
      if (!this.isCustomerFilterField(field)) {
        continue;
      }
      if (typeof metadata !== 'object' || metadata === null) {
        continue;
      }

      const constraints = Array.isArray(metadata) ? metadata : [metadata];
      for (const constraint of constraints) {
        if (typeof constraint !== 'object' || constraint === null) {
          continue;
        }

        const filterMetadata = constraint as { value?: unknown; matchMode?: unknown };
        if (typeof filterMetadata.value !== 'string' ||
            filterMetadata.value.trim().length === 0) {
          continue;
        }

        const operator = this.parseFilterOperator(filterMetadata.matchMode);
        if (operator === null) {
          continue;
        }

        result.push({
          field,
          operator,
          value: filterMetadata.value,
        });
      }
    }
    return result;
  }

  private parseFilterOperator(value: unknown): CustomerFilterOperator | null {
    if (typeof value !== 'string') {
      return 'contains';
    }
    if (value === 'contains' || value === 'notContains' ||
        value === 'equals' || value === 'notEquals' ||
        value === 'startsWith' || value === 'endsWith') {
      return value;
    }
    return null;
  }

  protected isSelected(id: string): boolean {
    return this.selectedIds().has(id);
  }

  protected toggleCustomer(id: string, selected: boolean): void {
    this.selectedIds.update((current) => {
      const next = new Set(current);
      if (selected) {
        next.add(id);
      } else {
        next.delete(id);
      }
      return next;
    });
    this.deleteError.set(null);
  }

  protected onCustomerSelectionChange(id: string, event: Event): void {
    const target = event.target;
    if (target instanceof HTMLInputElement) {
      this.toggleCustomer(id, target.checked);
    }
  }

  protected onSelectAllChange(event: Event): void {
    const target = event.target;
    if (target instanceof HTMLInputElement) {
      this.toggleAll(target.checked);
    }
  }

  protected toggleAll(selected: boolean): void {
    const current = this.customers();
    if (current.status !== 'success') {
      return;
    }

    this.selectedIds.set(
      selected ? new Set(current.data.map((customer) => customer.id)) : new Set(),
    );
    this.deleteError.set(null);
  }

  protected editSelected(): void {
    const id = this.selectedCustomerId();
    if (id) {
      void this.router.navigate(['/customers', id, 'edit']);
    }
  }

  protected async deleteSelected(): Promise<void> {
    const ids = [...this.selectedIds()];
    if (ids.length === 0 || this.deleteInProgress()) {
      return;
    }

    const confirmed = await this.confirmations.confirm({
      title: ids.length === 1 ? 'Delete customer?' : `Delete ${ids.length} customers?`,
      message:
        ids.length === 1
          ? 'This customer will be permanently deleted. This action cannot be undone.'
          : `These ${ids.length} customers will be permanently deleted. This action cannot be undone.`,
      confirmLabel: 'Yes, delete',
      cancelLabel: 'No, keep them',
      variant: 'danger',
    });
    if (!confirmed) {
      return;
    }

    this.deleteError.set(null);
    this.deleteInProgress.set(true);
    this.api
      .deleteCustomers(ids, {
        successMessage:
          ids.length === 1
            ? 'Customer deleted successfully.'
            : `${ids.length} customers deleted successfully.`,
        suppressErrorNotification: true,
      })
      .subscribe({
        next: () => {
          this.selectedIds.set(new Set());
          this.deleteInProgress.set(false);
          this.loadPagedCustomers(true);
        },
        error: (error: unknown) => {
          const message =
            error instanceof HttpErrorResponse && error.status === 404
              ? 'No customers were deleted because one or more no longer exist. Refresh the list before trying again.'
              : 'Unable to confirm deletion. The list and selection were kept. Refresh the list or retry.';
          this.deleteError.set(message);
          this.deleteInProgress.set(false);
        },
      });
  }
}
