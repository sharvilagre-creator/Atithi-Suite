using AtithiSuite.Application.DTOs.RateInventory;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IDemandCalendarService
{
    Task<PlannerOverlayResponse> GetPlannerOverlaysAsync(Guid hotelId, PlannerOverlayQuery query, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HolidayCalendarDto>> ListHolidayCalendarsAsync(HolidayCalendarListQuery query, CancellationToken cancellationToken = default);
    Task<HolidayCalendarDto> CreateHolidayCalendarAsync(UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HolidayCalendarItemDto>> ListHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayCalendarItemListQuery query, CancellationToken cancellationToken = default);
    Task<HolidayCalendarItemDto> CreateHolidayCalendarItemAsync(Guid holidayCalendarId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HotelHolidayCalendarMappingDto>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default);
    Task<HotelHolidayCalendarMappingDto> CreateHotelHolidayCalendarMappingAsync(Guid hotelId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default);
    Task<HolidayImportBatchDto> ImportHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayImportRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonDto>> ListSeasonsAsync(Guid hotelId, SeasonListQuery query, CancellationToken cancellationToken = default);
    Task<SeasonDto> CreateSeasonAsync(Guid hotelId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonAsync(Guid hotelId, Guid seasonId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonDateRangeDto>> ListSeasonDateRangesAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default);
    Task<SeasonDateRangeDto> CreateSeasonDateRangeAsync(Guid hotelId, Guid seasonId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeasonRateRuleDto>> ListSeasonRateRulesAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default);
    Task<SeasonRateRuleDto> CreateSeasonRateRuleAsync(Guid hotelId, Guid seasonId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default);
    Task<SeasonRateRuleDto?> SubmitSeasonRateRuleForApprovalAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default);
    Task<SeasonRateRuleDto?> ApproveSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default);
    Task<ApplySeasonRateRuleResponse?> ApplySeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default);
}

public sealed class DemandCalendarService : IDemandCalendarService
{
    private const int MaxPlannerRangeDays = 62;
    private readonly IDemandCalendarRepository _repository;
    private readonly IAuditLogService? _auditLogService;
    private readonly IOtaAriSyncService? _otaAriSyncService;

    public DemandCalendarService(IDemandCalendarRepository repository, IAuditLogService? auditLogService = null, IOtaAriSyncService? otaAriSyncService = null)
    {
        _repository = repository;
        _auditLogService = auditLogService;
        _otaAriSyncService = otaAriSyncService;
    }

    public async Task<PlannerOverlayResponse> GetPlannerOverlaysAsync(Guid hotelId, PlannerOverlayQuery query, Guid actorId, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        if (hotelId == Guid.Empty) errors["hotelId"] = ["Hotel is required."];
        if (!query.FromDate.HasValue) errors["fromDate"] = ["From date is required."];
        if (!query.ToDate.HasValue) errors["toDate"] = ["To date is required."];

        if (query.FromDate.HasValue && query.ToDate.HasValue)
        {
            if (query.FromDate.Value > query.ToDate.Value) errors["dateRange"] = ["From date must be before or equal to to date."];
            if (query.ToDate.Value.DayNumber - query.FromDate.Value.DayNumber > MaxPlannerRangeDays)
            {
                errors["dateRange"] = ["Planner overlay date range cannot exceed 62 days."];
            }
        }

        if (errors.Count > 0)
        {
            throw new DemandCalendarValidationException("Planner overlay filters are invalid.", errors);
        }

        var command = new PlannerOverlayCommand
        {
            HotelId = hotelId,
            FromDate = query.FromDate!.Value,
            ToDate = query.ToDate!.Value,
            IncludeHolidays = query.IncludeHolidays ?? true,
            IncludeSeasons = query.IncludeSeasons ?? true,
            IncludeEvents = query.IncludeEvents ?? true,
            IncludeWeekends = query.IncludeWeekends ?? true,
            IncludeLongWeekends = query.IncludeLongWeekends ?? false,
            IncludeRateRules = query.IncludeRateRules ?? false
        };

        var repositoryCommand = new PlannerOverlayCommand
        {
            HotelId = command.HotelId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            IncludeHolidays = command.IncludeHolidays || command.IncludeLongWeekends,
            IncludeSeasons = command.IncludeSeasons,
            IncludeEvents = command.IncludeEvents || command.IncludeLongWeekends,
            IncludeWeekends = command.IncludeWeekends,
            IncludeLongWeekends = command.IncludeLongWeekends,
            IncludeRateRules = command.IncludeRateRules
        };

        var rows = (await _repository.GetPlannerOverlaysAsync(repositoryCommand, cancellationToken)).ToList();
        if (command.IncludeWeekends)
        {
            rows.AddRange(BuildWeekendOverlays(command));
        }

        if (command.IncludeLongWeekends)
        {
            rows.AddRange(BuildLongWeekendOverlays(command, rows));
        }

        var overlays = rows
            .Where(row => IncludeByFlag(row, command))
            .GroupBy(OverlayIdentity)
            .Select(group => group.OrderByDescending(row => row.Priority).First())
            .OrderBy(row => row.Date ?? row.FromDate ?? command.FromDate)
            .ThenByDescending(row => row.Priority)
            .ThenBy(row => row.Title)
            .Select(Map)
            .ToList();

        return new PlannerOverlayResponse
        {
            HotelId = hotelId,
            FromDate = command.FromDate,
            ToDate = command.ToDate,
            Overlays = overlays
        };
    }

