export interface User {
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  role: 'Customer' | 'Owner' | 'Admin';
  memberSince: string;
}

export interface CustomerProfile extends User {
  preferredCurrency: string;
  savedPaymentLabel: string;
  loyaltyTier: string;
  upcomingTrips: number;
}
