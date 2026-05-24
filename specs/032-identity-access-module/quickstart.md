# Quickstart: Identity & Access Module

1. Apply SQL migration:

```powershell
sqlcmd -S localhost -d AtithiSuite_V1 -E -i src\AtithiSuite.Infrastructure\Persistence\Sql\IdentityAccess\identity-access-module.sql
```

2. Run focused backend tests:

```powershell
dotnet test tests\AtithiSuite.API.Tests\AtithiSuite.API.Tests.csproj --filter IdentityAccess
```

3. Start API:

```powershell
dotnet run --project src\AtithiSuite.API\AtithiSuite.API.csproj --urls http://localhost:5011
```

4. Start Angular:

```powershell
cd frontend
npm start -- --port 4201
```

5. Run focused Angular tests:

```powershell
npm test -- --watch=false --include src/app/core/auth/auth.service.spec.ts --include src/app/features/auth/admin-login.component.spec.ts --include src/app/features/auth/login.component.spec.ts --include src/app/core/services/identity-access.service.spec.ts --include src/app/core/guards/permission.guard.spec.ts --include src/app/core/directives/has-permission.directive.spec.ts --include src/app/features/identity-access/identity-access-page.component.spec.ts
```

6. Try the module:

- Admin login: `/auth/admin-login`
- Identity UI: `/admin/identity-access`
- Context API: `GET /api/v1/auth/me`

7. Validate security behavior:

- Failed login produces a `LoginActivityLogs` record.
- Role permission changes alter `/me.permissions` after re-login/refresh.
- Hotel access changes alter `/me.hotels`.
- Customer OTP rows store `OtpHash`, not plain OTP.
- SQL deployment includes `sp_IdentityAccess_%` procedures, seeded permissions, and Security menus.