    public async Task<IReadOnlyList<HolidayCalendarDto>> ListHolidayCalendarsAsync(HolidayCalendarListQuery query, CancellationToken cancellationToken = default)
    {
        var scope = string.IsNullOrWhiteSpace(query.Scope) ? null : NormalizeChoice(query.Scope, DemandCalendarValues.CalendarScopes, "scope");
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : NormalizeChoice(query.Status, DemandCalendarValues.Statuses, "status");
        var rows = await _repository.ListHolidayCalendarsAsync(new HolidayCalendarListCommand
        {
            HotelId = query.HotelId,
            YearNumber = query.Year,
            Scope = scope,
            Status = status
        }, cancellationToken);

        return rows.Select(MapCalendar).ToList();
    }

    public async Task<HolidayCalendarDto> CreateHolidayCalendarAsync(UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = await ValidateHolidayCalendarAsync(request, null, actorId, cancellationToken);
        var created = await _repository.CreateHolidayCalendarAsync(command, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HolidayCalendar", AuditLogWriter.Create, actorId, entityId: created.HolidayCalendarId, newValue: created, cancellationToken: cancellationToken);
        return MapCalendar(created);
    }

    public async Task<bool> UpdateHolidayCalendarAsync(Guid holidayCalendarId, UpsertHolidayCalendarRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (holidayCalendarId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar is required.");
        var existing = await _repository.GetHolidayCalendarAsync(holidayCalendarId, cancellationToken);
        if (existing is null) return false;
        var command = await ValidateHolidayCalendarAsync(request, holidayCalendarId, actorId, cancellationToken);
        var updated = await _repository.UpdateHolidayCalendarAsync(holidayCalendarId, command, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "HolidayCalendar", AuditLogWriter.Update, actorId, entityId: holidayCalendarId, oldValue: existing, newValue: command, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteHolidayCalendarAsync(Guid holidayCalendarId, CancellationToken cancellationToken = default)
    {
        if (holidayCalendarId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar is required.");
        var existing = await _repository.GetHolidayCalendarAsync(holidayCalendarId, cancellationToken);
        var deleted = await _repository.DeleteHolidayCalendarAsync(holidayCalendarId, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "HolidayCalendar", AuditLogWriter.Delete, entityId: holidayCalendarId, oldValue: existing, cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<IReadOnlyList<HolidayCalendarItemDto>> ListHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayCalendarItemListQuery query, CancellationToken cancellationToken = default)
    {
        if (holidayCalendarId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar is required.");
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : NormalizeChoice(query.Status, DemandCalendarValues.Statuses, "status");
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate.Value > query.ToDate.Value)
        {
            throw DemandCalendarValidationException.For("dateRange", "From date must be before or equal to to date.");
        }

        var rows = await _repository.ListHolidayCalendarItemsAsync(new HolidayCalendarItemListCommand
        {
            HolidayCalendarId = holidayCalendarId,
            FromDate = query.FromDate,
            ToDate = query.ToDate,
            Status = status
        }, cancellationToken);
        return rows.Select(MapCalendarItem).ToList();
    }

    public async Task<HolidayCalendarItemDto> CreateHolidayCalendarItemAsync(Guid holidayCalendarId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = await ValidateHolidayCalendarItemAsync(holidayCalendarId, request, actorId, cancellationToken);
        var created = await _repository.CreateHolidayCalendarItemAsync(command, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HolidayCalendarItem", AuditLogWriter.Create, actorId, entityId: created.HolidayCalendarItemId, newValue: created, cancellationToken: cancellationToken);
        return MapCalendarItem(created);
    }

    public async Task<bool> UpdateHolidayCalendarItemAsync(Guid holidayCalendarItemId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (holidayCalendarItemId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarItemId", "Holiday calendar item is required.");
        var command = await ValidateHolidayCalendarItemAsync(request.HolidayCalendarId, request, actorId, cancellationToken);
        var updated = await _repository.UpdateHolidayCalendarItemAsync(holidayCalendarItemId, command, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "HolidayCalendarItem", AuditLogWriter.Update, actorId, entityId: holidayCalendarItemId, newValue: command, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteHolidayCalendarItemAsync(Guid holidayCalendarItemId, CancellationToken cancellationToken = default)
    {
        if (holidayCalendarItemId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarItemId", "Holiday calendar item is required.");
        var deleted = await _repository.DeleteHolidayCalendarItemAsync(holidayCalendarItemId, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "HolidayCalendarItem", AuditLogWriter.Delete, entityId: holidayCalendarItemId, cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<IReadOnlyList<HotelHolidayCalendarMappingDto>> ListHotelHolidayCalendarMappingsAsync(Guid hotelId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        var rows = await _repository.ListHotelHolidayCalendarMappingsAsync(hotelId, cancellationToken);
        return rows.Select(MapCalendarMapping).ToList();
    }

    public async Task<HotelHolidayCalendarMappingDto> CreateHotelHolidayCalendarMappingAsync(Guid hotelId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = await ValidateHotelCalendarMappingAsync(hotelId, request, null, actorId, cancellationToken);
        var created = await _repository.CreateHotelHolidayCalendarMappingAsync(command, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HotelHolidayCalendarMapping", AuditLogWriter.Create, actorId, hotelId, created.Id, newValue: created, cancellationToken: cancellationToken);
        return MapCalendarMapping(created);
    }

    public async Task<bool> UpdateHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, UpsertHotelHolidayCalendarMappingRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (mappingId == Guid.Empty) throw DemandCalendarValidationException.For("mappingId", "Holiday calendar mapping is required.");
        var existing = (await _repository.ListHotelHolidayCalendarMappingsAsync(hotelId, cancellationToken)).FirstOrDefault(mapping => mapping.Id == mappingId);
        var command = await ValidateHotelCalendarMappingAsync(hotelId, request, mappingId, actorId, cancellationToken);
        var updated = await _repository.UpdateHotelHolidayCalendarMappingAsync(mappingId, command, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "HotelHolidayCalendarMapping", AuditLogWriter.Update, actorId, hotelId, mappingId, oldValue: existing, newValue: command, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteHotelHolidayCalendarMappingAsync(Guid hotelId, Guid mappingId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (mappingId == Guid.Empty) throw DemandCalendarValidationException.For("mappingId", "Holiday calendar mapping is required.");
        var existing = (await _repository.ListHotelHolidayCalendarMappingsAsync(hotelId, cancellationToken)).FirstOrDefault(mapping => mapping.Id == mappingId);
        if (existing is null) return false;

        var deleted = await _repository.DeleteHotelHolidayCalendarMappingAsync(hotelId, mappingId, cancellationToken);
        if (deleted)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "HotelHolidayCalendarMapping", AuditLogWriter.Delete, hotelId: hotelId, entityId: mappingId, oldValue: existing, cancellationToken: cancellationToken);
        }

        return deleted;
    }

    public async Task<HolidayImportBatchDto> ImportHolidayCalendarItemsAsync(Guid holidayCalendarId, HolidayImportRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (holidayCalendarId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar is required.");
        var calendar = await _repository.GetHolidayCalendarAsync(holidayCalendarId, cancellationToken)
            ?? throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar was not found.");

        var sourceType = NormalizeChoice(request.SourceType, DemandCalendarValues.ImportSourceTypes, "sourceType");
        var rows = request.Rows ?? Array.Empty<HolidayImportRowRequest>();
        if (rows.Count == 0) throw DemandCalendarValidationException.For("rows", "At least one import row is required.");

        var validItems = new List<UpsertHolidayCalendarItemCommand>();
        var errors = new List<HolidayImportRowErrorDto>();
        foreach (var row in rows)
        {
            try
            {
                var itemRequest = new UpsertHolidayCalendarItemRequest
                {
                    HolidayDate = row.HolidayDate ?? default,
                    HolidayName = row.HolidayName,
                    HolidayNameLocal = row.HolidayNameLocal,
                    HolidayType = row.HolidayType,
                    DemandLevel = row.DemandLevel,
                    DisplayColor = row.DisplayColor,
                    IsPublicHoliday = row.IsPublicHoliday ?? true,
                    IsRateImpact = row.IsRateImpact ?? false,
                    Notes = row.Notes,
                    Status = "Active",
                    ReviewStatus = "NeedsReview"
                };
                validItems.Add(await ValidateHolidayCalendarItemAsync(holidayCalendarId, itemRequest, actorId, cancellationToken));
            }
            catch (DemandCalendarValidationException ex)
            {
                foreach (var error in ex.Errors)
                {
                    errors.Add(new HolidayImportRowErrorDto
                    {
                        RowNumber = row.RowNumber,
                        Field = error.Key,
                        Message = error.Value.FirstOrDefault() ?? ex.Message
                    });
                }
            }
        }

        var batch = await _repository.CreateHolidayImportBatchAsync(new CreateHolidayImportBatchCommand
        {
            HolidayCalendarId = holidayCalendarId,
            SourceType = sourceType,
            FileName = TrimToNull(request.FileName),
            YearNumber = calendar.YearNumber,
            Status = errors.Count > 0 ? "NeedsReview" : "Validated",
            TotalRows = rows.Count,
            ValidRows = validItems.Count,
            InvalidRows = errors.Count,
            ErrorSummary = errors.Count > 0 ? string.Join("; ", errors.Take(5).Select(error => $"Row {error.RowNumber}: {error.Message}")) : null,
            ActorId = actorId,
            ValidItems = validItems
        }, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "HolidayImportBatch", AuditLogWriter.Create, actorId, batch.HotelId, batch.HolidayImportBatchId, newValue: batch, cancellationToken: cancellationToken);

        return new HolidayImportBatchDto
        {
            HolidayImportBatchId = batch.HolidayImportBatchId,
            HotelId = batch.HotelId,
            HolidayCalendarId = batch.HolidayCalendarId,
            SourceType = batch.SourceType,
            FileName = batch.FileName,
            YearNumber = batch.YearNumber,
            Status = batch.Status,
            TotalRows = batch.TotalRows,
            ValidRows = batch.ValidRows,
            InvalidRows = batch.InvalidRows,
            ErrorSummary = batch.ErrorSummary,
            Errors = errors
        };
    }

    public async Task<IReadOnlyList<SeasonDto>> ListSeasonsAsync(Guid hotelId, SeasonListQuery query, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : NormalizeChoice(query.Status, DemandCalendarValues.Statuses, "status");
        var seasonType = string.IsNullOrWhiteSpace(query.SeasonType) ? null : NormalizeChoice(query.SeasonType, DemandCalendarValues.SeasonTypes, "seasonType");
        if (query.Year is < 2000 or > 2100)
        {
            throw DemandCalendarValidationException.For("year", "Year must be between 2000 and 2100.");
        }

        var rows = await _repository.ListSeasonsAsync(new SeasonListCommand
        {
            HotelId = hotelId,
            YearNumber = query.Year,
            Status = status,
            SeasonType = seasonType
        }, cancellationToken);
        return rows.Select(MapSeason).ToList();
    }

    public async Task<SeasonDto> CreateSeasonAsync(Guid hotelId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = await ValidateSeasonAsync(hotelId, request, null, actorId, cancellationToken);
        var created = await _repository.CreateSeasonAsync(command, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "Season", AuditLogWriter.Create, actorId, hotelId, created.SeasonId, newValue: created, cancellationToken: cancellationToken);
        return MapSeason(created);
    }

    public async Task<bool> UpdateSeasonAsync(Guid hotelId, Guid seasonId, UpsertSeasonRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (seasonId == Guid.Empty) throw DemandCalendarValidationException.For("seasonId", "Season is required.");
        var existing = await _repository.GetSeasonAsync(seasonId, cancellationToken);
        if (existing is null || existing.HotelId != hotelId) return false;

        var command = await ValidateSeasonAsync(hotelId, request, seasonId, actorId, cancellationToken);
        var updated = await _repository.UpdateSeasonAsync(seasonId, command, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "Season", AuditLogWriter.Update, actorId, hotelId, seasonId, oldValue: existing, newValue: command, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteSeasonAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonId == Guid.Empty) throw DemandCalendarValidationException.For("seasonId", "Season is required.");
        var existing = await _repository.GetSeasonAsync(seasonId, cancellationToken);
        if (existing is null || existing.HotelId != hotelId) return false;

        return await _repository.DeleteSeasonAsync(hotelId, seasonId, cancellationToken);
    }

    public async Task<IReadOnlyList<SeasonDateRangeDto>> ListSeasonDateRangesAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default)
    {
        if (await GetSeasonForHotelAsync(hotelId, seasonId, cancellationToken) is null)
        {
            throw DemandCalendarValidationException.For("seasonId", "Season was not found for this hotel.");
        }

        var rows = await _repository.ListSeasonDateRangesAsync(seasonId, cancellationToken);
        return rows.Select(MapSeasonDateRange).ToList();
    }

    public async Task<SeasonDateRangeDto> CreateSeasonDateRangeAsync(Guid hotelId, Guid seasonId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = await ValidateSeasonDateRangeAsync(hotelId, seasonId, request, actorId, cancellationToken);
        var created = await _repository.CreateSeasonDateRangeAsync(command, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "SeasonDateRange", AuditLogWriter.Create, actorId, hotelId, created.SeasonDateRangeId, newValue: created, cancellationToken: cancellationToken);
        return MapSeasonDateRange(created);
    }

    public async Task<bool> UpdateSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonDateRangeId == Guid.Empty) throw DemandCalendarValidationException.For("seasonDateRangeId", "Season date range is required.");
        var existing = await _repository.GetSeasonDateRangeAsync(seasonDateRangeId, cancellationToken);
        if (existing is null) return false;
        if (await GetSeasonForHotelAsync(hotelId, existing.SeasonId, cancellationToken) is null) return false;

        var command = await ValidateSeasonDateRangeAsync(hotelId, existing.SeasonId, request, actorId, cancellationToken);
        var updated = await _repository.UpdateSeasonDateRangeAsync(seasonDateRangeId, command, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "SeasonDateRange", AuditLogWriter.Update, actorId, hotelId, seasonDateRangeId, oldValue: existing, newValue: command, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteSeasonDateRangeAsync(Guid hotelId, Guid seasonDateRangeId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonDateRangeId == Guid.Empty) throw DemandCalendarValidationException.For("seasonDateRangeId", "Season date range is required.");
        var existing = await _repository.GetSeasonDateRangeAsync(seasonDateRangeId, cancellationToken);
        if (existing is null || await GetSeasonForHotelAsync(hotelId, existing.SeasonId, cancellationToken) is null) return false;

        return await _repository.DeleteSeasonDateRangeAsync(hotelId, seasonDateRangeId, cancellationToken);
    }

    public async Task<IReadOnlyList<SeasonRateRuleDto>> ListSeasonRateRulesAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken = default)
    {
        if (await GetSeasonForHotelAsync(hotelId, seasonId, cancellationToken) is null)
        {
            throw DemandCalendarValidationException.For("seasonId", "Season was not found for this hotel.");
        }

        var rows = await _repository.ListSeasonRateRulesAsync(seasonId, cancellationToken);
        return rows.Select(MapSeasonRateRule).ToList();
    }

    public async Task<SeasonRateRuleDto> CreateSeasonRateRuleAsync(Guid hotelId, Guid seasonId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        var command = await ValidateSeasonRateRuleAsync(hotelId, seasonId, request, actorId, cancellationToken);
        var created = await _repository.CreateSeasonRateRuleAsync(command, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "SeasonRateRule", AuditLogWriter.Create, actorId, command.HotelId, created.SeasonRateRuleId, newValue: created, cancellationToken: cancellationToken);
        return MapSeasonRateRule(created);
    }

    public async Task<bool> UpdateSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonRateRuleId == Guid.Empty) throw DemandCalendarValidationException.For("seasonRateRuleId", "Season rate rule is required.");
        var existing = await _repository.GetSeasonRateRuleAsync(seasonRateRuleId, cancellationToken);
        if (existing is null || existing.HotelId != hotelId) return false;

        var command = await ValidateSeasonRateRuleAsync(hotelId, existing.SeasonId, request, actorId, cancellationToken);
        var updated = await _repository.UpdateSeasonRateRuleAsync(seasonRateRuleId, command, cancellationToken);
        if (updated)
        {
            await AuditLogWriter.WriteAsync(_auditLogService, "SeasonRateRule", AuditLogWriter.Update, actorId, command.HotelId, seasonRateRuleId, oldValue: existing, newValue: command, cancellationToken: cancellationToken);
        }

        return updated;
    }

    public async Task<bool> DeleteSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, CancellationToken cancellationToken = default)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonRateRuleId == Guid.Empty) throw DemandCalendarValidationException.For("seasonRateRuleId", "Season rate rule is required.");
        var existing = await _repository.GetSeasonRateRuleAsync(seasonRateRuleId, cancellationToken);
        if (existing is null || existing.HotelId != hotelId) return false;

        return await _repository.DeleteSeasonRateRuleAsync(hotelId, seasonRateRuleId, cancellationToken);
    }

    public async Task<SeasonRateRuleDto?> SubmitSeasonRateRuleForApprovalAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var rule = await GetRequiredSeasonRateRuleForTransitionAsync(hotelId, seasonRateRuleId, "Draft", "submit approval", cancellationToken);
        if (rule is null) return null;

        await _repository.UpdateSeasonRateRuleApprovalStatusAsync(hotelId, seasonRateRuleId, "PendingApproval", actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "SeasonRateRule", AuditLogWriter.StatusChange, actorId, rule.HotelId, seasonRateRuleId, oldValue: rule.ApprovalStatus, newValue: "PendingApproval", cancellationToken: cancellationToken);
        return MapSeasonRateRule((await _repository.GetSeasonRateRuleAsync(seasonRateRuleId, cancellationToken))!);
    }

    public async Task<SeasonRateRuleDto?> ApproveSeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var rule = await GetRequiredSeasonRateRuleForTransitionAsync(hotelId, seasonRateRuleId, "PendingApproval", "approve", cancellationToken);
        if (rule is null) return null;

        await _repository.UpdateSeasonRateRuleApprovalStatusAsync(hotelId, seasonRateRuleId, "Approved", actorId, cancellationToken);
        await AuditLogWriter.WriteAsync(_auditLogService, "SeasonRateRule", AuditLogWriter.StatusChange, actorId, rule.HotelId, seasonRateRuleId, oldValue: rule.ApprovalStatus, newValue: "Approved", cancellationToken: cancellationToken);
        return MapSeasonRateRule((await _repository.GetSeasonRateRuleAsync(seasonRateRuleId, cancellationToken))!);
    }

    public async Task<ApplySeasonRateRuleResponse?> ApplySeasonRateRuleAsync(Guid hotelId, Guid seasonRateRuleId, Guid actorId, CancellationToken cancellationToken = default)
    {
        var rule = await GetRequiredSeasonRateRuleForTransitionAsync(hotelId, seasonRateRuleId, "Approved", "apply", cancellationToken);
        if (rule is null) return null;

        var appliedRows = await _repository.ApplyApprovedSeasonRateRuleAsync(hotelId, seasonRateRuleId, actorId, cancellationToken);
        var updated = await _repository.GetSeasonRateRuleAsync(seasonRateRuleId, cancellationToken) ?? rule;
        await AuditLogWriter.WriteAsync(_auditLogService, "SeasonRateRule", AuditLogWriter.StatusChange, actorId, rule.HotelId, seasonRateRuleId, oldValue: rule.ApprovalStatus, newValue: new { ApprovalStatus = updated.ApprovalStatus, AppliedRows = appliedRows }, cancellationToken: cancellationToken);
        await QueueOtaSyncQuietlyAsync(rule.HotelId, "SeasonRateRule", seasonRateRuleId, actorId, cancellationToken);
        return new ApplySeasonRateRuleResponse
        {
            Rule = MapSeasonRateRule(updated),
            AppliedRows = appliedRows
        };
    }

    private async Task<UpsertHolidayCalendarCommand> ValidateHolidayCalendarAsync(UpsertHolidayCalendarRequest request, Guid? calendarId, Guid actorId, CancellationToken cancellationToken)
    {
        ValidateRequired(request.CalendarCode, "calendarCode", "Calendar code is required.");
        ValidateRequired(request.CalendarName, "calendarName", "Calendar name is required.");
        if (request.YearNumber < 2000 || request.YearNumber > 2100)
        {
            throw DemandCalendarValidationException.For("yearNumber", "Year must be between 2000 and 2100.");
        }

        var code = NormalizeCode(request.CalendarCode);
        if (await _repository.HolidayCalendarCodeExistsAsync(code, request.YearNumber, calendarId, cancellationToken))
        {
            throw DemandCalendarValidationException.For("calendarCode", $"Calendar code '{code}' already exists for {request.YearNumber}.");
        }

        return new UpsertHolidayCalendarCommand
        {
            CalendarCode = code,
            CalendarName = request.CalendarName!.Trim(),
            CountryCode = string.IsNullOrWhiteSpace(request.CountryCode) ? "IN" : request.CountryCode.Trim().ToUpperInvariant(),
            StateCode = TrimToNull(request.StateCode),
            CityName = TrimToNull(request.CityName),
            CalendarScope = NormalizeChoice(request.CalendarScope, DemandCalendarValues.CalendarScopes, "calendarScope"),
            YearNumber = request.YearNumber,
            IsSystemCalendar = request.IsSystemCalendar,
            Status = NormalizeChoice(request.Status, DemandCalendarValues.Statuses, "status"),
            ActorId = actorId
        };
    }

    private async Task<UpsertHolidayCalendarItemCommand> ValidateHolidayCalendarItemAsync(Guid holidayCalendarId, UpsertHolidayCalendarItemRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        if (holidayCalendarId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar is required.");
        if (await _repository.GetHolidayCalendarAsync(holidayCalendarId, cancellationToken) is null)
        {
            throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar was not found.");
        }

        if (request.HolidayDate == default) throw DemandCalendarValidationException.For("holidayDate", "Holiday date is required.");
        ValidateRequired(request.HolidayName, "holidayName", "Holiday name is required.");
        if (!request.IsFullDay && (!request.StartTime.HasValue || !request.EndTime.HasValue || request.EndTime <= request.StartTime))
        {
            throw DemandCalendarValidationException.For("endTime", "Partial-day holidays require a valid start and end time.");
        }

        return new UpsertHolidayCalendarItemCommand
        {
            HolidayCalendarId = holidayCalendarId,
            HolidayDate = request.HolidayDate,
            HolidayName = request.HolidayName!.Trim(),
            HolidayNameLocal = TrimToNull(request.HolidayNameLocal),
            HolidayType = NormalizeChoice(request.HolidayType, DemandCalendarValues.HolidayTypes, "holidayType"),
            IsFullDay = request.IsFullDay,
            StartTime = request.IsFullDay ? null : request.StartTime,
            EndTime = request.IsFullDay ? null : request.EndTime,
            DemandLevel = NormalizeChoice(request.DemandLevel, DemandCalendarValues.DemandLevels, "demandLevel"),
            DisplayColor = TrimToNull(request.DisplayColor),
            IconName = TrimToNull(request.IconName),
            IsPublicHoliday = request.IsPublicHoliday,
            IsRateImpact = request.IsRateImpact,
            Notes = TrimToNull(request.Notes),
            Status = NormalizeChoice(request.Status, DemandCalendarValues.Statuses, "status"),
            ReviewStatus = NormalizeChoice(request.ReviewStatus, DemandCalendarValues.ReviewStatuses, "reviewStatus"),
            ActorId = actorId
        };
    }

    private async Task<UpsertHotelHolidayCalendarMappingCommand> ValidateHotelCalendarMappingAsync(Guid hotelId, UpsertHotelHolidayCalendarMappingRequest request, Guid? mappingId, Guid actorId, CancellationToken cancellationToken)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (request.HolidayCalendarId == Guid.Empty) throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar is required.");
        if (await _repository.GetHolidayCalendarAsync(request.HolidayCalendarId, cancellationToken) is null)
        {
            throw DemandCalendarValidationException.For("holidayCalendarId", "Holiday calendar was not found.");
        }

        if (await _repository.HotelCalendarMappingExistsAsync(hotelId, request.HolidayCalendarId, mappingId, cancellationToken))
        {
            throw DemandCalendarValidationException.For("holidayCalendarId", "This calendar is already mapped to the hotel.");
        }

        return new UpsertHotelHolidayCalendarMappingCommand
        {
            HotelId = hotelId,
            HolidayCalendarId = request.HolidayCalendarId,
            IsPrimary = request.IsPrimary,
            ApplyToPlanner = request.ApplyToPlanner,
            ApplyToRateRules = request.ApplyToRateRules,
            Priority = Math.Max(0, request.Priority),
            Status = NormalizeChoice(request.Status, DemandCalendarValues.Statuses, "status"),
            ActorId = actorId
        };
    }

    private async Task<UpsertSeasonCommand> ValidateSeasonAsync(Guid hotelId, UpsertSeasonRequest request, Guid? seasonId, Guid actorId, CancellationToken cancellationToken)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        ValidateRequired(request.SeasonCode, "seasonCode", "Season code is required.");
        ValidateRequired(request.SeasonName, "seasonName", "Season name is required.");

        var code = NormalizeCode(request.SeasonCode);
        if (await _repository.SeasonCodeExistsAsync(hotelId, code, seasonId, cancellationToken))
        {
            throw DemandCalendarValidationException.For("seasonCode", $"Season code '{code}' already exists for this hotel.");
        }

        return new UpsertSeasonCommand
        {
            HotelId = hotelId,
            SeasonCode = code,
            SeasonName = request.SeasonName!.Trim(),
            SeasonNameLocal = TrimToNull(request.SeasonNameLocal),
            SeasonType = NormalizeChoice(request.SeasonType, DemandCalendarValues.SeasonTypes, "seasonType"),
            DemandLevel = NormalizeChoice(request.DemandLevel, DemandCalendarValues.DemandLevels, "demandLevel"),
            DisplayColor = TrimToNull(request.DisplayColor),
            IconName = TrimToNull(request.IconName),
            IsRateImpact = request.IsRateImpact,
            Status = NormalizeChoice(request.Status, DemandCalendarValues.Statuses, "status"),
            ActorId = actorId
        };
    }

    private async Task<UpsertSeasonDateRangeCommand> ValidateSeasonDateRangeAsync(Guid hotelId, Guid seasonId, UpsertSeasonDateRangeRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        if (await GetSeasonForHotelAsync(hotelId, seasonId, cancellationToken) is null)
        {
            throw DemandCalendarValidationException.For("seasonId", "Season was not found for this hotel.");
        }

        if (request.FromDate == default) throw DemandCalendarValidationException.For("fromDate", "From date is required.");
        if (request.ToDate == default) throw DemandCalendarValidationException.For("toDate", "To date is required.");
        if (request.ToDate <= request.FromDate)
        {
            throw DemandCalendarValidationException.For("toDate", "To date must be after from date because season ranges use an exclusive end date.");
        }

        if (!request.AppliesToWeekdays && !request.AppliesToWeekends)
        {
            throw DemandCalendarValidationException.For("appliesTo", "At least one of weekdays or weekends must be selected.");
        }

        return new UpsertSeasonDateRangeCommand
        {
            SeasonId = seasonId,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            AppliesToWeekdays = request.AppliesToWeekdays,
            AppliesToWeekends = request.AppliesToWeekends,
            Notes = TrimToNull(request.Notes),
            Status = NormalizeChoice(request.Status, DemandCalendarValues.Statuses, "status"),
            ActorId = actorId
        };
    }

    private async Task<UpsertSeasonRateRuleCommand> ValidateSeasonRateRuleAsync(Guid hotelId, Guid seasonId, UpsertSeasonRateRuleRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        var season = await GetSeasonForHotelAsync(hotelId, seasonId, cancellationToken)
            ?? throw DemandCalendarValidationException.For("seasonId", "Season was not found for this hotel.");

        if (request.AdjustmentValue < 0)
        {
            throw DemandCalendarValidationException.For("adjustmentValue", "Adjustment value cannot be negative.");
        }

        if (request.MinimumStay is < 1)
        {
            throw DemandCalendarValidationException.For("minimumStay", "Minimum stay must be at least 1 when provided.");
        }

        if (request.MaximumStay is < 1)
        {
            throw DemandCalendarValidationException.For("maximumStay", "Maximum stay must be at least 1 when provided.");
        }

        if (request.MinimumStay.HasValue && request.MaximumStay.HasValue && request.MaximumStay.Value < request.MinimumStay.Value)
        {
            throw DemandCalendarValidationException.For("maximumStay", "Maximum stay must be greater than or equal to minimum stay.");
        }

        return new UpsertSeasonRateRuleCommand
        {
            SeasonId = seasonId,
            HotelId = season.HotelId,
            RoomTypeId = request.RoomTypeId == Guid.Empty ? null : request.RoomTypeId,
            RatePlanId = request.RatePlanId == Guid.Empty ? null : request.RatePlanId,
            AdjustmentType = NormalizeChoice(request.AdjustmentType, DemandCalendarValues.AdjustmentTypes, "adjustmentType"),
            AdjustmentValue = request.AdjustmentValue,
            MinimumStay = request.MinimumStay,
            MaximumStay = request.MaximumStay,
            StopSell = request.StopSell,
            ClosedToArrival = request.ClosedToArrival,
            ClosedToDeparture = request.ClosedToDeparture,
            Status = NormalizeChoice(request.Status, DemandCalendarValues.Statuses, "status"),
            ActorId = actorId
        };
    }

    private async Task<SeasonRecord?> GetSeasonForHotelAsync(Guid hotelId, Guid seasonId, CancellationToken cancellationToken)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonId == Guid.Empty) throw DemandCalendarValidationException.For("seasonId", "Season is required.");

        var season = await _repository.GetSeasonAsync(seasonId, cancellationToken);
        return season is not null && season.HotelId == hotelId ? season : null;
    }

    private async Task<SeasonRateRuleRecord?> GetRequiredSeasonRateRuleForTransitionAsync(Guid hotelId, Guid seasonRateRuleId, string expectedStatus, string actionName, CancellationToken cancellationToken)
    {
        if (hotelId == Guid.Empty) throw DemandCalendarValidationException.For("hotelId", "Hotel is required.");
        if (seasonRateRuleId == Guid.Empty) throw DemandCalendarValidationException.For("seasonRateRuleId", "Season rate rule is required.");
        var rule = await _repository.GetSeasonRateRuleAsync(seasonRateRuleId, cancellationToken);
        if (rule is null) return null;
        if (rule.HotelId != hotelId) return null;
        if (!rule.ApprovalStatus.Equals(expectedStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw DemandCalendarValidationException.For("approvalStatus", $"Only {expectedStatus} season rate rules can {actionName}.");
        }

        return rule;
    }

    private static HolidayCalendarDto MapCalendar(HolidayCalendarRecord record) => new()
    {
        HolidayCalendarId = record.HolidayCalendarId,
        CalendarCode = record.CalendarCode,
        CalendarName = record.CalendarName,
        CountryCode = record.CountryCode,
        StateCode = record.StateCode,
        CityName = record.CityName,
        CalendarScope = record.CalendarScope,
        YearNumber = record.YearNumber,
        IsSystemCalendar = record.IsSystemCalendar,
        Status = record.Status
    };

    private static HolidayCalendarItemDto MapCalendarItem(HolidayCalendarItemRecord record) => new()
    {
        HolidayCalendarItemId = record.HolidayCalendarItemId,
        HolidayCalendarId = record.HolidayCalendarId,
        HolidayDate = record.HolidayDate,
        HolidayName = record.HolidayName,
        HolidayNameLocal = record.HolidayNameLocal,
        HolidayType = record.HolidayType,
        IsFullDay = record.IsFullDay,
        StartTime = record.StartTime,
        EndTime = record.EndTime,
        DemandLevel = record.DemandLevel,
        DisplayColor = record.DisplayColor,
        IconName = record.IconName,
        IsPublicHoliday = record.IsPublicHoliday,
        IsRateImpact = record.IsRateImpact,
        Notes = record.Notes,
        Status = record.Status,
        ReviewStatus = record.ReviewStatus
    };

    private static HotelHolidayCalendarMappingDto MapCalendarMapping(HotelHolidayCalendarMappingRecord record) => new()
    {
        Id = record.Id,
        HotelId = record.HotelId,
        HolidayCalendarId = record.HolidayCalendarId,
        CalendarName = record.CalendarName,
        IsPrimary = record.IsPrimary,
        ApplyToPlanner = record.ApplyToPlanner,
        ApplyToRateRules = record.ApplyToRateRules,
        Priority = record.Priority,
        Status = record.Status
    };

    private static SeasonDto MapSeason(SeasonRecord record) => new()
    {
        SeasonId = record.SeasonId,
        HotelId = record.HotelId,
        SeasonCode = record.SeasonCode,
        SeasonName = record.SeasonName,
        SeasonNameLocal = record.SeasonNameLocal,
        SeasonType = record.SeasonType,
        DemandLevel = record.DemandLevel,
        DisplayColor = record.DisplayColor,
        IconName = record.IconName,
        IsRateImpact = record.IsRateImpact,
        Status = record.Status
    };

    private static SeasonDateRangeDto MapSeasonDateRange(SeasonDateRangeRecord record) => new()
    {
        SeasonDateRangeId = record.SeasonDateRangeId,
        SeasonId = record.SeasonId,
        FromDate = record.FromDate,
        ToDate = record.ToDate,
        AppliesToWeekdays = record.AppliesToWeekdays,
        AppliesToWeekends = record.AppliesToWeekends,
        Notes = record.Notes,
        Status = record.Status
    };

    private static SeasonRateRuleDto MapSeasonRateRule(SeasonRateRuleRecord record) => new()
    {
        SeasonRateRuleId = record.SeasonRateRuleId,
        SeasonId = record.SeasonId,
        HotelId = record.HotelId,
        RoomTypeId = record.RoomTypeId,
        RatePlanId = record.RatePlanId,
        AdjustmentType = record.AdjustmentType,
        AdjustmentValue = record.AdjustmentValue,
        MinimumStay = record.MinimumStay,
        MaximumStay = record.MaximumStay,
        StopSell = record.StopSell,
        ClosedToArrival = record.ClosedToArrival,
        ClosedToDeparture = record.ClosedToDeparture,
        ApprovalStatus = record.ApprovalStatus,
        Status = record.Status
    };

    private static bool IncludeByFlag(PlannerOverlayRecord row, PlannerOverlayCommand command) =>
        row.OverlayType switch
        {
            "Holiday" => command.IncludeHolidays,
            "Season" => command.IncludeSeasons,
            "Event" => command.IncludeEvents,
            "Weekend" => command.IncludeWeekends,
            "LongWeekend" => command.IncludeLongWeekends,
            "RateRule" => command.IncludeRateRules,
            _ => true
        };

    private static string OverlayIdentity(PlannerOverlayRecord row) =>
        row.OverlayId.HasValue
            ? $"{row.OverlayType}:{row.OverlayId}"
            : $"{row.OverlayType}:{row.Date:yyyy-MM-dd}:{row.FromDate:yyyy-MM-dd}:{row.ToDate:yyyy-MM-dd}:{row.Title}";

    private static PlannerOverlayDto Map(PlannerOverlayRecord record) => new()
    {
        OverlayId = record.OverlayId,
        Date = record.Date,
        FromDate = record.FromDate,
        ToDate = record.ToDate,
        OverlayType = record.OverlayType,
        Title = record.Title,
        TitleLocal = record.TitleLocal,
        HolidayType = record.HolidayType,
        SeasonType = record.SeasonType,
        DemandLevel = record.DemandLevel,
        DisplayColor = record.DisplayColor,
        IconName = record.IconName,
        Priority = record.Priority,
        IsRateImpact = record.IsRateImpact,
        MinimumStay = record.MinimumStay,
        RateRuleSummary = record.RateRuleSummary,
        Tooltip = record.Tooltip,
        Source = record.Source
    };

    private static IEnumerable<PlannerOverlayRecord> BuildWeekendOverlays(PlannerOverlayCommand command)
    {
        for (var date = command.FromDate; date <= command.ToDate; date = date.AddDays(1))
        {
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                continue;
            }

            yield return new PlannerOverlayRecord
            {
                Date = date,
                OverlayType = "Weekend",
                Title = "Weekend",
                DemandLevel = "Normal",
                DisplayColor = "#F1F5F9",
                IconName = "calendar-days",
                Priority = 100,
                Tooltip = "Weekend demand marker.",
                Source = "ComputedWeekend"
            };
        }
    }

    private static IEnumerable<PlannerOverlayRecord> BuildLongWeekendOverlays(PlannerOverlayCommand command, IReadOnlyList<PlannerOverlayRecord> existingRows)
    {
        var holidayDates = existingRows
            .Where(row => row.Date.HasValue && row.OverlayType is "Holiday" or "Event")
            .Select(row => row.Date!.Value)
            .Distinct()
            .ToList();

        var longWeekendDates = new SortedSet<DateOnly>();
        foreach (var holiday in holidayDates)
        {
            if (holiday.DayOfWeek == DayOfWeek.Friday)
            {
                AddRange(holiday, holiday.AddDays(2), longWeekendDates);
            }
            else if (holiday.DayOfWeek == DayOfWeek.Monday)
            {
                AddRange(holiday.AddDays(-2), holiday, longWeekendDates);
            }
            else if (holiday.DayOfWeek == DayOfWeek.Thursday)
            {
                AddRange(holiday, holiday.AddDays(3), longWeekendDates);
            }
        }

        foreach (var date in longWeekendDates.Where(date => date >= command.FromDate && date <= command.ToDate))
        {
            yield return new PlannerOverlayRecord
            {
                Date = date,
                OverlayType = "LongWeekend",
                Title = "Long Weekend",
                DemandLevel = "High",
                DisplayColor = "#EDE9FE",
                IconName = "calendar-range",
                Priority = 180,
                IsRateImpact = true,
                Tooltip = "Holiday and weekend demand pattern detected.",
                Source = "ComputedLongWeekend"
            };
        }
    }

    private static void AddRange(DateOnly from, DateOnly to, ISet<DateOnly> dates)
    {
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            dates.Add(date);
        }
    }

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(item => item.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw DemandCalendarValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    private static string NormalizeCode(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ValidateRequired(string? value, string field, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw DemandCalendarValidationException.For(field, message);
        }
    }

    private async Task QueueOtaSyncQuietlyAsync(Guid hotelId, string relatedEntityType, Guid relatedEntityId, Guid actorId, CancellationToken cancellationToken)
    {
        if (_otaAriSyncService is null)
        {
            return;
        }

        try
        {
            await _otaAriSyncService.QueuePostCommitAriSyncAsync(hotelId, relatedEntityType, relatedEntityId, actorId, cancellationToken);
        }
        catch
        {
            // Demand-calendar commits remain authoritative even if an OTA queue hook is unavailable.
        }
    }
}

public class DemandCalendarValidationException : Exception
{
    public DemandCalendarValidationException(string message, IDictionary<string, string[]> errors) : base(message) =>
        Errors = errors;

    public IDictionary<string, string[]> Errors { get; }

    public static DemandCalendarValidationException For(string field, string message) =>
        new("Demand calendar request is invalid.", new Dictionary<string, string[]> { [field] = [message] });
}
