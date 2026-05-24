# Research: Reports + Dashboard Module

## Decision: Stored-procedure-backed read model

**Rationale**: The user explicitly requires stored procedures for data operations. Reports are read-heavy, aggregate oriented, and need stable company-standard outputs. Stored procedures keep report formulas close to SQL Server data, support server-side pagination, and avoid mixing report query complexity into Angular.

**Alternatives considered**: Inline Dapper SQL was already common in some repositories, but it violates this module's explicit stored procedure rule. EF Core LINQ was rejected because large aggregate and report grids need precise SQL control.

## Decision: One repository/service/controller module

**Rationale**: Dashboard and reports share filters, pagination, export history, policy names, and response models. A single module reduces repeated validation and keeps the reporting surface discoverable.

**Alternatives considered**: Splitting into separate reservation, revenue, payment, housekeeping, and maintenance services would mirror report categories but would add too much scaffolding for the MVP.

## Decision: Generic report execution endpoint plus dedicated dashboard endpoints

**Rationale**: Dashboards have different response shapes with KPIs, trends, and panels. Reports share a common result shape and can be served by report code with metadata-driven UI.

**Alternatives considered**: One endpoint per report gives very explicit APIs, but the MVP has many reports and a common workbench. The plan still leaves room to add dedicated endpoints later for high-value reports.

## Decision: Export history now, binary rendering later

**Rationale**: The spec requires export to Excel/PDF and export history. The MVP can record export requests and return metadata consistently, while browser print covers immediate print needs. Actual XLSX/PDF generation can be added with a library and file storage in a later focused slice.

**Alternatives considered**: Generating XLSX/PDF in the first slice was rejected because it would add file storage, rendering, and retention decisions before report correctness is verified.

## Decision: Financial revenue from invoices, operational revenue from bookings/daily rates

**Rationale**: The user's rule separates operational forecasts from official financial reports. Dashboard summaries may include operational values, but official revenue, invoice, and tax reports use invoice snapshot tables.

**Alternatives considered**: Calculating all revenue from bookings is simpler but would drift from issued invoice/tax snapshots and is unsuitable for accounting reports.

## Decision: Role policies map to existing roles

**Rationale**: Existing API uses role/policy authorization. New permissions are registered as policies and mapped to current roles: staff/front desk, accounts, manager, admin.

**Alternatives considered**: Adding a new permission table is useful long-term, but current application patterns use authorization policies in `Program.cs`.
