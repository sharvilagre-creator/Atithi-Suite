export type AmenityStatus = 'Active' | 'Inactive';
export type AmenityLevel = 'Hotel' | 'RoomType' | 'Both';

export interface ListQuery {
  page: number;
  size: number;
  sort?: string;
  search?: string;
}

export interface PagedList<T> {
  items: T[];
  totalCount: number;
  page: number;
  size: number;
  pageSize?: number;
}

export interface AmenityCategoryRow {
  id: number;
  categoryCode: string;
  categoryName: string;
  description?: string | null;
  displayOrder: number;
  status: AmenityStatus;
}

export interface AmenityCategoryForm {
  categoryCode: string;
  categoryName: string;
  description?: string | null;
  displayOrder: number;
  status: AmenityStatus;
}

export interface AmenityRow {
  amenityId: number;
  amenityCode: string;
  name: string;
  amenityCategoryId?: number | null;
  amenityCategoryName?: string | null;
  amenityLevel: AmenityLevel;
  icon?: string | null;
  description?: string | null;
  isChargeable: boolean;
  defaultChargeAmount?: number | null;
  displayOrder: number;
  status: AmenityStatus;
}

export interface AmenityForm {
  amenityCode: string;
  name: string;
  amenityCategoryId?: number | null;
  amenityLevel: AmenityLevel;
  icon?: string | null;
  description?: string | null;
  isChargeable: boolean;
  defaultChargeAmount?: number | null;
  displayOrder: number;
  status: AmenityStatus;
}

export interface AmenityAssignmentRow {
  id?: string;
  targetId?: string;
  amenityId: number;
  amenityCode?: string;
  amenityName?: string;
  name?: string;
  amenityCategoryId?: number | null;
  amenityCategoryName?: string | null;
  amenityLevel?: AmenityLevel;
  icon?: string | null;
  isAvailable: boolean;
  isFree: boolean;
  chargeAmount?: number | null;
  description?: string | null;
  displayOrder?: number;
  status: AmenityStatus;
}

export interface AmenityAssignmentRequest {
  amenityId: number;
  isAvailable: boolean;
  isFree: boolean;
  chargeAmount?: number | null;
  description?: string | null;
  displayOrder?: number;
  status: AmenityStatus;
}

export interface UpdateAmenityAssignmentsRequest {
  amenities: AmenityAssignmentRequest[];
}

export interface TargetSelector {
  id: string;
  label: string;
  status: AmenityStatus | string;
  parentLabel?: string | null;
}
