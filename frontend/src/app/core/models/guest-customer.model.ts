import type { PagedResult } from './room-setup.model';

export interface GuestCustomerListQuery {
  page: number;
  size: number;
  search?: string;
  status?: string;
  hotelId?: string;
  companyName?: string;
  corporateCode?: string;
  contractRatePlanId?: string;
}

export type GuestCustomerPagedResult<T> = PagedResult<T>;

export interface GuestCustomerLookup {
  id: string;
  code: string;
  name: string;
  status: string;
  parentId?: string | null;
}

export interface CustomerType {
  id: number;
  customerTypeCode: string;
  customerTypeName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertCustomerTypeRequest {
  customerTypeCode: string;
  customerTypeName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface GuestType {
  id: number;
  guestTypeCode: string;
  guestTypeName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertGuestTypeRequest {
  guestTypeCode: string;
  guestTypeName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface GuestCategory {
  id: number;
  guestCategoryCode: string;
  guestCategoryName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertGuestCategoryRequest {
  guestCategoryCode: string;
  guestCategoryName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface DocumentType {
  id: number;
  documentTypeCode: string;
  documentTypeName: string;
  country?: string | null;
  isMandatory: boolean;
  displayOrder: number;
  status: string;
}

export interface UpsertDocumentTypeRequest {
  documentTypeCode: string;
  documentTypeName: string;
  country?: string | null;
  isMandatory: boolean;
  displayOrder: number;
  status?: string | null;
}

export interface CorporateCustomer {
  id: string;
  hotelId: string;
  hotelName: string;
  corporateCode: string;
  companyName: string;
  contactPersonName?: string | null;
  contactEmail?: string | null;
  contactPhone?: string | null;
  billingAddress?: string | null;
  taxRegistrationNumber?: string | null;
  creditLimit?: number | null;
  paymentTermsDays?: number | null;
  contractRatePlanId?: string | null;
  contractRatePlanName?: string | null;
  status: string;
  remarks?: string | null;
}

export interface UpsertCorporateCustomerRequest {
  hotelId: string;
  corporateCode: string;
  companyName: string;
  contactPersonName: string;
  contactEmail: string;
  contactPhone: string;
  billingAddress?: string | null;
  taxRegistrationNumber?: string | null;
  creditLimit?: number | null;
  paymentTermsDays?: number | null;
  contractRatePlanId?: string | null;
  status?: string | null;
  remarks?: string | null;
}
