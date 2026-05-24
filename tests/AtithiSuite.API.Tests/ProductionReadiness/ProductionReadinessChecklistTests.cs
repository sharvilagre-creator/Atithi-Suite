using AtithiSuite.Application.DTOs.SystemAdministration;
using AtithiSuite.Application.Services;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Xunit;

namespace AtithiSuite.API.Tests.ProductionReadiness;

public sealed class ProductionReadinessChecklistTests
{
    [Fact]
    public async Task Readiness_checklists_can_be_created_updated_and_approved_with_evidence()
    {
        var repository = new ChecklistRepository();
        var service = new ProductionReadinessService(repository);
        var actorId = Guid.NewGuid();

        var run = await service.CreateReadinessChecklistRunAsync(new ReadinessChecklistCreateRequest
        {
            EnvironmentName = "UAT",
            ChecklistType = "GoLive"
        }, actorId);

        var item = repository.Items[0];
        var updated = await service.UpdateReadinessChecklistItemAsync(run.Id, item.Id, new ReadinessChecklistItemUpdateRequest
        {
            Status = "Passed",
            EvidenceUrl = "sharepoint://backup-restore",
            Notes = "Restore completed"
        }, actorId);

        foreach (var remaining in repository.Items.Where(existing => existing.Id != item.Id))
        {
            await service.UpdateReadinessChecklistItemAsync(run.Id, remaining.Id, new ReadinessChecklistItemUpdateRequest
            {
                Status = "Waived",
                Notes = "Covered by production readiness signoff"
            }, actorId);
        }

        var approved = await service.ApproveReadinessChecklistRunAsync(run.Id, new ReadinessChecklistApprovalRequest { Notes = "Approved for go-live" }, actorId);

        Assert.Equal("Passed", updated.Status);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal(actorId, approved.ApprovedByUserId);
    }

    [Fact]
    public async Task Approval_requires_all_items_passed_or_waived()
    {
        var service = new ProductionReadinessService(new ChecklistRepository());
        var actorId = Guid.NewGuid();
        var run = await service.CreateReadinessChecklistRunAsync(new ReadinessChecklistCreateRequest(), actorId);

        await Assert.ThrowsAsync<ProductionReadinessValidationException>(() =>
            service.ApproveReadinessChecklistRunAsync(run.Id, new ReadinessChecklistApprovalRequest(), actorId));
    }

    [Fact]
    public void System_administration_exposes_readiness_checklist_mutation_endpoints()
    {
        var controller = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.API", "Controllers", "SystemAdministrationController.cs"));
        var sql = File.ReadAllText(ProductionReadinessTestPaths.Source("src", "AtithiSuite.Infrastructure", "Persistence", "Sql", "SystemAdministration", "production-readiness-hardening.sql"));

        Assert.Contains("CreateReadinessChecklistRun", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UpdateReadinessChecklistItem", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ApproveReadinessChecklistRun", controller, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_ReadinessChecklistRun_Create", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_ReadinessChecklistItem_Update", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sp_System_ReadinessChecklistRun_Approve", sql, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class ChecklistRepository : IProductionReadinessRepository
    {
        public List<ReadinessChecklistItemRecord> Items { get; } = [];
        private ReadinessChecklistRunRecord? _run;

        public Task<ReadinessChecklistRunRecord?> CreateReadinessChecklistRunAsync(ReadinessChecklistCreateCommand command, CancellationToken cancellationToken = default)
        {
            _run = new ReadinessChecklistRunRecord
            {
                Id = Guid.NewGuid(),
                EnvironmentName = command.EnvironmentName,
                ChecklistType = command.ChecklistType,
                Status = "InProgress",
                StartedByUserId = command.StartedByUserId,
                StartedOnUtc = DateTime.UtcNow
            };

            Items.Clear();
            Items.AddRange([
                Item(_run.Id, "BACKUP-RESTORE", "Deployment"),
                Item(_run.Id, "UAT-SIGNOFF", "UAT"),
                Item(_run.Id, "MONITORING-ALERTS", "Monitoring")
            ]);
            return Task.FromResult<ReadinessChecklistRunRecord?>(_run);
        }

        public Task<IReadOnlyList<ReadinessChecklistItemRecord>> ListReadinessChecklistItemsAsync(Guid runId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReadinessChecklistItemRecord>>(Items.Where(item => item.RunId == runId).ToList());

        public Task<ReadinessChecklistItemRecord?> UpdateReadinessChecklistItemAsync(ReadinessChecklistItemUpdateCommand command, CancellationToken cancellationToken = default)
        {
            var item = Items.FirstOrDefault(existing => existing.Id == command.ItemId && existing.RunId == command.RunId);
            if (item is null) return Task.FromResult<ReadinessChecklistItemRecord?>(null);
            item.Status = command.Status;
            item.EvidenceUrl = command.EvidenceUrl;
            item.Notes = command.Notes;
            item.UpdatedByUserId = command.UpdatedByUserId;
            item.UpdatedOnUtc = DateTime.UtcNow;
            return Task.FromResult<ReadinessChecklistItemRecord?>(item);
        }

        public Task<ReadinessChecklistRunRecord?> ApproveReadinessChecklistRunAsync(ReadinessChecklistApprovalCommand command, CancellationToken cancellationToken = default)
        {
            if (_run is null || _run.Id != command.RunId) return Task.FromResult<ReadinessChecklistRunRecord?>(null);
            _run.Status = "Approved";
            _run.CompletedOnUtc = DateTime.UtcNow;
            _run.ApprovedByUserId = command.ApprovedByUserId;
            _run.ApprovedOnUtc = DateTime.UtcNow;
            return Task.FromResult<ReadinessChecklistRunRecord?>(_run);
        }

        public Task<IReadOnlyList<ReadinessChecklistRunRecord>> ListReadinessChecklistRunsAsync(ReadinessChecklistRunQuery query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ReadinessChecklistRunRecord>>(_run is null ? [] : [_run]);

        private static ReadinessChecklistItemRecord Item(Guid runId, string code, string category) => new()
        {
            Id = Guid.NewGuid(),
            RunId = runId,
            Code = code,
            Title = code,
            Category = category,
            Status = "Pending"
        };

        public Task<Guid> InsertApiErrorLogAsync(ApiErrorLogRecord record, CancellationToken cancellationToken = default) => Task.FromResult(Guid.NewGuid());
        public Task<PagedResult<ApiErrorLogRecord>> ListApiErrorLogsAsync(ApiErrorLogQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<ApiErrorLogRecord>());
        public Task<ApiErrorLogRecord?> GetApiErrorLogAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<ApiErrorLogRecord?>(null);
        public Task<Guid> InsertSupportOperationAsync(SupportOperationLogRecord record, CancellationToken cancellationToken = default) => Task.FromResult(Guid.NewGuid());
        public Task<PagedResult<SupportOperationLogRecord>> ListSupportOperationsAsync(PagedQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<SupportOperationLogRecord>());
        public Task<IdempotencyRecord?> TryCreateIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(record);
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(string scope, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> CompleteIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<IdempotencyRecord?> FailIdempotencyRecordAsync(string scope, string idempotencyKey, string? responseJson, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task<DatabaseCleanupResult> RunDatabaseCleanupAsync(DatabaseCleanupCommand command, CancellationToken cancellationToken = default) => Task.FromResult(new DatabaseCleanupResult());
        public Task<PagedResult<FileAssetRecord>> ListFileAssetsAsync(FileAssetQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new PagedResult<FileAssetRecord>());
        public Task<FileAssetRecord?> GetFileAssetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<FileAssetRecord?>(null);
    }
}
