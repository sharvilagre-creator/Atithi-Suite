# Repository Fakes

Application service tests should use explicit fake repositories backed by in-memory records.

Pattern:

1. Implement the Core repository interface directly in the test file or this folder.
2. Store in-memory records in private lists keyed by `HotelId` where the production workflow is hotel-specific.
3. Return `Task.FromResult(...)` or `ValueTask` from explicit async methods.
4. Do not expose lazy query surfaces or persistence-unit save methods.
5. Model stored procedure result codes where the service maps database outcomes to existing validation or API errors.

SQL Server-specific behavior such as row versions, locking, uniqueness, and booking/payment transactions belongs in SQL-backed integration tests guarded by `ATITHI_SQLSERVER_TEST_CONNECTION`.
