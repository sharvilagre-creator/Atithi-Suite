export interface RoomSetupApiError {
  status?: number;
  message?: string;
  error?: {
    message?: string;
    errors?: Record<string, string[]>;
  };
}

const FIELD_LABELS: Record<string, string> = {
  hotelId: 'Hotel',
  buildingId: 'Building / Wing',
  floorId: 'Floor',
  roomTypeId: 'Room type',
  roomNumber: 'Room number',
  bedTypeCode: 'Bed type code',
  bedTypeName: 'Bed type name',
  viewTypeCode: 'Room view type code',
  viewTypeName: 'Room view type name',
  file: 'Photo file',
  amenityId: 'Amenity',
};

const STATUS_MESSAGES: Record<number, string> = {
  400: 'Please review the highlighted room setup fields.',
  403: 'You do not have permission to change this room setup data.',
  404: 'The selected room setup record was not found.',
  409: 'This room setup change conflicts with existing data.',
  422: 'Some room setup values could not be accepted.',
};

export function roomSetupErrorMessage(error: RoomSetupApiError | unknown, fallback: string) {
  const apiError = error as RoomSetupApiError;
  const fieldMessage = firstFieldError(apiError?.error?.errors);
  if (fieldMessage) return fieldMessage;

  if (apiError?.error?.message) return apiError.error.message;
  if (apiError?.message) return apiError.message;
  if (apiError?.status && STATUS_MESSAGES[apiError.status]) return STATUS_MESSAGES[apiError.status];
  return fallback;
}

function firstFieldError(errors?: Record<string, string[]>) {
  if (!errors) return null;

  const [field, messages] = Object.entries(errors)[0] ?? [];
  const message = messages?.[0];
  if (!message) return null;

  const label = FIELD_LABELS[field] ?? field;
  return `${label}: ${message}`;
}
