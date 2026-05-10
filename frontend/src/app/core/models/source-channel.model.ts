import type { PagedResult } from './room-setup.model';

export interface SourceChannelListQuery {
  page: number;
  size: number;
  search?: string;
  status?: string;
  sourceType?: string;
  agentType?: string;
  sort?: string;
}

export type SourceChannelPagedResult<T> = PagedResult<T>;

export interface SourceChannelLookup {
  id: string;
  code: string;
  name: string;
  status: string;
}

export interface SourceChannelLookups {
  sourceTypes: string[];
  agentTypes: string[];
  commissionTypes: string[];
  statuses: string[];
  hotels: SourceChannelLookup[];
}

export interface SourceChannelErrorResponse {
  message: string;
  errors?: Record<string, string[]>;
}

export interface BookingSource {
  id: number;
  bookingSourceCode: string;
  bookingSourceName: string;
  sourceType: string;
  commissionApplicable: boolean;
  defaultCommissionType?: string | null;
  defaultCommissionValue?: number | null;
  externalSourceCode?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertBookingSourceRequest {
  bookingSourceCode: string;
  bookingSourceName: string;
  sourceType: string;
  commissionApplicable: boolean;
  defaultCommissionType?: string | null;
  defaultCommissionValue?: number | null;
  externalSourceCode?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface TravelAgent {
  id: string;
  hotelId: string;
  hotelName: string;
  agentCode: string;
  agentName: string;
  agentType: string;
  contactPersonName?: string | null;
  contactEmail?: string | null;
  contactPhone?: string | null;
  commissionType?: string | null;
  commissionValue?: number | null;
  paymentTermsDays?: number | null;
  externalAgentCode?: string | null;
  status: string;
  remarks?: string | null;
}

export interface UpsertTravelAgentRequest {
  agentCode: string;
  agentName: string;
  agentType: string;
  contactPersonName?: string | null;
  contactEmail?: string | null;
  contactPhone?: string | null;
  commissionType?: string | null;
  commissionValue?: number | null;
  paymentTermsDays?: number | null;
  externalAgentCode?: string | null;
  status?: string | null;
  remarks?: string | null;
}
