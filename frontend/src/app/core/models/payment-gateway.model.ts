export interface PaymentGatewayProvider {
  id: number;
  providerCode: string;
  providerName: string;
  supportsRefund: boolean;
  supportsWebhook: boolean;
  supportsPartialPayment: boolean;
  displayOrder: number;
  status: string;
}

export interface PaymentGatewaySetting {
  id: string;
  hotelId: string;
  providerId: number;
  providerCode: string;
  providerName: string;
  environment: 'Sandbox' | 'Production';
  merchantId?: string | null;
  apiKeyReference?: string | null;
  secretReference?: string | null;
  webhookSecretReference?: string | null;
  webhookUrl?: string | null;
  successRedirectUrl?: string | null;
  failureRedirectUrl?: string | null;
  isDefault: boolean;
  isEnabled: boolean;
  status: 'Active' | 'Inactive';
  createdOnUtc: string;
  modifiedOnUtc?: string | null;
}

export interface SavePaymentGatewaySettingRequest {
  id?: string | null;
  hotelId: string;
  providerCode: string;
  environment: 'Sandbox' | 'Production';
  merchantId?: string | null;
  apiKeyReference?: string | null;
  secretReference?: string | null;
  webhookSecretReference?: string | null;
  webhookUrl?: string | null;
  successRedirectUrl?: string | null;
  failureRedirectUrl?: string | null;
  isDefault: boolean;
  isEnabled: boolean;
  status: 'Active' | 'Inactive';
}

export interface PaymentGatewayPagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface PaymentSession {
  paymentSessionId: string;
  hotelId: string;
  bookingId: string;
  bookingNumber: string;
  providerCode: string;
  providerName: string;
  sessionNumber: string;
  gatewayOrderId?: string | null;
  gatewayPaymentId?: string | null;
  amount: number;
  amountInSubUnits: number;
  currencyCode: string;
  paymentPurpose: string;
  paymentSessionStatus: string;
  customerName?: string | null;
  customerEmail?: string | null;
  customerMobile?: string | null;
  expiresOnUtc?: string | null;
  initiatedOnUtc: string;
  failureCode?: string | null;
  failureReason?: string | null;
}

export interface PaymentGatewayEvent {
  paymentGatewayEventId: string;
  hotelId?: string | null;
  providerCode: string;
  providerName: string;
  eventId?: string | null;
  eventType: string;
  gatewayOrderId?: string | null;
  gatewayPaymentId?: string | null;
  paymentSessionId?: string | null;
  bookingId?: string | null;
  bookingNumber?: string | null;
  rawPayload?: string | null;
  headersJson?: string | null;
  isSignatureVerified: boolean;
  processingStatus: string;
  processedOnUtc?: string | null;
  errorMessage?: string | null;
  receivedOnUtc: string;
}

export interface PaymentReconcileResponse {
  paymentSessionId: string;
  status: string;
  message: string;
}

export interface CreatePaymentGatewayRefundRequest {
  paymentSessionId?: string | null;
  refundAmount: number;
  currencyCode?: string | null;
  refundReason?: string | null;
  idempotencyKey?: string | null;
}

export interface PaymentGatewayRefund {
  paymentGatewayRefundId: string;
  hotelId: string;
  bookingId: string;
  bookingNumber: string;
  paymentSessionId?: string | null;
  bookingPaymentId?: string | null;
  providerCode: string;
  providerName: string;
  gatewayPaymentId: string;
  gatewayRefundId?: string | null;
  refundAmount: number;
  refundAmountInSubUnits: number;
  currencyCode: string;
  refundReason?: string | null;
  refundStatus: string;
  requestedOnUtc: string;
  processedOnUtc?: string | null;
  failedOnUtc?: string | null;
  failureReason?: string | null;
  refundReceiptNumber?: string | null;
  refundDueAmount: number;
  paymentStatus: string;
}

export interface PaymentGatewayApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}
