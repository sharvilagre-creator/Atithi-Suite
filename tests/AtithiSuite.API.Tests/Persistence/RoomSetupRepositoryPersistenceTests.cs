using AtithiSuite.API.Tests.TestSupport;
using Xunit;

namespace AtithiSuite.API.Tests.Persistence;

public sealed class RoomSetupRepositoryPersistenceTests
{
    private static readonly string EfCore = "Microsoft.EntityFramework" + "Core";
    private static readonly string SaveChanges = "Save" + "ChangesAsync";
    private static readonly string Queryable = "IQueryable" + "<";

    [Fact]
    public void Room_setup_repository_uses_dapper_stored_procedures_without_ef_fallback()
    {
        var source = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Infrastructure",
            "Repositories",
            "RoomSetupRepository.cs");

        RepositorySourceAssertions.AssertContainsAll(
            source,
            "IDbConnectionFactory",
            "CommandType.StoredProcedure",
            "dbo.sp_RoomSetup_");
        RepositorySourceAssertions.AssertNotContainsAny(
            source,
            "TestDataStore",
            EfCore,
            SaveChanges,
            Queryable);
    }

    [Fact]
    public void Room_setup_contract_exposes_explicit_async_methods_only()
    {
        var source = RepositorySourceAssertions.ReadSource(
            "src",
            "AtithiSuite.Core",
            "Interfaces",
            "IRoomSetupRepository.cs");

        RepositorySourceAssertions.AssertContainsAll(
            source,
            "GetRoomAsync",
            "CreateRoomAsync",
            "UpdateRoomAsync",
            "SoftDeleteRoomAsync",
            "ListRoomAmenitiesAsync");
        RepositorySourceAssertions.AssertNotContainsAny(source, Queryable, SaveChanges);
    }
}
