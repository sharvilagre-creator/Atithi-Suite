# AtithiSuite Database Scripts

Run scripts in numeric order against SQL Server.

## Prerequisites
- SQL Server 2019 or later (Express, Developer, or Standard editions)
- `sqlcmd` or SQL Server Management Studio (SSMS)

## Execution Order

| Script | Description |
|--------|-------------|
| `01_CreateDatabase.sql` | Creates the `AtithiSuite` database |
| `02_CreateTables.sql` | All 15 tables with constraints |
| `03_CreateIndexes.sql` | Performance indexes |
| `04_StoredProcedures.sql` | `sp_CreateBooking` — overbooking-safe insert |
| `05_SeedData.sql` | Reference data (Roles, Amenities) + demo Admin user |
| `source_channels_master_support.sql` | Idempotent support for Booking Sources and Travel Agents / OTA requested value sets, commission checks, and `TravelAgents.Remarks` |
| `notification_templates_master_support.sql` | Idempotent support for Notification Template Master language and channel constraints |
| `billing_promotions_master_support.sql` | Idempotent support for Payment Methods and Promo Code / Discount masters, including `PackageDiscount` and `UsedCount` |
| `theme_master_support.sql` | Idempotent support for Theme Master tables, default theme seed, current-theme selection, guided settings, and visual asset metadata |

## Running via sqlcmd

```cmd
sqlcmd -S localhost -E -i database\01_CreateDatabase.sql
sqlcmd -S localhost -E -i database\02_CreateTables.sql
sqlcmd -S localhost -E -i database\03_CreateIndexes.sql
sqlcmd -S localhost -E -i database\04_StoredProcedures.sql
sqlcmd -S localhost -E -i database\05_SeedData.sql
sqlcmd -S localhost -E -i database\source_channels_master_support.sql
sqlcmd -S localhost -E -i database\notification_templates_master_support.sql
sqlcmd -S localhost -E -i database\billing_promotions_master_support.sql
sqlcmd -S localhost -E -i database\theme_master_support.sql
```

## Theme Master Rollout Notes

- Run `theme_master_support.sql` after the base schema and existing master support scripts.
- The script is safe to rerun and preserves existing theme rows and uploaded asset metadata.
- It seeds a safe `Default` active theme and current-theme selection only when no current selection exists.
- Rollback should first hide the Theme Master menu and stop selecting new themes; keep tables and asset files until no current theme references them.

## Default Admin Account
- **Email:** admin@atithisuite.com
- **Password:** Admin@1234
- **Action Required:** Change immediately after first login.

## EF Core Migrations
The application uses EF Core for CRUD operations. After running the DDL scripts above, you can also use migrations:

```cmd
cd src\AtithiSuite.API
dotnet ef migrations add InitialCreate --project ..\AtithiSuite.Infrastructure
dotnet ef database update --project ..\AtithiSuite.Infrastructure
```
