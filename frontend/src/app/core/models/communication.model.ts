import type { PagedResult } from './room-setup.model';

export interface CommunicationListQuery {
  page: number;
  size: number;
  search?: string;
  templateType?: string;
  channel?: string;
  status?: string;
  hotelId?: string;
  sort?: string;
}

export type CommunicationPagedResult<T> = PagedResult<T>;

export interface CommunicationLookup {
  id: string;
  code: string;
  name: string;
  status: string;
}

export interface CommunicationLookups {
  templateTypes: string[];
  channels: string[];
  statuses: string[];
  exampleVariables: string[];
  hotels: CommunicationLookup[];
}

export interface NotificationTemplate {
  id: string;
  hotelId?: string | null;
  hotelName?: string | null;
  templateCode: string;
  templateName: string;
  templateType: string;
  channel: string;
  subject?: string | null;
  body: string;
  availableVariables: string[];
  languageCode?: string | null;
  isDefault: boolean;
  status: string;
}

export interface UpsertNotificationTemplateRequest {
  hotelId?: string | null;
  templateCode: string;
  templateName: string;
  templateType: string;
  channel: string;
  subject?: string | null;
  body: string;
  availableVariables: string[];
  languageCode?: string | null;
  isDefault: boolean;
  status?: string | null;
}
