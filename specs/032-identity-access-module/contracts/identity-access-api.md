# Contract: Identity & Access API

## Authentication

- `POST /api/v1/auth/staff/login`
- `POST /api/v1/auth/staff/logout`
- `POST /api/v1/auth/staff/refresh`
- `POST /api/v1/auth/staff/forgot-password`
- `POST /api/v1/auth/staff/reset-password`
- `POST /api/v1/auth/staff/change-password`
- `GET /api/v1/auth/me`

Login response:

```json
{
  "accessToken": "jwt",
  "user": {
    "userId": "guid",
    "fullName": "Rajesh Kumar",
    "email": "frontdesk@hotel.com",
    "userType": "Staff",
    "roles": ["FrontDesk"],
    "permissions": ["booking.view", "payment.collect"],
    "hotels": [],
    "menus": []
  }
}
```

## Customer Authentication

- `POST /api/v1/customer/auth/request-otp`
- `POST /api/v1/customer/auth/verify-otp`
- `POST /api/v1/customer/auth/refresh`
- `POST /api/v1/customer/auth/logout`
- `GET /api/v1/customer/me`

## Security Administration

- `GET /api/v1/security/users`
- `GET /api/v1/security/users/{userId}`
- `POST /api/v1/security/users`
- `PUT /api/v1/security/users/{userId}`
- `POST /api/v1/security/users/{userId}/lock`
- `POST /api/v1/security/users/{userId}/unlock`
- `POST /api/v1/security/users/{userId}/reset-password`
- `GET /api/v1/security/roles`
- `POST /api/v1/security/roles`
- `PUT /api/v1/security/roles/{roleId}`
- `GET /api/v1/security/permissions`
- `GET /api/v1/security/roles/{roleId}/permissions`
- `PUT /api/v1/security/roles/{roleId}/permissions`
- `GET /api/v1/security/roles/{roleId}/menus`
- `PUT /api/v1/security/roles/{roleId}/menus`
- `PUT /api/v1/security/users/{userId}/roles`
- `GET /api/v1/security/users/{userId}/hotel-access`
- `PUT /api/v1/security/users/{userId}/hotel-access`
- `GET /api/v1/security/customer-accounts`
- `GET /api/v1/security/login-activity`
- `GET /api/v1/security/active-sessions`
- `POST /api/v1/security/sessions/{sessionId}/revoke`
- `GET /api/v1/security/audit-logs`

## Authorization

- Security APIs require authentication and permission policies such as `user.view`, `user.manage`, `role.manage`, `permission.manage`, `menu-access.manage`, or `hotel-access.manage`.
- Hotel-scoped APIs can use `[RequireHotelAccess]`.
- Angular guards/directives consume `/me`, but backend policies remain authoritative.
