export interface AuthState {
  userId: string;
  email: string;
  name: string;
  role: 'Customer' | 'Owner' | 'Admin';
  accessToken: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  firstName?: string;
  lastName?: string;
  name?: string;
  email: string;
  password: string;
  role: 'Customer' | 'Owner';
}

export interface AuthResponse {
  accessToken: string;
  user: {
    userId: string;
    firstName: string;
    lastName: string;
    email: string;
    roles: Array<'Customer' | 'Owner' | 'Admin'>;
  };
}

export interface RefreshTokenResponse {
  accessToken: string;
  user?: AuthResponse['user'];
}
