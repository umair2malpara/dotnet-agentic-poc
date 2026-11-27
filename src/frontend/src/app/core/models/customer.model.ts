export interface Customer {
  id: string;
  name: string;
  email: string;
  phone?: string | null;
  company?: string | null;
  jobTitle?: string | null;
  addressLine?: string | null;
  city?: string | null;
  stateOrProvince?: string | null;
  postalCode?: string | null;
  country?: string | null;
}

export type CustomerWrite = Pick<
  Customer,
  | 'name'
  | 'email'
  | 'phone'
  | 'company'
  | 'jobTitle'
  | 'addressLine'
  | 'city'
  | 'stateOrProvince'
  | 'postalCode'
  | 'country'
>;

export type CustomerFilterField =
  | 'name'
  | 'email'
  | 'phone'
  | 'company'
  | 'jobTitle'
  | 'addressLine'
  | 'city'
  | 'stateOrProvince'
  | 'postalCode'
  | 'country';

export type CustomerFilterOperator =
  | 'contains'
  | 'notContains'
  | 'equals'
  | 'notEquals'
  | 'startsWith'
  | 'endsWith';

export interface CustomerFilter {
  field: CustomerFilterField;
  operator: CustomerFilterOperator;
  value: string;
}

export interface CustomerGridQuery {
  page: number;
  pageSize: number;
  sortField: CustomerFilterField;
  sortDirection: 'asc' | 'desc';
  filters: readonly CustomerFilter[];
}

export interface PagedCustomerResult {
  items: Customer[];
  totalCount: number;
  page: number;
  pageSize: number;
}
