import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { Table } from 'primeng/table';
import { vi } from 'vitest';
import { ConfirmationService } from '../../core/services/confirmation.service';
import { CustomerApiService } from '../../core/services/customer-api.service';
import { NotificationService } from '../../core/services/notification.service';
import { CustomersComponent } from './customers.component';

describe('CustomersComponent', () => {
  const customers = [
    { id: 'customer-1', name: 'Alex Morgan', email: 'alex@example.test' },
    { id: 'customer-2', name: 'Jamie Lee', email: 'jamie@example.test' },
  ];
  let api: {
    getCustomers: ReturnType<typeof vi.fn>;
    getPagedCustomers: ReturnType<typeof vi.fn>;
    deleteCustomers: ReturnType<typeof vi.fn>;
  };
  let confirmations: {
    confirm: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    confirmations = {
      confirm: vi.fn(() => Promise.resolve(true)),
    };
    api = {
      getCustomers: vi.fn(() => of(customers)),
      getPagedCustomers: vi.fn(() =>
        of({
          items: customers,
          totalCount: customers.length,
          page: 1,
          pageSize: 10,
        }),
      ),
      deleteCustomers: vi.fn(() => of(undefined)),
    };
    TestBed.configureTestingModule({
      imports: [CustomersComponent],
      providers: [
        provideRouter([]),
        { provide: ConfirmationService, useValue: confirmations },
        { provide: CustomerApiService, useValue: api },
      ],
    });
  });

  afterEach(() => {
    TestBed.inject(NotificationService).dismiss();
    vi.restoreAllMocks();
  });

  it('displays customer contact details and accessible selection controls', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('h1')).toBeNull();
    expect(element.textContent).toContain('Alex Morgan');
    expect(element.textContent).toContain('alex@example.test');
    expect(element.querySelector('[aria-label="Select customer-1"]')).toBeNull();
    expect(element.querySelector('[aria-label="Select Alex Morgan"]')).not.toBeNull();
  });

  it('renders filter and sort controls in every customer column', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelectorAll('p-column-filter')).toHaveLength(10);
    expect(element.querySelectorAll('th[pSortableColumn]').length).toBeGreaterThanOrEqual(10);
  });

  it('applies a column filter from PrimeNG lazy filter metadata arrays', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const table = fixture.debugElement.query(By.directive(Table)).injector.get(Table);
    table.onLazyLoad.emit({
      first: 0,
      rows: 10,
      filters: {
        name: [{ value: 'Alex Morgan', matchMode: 'contains' }],
      },
    });

    await vi.waitFor(() => {
      expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
        expect.objectContaining({
          filters: [{ field: 'name', operator: 'contains', value: 'Alex Morgan' }],
        }),
        expect.objectContaining({ suppressErrorNotification: true }),
      );
    });
  });

  it('passes negative text match modes through to the customer query', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const table = fixture.debugElement.query(By.directive(Table)).injector.get(Table);
    table.onLazyLoad.emit({
      first: 0,
      rows: 10,
      filters: {
        name: [{ value: 'alex', matchMode: 'notContains' }],
      },
    });

    await vi.waitFor(() => {
      expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
        expect.objectContaining({
          filters: [{ field: 'name', operator: 'notContains', value: 'alex' }],
        }),
        expect.objectContaining({ suppressErrorNotification: true }),
      );
    });

    table.onLazyLoad.emit({
      first: 0,
      rows: 10,
      filters: {
        name: [{ value: 'Alex Morgan', matchMode: 'notEquals' }],
      },
    });

    await vi.waitFor(() => {
      expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
        expect.objectContaining({
          filters: [{ field: 'name', operator: 'notEquals', value: 'Alex Morgan' }],
        }),
        expect.objectContaining({ suppressErrorNotification: true }),
      );
    });
  });

  it('loads the first page once and does not refire it during table initialization', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(api.getPagedCustomers).toHaveBeenCalledTimes(1);
  });

  it('loads the selected page on the first page-number interaction', async () => {
    api.getPagedCustomers.mockImplementation((query) =>
      of({
        items: customers,
        totalCount: 30,
        page: query.page,
        pageSize: query.pageSize,
      }),
    );
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const table = fixture.debugElement.query(By.directive(Table)).injector.get(Table);
    table.onLazyLoad.emit({
      first: 20,
      rows: 10,
      sortField: 'name',
      sortOrder: 1,
      filters: {},
    });
    await vi.waitFor(() => {
      expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
        expect.objectContaining({ page: 3, pageSize: 10 }),
        expect.objectContaining({ suppressErrorNotification: true }),
      );
    });
  });

  it('loads page 2 on the first Next-button interaction', async () => {
    api.getPagedCustomers.mockImplementation((query) =>
      of({
        items: customers,
        totalCount: 30,
        page: query.page,
        pageSize: query.pageSize,
      }),
    );
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const table = fixture.debugElement.query(By.directive(Table)).injector.get(Table);
    table.onLazyLoad.emit({
      first: 10,
      rows: 10,
      sortField: 'name',
      sortOrder: 1,
      filters: {},
    });
    await vi.waitFor(() => {
      expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
        expect.objectContaining({ page: 2, pageSize: 10 }),
        expect.objectContaining({ suppressErrorNotification: true }),
      );
    });
  });

  it('loads the first selected page after the Customers component is recreated', async () => {
    api.getPagedCustomers.mockImplementation((query) =>
      of({
        items: customers,
        totalCount: 30,
        page: query.page,
        pageSize: query.pageSize,
      }),
    );
    const firstFixture = TestBed.createComponent(CustomersComponent);
    firstFixture.detectChanges();
    await firstFixture.whenStable();
    firstFixture.destroy();

    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const table = fixture.debugElement.query(By.directive(Table)).injector.get(Table);
    table.onLazyLoad.emit({
      first: 10,
      rows: 10,
      sortField: 'name',
      sortOrder: 1,
      filters: {},
    });
    await vi.waitFor(() => {
      expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
        expect.objectContaining({ page: 2, pageSize: 10 }),
        expect.objectContaining({ suppressErrorNotification: true }),
      );
    });
  });

  it('enables Delete for any selection and Edit only for one selected row', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const actions = element.querySelectorAll<HTMLButtonElement>(
      '[aria-label="Page actions"] button',
    );
    const edit = actions[1];
    const deleteButton = actions[2];
    const checkboxes = element.querySelectorAll<HTMLInputElement>('tbody input[type="checkbox"]');

    expect(edit?.disabled).toBe(true);
    expect(deleteButton?.disabled).toBe(true);

    checkboxes[0].click();
    fixture.detectChanges();
    expect(edit?.disabled).toBe(false);
    expect(deleteButton?.disabled).toBe(false);

    checkboxes[1].click();
    fixture.detectChanges();
    expect(edit?.disabled).toBe(true);
    expect(deleteButton?.disabled).toBe(false);
  });

  it('requires modal confirmation and sends selected IDs in one delete request', async () => {
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const checkboxes = element.querySelectorAll<HTMLInputElement>('tbody input[type="checkbox"]');
    api.getPagedCustomers.mockReturnValueOnce(
      of({ items: [], totalCount: 0, page: 1, pageSize: 10 }),
    );
    checkboxes[0].click();
    checkboxes[1].click();
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('[aria-label="Page actions"] .danger')?.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(confirmations.confirm).toHaveBeenCalledWith(
      expect.objectContaining({
        title: 'Delete 2 customers?',
        confirmLabel: 'Yes, delete',
        cancelLabel: 'No, keep them',
      }),
    );
    expect(api.deleteCustomers).toHaveBeenCalledWith(['customer-1', 'customer-2'], {
      successMessage: '2 customers deleted successfully.',
      suppressErrorNotification: true,
    });
    expect(element.textContent).not.toContain('Alex Morgan');
    expect(element.textContent).toContain('No customers match the active filters');
    expect(TestBed.inject(NotificationService).notification()).toBeNull();
  });

  it('does not send a delete request when modal confirmation is cancelled', async () => {
    confirmations.confirm.mockResolvedValue(false);
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLInputElement>('tbody input[type="checkbox"]')?.click();
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('[aria-label="Page actions"] .danger')?.click();
    await fixture.whenStable();

    expect(api.deleteCustomers).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Alex Morgan');
  });

  it('keeps customer data and selection and shows an inline error when deletion fails', async () => {
    api.deleteCustomers.mockReturnValue(throwError(() => new Error('API unavailable')));
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    const checkbox = element.querySelector<HTMLInputElement>('tbody input[type="checkbox"]');
    checkbox?.click();
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('[aria-label="Page actions"] .danger')?.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('Alex Morgan');
    expect(checkbox?.checked).toBe(true);
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Unable to confirm deletion',
    );
    expect(TestBed.inject(NotificationService).notification()).toBeNull();
  });

  it('offers retry when loading customers fails', async () => {
    api.getPagedCustomers.mockReturnValueOnce(throwError(() => new Error('API unavailable')));
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain(
      'Unable to load customers',
    );

    api.getPagedCustomers.mockReturnValueOnce(
      of({ items: customers, totalCount: customers.length, page: 1, pageSize: 10 }),
    );
    fixture.nativeElement.querySelector('button')?.click();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Alex Morgan');
    expect(api.getPagedCustomers).toHaveBeenLastCalledWith(
      expect.objectContaining({ page: 1, pageSize: 10 }),
      {
      successMessage: 'Customer list refreshed.',
      suppressErrorNotification: true,
      },
    );
  });

  it('explains stale IDs after an atomic delete fails without removing rows', async () => {
    api.deleteCustomers.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    const fixture = TestBed.createComponent(CustomersComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLInputElement>('tbody input[type="checkbox"]')?.click();
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('[aria-label="Page actions"] .danger')?.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(element.textContent).toContain('No customers were deleted');
    expect(element.textContent).toContain('Refresh list');
    expect(element.textContent).toContain('Alex Morgan');
  });
});
