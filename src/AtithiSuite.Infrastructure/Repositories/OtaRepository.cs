using System.Data;
using System.Text;
using System.Text.Json;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Persistence;
using Dapper;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class OtaRepository : IOtaRepository
{
    private readonly IDbConnectionFactory _db;

    public OtaRepository(IDbConnectionFactory db) => _db = db;

    public async Task<IReadOnlyList<OtaChannelRecord>> ListChannelsAsync(CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaChannelRecord>(new CommandDefinition(
            """
            SELECT OtaChannelId, ChannelCode, ChannelName, ProviderType, SupportsAriSync,
                   SupportsReservationImport, SupportsWebhook, SupportsContentSync,
                   CertificationStatus, DisplayOrder, Status
            FROM dbo.OtaChannels
            ORDER BY DisplayOrder, ChannelName;
            """,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PagedResult<OtaHotelConnectionRecord>> ListConnectionsAsync(OtaConnectionQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildConnectionWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<OtaHotelConnectionRecord>(new CommandDefinition(
            ConnectionSelect() + $" {where} ORDER BY c.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            """ + $" {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<OtaHotelConnectionRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaHotelConnectionRecord?> GetConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await GetConnectionAsync(connection, null, connectionId, cancellationToken);
    }

    public async Task<OtaHotelConnectionRecord?> SaveConnectionAsync(SaveOtaConnectionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        var id = command.OtaConnectionId.GetValueOrDefault(Guid.NewGuid());

        try
        {
            var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(1) FROM dbo.OtaHotelConnections WHERE OtaConnectionId = @Id;",
                new { Id = id },
                transaction,
                cancellationToken: cancellationToken)) > 0;

            if (exists)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.OtaHotelConnections
                    SET HotelId = @HotelId,
                        OtaChannelId = @OtaChannelId,
                        ExternalHotelCode = @ExternalHotelCode,
                        Environment = @Environment,
                        ConnectionName = @ConnectionName,
                        CredentialReference = @CredentialReference,
                        WebhookSecretReference = @WebhookSecretReference,
                        CertificateReference = @CertificateReference,
                        AutoConfirmOtaBookings = @AutoConfirmOtaBookings,
                        AutoApplyOtaModifications = @AutoApplyOtaModifications,
                        AutoCancelOnOtaCancellation = @AutoCancelOnOtaCancellation,
                        IsAriSyncEnabled = @IsAriSyncEnabled,
                        IsReservationImportEnabled = @IsReservationImportEnabled,
                        AutoSyncAvailability = @AutoSyncAvailability,
                        AutoSyncRates = @AutoSyncRates,
                        AutoSyncRestrictions = @AutoSyncRestrictions,
                        AriSyncDelaySeconds = @AriSyncDelaySeconds,
                        AriSyncHorizonDays = @AriSyncHorizonDays,
                        FullRefreshSchedule = @FullRefreshSchedule,
                        AriRetryMaxAttempts = @AriRetryMaxAttempts,
                        RateSyncMode = @RateSyncMode,
                        RestrictionSyncMode = @RestrictionSyncMode,
                        SkipSourceOtaAfterOtaBookingImport = @SkipSourceOtaAfterOtaBookingImport,
                        AutoApplyLowRiskModifications = @AutoApplyLowRiskModifications,
                        AutoApplyMediumRiskModifications = @AutoApplyMediumRiskModifications,
                        AutoApplyHighRiskModifications = @AutoApplyHighRiskModifications,
                        ModificationPriceToleranceAmount = @ModificationPriceToleranceAmount,
                        ModificationPriceTolerancePercentage = @ModificationPriceTolerancePercentage,
                        RequireApprovalForDateChange = @RequireApprovalForDateChange,
                        RequireApprovalForRoomTypeChange = @RequireApprovalForRoomTypeChange,
                        RequireApprovalForPriceChange = @RequireApprovalForPriceChange,
                        RequireApprovalForCheckedInBooking = @RequireApprovalForCheckedInBooking,
                        RetryMaxAttempts = @RetryMaxAttempts,
                        Status = @Status,
                        ModifiedBy = @ActorId,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE OtaConnectionId = @OtaConnectionId;
                    """,
                    new
                    {
                        OtaConnectionId = id,
                        command.HotelId,
                        command.OtaChannelId,
                        command.ExternalHotelCode,
                        command.Environment,
                        command.ConnectionName,
                        command.CredentialReference,
                        command.WebhookSecretReference,
                        command.CertificateReference,
                        command.AutoConfirmOtaBookings,
                        command.AutoApplyOtaModifications,
                        command.AutoCancelOnOtaCancellation,
                        command.IsAriSyncEnabled,
                        command.IsReservationImportEnabled,
                        command.AutoSyncAvailability,
                        command.AutoSyncRates,
                        command.AutoSyncRestrictions,
                        command.AriSyncDelaySeconds,
                        command.AriSyncHorizonDays,
                        command.FullRefreshSchedule,
                        command.AriRetryMaxAttempts,
                        command.RateSyncMode,
                        command.RestrictionSyncMode,
                        command.SkipSourceOtaAfterOtaBookingImport,
                        command.AutoApplyLowRiskModifications,
                        command.AutoApplyMediumRiskModifications,
                        command.AutoApplyHighRiskModifications,
                        command.ModificationPriceToleranceAmount,
                        command.ModificationPriceTolerancePercentage,
                        command.RequireApprovalForDateChange,
                        command.RequireApprovalForRoomTypeChange,
                        command.RequireApprovalForPriceChange,
                        command.RequireApprovalForCheckedInBooking,
                        command.RetryMaxAttempts,
                        command.Status,
                        command.ActorId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }
            else
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.OtaHotelConnections
                        (OtaConnectionId, HotelId, OtaChannelId, ExternalHotelCode, Environment, ConnectionName,
                         CredentialReference, WebhookSecretReference, CertificateReference, AutoConfirmOtaBookings,
                         AutoApplyOtaModifications, AutoCancelOnOtaCancellation, IsAriSyncEnabled,
                         IsReservationImportEnabled, AutoSyncAvailability, AutoSyncRates, AutoSyncRestrictions,
                         AriSyncDelaySeconds, AriSyncHorizonDays, FullRefreshSchedule, AriRetryMaxAttempts,
                         RateSyncMode, RestrictionSyncMode, SkipSourceOtaAfterOtaBookingImport,
                         AutoApplyLowRiskModifications, AutoApplyMediumRiskModifications, AutoApplyHighRiskModifications,
                         ModificationPriceToleranceAmount, ModificationPriceTolerancePercentage,
                         RequireApprovalForDateChange, RequireApprovalForRoomTypeChange, RequireApprovalForPriceChange,
                         RequireApprovalForCheckedInBooking,
                         RetryMaxAttempts, Status, CreatedBy)
                    VALUES
                        (@OtaConnectionId, @HotelId, @OtaChannelId, @ExternalHotelCode, @Environment, @ConnectionName,
                         @CredentialReference, @WebhookSecretReference, @CertificateReference, @AutoConfirmOtaBookings,
                         @AutoApplyOtaModifications, @AutoCancelOnOtaCancellation, @IsAriSyncEnabled,
                         @IsReservationImportEnabled, @AutoSyncAvailability, @AutoSyncRates, @AutoSyncRestrictions,
                         @AriSyncDelaySeconds, @AriSyncHorizonDays, @FullRefreshSchedule, @AriRetryMaxAttempts,
                         @RateSyncMode, @RestrictionSyncMode, @SkipSourceOtaAfterOtaBookingImport,
                         @AutoApplyLowRiskModifications, @AutoApplyMediumRiskModifications, @AutoApplyHighRiskModifications,
                         @ModificationPriceToleranceAmount, @ModificationPriceTolerancePercentage,
                         @RequireApprovalForDateChange, @RequireApprovalForRoomTypeChange, @RequireApprovalForPriceChange,
                         @RequireApprovalForCheckedInBooking,
                         @RetryMaxAttempts, @Status, @ActorId);
                    """,
                    new
                    {
                        OtaConnectionId = id,
                        command.HotelId,
                        command.OtaChannelId,
                        command.ExternalHotelCode,
                        command.Environment,
                        command.ConnectionName,
                        command.CredentialReference,
                        command.WebhookSecretReference,
                        command.CertificateReference,
                        command.AutoConfirmOtaBookings,
                        command.AutoApplyOtaModifications,
                        command.AutoCancelOnOtaCancellation,
                        command.IsAriSyncEnabled,
                        command.IsReservationImportEnabled,
                        command.AutoSyncAvailability,
                        command.AutoSyncRates,
                        command.AutoSyncRestrictions,
                        command.AriSyncDelaySeconds,
                        command.AriSyncHorizonDays,
                        command.FullRefreshSchedule,
                        command.AriRetryMaxAttempts,
                        command.RateSyncMode,
                        command.RestrictionSyncMode,
                        command.SkipSourceOtaAfterOtaBookingImport,
                        command.AutoApplyLowRiskModifications,
                        command.AutoApplyMediumRiskModifications,
                        command.AutoApplyHighRiskModifications,
                        command.ModificationPriceToleranceAmount,
                        command.ModificationPriceTolerancePercentage,
                        command.RequireApprovalForDateChange,
                        command.RequireApprovalForRoomTypeChange,
                        command.RequireApprovalForPriceChange,
                        command.RequireApprovalForCheckedInBooking,
                        command.RetryMaxAttempts,
                        command.Status,
                        command.ActorId
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return await GetConnectionAsync(id, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<AgodaConnectionSettingsRecord?> GetAgodaSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AgodaConnectionSettingsRecord>(new CommandDefinition(
            AgodaSettingsSelect() + " WHERE c.OtaConnectionId = @ConnectionId AND ch.ChannelCode = 'AGODA';",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<AgodaConnectionSettingsRecord?> SaveAgodaSettingsAsync(SaveAgodaConnectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE c
            SET ExternalHotelCode = @ExternalHotelCode,
                ProviderMode = @ProviderMode,
                AgodaApiVersion = @AgodaApiVersion,
                ApiBaseUrl = @ApiBaseUrl,
                OAuthClientIdReference = @OAuthClientIdReference,
                OAuthClientSecretReference = @OAuthClientSecretReference,
                AccessTokenCacheKey = @AccessTokenCacheKey,
                WhitelistedIpNotes = @WhitelistedIpNotes,
                AutoSyncAvailability = @AvailabilitySyncEnabled,
                AutoSyncRates = @RateSyncEnabled,
                AutoSyncRestrictions = @RestrictionSyncEnabled,
                IsAriSyncEnabled = CASE WHEN @AvailabilitySyncEnabled = 1 OR @RateSyncEnabled = 1 OR @RestrictionSyncEnabled = 1 THEN 1 ELSE 0 END,
                IsReservationImportEnabled = @BookingImportEnabled,
                AutoConfirmOtaBookings = @AutoConfirmAgodaBookings,
                AutoCancelOnOtaCancellation = @AutoCancelOnAgodaCancellation,
                AutoApplyOtaModifications = @AutoApplyAgodaModifications,
                BookingPollingIntervalMinutes = @BookingPollingIntervalMinutes,
                MaxRequestsPerHour = @MaxRequestsPerHour,
                MaxRequestsPerDay = @MaxRequestsPerDay,
                AriBatchSizeLimitBytes = @AriBatchSizeLimitBytes,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            WHERE c.OtaConnectionId = @OtaConnectionId
              AND ch.ChannelCode = 'AGODA'
              AND (@ExpectedRowVersion IS NULL OR c.RowVersion = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));

        return updated == 0 ? null : await GetAgodaSettingsAsync(command.OtaConnectionId, cancellationToken);
    }

    public async Task<ExpediaConnectionSettingsRecord?> GetExpediaSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<ExpediaConnectionSettingsRecord>(new CommandDefinition(
            ExpediaSettingsSelect() + " WHERE c.OtaConnectionId = @ConnectionId AND ch.ChannelCode = 'EXPEDIA';",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<ExpediaConnectionSettingsRecord?> SaveExpediaSettingsAsync(SaveExpediaConnectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE c
            SET ExternalHotelCode = @ExternalHotelCode,
                ProviderMode = @ProviderMode,
                ExpediaReservationManagementMode = @ReservationManagementMode,
                ApiBaseUrl = @ApiBaseUrl,
                CredentialReference = @CredentialReference,
                WebhookSecretReference = @WebhookSecretReference,
                ExpediaProductApiEnabled = @ProductApiEnabled,
                AutoSyncAvailability = @AvailabilitySyncEnabled,
                AutoSyncRates = @RateSyncEnabled,
                AutoSyncRestrictions = @RestrictionSyncEnabled,
                IsAriSyncEnabled = CASE WHEN @AvailabilitySyncEnabled = 1 OR @RateSyncEnabled = 1 OR @RestrictionSyncEnabled = 1 THEN 1 ELSE 0 END,
                IsReservationImportEnabled = @BookingImportEnabled,
                AutoConfirmOtaBookings = @AutoConfirmExpediaBookings,
                AutoCancelOnOtaCancellation = @AutoCancelOnExpediaCancellation,
                AutoApplyOtaModifications = @AutoApplyExpediaModifications,
                RateSyncMode = @RateTransmissionType,
                BookingPollingIntervalMinutes = @BookingPollingIntervalMinutes,
                MaxRequestsPerHour = @MaxRequestsPerHour,
                MaxRequestsPerDay = @MaxRequestsPerDay,
                AriBatchSizeLimitBytes = @AriBatchSizeLimitBytes,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            WHERE c.OtaConnectionId = @OtaConnectionId
              AND ch.ChannelCode = 'EXPEDIA'
              AND (@ExpectedRowVersion IS NULL OR c.RowVersion = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));

        return updated == 0 ? null : await GetExpediaSettingsAsync(command.OtaConnectionId, cancellationToken);
    }

    public async Task<OtaProviderTokenCacheRecord?> GetProviderTokenCacheAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaProviderTokenCacheRecord>(new CommandDefinition(
            """
            SELECT OtaProviderTokenCacheId, OtaConnectionId, OtaChannelId, TokenType,
                   AccessTokenEncrypted, ExpiresOnUtc, LastRefreshedOnUtc, RefreshStatus, LastError
            FROM dbo.OtaProviderTokenCaches
            WHERE OtaConnectionId = @ConnectionId;
            """,
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaProviderTokenCacheRecord> SaveProviderTokenCacheAsync(SaveOtaProviderTokenCacheCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var existingId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                "SELECT OtaProviderTokenCacheId FROM dbo.OtaProviderTokenCaches WHERE OtaConnectionId = @OtaConnectionId;",
                command,
                transaction,
                cancellationToken: cancellationToken));

            var id = existingId.GetValueOrDefault(Guid.NewGuid());
            if (existingId.HasValue)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.OtaProviderTokenCaches
                    SET OtaChannelId = @OtaChannelId,
                        TokenType = @TokenType,
                        AccessTokenEncrypted = @AccessTokenEncrypted,
                        ExpiresOnUtc = @ExpiresOnUtc,
                        LastRefreshedOnUtc = SYSUTCDATETIME(),
                        RefreshStatus = @RefreshStatus,
                        LastError = @LastError,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE OtaProviderTokenCacheId = @Id;
                    """,
                    new
                    {
                        Id = id,
                        command.OtaChannelId,
                        command.TokenType,
                        command.AccessTokenEncrypted,
                        command.ExpiresOnUtc,
                        command.RefreshStatus,
                        command.LastError
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }
            else
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.OtaProviderTokenCaches
                        (OtaProviderTokenCacheId, OtaConnectionId, OtaChannelId, TokenType,
                         AccessTokenEncrypted, ExpiresOnUtc, LastRefreshedOnUtc, RefreshStatus, LastError)
                    VALUES
                        (@Id, @OtaConnectionId, @OtaChannelId, @TokenType,
                         @AccessTokenEncrypted, @ExpiresOnUtc, SYSUTCDATETIME(), @RefreshStatus, @LastError);
                    """,
                    new
                    {
                        Id = id,
                        command.OtaConnectionId,
                        command.OtaChannelId,
                        command.TokenType,
                        command.AccessTokenEncrypted,
                        command.ExpiresOnUtc,
                        command.RefreshStatus,
                        command.LastError
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.OtaHotelConnections
                SET AccessTokenExpiresOnUtc = @ExpiresOnUtc,
                    AccessTokenCacheKey = COALESCE(NULLIF(AccessTokenCacheKey, ''), CONVERT(nvarchar(50), @OtaConnectionId)),
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE OtaConnectionId = @OtaConnectionId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return (await GetProviderTokenCacheAsync(command.OtaConnectionId, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PagedResult<AgodaHealthSummaryRecord>> ListAgodaHealthAsync(AgodaHealthQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = new StringBuilder("WHERE ch.ChannelCode = 'AGODA'");
        if (query.HotelId.HasValue) { where.Append(" AND c.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.Status)) { where.Append(" AND c.Status = @Status"); parameters.Add("Status", query.Status.Trim()); }

        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var sql =
            """
            SELECT c.OtaConnectionId, c.HotelId, CAST(NULL AS nvarchar(200)) AS HotelName,
                   c.Status AS ConnectionStatus,
                   COALESCE(NULLIF(c.ProviderMode, ''), 'YCS') AS ProviderMode,
                   CASE
                       WHEN t.OtaProviderTokenCacheId IS NULL THEN 'Missing'
                       WHEN t.RefreshStatus <> 'Active' THEN t.RefreshStatus
                       WHEN t.ExpiresOnUtc <= SYSUTCDATETIME() THEN 'Expired'
                       WHEN t.ExpiresOnUtc <= DATEADD(minute, 15, SYSUTCDATETIME()) THEN 'ExpiringSoon'
                       ELSE 'Active'
                   END AS TokenStatus,
                   t.ExpiresOnUtc AS TokenExpiresOnUtc,
                   CASE
                       WHEN c.Environment = 'Production' AND NULLIF(c.WhitelistedIpNotes, '') IS NULL THEN 'Missing'
                       WHEN NULLIF(c.WhitelistedIpNotes, '') IS NULL THEN 'NotRequired'
                       ELSE 'Configured'
                   END AS IpWhitelistStatus,
                   c.LastSuccessfulSyncOnUtc AS LastAriSyncOnUtc,
                   c.LastSuccessfulImportOnUtc AS LastBookingPollOnUtc,
                   (SELECT COUNT(1) FROM dbo.OtaSyncQueue q WHERE q.OtaConnectionId = c.OtaConnectionId AND q.QueueStatus IN ('Pending','Processing')) AS PendingSyncCount,
                   (SELECT COUNT(1) FROM dbo.OtaSyncQueue q WHERE q.OtaConnectionId = c.OtaConnectionId AND q.QueueStatus = 'Failed') AS FailedSyncCount,
                   (SELECT COUNT(1) FROM dbo.OtaReservationImports i WHERE i.OtaConnectionId = c.OtaConnectionId AND CONVERT(date, i.CreatedOnUtc) = CONVERT(date, SYSUTCDATETIME()) AND i.ImportStatus = 'Processed') AS BookingsImportedToday,
                   (SELECT COUNT(1) FROM dbo.OtaNeedsReviewItems n WHERE n.OtaConnectionId = c.OtaConnectionId AND n.ReviewStatus IN ('Open','InProgress')) AS NeedsReviewCount
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            LEFT JOIN dbo.OtaProviderTokenCaches t ON t.OtaConnectionId = c.OtaConnectionId
            """ + $" {where} ORDER BY c.ModifiedOnUtc DESC, c.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        var rows = (await connection.QueryAsync<AgodaHealthSummaryRecord>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            """ + $" {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<AgodaHealthSummaryRecord> { Items = rows, TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<PagedResult<ExpediaHealthSummaryRecord>> ListExpediaHealthAsync(ExpediaHealthQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = new StringBuilder("WHERE ch.ChannelCode = 'EXPEDIA'");
        if (query.HotelId.HasValue) { where.Append(" AND c.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.Status)) { where.Append(" AND c.Status = @Status"); parameters.Add("Status", query.Status.Trim()); }

        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var sql =
            """
            SELECT c.OtaConnectionId, c.HotelId, CAST(NULL AS nvarchar(200)) AS HotelName,
                   c.Status AS ConnectionStatus,
                   COALESCE(NULLIF(c.ProviderMode, ''), 'EXPEDIA_CONNECT') AS ProviderMode,
                   COALESCE(NULLIF(c.ExpediaReservationManagementMode, ''), 'BookingNotification') AS ReservationManagementMode,
                   CASE WHEN NULLIF(c.CredentialReference, '') IS NULL THEN 'Missing'
                        WHEN c.Environment = 'Production' AND NULLIF(c.ApiBaseUrl, '') IS NULL THEN 'EndpointMissing'
                        ELSE 'Configured' END AS CredentialStatus,
                   CASE WHEN EXISTS (SELECT 1 FROM dbo.OtaRoomTypeMappings rm WHERE rm.OtaConnectionId = c.OtaConnectionId AND rm.IsActive = 1)
                          AND EXISTS (SELECT 1 FROM dbo.OtaRatePlanMappings rpm WHERE rpm.OtaConnectionId = c.OtaConnectionId AND rpm.IsActive = 1)
                        THEN 'Complete' ELSE 'Missing' END AS MappingStatus,
                   c.LastSuccessfulSyncOnUtc AS LastAriSyncOnUtc,
                   c.LastSuccessfulImportOnUtc AS LastReservationPullOnUtc,
                   (SELECT COUNT(1) FROM dbo.OtaSyncQueue q WHERE q.OtaConnectionId = c.OtaConnectionId AND q.QueueStatus IN ('Pending','Processing')) AS PendingSyncCount,
                   (SELECT COUNT(1) FROM dbo.OtaSyncQueue q WHERE q.OtaConnectionId = c.OtaConnectionId AND q.QueueStatus = 'Failed') AS FailedSyncCount,
                   (SELECT COUNT(1) FROM dbo.OtaReservationImports i WHERE i.OtaConnectionId = c.OtaConnectionId AND CONVERT(date, i.CreatedOnUtc) = CONVERT(date, SYSUTCDATETIME()) AND i.ImportStatus = 'Processed') AS ReservationsImportedToday,
                   (SELECT COUNT(1) FROM dbo.OtaReservationImports i WHERE i.OtaConnectionId = c.OtaConnectionId AND i.ProviderConfirmationStatus = 'Failed') AS ConfirmationFailureCount,
                   (SELECT COUNT(1) FROM dbo.OtaNeedsReviewItems n WHERE n.OtaConnectionId = c.OtaConnectionId AND n.ReviewStatus IN ('Open','InProgress')) AS NeedsReviewCount
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            """ + $" {where} ORDER BY c.ModifiedOnUtc DESC, c.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        var rows = (await connection.QueryAsync<ExpediaHealthSummaryRecord>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            """ + $" {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<ExpediaHealthSummaryRecord> { Items = rows, TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<IReadOnlyList<OtaBookingBrandRecord>> ListBookingBrandsAsync(int? otaChannelId = null, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var where = otaChannelId.HasValue ? "WHERE OtaChannelId = @OtaChannelId" : string.Empty;
        var rows = await connection.QueryAsync<OtaBookingBrandRecord>(new CommandDefinition(
            $"""
            SELECT OtaBookingBrandId, OtaChannelId, BrandCode, BrandName, Status
            FROM dbo.OtaBookingBrands
            {where}
            ORDER BY BrandName;
            """,
            new { OtaChannelId = otaChannelId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<GoMmtConnectionSettingsRecord?> GetGoMmtSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<GoMmtConnectionSettingsRecord>(new CommandDefinition(
            GoMmtSettingsSelect() + " WHERE c.OtaConnectionId = @ConnectionId AND ch.ChannelCode = 'GO_MMT';",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<GoMmtConnectionSettingsRecord?> SaveGoMmtSettingsAsync(SaveGoMmtConnectionSettingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE c
            SET ExternalHotelCode = @ExternalHotelCode,
                ProviderMode = @ProviderMode,
                ApiBaseUrl = @ApiBaseUrl,
                CredentialReference = @AccessTokenReference,
                WebhookSecretReference = @WebhookSecretReference,
                GoMmtBrandMappingMode = @BrandMappingMode,
                GoMmtExternalHotelName = @ExternalHotelName,
                GoMmtApprovedApiContractVersion = @ApprovedApiContractVersion,
                GoMmtEnableMakeMyTrip = @EnableMakeMyTrip,
                GoMmtEnableGoibibo = @EnableGoibibo,
                AutoSyncAvailability = @PushAvailabilityEnabled,
                AutoSyncRates = @PushRatesEnabled,
                AutoSyncRestrictions = @PushRestrictionsEnabled,
                IsAriSyncEnabled = CASE WHEN @PushAvailabilityEnabled = 1 OR @PushRatesEnabled = 1 OR @PushRestrictionsEnabled = 1 THEN 1 ELSE 0 END,
                IsReservationImportEnabled = CASE WHEN @BookingImportEnabled = 1 OR @CancellationImportEnabled = 1 OR @ModificationImportEnabled = 1 THEN 1 ELSE 0 END,
                AutoCancelOnOtaCancellation = @AutoCancelOnOtaCancellation,
                AutoApplyOtaModifications = @AutoApplyOtaModifications,
                BookingPollingIntervalMinutes = @BookingPollingIntervalMinutes,
                AriBatchSizeLimitBytes = @AriBatchSizeLimitBytes,
                GoMmtPaymentStatusImportEnabled = @PaymentStatusImportEnabled,
                GoMmtSettlementImportEnabled = @SettlementImportEnabled,
                GoMmtGstInvoiceUploadEnabled = @GstInvoiceUploadEnabled,
                GoMmtManualGstTrackingEnabled = @ManualGstTrackingEnabled,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            WHERE c.OtaConnectionId = @OtaConnectionId
              AND ch.ChannelCode = 'GO_MMT'
              AND (@ExpectedRowVersion IS NULL OR c.RowVersion = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));

        return updated == 0 ? null : await GetGoMmtSettingsAsync(command.OtaConnectionId, cancellationToken);
    }

    public async Task<IReadOnlyList<GoMmtProductCandidateRecord>> ListGoMmtProductCandidatesAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<GoMmtProductCandidateRecord>(new CommandDefinition(
            """
            SELECT 'Room' AS CandidateType,
                   r.ExternalRoomTypeCode, r.ExternalRoomTypeName,
                   CAST(NULL AS nvarchar(100)) AS ExternalRatePlanCode,
                   CAST(NULL AS nvarchar(200)) AS ExternalRatePlanName,
                   CAST(NULL AS nvarchar(100)) AS ExternalPackageCode,
                   CAST(NULL AS nvarchar(200)) AS ExternalPackageName,
                   CAST(NULL AS nvarchar(100)) AS ExternalMealPlanCode,
                   CAST(NULL AS nvarchar(100)) AS ExternalInclusionCode,
                   CAST(0 AS bit) AS IsLinkedRate,
                   r.IsActive,
                   r.RoomTypeId AS SuggestedRoomTypeId,
                   CAST(NULL AS uniqueidentifier) AS SuggestedRatePlanId
            FROM dbo.OtaRoomTypeMappings r
            WHERE r.OtaConnectionId = @ConnectionId
            UNION ALL
            SELECT CASE WHEN NULLIF(p.ExternalPackageCode, '') IS NULL THEN 'RatePlan' ELSE 'Package' END AS CandidateType,
                   p.ExternalRoomTypeCode, CAST(NULL AS nvarchar(200)) AS ExternalRoomTypeName,
                   p.ExternalRatePlanCode, p.ExternalRatePlanName,
                   p.ExternalPackageCode, p.ExternalPackageName,
                   p.ExternalMealPlanCode, p.ExternalInclusionCode,
                   p.IsLinkedRate,
                   p.IsActive,
                   CAST(NULL AS uniqueidentifier) AS SuggestedRoomTypeId,
                   p.RatePlanId AS SuggestedRatePlanId
            FROM dbo.OtaRatePlanMappings p
            WHERE p.OtaConnectionId = @ConnectionId
            ORDER BY CandidateType, ExternalRoomTypeCode, ExternalRatePlanCode, ExternalPackageCode;
            """,
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task RecordAgodaBookingPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaHotelConnections
            SET LastSuccessfulImportOnUtc = @PulledOnUtc,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaConnectionId = @ConnectionId;
            """,
            new { ConnectionId = connectionId, PulledOnUtc = pulledOnUtc, ActorId = actorId },
            cancellationToken: cancellationToken));
    }

    public async Task RecordExpediaReservationPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaHotelConnections
            SET LastSuccessfulImportOnUtc = @PulledOnUtc,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaConnectionId = @ConnectionId;
            """,
            new { ConnectionId = connectionId, PulledOnUtc = pulledOnUtc, ActorId = actorId },
            cancellationToken: cancellationToken));
    }

    public async Task RecordGoMmtBookingPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaHotelConnections
            SET LastSuccessfulImportOnUtc = @PulledOnUtc,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaConnectionId = @ConnectionId;
            """,
            new { ConnectionId = connectionId, PulledOnUtc = pulledOnUtc, ActorId = actorId },
            cancellationToken: cancellationToken));
    }

    public async Task RecordGoMmtPaymentPullCheckpointAsync(Guid connectionId, DateTime pulledOnUtc, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaHotelConnections
            SET GoMmtLastPaymentStatusPullOnUtc = @PulledOnUtc,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaConnectionId = @ConnectionId;
            """,
            new { ConnectionId = connectionId, PulledOnUtc = pulledOnUtc, ActorId = actorId },
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<GoMmtHealthSummaryRecord>> ListGoMmtHealthAsync(GoMmtHealthQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = new StringBuilder("WHERE ch.ChannelCode = 'GO_MMT'");
        if (query.HotelId.HasValue) { where.Append(" AND c.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.Status)) { where.Append(" AND c.Status = @Status"); parameters.Add("Status", query.Status.Trim()); }

        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var sql =
            """
            SELECT c.OtaConnectionId, c.HotelId, CAST(NULL AS nvarchar(200)) AS HotelName,
                   c.Status AS ConnectionStatus,
                   COALESCE(c.GoMmtEnableMakeMyTrip, 1) AS MakeMyTripEnabled,
                   COALESCE(c.GoMmtEnableGoibibo, 1) AS GoibiboEnabled,
                   (SELECT COUNT(1) FROM dbo.OtaSyncQueue q WHERE q.OtaConnectionId = c.OtaConnectionId AND q.QueueStatus IN ('Pending','Processing')) AS AriPending,
                   (SELECT COUNT(1) FROM dbo.OtaSyncQueue q WHERE q.OtaConnectionId = c.OtaConnectionId AND q.QueueStatus = 'Failed') AS AriFailed,
                   (SELECT COUNT(1) FROM dbo.OtaReservationImports i WHERE i.OtaConnectionId = c.OtaConnectionId AND CONVERT(date, i.CreatedOnUtc) = CONVERT(date, SYSUTCDATETIME())) AS BookingsToday,
                   (SELECT COUNT(1) FROM dbo.OtaReservationImports i INNER JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = i.OtaBookingBrandId WHERE i.OtaConnectionId = c.OtaConnectionId AND b.BrandCode = 'MAKEMYTRIP' AND CONVERT(date, i.CreatedOnUtc) = CONVERT(date, SYSUTCDATETIME())) AS MakeMyTripBookingsToday,
                   (SELECT COUNT(1) FROM dbo.OtaReservationImports i INNER JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = i.OtaBookingBrandId WHERE i.OtaConnectionId = c.OtaConnectionId AND b.BrandCode = 'GOIBIBO' AND CONVERT(date, i.CreatedOnUtc) = CONVERT(date, SYSUTCDATETIME())) AS GoibiboBookingsToday,
                   COALESCE((SELECT SUM(COALESCE(s.NetSettlementAmount, s.GrossAmount, 0)) FROM dbo.OtaSettlementRecords s WHERE s.OtaConnectionId = c.OtaConnectionId AND s.SettlementStatus IN ('Pending','Failed','PartiallyProcessed','Disputed')), 0) AS PaymentPendingAmount,
                   (SELECT COUNT(1) FROM dbo.OtaInvoiceUploadRecords inv WHERE inv.OtaConnectionId = c.OtaConnectionId AND inv.UploadStatus IN ('Pending','Failed','Rejected')) AS GstInvoicePending,
                   (SELECT COUNT(1) FROM dbo.OtaNeedsReviewItems n WHERE n.OtaConnectionId = c.OtaConnectionId AND n.ReviewStatus IN ('Open','InProgress')) AS NeedsReview,
                   (SELECT MAX(v) FROM (VALUES (c.LastSuccessfulSyncOnUtc), (c.LastSuccessfulImportOnUtc), (c.GoMmtLastPaymentStatusPullOnUtc), (c.GoMmtLastInvoiceUploadOnUtc)) AS successes(v)) AS LastSuccessOnUtc,
                   (SELECT MAX(e.CreatedOnUtc) FROM dbo.OtaErrorLogs e WHERE e.OtaConnectionId = c.OtaConnectionId AND e.IsResolved = 0) AS LastFailureOnUtc,
                   (SELECT TOP 1 e.ErrorCode FROM dbo.OtaErrorLogs e WHERE e.OtaConnectionId = c.OtaConnectionId AND e.IsResolved = 0 ORDER BY e.CreatedOnUtc DESC) AS LatestErrorCode
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            """ + $" {where} ORDER BY c.ModifiedOnUtc DESC, c.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        var rows = (await connection.QueryAsync<GoMmtHealthSummaryRecord>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
            """ + $" {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<GoMmtHealthSummaryRecord> { Items = rows, TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<PagedResult<GoMmtSettlementRecord>> ListGoMmtSettlementsAsync(GoMmtSettlementQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildGoMmtSettlementWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<GoMmtSettlementRecord>(new CommandDefinition(
            GoMmtSettlementSelect() + $" {where} ORDER BY s.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaSettlementRecords s
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = s.OtaChannelId
            LEFT JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = s.OtaBookingBrandId
            """ + $" {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<GoMmtSettlementRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<GoMmtSettlementRecord?> ReconcileGoMmtSettlementAsync(ReconcileGoMmtSettlementCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var status = command.Action.Equals("Dispute", StringComparison.OrdinalIgnoreCase) ? "Disputed" : "Reconciled";
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSettlementRecords
            SET SettlementStatus = @Status,
                NetSettlementAmount = COALESCE(@SettledAmount, NetSettlementAmount),
                BankReferenceNumber = COALESCE(@BankReferenceNumber, BankReferenceNumber),
                SettlementDate = COALESCE(@SettlementDate, SettlementDate),
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaSettlementRecordId = @OtaSettlementRecordId
              AND (@ExpectedRowVersion IS NULL OR RowVersion = @ExpectedRowVersion);
            """,
            new
            {
                command.OtaSettlementRecordId,
                Status = status,
                command.SettledAmount,
                command.BankReferenceNumber,
                command.SettlementDate,
                command.ExpectedRowVersion
            },
            cancellationToken: cancellationToken));

        if (updated == 0) return null;
        return await GetGoMmtSettlementAsync(connection, command.OtaSettlementRecordId, cancellationToken);
    }

    public async Task<GoMmtSettlementRecord> UpsertGoMmtSettlementAsync(UpsertGoMmtSettlementCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var id = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                """
                SELECT OtaSettlementRecordId
                FROM dbo.OtaSettlementRecords
                WHERE OtaConnectionId = @OtaConnectionId AND ExternalReservationId = @ExternalReservationId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken)) ?? Guid.NewGuid();

            var affected = await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.OtaSettlementRecords
                SET OtaBookingBrandId = @OtaBookingBrandId,
                    BookingId = @BookingId,
                    PaymentCollectType = @PaymentCollectType,
                    GrossAmount = @GrossAmount,
                    CommissionAmount = @CommissionAmount,
                    TdsAmount = @TdsAmount,
                    GstOnCommissionAmount = @GstOnCommissionAmount,
                    NetSettlementAmount = @NetSettlementAmount,
                    SettlementStatus = @SettlementStatus,
                    BankReferenceNumber = @BankReferenceNumber,
                    SettlementDate = @SettlementDate,
                    RawSettlementJson = @RawSettlementJson,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE OtaSettlementRecordId = @Id;
                """,
                new { Id = id, command.OtaBookingBrandId, command.BookingId, command.PaymentCollectType, command.GrossAmount, command.CommissionAmount, command.TdsAmount, command.GstOnCommissionAmount, command.NetSettlementAmount, command.SettlementStatus, command.BankReferenceNumber, command.SettlementDate, command.RawSettlementJson },
                transaction,
                cancellationToken: cancellationToken));

            if (affected == 0)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.OtaSettlementRecords
                        (OtaSettlementRecordId, HotelId, OtaConnectionId, OtaChannelId, OtaBookingBrandId,
                         BookingId, ExternalReservationId, PaymentCollectType, GrossAmount, CommissionAmount,
                         TdsAmount, GstOnCommissionAmount, NetSettlementAmount, SettlementStatus,
                         BankReferenceNumber, SettlementDate, RawSettlementJson)
                    VALUES
                        (@Id, @HotelId, @OtaConnectionId, @OtaChannelId, @OtaBookingBrandId,
                         @BookingId, @ExternalReservationId, @PaymentCollectType, @GrossAmount, @CommissionAmount,
                         @TdsAmount, @GstOnCommissionAmount, @NetSettlementAmount, @SettlementStatus,
                         @BankReferenceNumber, @SettlementDate, @RawSettlementJson);
                    """,
                    new { Id = id, command.HotelId, command.OtaConnectionId, command.OtaChannelId, command.OtaBookingBrandId, command.BookingId, command.ExternalReservationId, command.PaymentCollectType, command.GrossAmount, command.CommissionAmount, command.TdsAmount, command.GstOnCommissionAmount, command.NetSettlementAmount, command.SettlementStatus, command.BankReferenceNumber, command.SettlementDate, command.RawSettlementJson },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return (await GetGoMmtSettlementAsync(connection, id, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PagedResult<GoMmtInvoiceUploadRecord>> ListGoMmtInvoiceUploadsAsync(GoMmtInvoiceUploadQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildGoMmtInvoiceWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<GoMmtInvoiceUploadRecord>(new CommandDefinition(
            GoMmtInvoiceUploadSelect() + $" {where} ORDER BY i.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaInvoiceUploadRecords i
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = i.OtaChannelId
            LEFT JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = i.OtaBookingBrandId
            """ + $" {where};",
            parameters,
            cancellationToken: cancellationToken));

        return new PagedResult<GoMmtInvoiceUploadRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<GoMmtInvoiceUploadRecord?> SaveGoMmtInvoiceUploadStatusAsync(SaveGoMmtInvoiceUploadStatusCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaInvoiceUploadRecords
            SET UploadStatus = @UploadStatus,
                InvoiceId = COALESCE(@InvoiceId, InvoiceId),
                UploadedOnUtc = CASE WHEN @UploadStatus IN ('Uploaded','Manual','NotRequired') THEN SYSUTCDATETIME() ELSE UploadedOnUtc END,
                UploadedBy = CASE WHEN @UploadStatus IN ('Uploaded','Manual','NotRequired') THEN @ActorId ELSE UploadedBy END,
                ProviderReferenceNumber = COALESCE(@ProviderReferenceNumber, ProviderReferenceNumber),
                ErrorMessage = @ErrorMessage,
                RawRequestJson = COALESCE(@RawRequestJson, RawRequestJson),
                RawResponseJson = COALESCE(@RawResponseJson, RawResponseJson)
            WHERE OtaInvoiceUploadRecordId = @OtaInvoiceUploadRecordId;
            """,
            command,
            cancellationToken: cancellationToken));

        if (updated == 0) return null;
        return await GetGoMmtInvoiceUploadAsync(connection, command.OtaInvoiceUploadRecordId, cancellationToken);
    }

    public async Task<GoMmtInvoiceUploadRecord> UpsertGoMmtInvoiceUploadAsync(UpsertGoMmtInvoiceUploadCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var id = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                """
                SELECT OtaInvoiceUploadRecordId
                FROM dbo.OtaInvoiceUploadRecords
                WHERE BookingId = @BookingId AND ExternalReservationId = @ExternalReservationId;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken)) ?? Guid.NewGuid();

            var affected = await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.OtaInvoiceUploadRecords
                SET OtaBookingBrandId = @OtaBookingBrandId,
                    InvoiceId = COALESCE(@InvoiceId, InvoiceId),
                    UploadStatus = @UploadStatus,
                    ProviderReferenceNumber = @ProviderReferenceNumber,
                    ErrorMessage = @ErrorMessage,
                    RawRequestJson = @RawRequestJson,
                    RawResponseJson = @RawResponseJson
                WHERE OtaInvoiceUploadRecordId = @Id;
                """,
                new { Id = id, command.OtaBookingBrandId, command.InvoiceId, command.UploadStatus, command.ProviderReferenceNumber, command.ErrorMessage, command.RawRequestJson, command.RawResponseJson },
                transaction,
                cancellationToken: cancellationToken));

            if (affected == 0)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.OtaInvoiceUploadRecords
                        (OtaInvoiceUploadRecordId, HotelId, OtaConnectionId, OtaChannelId, OtaBookingBrandId,
                         BookingId, InvoiceId, ExternalReservationId, UploadStatus,
                         ProviderReferenceNumber, ErrorMessage, RawRequestJson, RawResponseJson)
                    VALUES
                        (@Id, @HotelId, @OtaConnectionId, @OtaChannelId, @OtaBookingBrandId,
                         @BookingId, @InvoiceId, @ExternalReservationId, @UploadStatus,
                         @ProviderReferenceNumber, @ErrorMessage, @RawRequestJson, @RawResponseJson);
                    """,
                    new { Id = id, command.HotelId, command.OtaConnectionId, command.OtaChannelId, command.OtaBookingBrandId, command.BookingId, command.InvoiceId, command.ExternalReservationId, command.UploadStatus, command.ProviderReferenceNumber, command.ErrorMessage, command.RawRequestJson, command.RawResponseJson },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return (await GetGoMmtInvoiceUploadAsync(connection, id, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<IReadOnlyList<OtaRoomTypeMappingRecord>> ListRoomTypeMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaRoomTypeMappingRecord>(new CommandDefinition(
            RoomMappingSelect() + " WHERE m.OtaConnectionId = @ConnectionId ORDER BY m.ExternalRoomTypeCode;",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<OtaRatePlanMappingRecord>> ListRatePlanMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaRatePlanMappingRecord>(new CommandDefinition(
            RateMappingSelect() + " WHERE m.OtaConnectionId = @ConnectionId ORDER BY COALESCE(m.ExternalRoomTypeCode, ''), m.ExternalRatePlanCode;",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<OtaRoomTypeMappingRecord>> UpsertRoomTypeMappingsAsync(UpsertOtaRoomTypeMappingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var hotelId = await ConnectionHotelIdAsync(connection, transaction, command.OtaConnectionId, cancellationToken);
            foreach (var mapping in command.Mappings)
            {
                var existingId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                    """
                    SELECT TOP 1 OtaRoomTypeMappingId
                    FROM dbo.OtaRoomTypeMappings
                    WHERE OtaConnectionId = @OtaConnectionId AND ExternalRoomTypeCode = @ExternalRoomTypeCode;
                    """,
                    new { command.OtaConnectionId, mapping.ExternalRoomTypeCode },
                    transaction,
                    cancellationToken: cancellationToken));

                if (existingId.HasValue)
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE dbo.OtaRoomTypeMappings
                        SET HotelId = @HotelId,
                            ExternalRoomTypeName = @ExternalRoomTypeName,
                            ExternalProductCode = @ExternalProductCode,
                            ExternalProductName = @ExternalProductName,
                            RoomTypeId = @RoomTypeId,
                            IsActive = @IsActive,
                            LastVerifiedOnUtc = CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() ELSE LastVerifiedOnUtc END,
                            ModifiedBy = @ActorId,
                            ModifiedOnUtc = SYSUTCDATETIME()
                        WHERE OtaRoomTypeMappingId = @OtaRoomTypeMappingId;
                        """,
                        new
                        {
                            OtaRoomTypeMappingId = existingId.Value,
                            HotelId = hotelId,
                            mapping.ExternalRoomTypeName,
                            mapping.ExternalProductCode,
                            mapping.ExternalProductName,
                            mapping.RoomTypeId,
                            mapping.IsActive,
                            command.ActorId
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }
                else
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        INSERT INTO dbo.OtaRoomTypeMappings
                            (OtaRoomTypeMappingId, OtaConnectionId, HotelId, ExternalRoomTypeCode, ExternalRoomTypeName,
                             ExternalProductCode, ExternalProductName, RoomTypeId, IsActive, LastVerifiedOnUtc, CreatedBy)
                        VALUES
                            (NEWID(), @OtaConnectionId, @HotelId, @ExternalRoomTypeCode, @ExternalRoomTypeName,
                             @ExternalProductCode, @ExternalProductName, @RoomTypeId, @IsActive, CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() ELSE NULL END, @ActorId);
                        """,
                        new
                        {
                            command.OtaConnectionId,
                            HotelId = hotelId,
                            mapping.ExternalRoomTypeCode,
                            mapping.ExternalRoomTypeName,
                            mapping.ExternalProductCode,
                            mapping.ExternalProductName,
                            mapping.RoomTypeId,
                            mapping.IsActive,
                            command.ActorId
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }
            }

            transaction.Commit();
            return await ListRoomTypeMappingsAsync(command.OtaConnectionId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<IReadOnlyList<OtaRatePlanMappingRecord>> UpsertRatePlanMappingsAsync(UpsertOtaRatePlanMappingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var hotelId = await ConnectionHotelIdAsync(connection, transaction, command.OtaConnectionId, cancellationToken);
            foreach (var mapping in command.Mappings)
            {
                var roomMappingId = string.IsNullOrWhiteSpace(mapping.ExternalRoomTypeCode)
                    ? null
                    : await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                        """
                        SELECT TOP 1 OtaRoomTypeMappingId
                        FROM dbo.OtaRoomTypeMappings
                        WHERE OtaConnectionId = @OtaConnectionId AND ExternalRoomTypeCode = @ExternalRoomTypeCode
                        ORDER BY IsActive DESC, CreatedOnUtc DESC;
                        """,
                        new { command.OtaConnectionId, mapping.ExternalRoomTypeCode },
                        transaction,
                        cancellationToken: cancellationToken));

                var existingId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                    """
                    SELECT TOP 1 OtaRatePlanMappingId
                    FROM dbo.OtaRatePlanMappings
                    WHERE OtaConnectionId = @OtaConnectionId
                      AND ISNULL(ExternalRoomTypeCode, '') = ISNULL(@ExternalRoomTypeCode, '')
                      AND ExternalRatePlanCode = @ExternalRatePlanCode;
                    """,
                    new { command.OtaConnectionId, mapping.ExternalRoomTypeCode, mapping.ExternalRatePlanCode },
                    transaction,
                    cancellationToken: cancellationToken));

                if (existingId.HasValue)
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE dbo.OtaRatePlanMappings
                        SET OtaRoomTypeMappingId = @OtaRoomTypeMappingId,
                            HotelId = @HotelId,
                            ExternalRatePlanName = @ExternalRatePlanName,
                            ExternalProductCode = @ExternalProductCode,
                            ExternalProductName = @ExternalProductName,
                            ExternalPackageCode = @ExternalPackageCode,
                            ExternalPackageName = @ExternalPackageName,
                            ExternalMealPlanCode = @ExternalMealPlanCode,
                            ExternalInclusionCode = @ExternalInclusionCode,
                            IsLinkedRate = @IsLinkedRate,
                            LinkedRateRuleJson = @LinkedRateRuleJson,
                            RatePlanId = @RatePlanId,
                            OccupancyCode = @OccupancyCode,
                            PricingMode = @PricingMode,
                            IsActive = @IsActive,
                            LastVerifiedOnUtc = CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() ELSE LastVerifiedOnUtc END,
                            ModifiedBy = @ActorId,
                            ModifiedOnUtc = SYSUTCDATETIME()
                        WHERE OtaRatePlanMappingId = @OtaRatePlanMappingId;
                        """,
                        new
                        {
                            OtaRatePlanMappingId = existingId.Value,
                            OtaRoomTypeMappingId = roomMappingId,
                            HotelId = hotelId,
                            mapping.ExternalRatePlanName,
                            mapping.ExternalProductCode,
                            mapping.ExternalProductName,
                            mapping.ExternalPackageCode,
                            mapping.ExternalPackageName,
                            mapping.ExternalMealPlanCode,
                            mapping.ExternalInclusionCode,
                            mapping.IsLinkedRate,
                            mapping.LinkedRateRuleJson,
                            mapping.RatePlanId,
                            mapping.OccupancyCode,
                            mapping.PricingMode,
                            mapping.IsActive,
                            command.ActorId
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }
                else
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        INSERT INTO dbo.OtaRatePlanMappings
                            (OtaRatePlanMappingId, OtaConnectionId, OtaRoomTypeMappingId, HotelId, ExternalRoomTypeCode,
                             ExternalRatePlanCode, ExternalRatePlanName, ExternalProductCode, ExternalProductName,
                             ExternalPackageCode, ExternalPackageName, ExternalMealPlanCode, ExternalInclusionCode,
                             IsLinkedRate, LinkedRateRuleJson, RatePlanId, OccupancyCode, PricingMode,
                             IsActive, LastVerifiedOnUtc, CreatedBy)
                        VALUES
                            (NEWID(), @OtaConnectionId, @OtaRoomTypeMappingId, @HotelId, @ExternalRoomTypeCode,
                             @ExternalRatePlanCode, @ExternalRatePlanName, @ExternalProductCode, @ExternalProductName,
                             @ExternalPackageCode, @ExternalPackageName, @ExternalMealPlanCode, @ExternalInclusionCode,
                             @IsLinkedRate, @LinkedRateRuleJson, @RatePlanId, @OccupancyCode, @PricingMode,
                             @IsActive, CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() ELSE NULL END, @ActorId);
                        """,
                        new
                        {
                            command.OtaConnectionId,
                            OtaRoomTypeMappingId = roomMappingId,
                            HotelId = hotelId,
                            mapping.ExternalRoomTypeCode,
                            mapping.ExternalRatePlanCode,
                            mapping.ExternalRatePlanName,
                            mapping.ExternalProductCode,
                            mapping.ExternalProductName,
                            mapping.ExternalPackageCode,
                            mapping.ExternalPackageName,
                            mapping.ExternalMealPlanCode,
                            mapping.ExternalInclusionCode,
                            mapping.IsLinkedRate,
                            mapping.LinkedRateRuleJson,
                            mapping.RatePlanId,
                            mapping.OccupancyCode,
                            mapping.PricingMode,
                            mapping.IsActive,
                            command.ActorId
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }
            }

            transaction.Commit();
            return await ListRatePlanMappingsAsync(command.OtaConnectionId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<OtaMappingCompletenessRecord> GetMappingCompletenessAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var row = await connection.QuerySingleAsync<OtaMappingCompletenessRecord>(new CommandDefinition(
            """
            SELECT @ConnectionId AS OtaConnectionId,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.OtaRoomTypeMappings WHERE OtaConnectionId = @ConnectionId AND IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasActiveRoomMappings,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.OtaRatePlanMappings WHERE OtaConnectionId = @ConnectionId AND IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasActiveRateMappings;
            """,
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
        return row;
    }

    public async Task<OtaAriSettingsRecord?> GetAriSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaAriSettingsRecord>(new CommandDefinition(
            AriSettingsSelect() + " WHERE c.OtaConnectionId = @ConnectionId;",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaAriSettingsRecord?> SaveAriSettingsAsync(SaveOtaAriSettingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaHotelConnections
            SET AutoSyncAvailability = @AutoSyncAvailability,
                AutoSyncRates = @AutoSyncRates,
                AutoSyncRestrictions = @AutoSyncRestrictions,
                AriSyncDelaySeconds = @AriSyncDelaySeconds,
                AriSyncHorizonDays = @AriSyncHorizonDays,
                FullRefreshSchedule = @FullRefreshSchedule,
                AriRetryMaxAttempts = @AriRetryMaxAttempts,
                RateSyncMode = @RateSyncMode,
                RestrictionSyncMode = @RestrictionSyncMode,
                SkipSourceOtaAfterOtaBookingImport = @SkipSourceOtaAfterOtaBookingImport,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaConnectionId = @OtaConnectionId;
            """,
            command,
            cancellationToken: cancellationToken));

        return updated == 0 ? null : await GetAriSettingsAsync(command.OtaConnectionId, cancellationToken);
    }

    public async Task<OtaModificationSettingsRecord?> GetModificationSettingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaModificationSettingsRecord>(new CommandDefinition(
            ModificationSettingsSelect() + " WHERE c.OtaConnectionId = @ConnectionId;",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaModificationSettingsRecord?> SaveModificationSettingsAsync(SaveOtaModificationSettingsCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaHotelConnections
            SET AutoApplyLowRiskModifications = @AutoApplyLowRiskModifications,
                AutoApplyMediumRiskModifications = @AutoApplyMediumRiskModifications,
                AutoApplyHighRiskModifications = @AutoApplyHighRiskModifications,
                ModificationPriceToleranceAmount = @ModificationPriceToleranceAmount,
                ModificationPriceTolerancePercentage = @ModificationPriceTolerancePercentage,
                RequireApprovalForDateChange = @RequireApprovalForDateChange,
                RequireApprovalForRoomTypeChange = @RequireApprovalForRoomTypeChange,
                RequireApprovalForPriceChange = @RequireApprovalForPriceChange,
                RequireApprovalForCheckedInBooking = @RequireApprovalForCheckedInBooking,
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaConnectionId = @OtaConnectionId
              AND (@ExpectedRowVersion IS NULL OR RowVersion = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));

        return updated == 0 ? null : await GetModificationSettingsAsync(command.OtaConnectionId, cancellationToken);
    }

    public async Task<OtaSyncQueueRecord> QueueSyncAsync(QueueOtaSyncCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var existing = await connection.QuerySingleOrDefaultAsync<OtaSyncQueueRecord>(new CommandDefinition(
                QueueSelect() + """
                WHERE q.OtaConnectionId = @OtaConnectionId
                  AND q.SyncType = @SyncType
                  AND ISNULL(CONVERT(nvarchar(50), q.RoomTypeId), '') = ISNULL(CONVERT(nvarchar(50), @RoomTypeId), '')
                  AND ISNULL(CONVERT(nvarchar(50), q.RatePlanId), '') = ISNULL(CONVERT(nvarchar(50), @RatePlanId), '')
                  AND ISNULL(q.FromDate, '19000101') = ISNULL(@FromDate, '19000101')
                  AND ISNULL(q.ToDate, '19000101') = ISNULL(@ToDate, '19000101')
                  AND q.PayloadHash = @PayloadHash
                  AND q.QueueStatus IN ('Pending','Processing');
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));
            if (existing is not null)
            {
                transaction.Commit();
                return existing;
            }

            var connectionRecord = await GetConnectionAsync(connection, transaction, command.OtaConnectionId, cancellationToken)
                ?? throw new InvalidOperationException("OTA connection was not found.");
            var id = Guid.NewGuid();
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.OtaSyncQueue
                    (OtaSyncQueueId, OtaConnectionId, HotelId, OtaChannelId, SyncType, RoomTypeId, RatePlanId,
                     FromDate, ToDate, PayloadHash, Priority, QueueStatus, MaxAttempts, RelatedEntityType,
                     RelatedEntityId, EntityType, EntityId, IdempotencyKey, PayloadScope, DebounceUntilUtc,
                     CreatedBy)
                VALUES
                    (@OtaSyncQueueId, @OtaConnectionId, @HotelId, @OtaChannelId, @SyncType, @RoomTypeId, @RatePlanId,
                     @FromDate, @ToDate, @PayloadHash, @Priority, 'Pending', @MaxAttempts, @RelatedEntityType,
                     @RelatedEntityId, @EntityType, @EntityId, @IdempotencyKey, @PayloadScope, @DebounceUntilUtc,
                     @ActorId);
                """,
                new
                {
                    OtaSyncQueueId = id,
                    command.OtaConnectionId,
                    connectionRecord.HotelId,
                    connectionRecord.OtaChannelId,
                    command.SyncType,
                    command.RoomTypeId,
                    command.RatePlanId,
                    command.FromDate,
                    command.ToDate,
                    command.PayloadHash,
                    command.Priority,
                    MaxAttempts = connectionRecord.RetryMaxAttempts,
                    command.RelatedEntityType,
                    command.RelatedEntityId,
                    command.EntityType,
                    command.EntityId,
                    command.IdempotencyKey,
                    command.PayloadScope,
                    command.DebounceUntilUtc,
                    command.ActorId
                },
                transaction,
                cancellationToken: cancellationToken));
            transaction.Commit();
            return (await GetSyncQueueItemAsync(id, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<OtaSyncQueueRecord> QueueAriSyncAsync(QueueOtaAriSyncCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var existing = await connection.QuerySingleOrDefaultAsync<OtaSyncQueueRecord>(new CommandDefinition(
                QueueSelect() + """
                WHERE q.OtaConnectionId = @OtaConnectionId
                  AND q.SyncType = @SyncType
                  AND q.QueueStatus IN ('Pending','Processing')
                  AND (
                        (NULLIF(@IdempotencyKey, '') IS NOT NULL AND q.IdempotencyKey = @IdempotencyKey)
                        OR (
                            NULLIF(@IdempotencyKey, '') IS NULL
                            AND ISNULL(CONVERT(nvarchar(50), q.RoomTypeId), '') = ISNULL(CONVERT(nvarchar(50), @RoomTypeId), '')
                            AND ISNULL(CONVERT(nvarchar(50), q.RatePlanId), '') = ISNULL(CONVERT(nvarchar(50), @RatePlanId), '')
                            AND ISNULL(q.FromDate, '19000101') = ISNULL(@FromDate, '19000101')
                            AND ISNULL(q.ToDate, '19000101') = ISNULL(@ToDate, '19000101')
                            AND ISNULL(q.PayloadScope, '') = ISNULL(@PayloadScope, '')
                        )
                      );
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            if (existing is not null)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.OtaSyncQueue
                    SET FromDate = CASE WHEN @FromDate IS NULL OR FromDate IS NULL OR @FromDate < FromDate THEN @FromDate ELSE FromDate END,
                        ToDate = CASE WHEN @ToDate IS NULL OR ToDate IS NULL OR @ToDate > ToDate THEN @ToDate ELSE ToDate END,
                        PayloadHash = CASE WHEN NULLIF(@PayloadHash, '') IS NULL THEN PayloadHash ELSE @PayloadHash END,
                        Priority = CASE WHEN @Priority < Priority THEN @Priority ELSE Priority END,
                        PayloadScope = COALESCE(@PayloadScope, PayloadScope),
                        DebounceUntilUtc = CASE WHEN @DebounceUntilUtc IS NULL THEN DebounceUntilUtc
                                                WHEN DebounceUntilUtc IS NULL OR @DebounceUntilUtc > DebounceUntilUtc THEN @DebounceUntilUtc
                                                ELSE DebounceUntilUtc END,
                        ScheduledOnUtc = CASE WHEN @DebounceUntilUtc IS NULL THEN ScheduledOnUtc
                                              WHEN @DebounceUntilUtc > ScheduledOnUtc THEN @DebounceUntilUtc
                                              ELSE ScheduledOnUtc END
                    WHERE OtaSyncQueueId = @OtaSyncQueueId;
                    """,
                    new
                    {
                        existing.OtaSyncQueueId,
                        command.FromDate,
                        command.ToDate,
                        command.PayloadHash,
                        command.Priority,
                        command.PayloadScope,
                        command.DebounceUntilUtc
                    },
                    transaction,
                    cancellationToken: cancellationToken));

                transaction.Commit();
                return (await GetSyncQueueItemAsync(existing.OtaSyncQueueId, cancellationToken))!;
            }

            var connectionRecord = await GetConnectionAsync(connection, transaction, command.OtaConnectionId, cancellationToken)
                ?? throw new InvalidOperationException("OTA connection was not found.");
            var id = Guid.NewGuid();
            var scheduledOnUtc = command.DebounceUntilUtc ?? DateTime.UtcNow;
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.OtaSyncQueue
                    (OtaSyncQueueId, OtaConnectionId, HotelId, OtaChannelId, SyncType, RoomTypeId, RatePlanId,
                     FromDate, ToDate, PayloadHash, Priority, QueueStatus, MaxAttempts, ScheduledOnUtc,
                     RelatedEntityType, RelatedEntityId, EntityType, EntityId, IdempotencyKey, PayloadScope,
                     DebounceUntilUtc, CreatedBy)
                VALUES
                    (@OtaSyncQueueId, @OtaConnectionId, @HotelId, @OtaChannelId, @SyncType, @RoomTypeId, @RatePlanId,
                     @FromDate, @ToDate, @PayloadHash, @Priority, 'Pending', @MaxAttempts, @ScheduledOnUtc,
                     @RelatedEntityType, @RelatedEntityId, @EntityType, @EntityId, @IdempotencyKey, @PayloadScope,
                     @DebounceUntilUtc, @ActorId);
                """,
                new
                {
                    OtaSyncQueueId = id,
                    command.OtaConnectionId,
                    connectionRecord.HotelId,
                    connectionRecord.OtaChannelId,
                    command.SyncType,
                    command.RoomTypeId,
                    command.RatePlanId,
                    command.FromDate,
                    command.ToDate,
                    command.PayloadHash,
                    command.Priority,
                    ScheduledOnUtc = scheduledOnUtc,
                    MaxAttempts = connectionRecord.AriRetryMaxAttempts,
                    command.RelatedEntityType,
                    command.RelatedEntityId,
                    command.EntityType,
                    command.EntityId,
                    command.IdempotencyKey,
                    command.PayloadScope,
                    command.DebounceUntilUtc,
                    command.ActorId
                },
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
            return (await GetSyncQueueItemAsync(id, cancellationToken))!;
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<PagedResult<OtaSyncQueueRecord>> ListSyncQueueAsync(OtaSyncQueueQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildSyncQueueWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<OtaSyncQueueRecord>(new CommandDefinition(
            QueueSelect() + $" {where} ORDER BY q.Priority, q.ScheduledOnUtc OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaSyncQueue q", where, parameters, cancellationToken);
        return new PagedResult<OtaSyncQueueRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaSyncQueueRecord?> GetSyncQueueItemAsync(Guid queueId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaSyncQueueRecord>(new CommandDefinition(
            QueueSelect() + " WHERE q.OtaSyncQueueId = @QueueId;",
            new { QueueId = queueId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaSyncQueueRecord>> ClaimDueSyncQueueAsync(ClaimOtaSyncQueueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var claimed = await connection.QueryAsync<OtaSyncQueueRecord>(new CommandDefinition(
            """
            DECLARE @Claimed TABLE (OtaSyncQueueId uniqueidentifier NOT NULL);

            ;WITH due AS
            (
                SELECT TOP (@BatchSize) *
                FROM dbo.OtaSyncQueue WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE QueueStatus = 'Pending' AND ScheduledOnUtc <= @NowUtc
                ORDER BY Priority, ScheduledOnUtc
            )
            UPDATE due
            SET QueueStatus = 'Processing',
                ProcessingStartedOnUtc = @NowUtc,
                AttemptCount = AttemptCount + 1,
                LockedBy = COALESCE(@WorkerId, HOST_NAME()),
                LockExpiresOnUtc = DATEADD(minute, 10, @NowUtc)
            OUTPUT inserted.OtaSyncQueueId INTO @Claimed;

            SELECT q.OtaSyncQueueId, q.OtaConnectionId, q.HotelId, q.OtaChannelId, ch.ChannelCode,
                   q.SyncType, q.RoomTypeId, q.RatePlanId, q.FromDate, q.ToDate, q.PayloadHash,
                   q.Priority, q.QueueStatus, q.AttemptCount, q.MaxAttempts, q.ScheduledOnUtc,
                   q.ProcessingStartedOnUtc, q.CompletedOnUtc, q.LastErrorCode, q.LastErrorMessage,
                   q.RelatedEntityType, q.RelatedEntityId, q.EntityType, q.EntityId, q.IdempotencyKey,
                   q.PayloadScope, q.DebounceUntilUtc, q.LockedBy, q.LockExpiresOnUtc, q.ProviderBatchKey,
                   q.LastProviderCorrelationId, q.CreatedOnUtc
            FROM dbo.OtaSyncQueue q
            INNER JOIN @Claimed c ON c.OtaSyncQueueId = q.OtaSyncQueueId
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = q.OtaChannelId
            ORDER BY q.Priority, q.ScheduledOnUtc;
            """,
            new { BatchSize = Math.Clamp(command.BatchSize, 1, 100), command.NowUtc, WorkerId = Environment.MachineName },
            cancellationToken: cancellationToken));
        return claimed.ToList();
    }

    public async Task<OtaSyncQueueRecord?> RetrySyncQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSyncQueue
            SET QueueStatus = 'Pending',
                ScheduledOnUtc = SYSUTCDATETIME(),
                ProcessingStartedOnUtc = NULL,
                CompletedOnUtc = NULL,
                LastErrorCode = NULL,
                LastErrorMessage = NULL
            WHERE OtaSyncQueueId = @QueueId
              AND QueueStatus IN ('Failed','Skipped','Cancelled');
            """,
            new { QueueId = queueId, ActorId = actorId },
            cancellationToken: cancellationToken));
        return await GetSyncQueueItemAsync(queueId, cancellationToken);
    }

    public async Task<OtaSyncQueueRecord?> CancelSyncQueueItemAsync(Guid queueId, Guid actorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSyncQueue
            SET QueueStatus = 'Cancelled',
                CompletedOnUtc = SYSUTCDATETIME(),
                LockedBy = NULL,
                LockExpiresOnUtc = NULL
            WHERE OtaSyncQueueId = @QueueId
              AND QueueStatus IN ('Pending','Processing');
            """,
            new { QueueId = queueId, ActorId = actorId },
            cancellationToken: cancellationToken));
        return await GetSyncQueueItemAsync(queueId, cancellationToken);
    }

    public async Task CompleteSyncQueueItemAsync(CompleteOtaSyncQueueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSyncQueue
            SET QueueStatus = CASE WHEN @SyncStatus IN ('Success','PartialSuccess') THEN @SyncStatus ELSE 'Skipped' END,
                CompletedOnUtc = SYSUTCDATETIME(),
                LastErrorCode = NULL,
                LastErrorMessage = NULL,
                LockedBy = NULL,
                LockExpiresOnUtc = NULL,
                LastProviderCorrelationId = @ProviderCorrelationId
            WHERE OtaSyncQueueId = @OtaSyncQueueId;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task FailSyncQueueItemAsync(FailOtaSyncQueueCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSyncQueue
            SET QueueStatus = CASE WHEN @Retryable = 1 AND AttemptCount < MaxAttempts THEN 'Pending' ELSE 'Failed' END,
                ScheduledOnUtc = CASE WHEN @Retryable = 1 AND AttemptCount < MaxAttempts THEN DATEADD(minute, AttemptCount * 5, @NowUtc) ELSE ScheduledOnUtc END,
                CompletedOnUtc = CASE WHEN @Retryable = 1 AND AttemptCount < MaxAttempts THEN NULL ELSE @NowUtc END,
                LastErrorCode = @ErrorCode,
                LastErrorMessage = @ErrorMessage,
                LockedBy = NULL,
                LockExpiresOnUtc = NULL
            WHERE OtaSyncQueueId = @OtaSyncQueueId;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<Guid> RecordSyncLogAsync(RecordOtaSyncLogCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSyncLogs
                (OtaSyncLogId, OtaSyncQueueId, OtaConnectionId, HotelId, OtaChannelId, AttemptNumber,
                 RequestPayload, ResponsePayload, HttpStatusCode, ProviderErrorCode, ProviderErrorMessage,
                 SyncStatus, StartedOnUtc, CompletedOnUtc, DurationMs, CorrelationId)
            VALUES
                (@Id, @OtaSyncQueueId, @OtaConnectionId, @HotelId, @OtaChannelId, @AttemptNumber,
                 @RequestPayload, @ResponsePayload, @HttpStatusCode, @ProviderErrorCode, @ProviderErrorMessage,
                 @SyncStatus, @StartedOnUtc, @CompletedOnUtc, @DurationMs, @CorrelationId);
            """,
            new
            {
                Id = id,
                command.OtaSyncQueueId,
                command.OtaConnectionId,
                command.HotelId,
                command.OtaChannelId,
                command.AttemptNumber,
                command.RequestPayload,
                command.ResponsePayload,
                command.HttpStatusCode,
                command.ProviderErrorCode,
                command.ProviderErrorMessage,
                command.SyncStatus,
                command.StartedOnUtc,
                command.CompletedOnUtc,
                command.DurationMs,
                command.CorrelationId
            },
            cancellationToken: cancellationToken));
        return id;
    }

    public async Task<PagedResult<OtaSyncLogRecord>> ListSyncLogsAsync(OtaSyncLogQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildSyncLogWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);
        var rows = await connection.QueryAsync<OtaSyncLogRecord>(new CommandDefinition(
            SyncLogSelect() + $" {where} ORDER BY l.StartedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaSyncLogs l", where, parameters, cancellationToken);
        return new PagedResult<OtaSyncLogRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaWebhookEventRecord> RecordWebhookEventAsync(RecordOtaWebhookEventCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        if (!string.IsNullOrWhiteSpace(command.EventId))
        {
            var existing = await connection.QuerySingleOrDefaultAsync<OtaWebhookEventRecord>(new CommandDefinition(
                WebhookSelect() + " WHERE e.OtaChannelId = @OtaChannelId AND e.EventId = @EventId;",
                new { command.OtaChannelId, command.EventId },
                cancellationToken: cancellationToken));
            if (existing is not null)
            {
                existing.IsDuplicate = true;
                return existing;
            }
        }

        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaWebhookEvents
                (OtaWebhookEventId, OtaConnectionId, OtaChannelId, HotelId, EventId, EventType,
                 ExternalReservationId, RawPayload, HeadersJson, SignatureHeader, IsSignatureVerified,
                 ProcessingStatus, PayloadHash, CorrelationId)
            VALUES
                (@Id, @OtaConnectionId, @OtaChannelId, @HotelId, @EventId, @EventType,
                 @ExternalReservationId, @RawPayload, @HeadersJson, @SignatureHeader, @IsSignatureVerified,
                 'Received', @PayloadHash, @CorrelationId);
            """,
            new
            {
                Id = id,
                command.OtaConnectionId,
                command.OtaChannelId,
                command.HotelId,
                command.EventId,
                command.EventType,
                command.ExternalReservationId,
                command.RawPayload,
                command.HeadersJson,
                command.SignatureHeader,
                command.IsSignatureVerified,
                command.PayloadHash,
                command.CorrelationId
            },
            cancellationToken: cancellationToken));
        return (await connection.QueryFirstAsync<OtaWebhookEventRecord>(new CommandDefinition(
            WebhookSelect() + " WHERE e.OtaWebhookEventId = @Id;",
            new { Id = id },
            cancellationToken: cancellationToken)))!;
    }

    public async Task MarkWebhookEventAsync(MarkOtaWebhookEventCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaWebhookEvents
            SET ProcessingStatus = @ProcessingStatus,
                ProcessedOnUtc = SYSUTCDATETIME(),
                ErrorCode = @ErrorCode,
                ErrorMessage = @ErrorMessage
            WHERE OtaWebhookEventId = @OtaWebhookEventId;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<OtaReservationImportRecord> UpsertReservationImportAsync(UpsertOtaReservationImportCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var externalMessageId = ExtractJsonString(command.NormalizedPayloadJson, "externalMessageId");
        var existing = await connection.QuerySingleOrDefaultAsync<OtaReservationImportRecord>(new CommandDefinition(
            ImportSelect() + """
            WHERE i.OtaConnectionId = @OtaConnectionId
              AND i.ExternalReservationId = @ExternalReservationId
              AND i.ReservationAction = @ReservationAction
              AND (
                    @ReservationAction <> 'Modify'
                    OR i.OtaWebhookEventId = @OtaWebhookEventId
                    OR (NULLIF(@ExternalMessageId, '') IS NOT NULL
                        AND JSON_VALUE(i.NormalizedPayloadJson, '$.externalMessageId') = @ExternalMessageId)
                  );
            """,
            new
            {
                command.OtaConnectionId,
                command.ExternalReservationId,
                command.ReservationAction,
                command.OtaWebhookEventId,
                ExternalMessageId = externalMessageId
            },
            cancellationToken: cancellationToken));
        if (existing is not null)
        {
            existing.ImportStatus = "Duplicate";
            return existing;
        }

        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaReservationImports
                (OtaReservationImportId, OtaWebhookEventId, OtaConnectionId, HotelId, OtaChannelId,
                 ReservationAction, ExternalReservationId, ExternalReservationCode, ExternalRoomTypeCode,
                 ExternalRatePlanCode, CheckInDate, CheckoutDate, GuestName, GuestEmail, GuestMobile,
                 Adults, Children, TotalAmount, CommissionAmount, ReferenceSellAmount, NetInclusiveAmount,
                 AgodaPriceJson, GrossAmount, NetAmount, TaxOnCommissionAmount, ExpediaBusinessModel,
                 VirtualCardStatus, VirtualCardTokenReference, MaskedCardNumber, VirtualCardActivationDate,
                 VirtualCardExpiryDate, ProviderConfirmationStatus, ProviderConfirmationNumber,
                 ProviderConfirmedOnUtc, ProviderConfirmationError, OtaBookingBrandId, GoMmtBookingVoucherUrl,
                 GoMmtPaymentStatus, GoMmtCustomerPaymentStatus, GoMmtInvoiceStatus, IsMyBizBooking,
                 IsMyPartnerBooking, GoMmtRawPaymentJson, CurrencyCode, PaymentCollectType,
                 ImportStatus, NeedsReviewReason, LinkedBookingId, RawPayloadJson, NormalizedPayloadJson,
                 ErrorMessage)
            VALUES
                (@Id, @OtaWebhookEventId, @OtaConnectionId, @HotelId, @OtaChannelId,
                 @ReservationAction, @ExternalReservationId, @ExternalReservationCode, @ExternalRoomTypeCode,
                 @ExternalRatePlanCode, @CheckInDate, @CheckoutDate, @GuestName, @GuestEmail, @GuestMobile,
                 @Adults, @Children, @TotalAmount, @CommissionAmount, @ReferenceSellAmount, @NetInclusiveAmount,
                 @AgodaPriceJson, @GrossAmount, @NetAmount, @TaxOnCommissionAmount, @ExpediaBusinessModel,
                 @VirtualCardStatus, @VirtualCardTokenReference, @MaskedCardNumber, @VirtualCardActivationDate,
                 @VirtualCardExpiryDate, @ProviderConfirmationStatus, @ProviderConfirmationNumber,
                 @ProviderConfirmedOnUtc, @ProviderConfirmationError, @OtaBookingBrandId, @GoMmtBookingVoucherUrl,
                 @GoMmtPaymentStatus, @GoMmtCustomerPaymentStatus, @GoMmtInvoiceStatus, @IsMyBizBooking,
                 @IsMyPartnerBooking, @GoMmtRawPaymentJson, @CurrencyCode, @PaymentCollectType,
                 @ImportStatus, @NeedsReviewReason, @LinkedBookingId, @RawPayloadJson, @NormalizedPayloadJson,
                 @ErrorMessage);
            """,
            new
            {
                Id = id,
                command.OtaWebhookEventId,
                command.OtaConnectionId,
                command.HotelId,
                command.OtaChannelId,
                command.ReservationAction,
                command.ExternalReservationId,
                command.ExternalReservationCode,
                command.ExternalRoomTypeCode,
                command.ExternalRatePlanCode,
                command.CheckInDate,
                command.CheckoutDate,
                command.GuestName,
                command.GuestEmail,
                command.GuestMobile,
                command.Adults,
                command.Children,
                command.TotalAmount,
                command.CommissionAmount,
                command.ReferenceSellAmount,
                command.NetInclusiveAmount,
                command.AgodaPriceJson,
                command.GrossAmount,
                command.NetAmount,
                command.TaxOnCommissionAmount,
                command.ExpediaBusinessModel,
                command.VirtualCardStatus,
                command.VirtualCardTokenReference,
                command.MaskedCardNumber,
                command.VirtualCardActivationDate,
                command.VirtualCardExpiryDate,
                command.ProviderConfirmationStatus,
                command.ProviderConfirmationNumber,
                command.ProviderConfirmedOnUtc,
                command.ProviderConfirmationError,
                command.OtaBookingBrandId,
                command.GoMmtBookingVoucherUrl,
                command.GoMmtPaymentStatus,
                command.GoMmtCustomerPaymentStatus,
                command.GoMmtInvoiceStatus,
                command.IsMyBizBooking,
                command.IsMyPartnerBooking,
                command.GoMmtRawPaymentJson,
                command.CurrencyCode,
                command.PaymentCollectType,
                command.ImportStatus,
                command.NeedsReviewReason,
                command.LinkedBookingId,
                command.RawPayloadJson,
                command.NormalizedPayloadJson,
                command.ErrorMessage
            },
            cancellationToken: cancellationToken));
        return (await GetReservationImportAsync(id, cancellationToken))!;
    }

    public async Task<OtaReservationImportRecord?> SaveExpediaReservationConfirmationAsync(SaveExpediaReservationConfirmationCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaReservationImports
            SET ProviderConfirmationStatus = @ProviderConfirmationStatus,
                ProviderConfirmationNumber = @ProviderConfirmationNumber,
                ProviderConfirmedOnUtc = @ProviderConfirmedOnUtc,
                ProviderConfirmationError = @ProviderConfirmationError,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaReservationImportId = @OtaReservationImportId;
            """,
            command,
            cancellationToken: cancellationToken));

        return await GetReservationImportAsync(command.OtaReservationImportId, cancellationToken);
    }

    public async Task<PagedResult<OtaReservationImportRecord>> ListReservationImportsAsync(OtaReservationImportQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildImportWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);
        var rows = await connection.QueryAsync<OtaReservationImportRecord>(new CommandDefinition(
            ImportSelect() + $" {where} ORDER BY i.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaReservationImports i", where, parameters, cancellationToken);
        return new PagedResult<OtaReservationImportRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaReservationImportRecord?> GetReservationImportAsync(Guid importId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaReservationImportRecord>(new CommandDefinition(
            ImportSelect() + " WHERE i.OtaReservationImportId = @ImportId;",
            new { ImportId = importId },
            cancellationToken: cancellationToken));
    }

    public async Task MarkReservationImportAsync(MarkOtaReservationImportCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaReservationImports
            SET ImportStatus = @ImportStatus,
                NeedsReviewReason = @NeedsReviewReason,
                LinkedBookingId = COALESCE(@LinkedBookingId, LinkedBookingId),
                ErrorMessage = @ErrorMessage,
                ProcessedOnUtc = CASE WHEN @ImportStatus IN ('Processed','Duplicate','Ignored') THEN SYSUTCDATETIME() ELSE ProcessedOnUtc END,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaReservationImportId = @OtaReservationImportId;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<OtaBookingReferenceRecord?> GetBookingReferenceAsync(Guid connectionId, string externalReservationId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaBookingReferenceRecord>(new CommandDefinition(
            """
            SELECT r.OtaBookingReferenceId, r.BookingId, r.HotelId, r.OtaConnectionId, r.OtaChannelId,
                   r.OtaBookingBrandId, b.BrandCode, r.ExternalReservationId, r.ExternalReservationCode,
                   r.LastExternalModifiedOnUtc, r.LastExternalMessageId, r.CreatedOnUtc
            FROM dbo.OtaBookingReferences r
            LEFT JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = r.OtaBookingBrandId
            WHERE r.OtaConnectionId = @ConnectionId AND r.ExternalReservationId = @ExternalReservationId;
            """,
            new { ConnectionId = connectionId, ExternalReservationId = externalReservationId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaBookingReferenceRecord?> FindBookingReferenceByBookingSourceAsync(Guid connectionId, string externalReservationId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaBookingReferenceRecord>(new CommandDefinition(
            """
            SELECT TOP 1 NEWID() AS OtaBookingReferenceId,
                   b.BookingId,
                   b.HotelId,
                   c.OtaConnectionId,
                   c.OtaChannelId,
                   CAST(NULL AS int) AS OtaBookingBrandId,
                   CAST(NULL AS nvarchar(50)) AS BrandCode,
                   @ExternalReservationId AS ExternalReservationId,
                   b.SourceReferenceNumber AS ExternalReservationCode,
                   CAST(NULL AS datetime2) AS LastExternalModifiedOnUtc,
                   CAST(NULL AS nvarchar(150)) AS LastExternalMessageId,
                   b.CreatedOnUtc
            FROM dbo.OtaHotelConnections c
            INNER JOIN dbo.Bookings b ON b.HotelId = c.HotelId
            WHERE c.OtaConnectionId = @ConnectionId
              AND b.SourceReferenceNumber = @ExternalReservationId
              AND b.IsDeleted = 0
            ORDER BY b.CreatedOnUtc DESC;
            """,
            new { ConnectionId = connectionId, ExternalReservationId = externalReservationId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaCurrentBookingSnapshotRecord?> GetCurrentBookingSnapshotAsync(Guid connectionId, Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaCurrentBookingSnapshotRecord>(new CommandDefinition(
            """
            SELECT TOP 1
                   b.BookingId,
                   b.HotelId,
                   b.BookingNumber,
                   b.CheckInDate,
                   b.CheckoutDate,
                   firstLine.RoomTypeId,
                   COALESCE(NULLIF(rt.RoomTypeName, ''), NULLIF(rt.Name, ''), firstLine.RoomTypeNameSnapshot) AS RoomTypeName,
                   firstLine.RatePlanId,
                   COALESCE(NULLIF(rp.RatePlanName, ''), firstLine.RatePlanNameSnapshot) AS RatePlanName,
                   roomMapping.ExternalRoomTypeCode,
                   rateMapping.ExternalRatePlanCode,
                   b.Adults,
                   b.Children,
                   LTRIM(RTRIM(COALESCE(NULLIF(CONCAT(pg.FirstName, ' ', pg.LastName), ' '), NULLIF(CONCAT(c.FirstName, ' ', c.LastName), ' '), c.CompanyName, ''))) AS GuestName,
                   COALESCE(pg.Email, c.Email) AS GuestEmail,
                   COALESCE(pg.MobileNumber, pg.Phone, c.MobileNumber) AS GuestMobile,
                   b.GrandTotalAmount AS TotalAmount,
                   b.TaxAmount,
                   b.CurrencyCode,
                   b.PaymentOption AS PaymentCollectType,
                   b.SpecialRequest,
                   CONVERT(nvarchar(50), b.CancellationPolicyId) AS CancellationPolicyCode,
                   b.BookingStatus
            FROM dbo.Bookings b
            LEFT JOIN dbo.Customers c ON c.CustomerId = b.CustomerId
            LEFT JOIN dbo.Guests pg ON pg.GuestId = b.PrimaryGuestId
            OUTER APPLY
            (
                SELECT TOP (1)
                       brl.RoomTypeId,
                       brl.RatePlanId,
                       brl.RoomTypeNameSnapshot,
                       brl.RatePlanNameSnapshot
                FROM dbo.BookingRoomLines brl
                WHERE brl.BookingId = b.BookingId
                  AND ISNULL(brl.LineStatus, 'Active') <> 'Cancelled'
                ORDER BY brl.LineNumber, brl.CreatedOnUtc
            ) firstLine
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = firstLine.RoomTypeId
            LEFT JOIN dbo.RatePlans rp ON rp.Id = firstLine.RatePlanId
            OUTER APPLY
            (
                SELECT TOP (1) m.ExternalRoomTypeCode
                FROM dbo.OtaRoomTypeMappings m
                WHERE m.OtaConnectionId = @ConnectionId
                  AND m.RoomTypeId = firstLine.RoomTypeId
                  AND m.IsActive = 1
                ORDER BY m.LastVerifiedOnUtc DESC, m.CreatedOnUtc DESC
            ) roomMapping
            OUTER APPLY
            (
                SELECT TOP (1) m.ExternalRatePlanCode
                FROM dbo.OtaRatePlanMappings m
                WHERE m.OtaConnectionId = @ConnectionId
                  AND m.RatePlanId = firstLine.RatePlanId
                  AND m.IsActive = 1
                ORDER BY CASE WHEN roomMapping.ExternalRoomTypeCode IS NOT NULL AND m.ExternalRoomTypeCode = roomMapping.ExternalRoomTypeCode THEN 0 ELSE 1 END,
                         m.LastVerifiedOnUtc DESC,
                         m.CreatedOnUtc DESC
            ) rateMapping
            WHERE b.BookingId = @BookingId
              AND ISNULL(b.IsDeleted, 0) = 0;
            """,
            new { ConnectionId = connectionId, BookingId = bookingId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaBookingReferenceRecord> CreateBookingReferenceAsync(CreateOtaBookingReferenceCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var existing = await GetBookingReferenceAsync(command.OtaConnectionId, command.ExternalReservationId, cancellationToken);
        if (existing is not null) return existing;

        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaBookingReferences
                (OtaBookingReferenceId, BookingId, HotelId, OtaConnectionId, OtaChannelId, OtaBookingBrandId, ExternalReservationId, ExternalReservationCode)
            VALUES
                (@Id, @BookingId, @HotelId, @OtaConnectionId, @OtaChannelId, @OtaBookingBrandId, @ExternalReservationId, @ExternalReservationCode);
            """,
            new
            {
                Id = id,
                command.BookingId,
                command.HotelId,
                command.OtaConnectionId,
                command.OtaChannelId,
                command.OtaBookingBrandId,
                command.ExternalReservationId,
                command.ExternalReservationCode
            },
            cancellationToken: cancellationToken));
        return (await GetBookingReferenceAsync(command.OtaConnectionId, command.ExternalReservationId, cancellationToken))!;
    }

    public async Task UpdateBookingReferenceExternalVersionAsync(UpdateOtaBookingReferenceVersionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaBookingReferences
            SET LastExternalModifiedOnUtc = COALESCE(@LastExternalModifiedOnUtc, LastExternalModifiedOnUtc),
                LastExternalMessageId = COALESCE(NULLIF(@LastExternalMessageId, ''), LastExternalMessageId)
            WHERE OtaConnectionId = @OtaConnectionId
              AND ExternalReservationId = @ExternalReservationId;
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<OtaModificationReviewRecord?> GetModificationReviewByMessageAsync(Guid connectionId, string? externalMessageId, string externalReservationId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(externalMessageId))
        {
            return null;
        }

        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaModificationReviewRecord>(new CommandDefinition(
            ModificationReviewSelect() + """
            WHERE r.OtaConnectionId = @ConnectionId
              AND r.ExternalMessageId = @ExternalMessageId;
            """,
            new { ConnectionId = connectionId, ExternalMessageId = externalMessageId, ExternalReservationId = externalReservationId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaModificationReviewRecord?> GetModificationReviewByImportAsync(Guid importId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaModificationReviewRecord>(new CommandDefinition(
            ModificationReviewSelect() + " WHERE r.OtaReservationImportId = @ImportId;",
            new { ImportId = importId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaModificationReviewRecord> UpsertModificationReviewAsync(UpsertOtaModificationReviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var id = command.OtaModificationReviewId.GetValueOrDefault();
        OtaModificationReviewRecord? existing = null;
        if (id != Guid.Empty)
        {
            existing = await GetModificationReviewAsync(id, cancellationToken);
        }
        else
        {
            existing = await GetModificationReviewByMessageAsync(command.OtaConnectionId, command.ExternalMessageId, command.ExternalReservationId, cancellationToken);
            id = existing?.OtaModificationReviewId ?? Guid.NewGuid();
        }

        if (existing is not null)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.OtaModificationReviews
                SET OtaReservationImportId = @OtaReservationImportId,
                    BookingId = @BookingId,
                    ExternalReservationCode = @ExternalReservationCode,
                    ExternalMessageId = @ExternalMessageId,
                    ExternalModifiedOnUtc = @ExternalModifiedOnUtc,
                    ModificationType = @ModificationType,
                    RiskLevel = @RiskLevel,
                    ReviewStatus = @ReviewStatus,
                    CanAutoApply = @CanAutoApply,
                    RequiresApproval = @RequiresApproval,
                    CurrentBookingSnapshotJson = @CurrentBookingSnapshotJson,
                    OtaModifiedSnapshotJson = @OtaModifiedSnapshotJson,
                    ImpactSummaryJson = @ImpactSummaryJson,
                    ValidationStatus = @ValidationStatus,
                    ValidationErrorsJson = @ValidationErrorsJson,
                    RawPayloadJson = @RawPayloadJson,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE OtaModificationReviewId = @OtaModificationReviewId;
                """,
                new
                {
                    OtaModificationReviewId = id,
                    command.OtaReservationImportId,
                    command.BookingId,
                    command.ExternalReservationCode,
                    command.ExternalMessageId,
                    command.ExternalModifiedOnUtc,
                    command.ModificationType,
                    command.RiskLevel,
                    command.ReviewStatus,
                    command.CanAutoApply,
                    command.RequiresApproval,
                    command.CurrentBookingSnapshotJson,
                    command.OtaModifiedSnapshotJson,
                    command.ImpactSummaryJson,
                    command.ValidationStatus,
                    command.ValidationErrorsJson,
                    command.RawPayloadJson
                },
                cancellationToken: cancellationToken));
        }
        else
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.OtaModificationReviews
                    (OtaModificationReviewId, OtaReservationImportId, OtaConnectionId, HotelId, OtaChannelId,
                     BookingId, ExternalReservationId, ExternalReservationCode, ExternalMessageId, ExternalModifiedOnUtc,
                     ModificationType, RiskLevel, ReviewStatus, CanAutoApply, RequiresApproval,
                     CurrentBookingSnapshotJson, OtaModifiedSnapshotJson, ImpactSummaryJson, ValidationStatus,
                     ValidationErrorsJson, RawPayloadJson)
                VALUES
                    (@OtaModificationReviewId, @OtaReservationImportId, @OtaConnectionId, @HotelId, @OtaChannelId,
                     @BookingId, @ExternalReservationId, @ExternalReservationCode, @ExternalMessageId, @ExternalModifiedOnUtc,
                     @ModificationType, @RiskLevel, @ReviewStatus, @CanAutoApply, @RequiresApproval,
                     @CurrentBookingSnapshotJson, @OtaModifiedSnapshotJson, @ImpactSummaryJson, @ValidationStatus,
                     @ValidationErrorsJson, @RawPayloadJson);
                """,
                new
                {
                    OtaModificationReviewId = id,
                    command.OtaReservationImportId,
                    command.OtaConnectionId,
                    command.HotelId,
                    command.OtaChannelId,
                    command.BookingId,
                    command.ExternalReservationId,
                    command.ExternalReservationCode,
                    command.ExternalMessageId,
                    command.ExternalModifiedOnUtc,
                    command.ModificationType,
                    command.RiskLevel,
                    command.ReviewStatus,
                    command.CanAutoApply,
                    command.RequiresApproval,
                    command.CurrentBookingSnapshotJson,
                    command.OtaModifiedSnapshotJson,
                    command.ImpactSummaryJson,
                    command.ValidationStatus,
                    command.ValidationErrorsJson,
                    command.RawPayloadJson
                },
                cancellationToken: cancellationToken));
        }

        return (await GetModificationReviewAsync(id, cancellationToken))!;
    }

    public async Task<IReadOnlyList<OtaModificationChangeRecord>> ReplaceModificationChangesAsync(Guid reviewId, IReadOnlyList<OtaModificationChangeRecord> changes, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "DELETE FROM dbo.OtaModificationChanges WHERE OtaModificationReviewId = @ReviewId;",
                new { ReviewId = reviewId },
                transaction,
                cancellationToken: cancellationToken));

            foreach (var change in changes)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    INSERT INTO dbo.OtaModificationChanges
                        (OtaModificationChangeId, OtaModificationReviewId, ChangeGroup, FieldName, OldValue,
                         NewValue, ChangeSeverity, RequiresInventoryRecheck, RequiresRateRecalculation,
                         RequiresPaymentUpdate, RequiresGuestReview, ApplyStatus, ApplyMessage)
                    VALUES
                        (@OtaModificationChangeId, @OtaModificationReviewId, @ChangeGroup, @FieldName, @OldValue,
                         @NewValue, @ChangeSeverity, @RequiresInventoryRecheck, @RequiresRateRecalculation,
                         @RequiresPaymentUpdate, @RequiresGuestReview, @ApplyStatus, @ApplyMessage);
                    """,
                    new
                    {
                        OtaModificationChangeId = change.OtaModificationChangeId == Guid.Empty ? Guid.NewGuid() : change.OtaModificationChangeId,
                        OtaModificationReviewId = reviewId,
                        change.ChangeGroup,
                        change.FieldName,
                        change.OldValue,
                        change.NewValue,
                        change.ChangeSeverity,
                        change.RequiresInventoryRecheck,
                        change.RequiresRateRecalculation,
                        change.RequiresPaymentUpdate,
                        change.RequiresGuestReview,
                        change.ApplyStatus,
                        change.ApplyMessage
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            transaction.Commit();
            return await ListModificationChangesAsync(reviewId, cancellationToken);
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<OtaModificationStatusHistoryRecord> AddModificationStatusHistoryAsync(AddOtaModificationStatusHistoryCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaModificationStatusHistory
                (OtaModificationStatusHistoryId, OtaModificationReviewId, OldStatus, NewStatus, Reason, Remarks, ChangedBy)
            VALUES
                (@Id, @OtaModificationReviewId, @OldStatus, @NewStatus, @Reason, @Remarks, @ChangedBy);
            """,
            new
            {
                Id = id,
                command.OtaModificationReviewId,
                command.OldStatus,
                command.NewStatus,
                command.Reason,
                command.Remarks,
                command.ChangedBy
            },
            cancellationToken: cancellationToken));

        return (await ListModificationStatusHistoryAsync(command.OtaModificationReviewId, cancellationToken))
            .First(item => item.Id == id);
    }

    public async Task<PagedResult<OtaModificationReviewRecord>> ListModificationReviewsAsync(OtaModificationReviewQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildModificationReviewWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<OtaModificationReviewRecord>(new CommandDefinition(
            ModificationReviewSelect() + $" {where} ORDER BY r.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            $"""
             SELECT COUNT(1)
             FROM dbo.OtaModificationReviews r
             LEFT JOIN dbo.Bookings b ON b.BookingId = r.BookingId
             {where};
             """,
            parameters,
            cancellationToken: cancellationToken));
        return new PagedResult<OtaModificationReviewRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaModificationReviewRecord?> GetModificationReviewAsync(Guid reviewId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaModificationReviewRecord>(new CommandDefinition(
            ModificationReviewSelect() + " WHERE r.OtaModificationReviewId = @ReviewId;",
            new { ReviewId = reviewId },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaModificationChangeRecord>> ListModificationChangesAsync(Guid reviewId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaModificationChangeRecord>(new CommandDefinition(
            """
            SELECT OtaModificationChangeId, OtaModificationReviewId, ChangeGroup, FieldName, OldValue,
                   NewValue, ChangeSeverity, RequiresInventoryRecheck, RequiresRateRecalculation,
                   RequiresPaymentUpdate, RequiresGuestReview, ApplyStatus, ApplyMessage, CreatedOnUtc
            FROM dbo.OtaModificationChanges
            WHERE OtaModificationReviewId = @ReviewId
            ORDER BY CreatedOnUtc, ChangeGroup, FieldName;
            """,
            new { ReviewId = reviewId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<OtaModificationStatusHistoryRecord>> ListModificationStatusHistoryAsync(Guid reviewId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaModificationStatusHistoryRecord>(new CommandDefinition(
            """
            SELECT OtaModificationStatusHistoryId AS Id, OtaModificationReviewId, OldStatus, NewStatus,
                   Reason, Remarks, ChangedBy, ChangedOnUtc
            FROM dbo.OtaModificationStatusHistory
            WHERE OtaModificationReviewId = @ReviewId
            ORDER BY ChangedOnUtc;
            """,
            new { ReviewId = reviewId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<OtaModificationReviewRecord?> MarkModificationReviewAsync(MarkOtaModificationReviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaModificationReviews
            SET ReviewStatus = @ReviewStatus,
                ValidationStatus = COALESCE(@ValidationStatus, ValidationStatus),
                ValidationErrorsJson = COALESCE(@ValidationErrorsJson, ValidationErrorsJson),
                ReviewedBy = COALESCE(@ReviewedBy, ReviewedBy),
                ReviewedOnUtc = CASE WHEN @ReviewedBy IS NULL THEN ReviewedOnUtc ELSE SYSUTCDATETIME() END,
                ReviewRemarks = COALESCE(@ReviewRemarks, ReviewRemarks),
                AppliedBy = COALESCE(@AppliedBy, AppliedBy),
                AppliedOnUtc = CASE WHEN @AppliedBy IS NULL THEN AppliedOnUtc ELSE SYSUTCDATETIME() END,
                ApplyErrorMessage = @ApplyErrorMessage,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE OtaModificationReviewId = @OtaModificationReviewId
              AND (@ExpectedRowVersion IS NULL OR RowVersion = @ExpectedRowVersion);
            """,
            command,
            cancellationToken: cancellationToken));

        if (affected == 0)
        {
            return null;
        }

        return await GetModificationReviewAsync(command.OtaModificationReviewId, cancellationToken);
    }

    public async Task ApplyModificationToBookingAsync(ApplyOtaModificationToBookingCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);

        try
        {
            var booking = await connection.QuerySingleOrDefaultAsync<(string BookingStatus, decimal PaidAmount)>(new CommandDefinition(
                """
                SELECT BookingStatus, PaidAmount
                FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId
                  AND HotelId = @HotelId
                  AND IsDeleted = 0;
                """,
                new { command.BookingId, command.HotelId },
                transaction,
                cancellationToken: cancellationToken));

            if (booking == default)
            {
                throw new InvalidOperationException("Booking was not found for OTA modification apply.");
            }

            if (booking.BookingStatus is "CheckedIn" or "CheckedOut" or "Cancelled" or "NoShow")
            {
                throw new InvalidOperationException($"Booking status '{booking.BookingStatus}' does not allow OTA modification apply.");
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.Bookings
                SET CheckInDate = COALESCE(@CheckInDate, CheckInDate),
                    CheckoutDate = COALESCE(@CheckoutDate, CheckoutDate),
                    Adults = COALESCE(@Adults, Adults),
                    Children = COALESCE(@Children, Children),
                    CurrencyCode = COALESCE(NULLIF(@CurrencyCode, ''), CurrencyCode),
                    SubTotalAmount = CASE WHEN @TotalAmount IS NULL THEN SubTotalAmount ELSE
                        CASE WHEN @TaxAmount IS NULL THEN @TotalAmount ELSE @TotalAmount - @TaxAmount END END,
                    TaxAmount = COALESCE(@TaxAmount, TaxAmount),
                    GrandTotalAmount = COALESCE(@TotalAmount, GrandTotalAmount),
                    BalanceAmount = CASE WHEN @TotalAmount IS NULL THEN BalanceAmount
                                         WHEN @TotalAmount > PaidAmount THEN @TotalAmount - PaidAmount
                                         ELSE 0 END,
                    RefundDueAmount = CASE WHEN @TotalAmount IS NULL THEN RefundDueAmount
                                           WHEN PaidAmount > @TotalAmount THEN PaidAmount - @TotalAmount
                                           ELSE 0 END,
                    PaymentStatus = CASE WHEN @TotalAmount IS NULL THEN PaymentStatus
                                         WHEN PaidAmount <= 0 THEN 'Unpaid'
                                         WHEN PaidAmount < @TotalAmount THEN 'PartiallyPaid'
                                         WHEN PaidAmount = @TotalAmount THEN 'Paid'
                                         ELSE 'RefundDue' END,
                    PaymentOption = CASE
                        WHEN @PaymentCollectType IS NULL OR @PaymentCollectType = '' THEN PaymentOption
                        WHEN @PaymentCollectType IN ('OTACollect','OTACollectVirtualCard','Online') THEN 'PayNow'
                        WHEN @PaymentCollectType IN ('HotelCollect','PayAtHotel') THEN 'PayAtHotel'
                        ELSE PaymentOption END,
                    SpecialRequest = COALESCE(NULLIF(@SpecialRequest, ''), SpecialRequest),
                    ModifiedBy = @ActorId,
                    ModifiedOnUtc = SYSUTCDATETIME()
                WHERE BookingId = @BookingId
                  AND HotelId = @HotelId
                  AND IsDeleted = 0;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            var lineId = await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
                """
                SELECT TOP 1 Id
                FROM dbo.BookingRoomLines WITH (UPDLOCK, HOLDLOCK)
                WHERE BookingId = @BookingId
                  AND LineStatus <> 'Cancelled'
                ORDER BY LineNumber, CreatedOnUtc;
                """,
                new { command.BookingId },
                transaction,
                cancellationToken: cancellationToken));

            if (lineId.HasValue)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE dbo.BookingRoomLines
                    SET RoomTypeId = COALESCE(@RoomTypeId, RoomTypeId),
                        RatePlanId = COALESCE(@RatePlanId, RatePlanId),
                        Adults = COALESCE(@Adults, Adults),
                        Children = COALESCE(@Children, Children),
                        TaxAmount = COALESCE(@TaxAmount, TaxAmount),
                        LineTotalAmount = COALESCE(@TotalAmount, LineTotalAmount),
                        ModifiedBy = @ActorId,
                        ModifiedOnUtc = SYSUTCDATETIME()
                    WHERE Id = @LineId;
                    """,
                    new
                    {
                        LineId = lineId.Value,
                        command.RoomTypeId,
                        command.RatePlanId,
                        command.Adults,
                        command.Children,
                        command.TaxAmount,
                        command.TotalAmount,
                        command.ActorId
                    },
                    transaction,
                    cancellationToken: cancellationToken));

                if (command.TotalAmount.HasValue && command.CheckInDate.HasValue && command.CheckoutDate.HasValue && command.CheckoutDate > command.CheckInDate)
                {
                    await connection.ExecuteAsync(new CommandDefinition(
                        """
                        DELETE FROM dbo.BookingDailyRates
                        WHERE BookingRoomLineId = @LineId;

                        DECLARE @Nights int = NULLIF(DATEDIFF(DAY, @CheckInDate, @CheckoutDate), 0);
                        DECLARE @RoomRate decimal(18, 2) = ROUND(@TotalAmount / @Nights, 2);
                        DECLARE @DailyTax decimal(18, 2) = CASE WHEN @TaxAmount IS NULL THEN 0 ELSE ROUND(@TaxAmount / @Nights, 2) END;

                        ;WITH Dates AS
                        (
                            SELECT CAST(@CheckInDate AS date) AS StayDate
                            UNION ALL
                            SELECT DATEADD(day, 1, StayDate)
                            FROM Dates
                            WHERE DATEADD(day, 1, StayDate) < CAST(@CheckoutDate AS date)
                        )
                        INSERT INTO dbo.BookingDailyRates
                            (Id, BookingId, BookingRoomLineId, StayDate, RoomRate, TaxAmount, TotalAmount)
                        SELECT NEWID(), @BookingId, @LineId, StayDate, @RoomRate, @DailyTax, @RoomRate
                        FROM Dates
                        OPTION (MAXRECURSION 370);
                        """,
                        new
                        {
                            LineId = lineId.Value,
                            command.BookingId,
                            command.CheckInDate,
                            command.CheckoutDate,
                            command.TotalAmount,
                            command.TaxAmount
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                }
            }

            await connection.ExecuteAsync(new CommandDefinition(
                """
                IF OBJECT_ID(N'dbo.BookingModificationHistory', N'U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.BookingModificationHistory
                        (Id, HotelId, BookingId, ActionType, OldValueJson, NewValueJson, Reason, ModifiedBy)
                    VALUES
                        (NEWID(), @HotelId, @BookingId, 'OtaModificationApply', @OldValueJson, @NewValueJson, @Remarks, @ActorId);
                END;

                IF OBJECT_ID(N'dbo.BookingStatusHistories', N'U') IS NOT NULL
                   AND COL_LENGTH('dbo.BookingStatusHistories', 'BookingStatusHistoryId') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.BookingStatusHistories
                        (BookingStatusHistoryId, Id, BookingId, FromStatus, ToStatus, ChangedOnUtc, ChangedBy, Remarks, Reason, SourceAction)
                    SELECT NEWID(), NEWID(), @BookingId, BookingStatus, BookingStatus, SYSUTCDATETIME(), @ActorId,
                           @Remarks, 'OTA modification applied', 'OtaModificationApply'
                    FROM dbo.Bookings
                    WHERE BookingId = @BookingId;
                END;
                """,
                command,
                transaction,
                cancellationToken: cancellationToken));

            transaction.Commit();
        }
        catch
        {
            RollbackQuietly(transaction);
            throw;
        }
    }

    public async Task<OtaNeedsReviewRecord> CreateNeedsReviewAsync(CreateOtaNeedsReviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var existing = await connection.QuerySingleOrDefaultAsync<OtaNeedsReviewRecord>(new CommandDefinition(
            NeedsReviewSelect() + " WHERE n.OtaReservationImportId = @OtaReservationImportId AND n.ReviewStatus IN ('Open','InProgress');",
            new { command.OtaReservationImportId },
            cancellationToken: cancellationToken));
        if (existing is not null) return existing;

        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaNeedsReviewItems
                (NeedsReviewItemId, HotelId, OtaConnectionId, OtaReservationImportId, ReviewReason, SuggestedAction)
            VALUES
                (@Id, @HotelId, @OtaConnectionId, @OtaReservationImportId, @ReviewReason, @SuggestedAction);
            """,
            new
            {
                Id = id,
                command.HotelId,
                command.OtaConnectionId,
                command.OtaReservationImportId,
                command.ReviewReason,
                command.SuggestedAction
            },
            cancellationToken: cancellationToken));
        return (await connection.QueryFirstAsync<OtaNeedsReviewRecord>(new CommandDefinition(
            NeedsReviewSelect() + " WHERE n.NeedsReviewItemId = @Id;",
            new { Id = id },
            cancellationToken: cancellationToken)))!;
    }

    public async Task<PagedResult<OtaNeedsReviewRecord>> ListNeedsReviewAsync(OtaNeedsReviewQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildNeedsReviewWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);
        var rows = await connection.QueryAsync<OtaNeedsReviewRecord>(new CommandDefinition(
            NeedsReviewSelect() + $" {where} ORDER BY n.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaNeedsReviewItems n", where, parameters, cancellationToken);
        return new PagedResult<OtaNeedsReviewRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaNeedsReviewRecord?> ResolveNeedsReviewAsync(ResolveOtaNeedsReviewCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaNeedsReviewItems
            SET ReviewStatus = CASE WHEN @ResolutionAction = 'Ignore' THEN 'Ignored' ELSE 'Resolved' END,
                ResolutionAction = @ResolutionAction,
                ResolutionNote = @ResolutionNote,
                ResolvedBy = @ActorId,
                ResolvedOnUtc = SYSUTCDATETIME()
            WHERE (NeedsReviewItemId = @NeedsReviewItemId OR OtaReservationImportId = @OtaReservationImportId)
              AND ReviewStatus IN ('Open','InProgress');
            """,
            command,
            cancellationToken: cancellationToken));
        return await connection.QuerySingleOrDefaultAsync<OtaNeedsReviewRecord>(new CommandDefinition(
            NeedsReviewSelect() + " WHERE n.NeedsReviewItemId = @NeedsReviewItemId OR n.OtaReservationImportId = @OtaReservationImportId;",
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<OtaErrorLogRecord>> ListErrorsAsync(OtaErrorQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildErrorWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);
        var rows = await connection.QueryAsync<OtaErrorLogRecord>(new CommandDefinition(
            ErrorSelect() + $" {where} ORDER BY e.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaErrorLogs e", where, parameters, cancellationToken);
        return new PagedResult<OtaErrorLogRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaErrorLogRecord?> GetErrorAsync(Guid errorId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaErrorLogRecord>(new CommandDefinition(
            ErrorSelect() + " WHERE e.OtaErrorLogId = @ErrorId;",
            new { ErrorId = errorId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaErrorLogRecord?> ResolveErrorAsync(ResolveOtaErrorCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaErrorLogs
            SET IsResolved = 1,
                ResolvedBy = @ActorId,
                ResolvedOnUtc = SYSUTCDATETIME(),
                ResolutionNote = @ResolutionNote
            WHERE OtaErrorLogId = @OtaErrorLogId;
            """,
            command,
            cancellationToken: cancellationToken));
        return await GetErrorAsync(command.OtaErrorLogId, cancellationToken);
    }

    public async Task<OtaDashboardSummaryRecord> GetDashboardSummaryAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleAsync<OtaDashboardSummaryRecord>(new CommandDefinition(
            """
            SELECT
                (SELECT COUNT(1) FROM dbo.OtaHotelConnections WHERE Status = 'Active' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS ActiveConnections,
                (SELECT COUNT(1) FROM dbo.OtaSyncQueue WHERE QueueStatus = 'Pending' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS PendingSyncCount,
                (SELECT COUNT(1) FROM dbo.OtaSyncQueue WHERE QueueStatus = 'Failed' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS FailedSyncCount,
                (SELECT COUNT(1) FROM dbo.OtaNeedsReviewItems WHERE ReviewStatus IN ('Open','InProgress') AND (@HotelId IS NULL OR HotelId = @HotelId)) AS NeedsReviewCount,
                (SELECT COUNT(1) FROM dbo.OtaWebhookEvents WHERE ProcessingStatus = 'Duplicate' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS DuplicateEventCount,
                (SELECT COUNT(1) FROM dbo.OtaErrorLogs WHERE IsResolved = 0 AND (@HotelId IS NULL OR HotelId = @HotelId)) AS OpenErrorCount,
                (SELECT COUNT(1) FROM dbo.OtaModificationReviews WHERE ReviewStatus IN ('NeedsReview','Validated','Approved') AND (@HotelId IS NULL OR HotelId = @HotelId)) AS ModificationNeedsReviewCount,
                (SELECT COUNT(1) FROM dbo.OtaModificationReviews WHERE ReviewStatus = 'Failed' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS ModificationFailedCount,
                (SELECT COUNT(1) FROM dbo.OtaModificationReviews WHERE ReviewStatus = 'AutoApplied' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS ModificationAutoAppliedCount,
                (SELECT MAX(CompletedOnUtc) FROM dbo.OtaSyncQueue WHERE QueueStatus IN ('Success','PartialSuccess') AND (@HotelId IS NULL OR HotelId = @HotelId)) AS LatestSyncOnUtc,
                (SELECT MAX(ProcessedOnUtc) FROM dbo.OtaReservationImports WHERE ImportStatus = 'Processed' AND (@HotelId IS NULL OR HotelId = @HotelId)) AS LatestImportOnUtc,
                (SELECT MAX(COALESCE(AppliedOnUtc, ModifiedOnUtc, CreatedOnUtc)) FROM dbo.OtaModificationReviews WHERE (@HotelId IS NULL OR HotelId = @HotelId)) AS LatestModificationOnUtc;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<OtaModificationReportRowRecord>> ListModificationReportRowsAsync(OtaModificationReportQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildModificationReportWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = (await connection.QueryAsync<OtaModificationReportRowRecord>(new CommandDefinition(
            """
            SELECT r.OtaModificationReviewId, r.OtaReservationImportId, r.HotelId, r.OtaConnectionId,
                   r.OtaChannelId, ch.ChannelName AS OtaChannelName, r.BookingId, b.BookingNumber,
                   r.ExternalReservationId, r.ExternalReservationCode, r.ModificationType, r.RiskLevel,
                   r.ReviewStatus, r.ValidationStatus,
                   JSON_VALUE(r.OtaModifiedSnapshotJson, '$.guestName') AS GuestName,
                   TRY_CONVERT(date, JSON_VALUE(r.OtaModifiedSnapshotJson, '$.checkInDate')) AS CheckInDate,
                   TRY_CONVERT(date, JSON_VALUE(r.OtaModifiedSnapshotJson, '$.checkoutDate')) AS CheckoutDate,
                   TRY_CONVERT(decimal(18, 2), JSON_VALUE(r.ImpactSummaryJson, '$.amountDifference')) AS FinancialImpactAmount,
                   JSON_VALUE(r.ImpactSummaryJson, '$.summaryText') AS ImpactSummary,
                   r.AppliedBy, r.AppliedOnUtc, r.CreatedOnUtc,
                   COUNT(1) OVER() AS TotalCount
            FROM dbo.OtaModificationReviews r
            INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = r.OtaChannelId
            LEFT JOIN dbo.Bookings b ON b.BookingId = r.BookingId
            """ + $" {where} ORDER BY COALESCE(r.AppliedOnUtc, r.ModifiedOnUtc, r.CreatedOnUtc) DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaModificationReportRowRecord>
        {
            Items = rows,
            TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<OtaReconciliationRunRecord> CreateReconciliationRunAsync(CreateOtaReconciliationRunCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaReconciliationRuns
                (OtaReconciliationRunId, HotelId, OtaConnectionId, RunType, FromDate, ToDate, RunStatus, SummaryJson, CreatedBy)
            VALUES
                (@Id, @HotelId, @OtaConnectionId, @RunType, @FromDate, @ToDate, 'Queued', @SummaryJson, @ActorId);
            """,
            new
            {
                Id = id,
                command.HotelId,
                command.OtaConnectionId,
                command.RunType,
                command.FromDate,
                command.ToDate,
                SummaryJson = command.SummaryJson ?? """{"status":"planned","mismatches":[]}""",
                command.ActorId
            },
            cancellationToken: cancellationToken));
        return (await ListReconciliationRunsAsync(new OtaReconciliationQuery { OtaConnectionId = command.OtaConnectionId, PageNumber = 1, PageSize = 1 }, cancellationToken)).Items.First();
    }

    public async Task<PagedResult<OtaReconciliationRunRecord>> ListReconciliationRunsAsync(OtaReconciliationQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildReconciliationWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);
        var rows = await connection.QueryAsync<OtaReconciliationRunRecord>(new CommandDefinition(
            """
            SELECT r.OtaReconciliationRunId, r.HotelId, r.OtaConnectionId, r.RunType, r.FromDate, r.ToDate,
                   r.RunStatus, r.StartedOnUtc, r.CompletedOnUtc, r.SummaryJson, r.CreatedBy, r.CreatedOnUtc
            FROM dbo.OtaReconciliationRuns r
            """ + $" {where} ORDER BY r.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaReconciliationRuns r", where, parameters, cancellationToken);
        return new PagedResult<OtaReconciliationRunRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<Guid> RecordAriValidationErrorAsync(RecordOtaAriValidationErrorCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaAriValidationErrors
                (OtaAriValidationErrorId, OtaConnectionId, HotelId, OtaChannelId, RoomTypeId, RatePlanId,
                 FromDate, ToDate, ErrorCode, ErrorMessage)
            VALUES
                (@Id, @OtaConnectionId, @HotelId, @OtaChannelId, @RoomTypeId, @RatePlanId,
                 @FromDate, @ToDate, @ErrorCode, @ErrorMessage);
            """,
            new
            {
                Id = id,
                command.OtaConnectionId,
                command.HotelId,
                command.OtaChannelId,
                command.RoomTypeId,
                command.RatePlanId,
                command.FromDate,
                command.ToDate,
                command.ErrorCode,
                command.ErrorMessage
            },
            cancellationToken: cancellationToken));
        return id;
    }

    public async Task<PagedResult<OtaAriValidationErrorRecord>> ListAriValidationErrorsAsync(OtaAriValidationErrorQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildAriValidationErrorWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = await connection.QueryAsync<OtaAriValidationErrorRecord>(new CommandDefinition(
            AriValidationErrorSelect() + $" {where} ORDER BY v.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken));
        var total = await CountAsync(connection, "dbo.OtaAriValidationErrors v", where, parameters, cancellationToken);
        return new PagedResult<OtaAriValidationErrorRecord> { Items = rows.ToList(), TotalCount = total, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaAriValidationErrorRecord?> ResolveAriValidationErrorAsync(ResolveOtaAriValidationErrorCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaAriValidationErrors
            SET ResolutionStatus = @ResolutionStatus,
                ResolutionRemarks = @ResolutionRemarks,
                ResolvedBy = @ActorId,
                ResolvedOnUtc = SYSUTCDATETIME()
            WHERE OtaAriValidationErrorId = @OtaAriValidationErrorId;
            """,
            command,
            cancellationToken: cancellationToken));

        return await connection.QuerySingleOrDefaultAsync<OtaAriValidationErrorRecord>(new CommandDefinition(
            AriValidationErrorSelect() + " WHERE v.OtaAriValidationErrorId = @OtaAriValidationErrorId;",
            command,
            cancellationToken: cancellationToken));
    }

    public async Task UpsertAriSyncStateAsync(UpsertOtaAriSyncStateCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            MERGE dbo.OtaAriSyncStates AS target
            USING (SELECT @OtaConnectionId AS OtaConnectionId,
                          @RoomTypeId AS RoomTypeId,
                          @RatePlanId AS RatePlanId,
                          @InventoryDate AS InventoryDate) AS source
               ON target.OtaConnectionId = source.OtaConnectionId
              AND target.RoomTypeId = source.RoomTypeId
              AND ISNULL(CONVERT(nvarchar(50), target.RatePlanId), '') = ISNULL(CONVERT(nvarchar(50), source.RatePlanId), '')
              AND target.InventoryDate = source.InventoryDate
            WHEN MATCHED THEN
                UPDATE SET HotelId = @HotelId,
                           OtaChannelId = @OtaChannelId,
                           LastPushedRoomsToSell = @LastPushedRoomsToSell,
                           LastPushedRateAmount = @LastPushedRateAmount,
                           LastPushedStopSell = @LastPushedStopSell,
                           LastPushedClosedToArrival = @LastPushedClosedToArrival,
                           LastPushedClosedToDeparture = @LastPushedClosedToDeparture,
                           LastPushedMinimumStay = @LastPushedMinimumStay,
                           LastPushedMaximumStay = @LastPushedMaximumStay,
                           LastPayloadHash = @LastPayloadHash,
                           LastSuccessfulSyncOnUtc = CASE WHEN @IsSuccess = 1 THEN SYSUTCDATETIME() ELSE LastSuccessfulSyncOnUtc END,
                           LastFailedSyncOnUtc = CASE WHEN @IsSuccess = 1 THEN LastFailedSyncOnUtc ELSE SYSUTCDATETIME() END,
                           LastError = CASE WHEN @IsSuccess = 1 THEN NULL ELSE @LastError END,
                           ModifiedOnUtc = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN
                INSERT (OtaAriSyncStateId, OtaConnectionId, HotelId, OtaChannelId, RoomTypeId, RatePlanId, InventoryDate,
                        LastPushedRoomsToSell, LastPushedRateAmount, LastPushedStopSell, LastPushedClosedToArrival,
                        LastPushedClosedToDeparture, LastPushedMinimumStay, LastPushedMaximumStay, LastPayloadHash,
                        LastSuccessfulSyncOnUtc, LastFailedSyncOnUtc, LastError)
                VALUES (NEWID(), @OtaConnectionId, @HotelId, @OtaChannelId, @RoomTypeId, @RatePlanId, @InventoryDate,
                        @LastPushedRoomsToSell, @LastPushedRateAmount, @LastPushedStopSell, @LastPushedClosedToArrival,
                        @LastPushedClosedToDeparture, @LastPushedMinimumStay, @LastPushedMaximumStay, @LastPayloadHash,
                        CASE WHEN @IsSuccess = 1 THEN SYSUTCDATETIME() ELSE NULL END,
                        CASE WHEN @IsSuccess = 1 THEN NULL ELSE SYSUTCDATETIME() END,
                        CASE WHEN @IsSuccess = 1 THEN NULL ELSE @LastError END);
            """,
            command,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaAriMatrixRowRecord>> ListAriMatrixRowsAsync(OtaAriMatrixQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaAriMatrixRowRecord>(new CommandDefinition(
            """
            SELECT s.InventoryDate AS [Date],
                   s.RoomTypeId,
                   COALESCE(NULLIF(rt.RoomTypeName, ''), NULLIF(rt.Name, ''), CONVERT(nvarchar(50), s.RoomTypeId)) AS RoomTypeName,
                   s.RatePlanId,
                   COALESCE(NULLIF(rp.RatePlanName, ''), CONVERT(nvarchar(50), s.RatePlanId)) AS RatePlanName,
                   CASE WHEN COL_LENGTH('dbo.RoomInventories', 'AvailableRooms') IS NULL THEN NULL ELSE ri.AvailableRooms END AS PmsRoomsToSell,
                   s.LastPushedRoomsToSell,
                   rrc.BaseRate AS PmsRateAmount,
                   s.LastPushedRateAmount,
                   COALESCE(rrc.StopSell, ri.StopSell) AS StopSell,
                   s.LastPushedStopSell,
                   CASE WHEN s.LastFailedSyncOnUtc IS NOT NULL AND (s.LastSuccessfulSyncOnUtc IS NULL OR s.LastFailedSyncOnUtc > s.LastSuccessfulSyncOnUtc) THEN 'Failed'
                        WHEN s.LastSuccessfulSyncOnUtc IS NOT NULL THEN 'Success'
                        ELSE 'Unknown' END AS LastSyncStatus,
                   COALESCE(s.LastSuccessfulSyncOnUtc, s.LastFailedSyncOnUtc) AS LastSyncTimeUtc,
                   CAST(CASE
                        WHEN ISNULL(ri.AvailableRooms, -2147483648) <> ISNULL(s.LastPushedRoomsToSell, -2147483648) THEN 1
                        WHEN ISNULL(rrc.BaseRate, -2147483648) <> ISNULL(s.LastPushedRateAmount, -2147483648) THEN 1
                        WHEN ISNULL(CAST(COALESCE(rrc.StopSell, ri.StopSell) AS int), -1) <> ISNULL(CAST(s.LastPushedStopSell AS int), -1) THEN 1
                        ELSE 0 END AS bit) AS HasMismatch
            FROM dbo.OtaAriSyncStates s
            LEFT JOIN dbo.RoomTypes rt ON rt.RoomTypeId = s.RoomTypeId
            LEFT JOIN dbo.RatePlans rp ON rp.Id = s.RatePlanId
            LEFT JOIN dbo.RoomInventories ri ON ri.HotelId = s.HotelId AND ri.RoomTypeId = s.RoomTypeId AND ri.InventoryDate = s.InventoryDate
            LEFT JOIN dbo.RoomRateCalendars rrc ON rrc.HotelId = s.HotelId AND rrc.RoomTypeId = s.RoomTypeId AND rrc.RatePlanId = s.RatePlanId AND rrc.RateDate = s.InventoryDate
            WHERE s.HotelId = @HotelId
              AND s.OtaConnectionId = @OtaConnectionId
              AND s.InventoryDate BETWEEN @FromDate AND @ToDate
              AND (@RoomTypeId IS NULL OR s.RoomTypeId = @RoomTypeId)
              AND (@RatePlanId IS NULL OR s.RatePlanId = @RatePlanId)
              AND (
                    @MismatchOnly = 0
                    OR ISNULL(ri.AvailableRooms, -2147483648) <> ISNULL(s.LastPushedRoomsToSell, -2147483648)
                    OR ISNULL(rrc.BaseRate, -2147483648) <> ISNULL(s.LastPushedRateAmount, -2147483648)
                    OR ISNULL(CAST(COALESCE(rrc.StopSell, ri.StopSell) AS int), -1) <> ISNULL(CAST(s.LastPushedStopSell AS int), -1)
                  )
            ORDER BY s.InventoryDate, RoomTypeName, RatePlanName;
            """,
            query,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Guid> RecordErrorAsync(RecordOtaErrorCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaErrorLogs
                (OtaErrorLogId, HotelId, OtaConnectionId, OtaChannelId, ErrorSource, Severity,
                 ErrorCode, ErrorMessage, RelatedEntityType, RelatedEntityId)
            VALUES
                (@Id, @HotelId, @OtaConnectionId, @OtaChannelId, @ErrorSource, @Severity,
                 @ErrorCode, @ErrorMessage, @RelatedEntityType, @RelatedEntityId);
            """,
            new
            {
                Id = id,
                command.HotelId,
                command.OtaConnectionId,
                command.OtaChannelId,
                command.ErrorSource,
                command.Severity,
                command.ErrorCode,
                command.ErrorMessage,
                command.RelatedEntityType,
                command.RelatedEntityId
            },
            cancellationToken: cancellationToken));
        return id;
    }

    public async Task<PagedResult<OtaGoLiveChecklistRecord>> ListGoLiveChecklistsAsync(OtaGoLiveChecklistQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildGoLiveChecklistWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = (await connection.QueryAsync<OtaGoLiveChecklistRecord>(new CommandDefinition(
            GoLiveChecklistSelect() + $" {where} ORDER BY g.ModifiedOnUtc DESC, g.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaGoLiveChecklistRecord> { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaGoLiveChecklistRecord?> GetGoLiveChecklistAsync(Guid checklistId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaGoLiveChecklistRecord>(new CommandDefinition(
            GoLiveChecklistSelect() + " WHERE g.ChecklistId = @ChecklistId;",
            new { ChecklistId = checklistId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaGoLiveChecklistRecord?> GetGoLiveChecklistByConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaGoLiveChecklistRecord>(new CommandDefinition(
            GoLiveChecklistSelect() + " WHERE g.OtaConnectionId = @ConnectionId;",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaGoLiveChecklistRecord?> CreateGoLiveChecklistAsync(CreateOtaGoLiveChecklistCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var existing = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT ChecklistId FROM dbo.OtaGoLiveChecklists WHERE OtaConnectionId = @OtaConnectionId;",
            new { command.OtaConnectionId },
            cancellationToken: cancellationToken));

        if (existing.HasValue)
        {
            return await GetGoLiveChecklistAsync(existing.Value, cancellationToken);
        }

        var id = Guid.NewGuid();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaGoLiveChecklists
                (ChecklistId, OtaConnectionId, HotelId, OtaChannelId, Notes, CreatedBy)
            SELECT @ChecklistId, c.OtaConnectionId, c.HotelId, c.OtaChannelId, @Notes, @ActorId
            FROM dbo.OtaHotelConnections c
            WHERE c.OtaConnectionId = @OtaConnectionId;
            """,
            new { ChecklistId = id, command.OtaConnectionId, command.Notes, command.ActorId },
            cancellationToken: cancellationToken));

        return await GetGoLiveChecklistAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<OtaGoLiveChecklistItemRecord>> ListGoLiveChecklistItemsAsync(Guid checklistId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaGoLiveChecklistItemRecord>(new CommandDefinition(
            """
            SELECT ChecklistItemId, ChecklistId, ItemCode, Category, Requirement, IsRequired,
                   ItemStatus, Evidence, LastCheckedOnUtc, FailureReason, SortOrder
            FROM dbo.OtaGoLiveChecklistItems
            WHERE ChecklistId = @ChecklistId
            ORDER BY SortOrder, Category, ItemCode;
            """,
            new { ChecklistId = checklistId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<OtaGoLiveChecklistItemRecord> UpsertGoLiveChecklistItemAsync(UpsertOtaGoLiveChecklistItemCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            MERGE dbo.OtaGoLiveChecklistItems AS target
            USING (SELECT @ChecklistId AS ChecklistId, @ItemCode AS ItemCode) AS source
               ON target.ChecklistId = source.ChecklistId AND target.ItemCode = source.ItemCode
            WHEN MATCHED THEN
                UPDATE SET Category = @Category,
                           Requirement = @Requirement,
                           IsRequired = @IsRequired,
                           ItemStatus = @ItemStatus,
                           Evidence = @Evidence,
                           LastCheckedOnUtc = SYSUTCDATETIME(),
                           FailureReason = @FailureReason,
                           SortOrder = @SortOrder,
                           ModifiedOnUtc = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN
                INSERT (ChecklistId, ItemCode, Category, Requirement, IsRequired, ItemStatus,
                        Evidence, LastCheckedOnUtc, FailureReason, SortOrder)
                VALUES (@ChecklistId, @ItemCode, @Category, @Requirement, @IsRequired, @ItemStatus,
                        @Evidence, SYSUTCDATETIME(), @FailureReason, @SortOrder);
            """,
            command,
            cancellationToken: cancellationToken));

        return await connection.QuerySingleAsync<OtaGoLiveChecklistItemRecord>(new CommandDefinition(
            """
            SELECT ChecklistItemId, ChecklistId, ItemCode, Category, Requirement, IsRequired,
                   ItemStatus, Evidence, LastCheckedOnUtc, FailureReason, SortOrder
            FROM dbo.OtaGoLiveChecklistItems
            WHERE ChecklistId = @ChecklistId AND ItemCode = @ItemCode;
            """,
            new { command.ChecklistId, command.ItemCode },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaGoLiveChecklistRecord?> UpdateGoLiveChecklistStatusAsync(UpdateOtaGoLiveChecklistStatusCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaGoLiveChecklists
            SET ChecklistStatus = @ChecklistStatus,
                ReadinessScore = COALESCE(@ReadinessScore, ReadinessScore),
                LastValidatedOnUtc = CASE WHEN @ReadinessScore IS NULL THEN LastValidatedOnUtc ELSE SYSUTCDATETIME() END,
                ApprovedBy = COALESCE(@ApprovedBy, ApprovedBy),
                ApprovedOnUtc = COALESCE(@ApprovedOnUtc, ApprovedOnUtc),
                LiveOnUtc = COALESCE(@LiveOnUtc, LiveOnUtc),
                SuspendedOnUtc = COALESCE(@SuspendedOnUtc, SuspendedOnUtc),
                DisabledOnUtc = COALESCE(@DisabledOnUtc, DisabledOnUtc),
                Notes = COALESCE(@Notes, Notes),
                ModifiedBy = @ActorId,
                ModifiedOnUtc = SYSUTCDATETIME()
            WHERE ChecklistId = @ChecklistId;
            """,
            command,
            cancellationToken: cancellationToken));

        return await GetGoLiveChecklistAsync(command.ChecklistId, cancellationToken);
    }

    public async Task<OtaGoLiveHistoryRecord> AddGoLiveHistoryAsync(AddOtaGoLiveHistoryCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaGoLiveHistory
                (OtaGoLiveHistoryId, ChecklistId, OtaConnectionId, Action, FromStatus, ToStatus, Note, ActorId)
            VALUES
                (@OtaGoLiveHistoryId, @ChecklistId, @OtaConnectionId, @Action, @FromStatus, @ToStatus, @Note, @ActorId);
            """,
            new { OtaGoLiveHistoryId = id, command.ChecklistId, command.OtaConnectionId, command.Action, command.FromStatus, command.ToStatus, command.Note, command.ActorId },
            cancellationToken: cancellationToken));

        return await connection.QuerySingleAsync<OtaGoLiveHistoryRecord>(new CommandDefinition(
            """
            SELECT OtaGoLiveHistoryId, ChecklistId, OtaConnectionId, Action, FromStatus,
                   ToStatus, Note, ActorId, CreatedOnUtc
            FROM dbo.OtaGoLiveHistory
            WHERE OtaGoLiveHistoryId = @Id;
            """,
            new { Id = id },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OtaGoLiveHistoryRecord>> ListGoLiveHistoryAsync(Guid checklistId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var rows = await connection.QueryAsync<OtaGoLiveHistoryRecord>(new CommandDefinition(
            """
            SELECT OtaGoLiveHistoryId, ChecklistId, OtaConnectionId, Action, FromStatus,
                   ToStatus, Note, ActorId, CreatedOnUtc
            FROM dbo.OtaGoLiveHistory
            WHERE ChecklistId = @ChecklistId
            ORDER BY CreatedOnUtc DESC;
            """,
            new { ChecklistId = checklistId },
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<OtaTestScenarioRecord>> ListTestScenariosAsync(OtaTestScenarioQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.ActiveOnly) where.Append(" AND Status = 'Active'");
        if (!string.IsNullOrWhiteSpace(query.ChannelCode)) { where.Append(" AND (ChannelCode IS NULL OR ChannelCode = @ChannelCode)"); parameters.Add("ChannelCode", query.ChannelCode.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(query.Category)) { where.Append(" AND Category = @Category"); parameters.Add("Category", query.Category.Trim()); }

        var rows = await connection.QueryAsync<OtaTestScenarioRecord>(new CommandDefinition(
            $"""
            SELECT OtaTestScenarioId, ScenarioCode, ScenarioName, ChannelCode, Category,
                   IsRequired, ExpectedResult, SortOrder, Status
            FROM dbo.OtaTestScenarios
            {where}
            ORDER BY SortOrder, ScenarioName;
            """,
            parameters,
            cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<OtaTestScenarioRecord?> GetTestScenarioAsync(Guid scenarioId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaTestScenarioRecord>(new CommandDefinition(
            """
            SELECT OtaTestScenarioId, ScenarioCode, ScenarioName, ChannelCode, Category,
                   IsRequired, ExpectedResult, SortOrder, Status
            FROM dbo.OtaTestScenarios
            WHERE OtaTestScenarioId = @ScenarioId;
            """,
            new { ScenarioId = scenarioId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaTestScenarioRunRecord> CreateTestScenarioRunAsync(CreateOtaTestScenarioRunCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaTestScenarioRuns
                (OtaTestScenarioRunId, OtaTestScenarioId, OtaConnectionId, HotelId, RunStatus, RequestPayload, ExecutedBy)
            VALUES
                (@OtaTestScenarioRunId, @OtaTestScenarioId, @OtaConnectionId, @HotelId, @RunStatus, @RequestPayload, @ExecutedBy);
            """,
            new { OtaTestScenarioRunId = id, command.OtaTestScenarioId, command.OtaConnectionId, command.HotelId, command.RunStatus, command.RequestPayload, command.ExecutedBy },
            cancellationToken: cancellationToken));

        return await GetTestScenarioRunAsync(connection, id, cancellationToken) ?? new OtaTestScenarioRunRecord { OtaTestScenarioRunId = id };
    }

    public async Task<OtaTestScenarioRunRecord?> UpdateTestScenarioRunAsync(UpdateOtaTestScenarioRunCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaTestScenarioRuns
            SET RunStatus = @RunStatus,
                CompletedOnUtc = SYSUTCDATETIME(),
                DurationMs = DATEDIFF(MILLISECOND, StartedOnUtc, SYSUTCDATETIME()),
                ResponsePayload = @ResponsePayload,
                ErrorMessage = @ErrorMessage,
                ProviderCorrelationId = @ProviderCorrelationId
            WHERE OtaTestScenarioRunId = @OtaTestScenarioRunId;
            """,
            command,
            cancellationToken: cancellationToken));

        return await GetTestScenarioRunAsync(connection, command.OtaTestScenarioRunId, cancellationToken);
    }

    public async Task<PagedResult<OtaTestScenarioRunRecord>> ListTestScenarioRunsAsync(OtaTestScenarioRunQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildTestScenarioRunWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = (await connection.QueryAsync<OtaTestScenarioRunRecord>(new CommandDefinition(
            TestScenarioRunSelect() + $" {where} ORDER BY r.StartedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaTestScenarioRunRecord> { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0, PageNumber = page, PageSize = pageSize };
    }

    public async Task<PagedResult<OtaConnectionHealthSnapshotRecord>> ListConnectionHealthSnapshotsAsync(OtaConnectionHealthQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildConnectionHealthWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = (await connection.QueryAsync<OtaConnectionHealthSnapshotRecord>(new CommandDefinition(
            ConnectionHealthSelect() + $" {where} ORDER BY h.CapturedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaConnectionHealthSnapshotRecord> { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0, PageNumber = page, PageSize = pageSize };
    }

    public async Task<OtaConnectionHealthSnapshotRecord?> GetLatestConnectionHealthSnapshotAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<OtaConnectionHealthSnapshotRecord>(new CommandDefinition(
            ConnectionHealthSelect() + " WHERE h.OtaConnectionHealthSnapshotId = (SELECT TOP (1) hs.OtaConnectionHealthSnapshotId FROM dbo.OtaConnectionHealthSnapshots hs WHERE hs.OtaConnectionId = @ConnectionId ORDER BY hs.CapturedOnUtc DESC);",
            new { ConnectionId = connectionId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaConnectionHealthSnapshotRecord> CreateConnectionHealthSnapshotAsync(CreateOtaConnectionHealthSnapshotCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaConnectionHealthSnapshots
                (OtaConnectionHealthSnapshotId, OtaConnectionId, HotelId, OtaChannelId,
                 HealthStatus, CredentialStatus, MappingStatus, AriStatus, BookingImportStatus,
                 AlertCount, FailedSyncCount, PendingSyncCount, NeedsReviewCount,
                 LastSuccessfulSyncOnUtc, LastSuccessfulImportOnUtc, LastFailureOnUtc,
                 LatestErrorCode, LatestErrorMessage)
            VALUES
                (@OtaConnectionHealthSnapshotId, @OtaConnectionId, @HotelId, @OtaChannelId,
                 @HealthStatus, @CredentialStatus, @MappingStatus, @AriStatus, @BookingImportStatus,
                 @AlertCount, @FailedSyncCount, @PendingSyncCount, @NeedsReviewCount,
                 @LastSuccessfulSyncOnUtc, @LastSuccessfulImportOnUtc, @LastFailureOnUtc,
                 @LatestErrorCode, @LatestErrorMessage);
            """,
            new
            {
                OtaConnectionHealthSnapshotId = id,
                command.OtaConnectionId,
                command.HotelId,
                command.OtaChannelId,
                command.HealthStatus,
                command.CredentialStatus,
                command.MappingStatus,
                command.AriStatus,
                command.BookingImportStatus,
                command.AlertCount,
                command.FailedSyncCount,
                command.PendingSyncCount,
                command.NeedsReviewCount,
                command.LastSuccessfulSyncOnUtc,
                command.LastSuccessfulImportOnUtc,
                command.LastFailureOnUtc,
                command.LatestErrorCode,
                command.LatestErrorMessage
            },
            cancellationToken: cancellationToken));

        return await connection.QuerySingleAsync<OtaConnectionHealthSnapshotRecord>(new CommandDefinition(
            ConnectionHealthSelect() + " WHERE h.OtaConnectionHealthSnapshotId = @Id;",
            new { Id = id },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaMonitoringDashboardRecord> GetMonitoringDashboardAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleAsync<OtaMonitoringDashboardRecord>(new CommandDefinition(
            """
            WITH latest AS
            (
                SELECT h.*, ROW_NUMBER() OVER (PARTITION BY h.OtaConnectionId ORDER BY h.CapturedOnUtc DESC) AS rn
                FROM dbo.OtaConnectionHealthSnapshots h
                WHERE (@HotelId IS NULL OR h.HotelId = @HotelId)
            )
            SELECT COUNT(1) AS TotalConnections,
                   COALESCE(SUM(CASE WHEN HealthStatus = 'Healthy' THEN 1 ELSE 0 END), 0) AS HealthyConnections,
                   COALESCE(SUM(CASE WHEN HealthStatus IN ('Degraded','Warning') THEN 1 ELSE 0 END), 0) AS DegradedConnections,
                   COALESCE(SUM(CASE WHEN HealthStatus IN ('Down','Error','Suspended','Disabled','NotConfigured') THEN 1 ELSE 0 END), 0) AS DownConnections,
                   (SELECT COUNT(1) FROM dbo.OtaOperationalAlerts a WHERE (@HotelId IS NULL OR a.HotelId = @HotelId) AND a.AlertStatus IN ('Open','Acknowledged','Escalated')) AS OpenAlerts,
                   (SELECT COUNT(1) FROM dbo.OtaOperationalAlerts a WHERE (@HotelId IS NULL OR a.HotelId = @HotelId) AND a.AlertStatus IN ('Open','Acknowledged','Escalated') AND a.Severity = 'Critical') AS CriticalAlerts,
                   COALESCE(SUM(FailedSyncCount), 0) AS FailedSyncCount,
                   COALESCE(SUM(PendingSyncCount), 0) AS PendingSyncCount,
                   MAX(CapturedOnUtc) AS LastCapturedOnUtc
            FROM latest
            WHERE rn = 1;
            """,
            new { HotelId = hotelId },
            cancellationToken: cancellationToken));
    }

    public async Task<PagedResult<OtaOperationalAlertRecord>> ListOperationalAlertsAsync(OtaOperationalAlertQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        var parameters = new DynamicParameters();
        var where = BuildOperationalAlertWhere(query, parameters);
        var page = NormalizePage(query.PageNumber);
        var pageSize = NormalizePageSize(query.PageSize);
        parameters.Add("Offset", (page - 1) * pageSize);
        parameters.Add("PageSize", pageSize);

        var rows = (await connection.QueryAsync<OtaOperationalAlertRecord>(new CommandDefinition(
            OperationalAlertSelect() + $" {where} ORDER BY a.CreatedOnUtc DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;",
            parameters,
            cancellationToken: cancellationToken))).ToList();

        return new PagedResult<OtaOperationalAlertRecord> { Items = rows, TotalCount = rows.FirstOrDefault()?.TotalCount ?? 0, PageNumber = page, PageSize = pageSize };
    }

    public async Task<bool> HasActiveOperationalAlertRecipientAsync(Guid hotelId, Guid connectionId, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM dbo.OtaOperationalAlertRecipients r
            WHERE r.HotelId = @HotelId
              AND (r.OtaConnectionId IS NULL OR r.OtaConnectionId = @ConnectionId)
              AND r.IsActive = 1;
            """,
            new { HotelId = hotelId, ConnectionId = connectionId },
            cancellationToken: cancellationToken)) > 0;
    }

    public async Task<OtaOperationalAlertRecord> UpsertOperationalAlertAsync(UpsertOtaOperationalAlertCommand command, CancellationToken cancellationToken = default)
    {
        var id = command.OtaOperationalAlertId.GetValueOrDefault(Guid.NewGuid());
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            MERGE dbo.OtaOperationalAlerts AS target
            USING (SELECT @OtaOperationalAlertId AS OtaOperationalAlertId) AS source
               ON target.OtaOperationalAlertId = source.OtaOperationalAlertId
            WHEN MATCHED THEN
                UPDATE SET OtaConnectionId = @OtaConnectionId,
                           HotelId = @HotelId,
                           OtaChannelId = @OtaChannelId,
                           AlertType = @AlertType,
                           Severity = @Severity,
                           AlertStatus = @AlertStatus,
                           Title = @Title,
                           Message = @Message,
                           RelatedEntityType = @RelatedEntityType,
                           RelatedEntityId = @RelatedEntityId
            WHEN NOT MATCHED THEN
                INSERT (OtaOperationalAlertId, OtaConnectionId, HotelId, OtaChannelId, AlertType,
                        Severity, AlertStatus, Title, Message, RelatedEntityType, RelatedEntityId)
                VALUES (@OtaOperationalAlertId, @OtaConnectionId, @HotelId, @OtaChannelId, @AlertType,
                        @Severity, @AlertStatus, @Title, @Message, @RelatedEntityType, @RelatedEntityId);
            """,
            new
            {
                OtaOperationalAlertId = id,
                command.OtaConnectionId,
                command.HotelId,
                command.OtaChannelId,
                command.AlertType,
                command.Severity,
                command.AlertStatus,
                command.Title,
                command.Message,
                command.RelatedEntityType,
                command.RelatedEntityId
            },
            cancellationToken: cancellationToken));

        return await connection.QuerySingleAsync<OtaOperationalAlertRecord>(new CommandDefinition(
            OperationalAlertSelect() + " WHERE a.OtaOperationalAlertId = @Id;",
            new { Id = id },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaOperationalAlertRecord?> UpdateOperationalAlertStatusAsync(UpdateOtaOperationalAlertStatusCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaOperationalAlerts
            SET AlertStatus = @AlertStatus,
                AcknowledgedBy = CASE WHEN @AlertStatus IN ('Acknowledged','Escalated') THEN @ActorId ELSE AcknowledgedBy END,
                AcknowledgedOnUtc = CASE WHEN @AlertStatus IN ('Acknowledged','Escalated') THEN SYSUTCDATETIME() ELSE AcknowledgedOnUtc END,
                ResolvedBy = CASE WHEN @AlertStatus IN ('Resolved','Dismissed') THEN @ActorId ELSE ResolvedBy END,
                ResolvedOnUtc = CASE WHEN @AlertStatus IN ('Resolved','Dismissed') THEN SYSUTCDATETIME() ELSE ResolvedOnUtc END,
                ResolutionNote = COALESCE(@ResolutionNote, ResolutionNote)
            WHERE OtaOperationalAlertId = @OtaOperationalAlertId;
            """,
            command,
            cancellationToken: cancellationToken));

        return await connection.QuerySingleOrDefaultAsync<OtaOperationalAlertRecord>(new CommandDefinition(
            OperationalAlertSelect() + " WHERE a.OtaOperationalAlertId = @Id;",
            new { Id = command.OtaOperationalAlertId },
            cancellationToken: cancellationToken));
    }

    public async Task<OtaSupportActionRecord> RecordSupportActionAsync(RecordOtaSupportActionCommand command, CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO dbo.OtaSupportActionAudit
                (OtaSupportActionId, OtaConnectionId, HotelId, ActionType, ActionStatus, RequestJson, CreatedBy)
            VALUES
                (@OtaSupportActionId, @OtaConnectionId, @HotelId, @ActionType, @ActionStatus, @RequestJson, @ActorId);
            """,
            new { OtaSupportActionId = id, command.OtaConnectionId, command.HotelId, command.ActionType, command.ActionStatus, command.RequestJson, command.ActorId },
            cancellationToken: cancellationToken));

        return await GetSupportActionAsync(connection, id, cancellationToken) ?? new OtaSupportActionRecord { OtaSupportActionId = id };
    }

    public async Task<OtaSupportActionRecord?> UpdateSupportActionAsync(UpdateOtaSupportActionCommand command, CancellationToken cancellationToken = default)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE dbo.OtaSupportActionAudit
            SET ActionStatus = @ActionStatus,
                ResultJson = @ResultJson,
                ErrorMessage = @ErrorMessage,
                CompletedOnUtc = SYSUTCDATETIME()
            WHERE OtaSupportActionId = @OtaSupportActionId;
            """,
            command,
            cancellationToken: cancellationToken));

        return await GetSupportActionAsync(connection, command.OtaSupportActionId, cancellationToken);
    }

    private IDbConnection CreateConnection() => _db.CreateConnection();

    private static async Task<OtaTestScenarioRunRecord?> GetTestScenarioRunAsync(IDbConnection connection, Guid scenarioRunId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<OtaTestScenarioRunRecord>(new CommandDefinition(
            TestScenarioRunSelect() + " WHERE r.OtaTestScenarioRunId = @ScenarioRunId;",
            new { ScenarioRunId = scenarioRunId },
            cancellationToken: cancellationToken));

    private static async Task<OtaSupportActionRecord?> GetSupportActionAsync(IDbConnection connection, Guid supportActionId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<OtaSupportActionRecord>(new CommandDefinition(
            """
            SELECT OtaSupportActionId, OtaConnectionId, HotelId, ActionType, ActionStatus,
                   RequestJson, ResultJson, ErrorMessage, CreatedBy, CreatedOnUtc, CompletedOnUtc
            FROM dbo.OtaSupportActionAudit
            WHERE OtaSupportActionId = @SupportActionId;
            """,
            new { SupportActionId = supportActionId },
            cancellationToken: cancellationToken));

    private static async Task<OtaHotelConnectionRecord?> GetConnectionAsync(IDbConnection connection, IDbTransaction? transaction, Guid connectionId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<OtaHotelConnectionRecord>(new CommandDefinition(
            ConnectionSelect() + " WHERE c.OtaConnectionId = @ConnectionId;",
            new { ConnectionId = connectionId },
            transaction,
            cancellationToken: cancellationToken));

    private static async Task<Guid> ConnectionHotelIdAsync(IDbConnection connection, IDbTransaction transaction, Guid connectionId, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<Guid?>(new CommandDefinition(
            "SELECT HotelId FROM dbo.OtaHotelConnections WHERE OtaConnectionId = @ConnectionId;",
            new { ConnectionId = connectionId },
            transaction,
            cancellationToken: cancellationToken)) ?? throw new InvalidOperationException("OTA connection was not found.");

    private static async Task<int> CountAsync(IDbConnection connection, string from, string where, DynamicParameters parameters, CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(1) FROM {from} {where};", parameters, cancellationToken: cancellationToken));

    private static async Task<GoMmtSettlementRecord?> GetGoMmtSettlementAsync(IDbConnection connection, Guid settlementRecordId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<GoMmtSettlementRecord>(new CommandDefinition(
            GoMmtSettlementSelect() + " WHERE s.OtaSettlementRecordId = @SettlementRecordId AND ch.ChannelCode = 'GO_MMT';",
            new { SettlementRecordId = settlementRecordId },
            cancellationToken: cancellationToken));

    private static async Task<GoMmtInvoiceUploadRecord?> GetGoMmtInvoiceUploadAsync(IDbConnection connection, Guid invoiceUploadRecordId, CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<GoMmtInvoiceUploadRecord>(new CommandDefinition(
            GoMmtInvoiceUploadSelect() + " WHERE i.OtaInvoiceUploadRecordId = @InvoiceUploadRecordId AND ch.ChannelCode = 'GO_MMT';",
            new { InvoiceUploadRecordId = invoiceUploadRecordId },
            cancellationToken: cancellationToken));

    private static string ConnectionSelect() =>
        """
        SELECT c.OtaConnectionId, c.HotelId, c.OtaChannelId, ch.ChannelCode, ch.ChannelName,
               c.ExternalHotelCode, c.Environment, c.ConnectionName, c.CredentialReference,
               c.WebhookSecretReference, c.CertificateReference, c.ProviderMode, c.ApiBaseUrl,
               c.OAuthClientIdReference, c.OAuthClientSecretReference, c.AccessTokenCacheKey,
               c.AccessTokenExpiresOnUtc, c.AgodaApiVersion,
               COALESCE(NULLIF(c.ExpediaReservationManagementMode, ''), NULL) AS ReservationManagementMode,
               c.WhitelistedIpNotes,
               c.MaxRequestsPerHour, c.MaxRequestsPerDay, c.BookingPollingIntervalMinutes,
               c.AriBatchSizeLimitBytes, c.AutoConfirmOtaBookings,
               c.AutoApplyOtaModifications, c.AutoCancelOnOtaCancellation, c.IsAriSyncEnabled,
               c.IsReservationImportEnabled, c.AutoSyncAvailability, c.AutoSyncRates,
               c.AutoSyncRestrictions, c.AriSyncDelaySeconds, c.AriSyncHorizonDays,
               c.FullRefreshSchedule, c.AriRetryMaxAttempts, c.RateSyncMode,
               c.RestrictionSyncMode, c.SkipSourceOtaAfterOtaBookingImport,
               c.AutoApplyLowRiskModifications, c.AutoApplyMediumRiskModifications,
               c.AutoApplyHighRiskModifications, c.ModificationPriceToleranceAmount,
               c.ModificationPriceTolerancePercentage, c.RequireApprovalForDateChange,
               c.RequireApprovalForRoomTypeChange, c.RequireApprovalForPriceChange,
               c.RequireApprovalForCheckedInBooking,
               c.RetryMaxAttempts, c.Status,
               c.LastSuccessfulSyncOnUtc, c.LastSuccessfulImportOnUtc, c.CreatedOnUtc, c.ModifiedOnUtc,
               c.RowVersion
        FROM dbo.OtaHotelConnections c
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
        """;

    private static string AgodaSettingsSelect() =>
        """
        SELECT c.OtaConnectionId, c.HotelId, c.OtaChannelId, ch.ChannelCode,
               c.ExternalHotelCode, c.Status AS ConnectionStatus, c.Environment,
               COALESCE(NULLIF(c.ProviderMode, ''), 'YCS') AS ProviderMode,
               COALESCE(NULLIF(c.AgodaApiVersion, ''), 'YCS5') AS AgodaApiVersion,
               c.ApiBaseUrl, c.OAuthClientIdReference, c.OAuthClientSecretReference,
               c.AccessTokenCacheKey, c.AccessTokenExpiresOnUtc, c.WhitelistedIpNotes,
               c.AutoSyncAvailability AS AvailabilitySyncEnabled,
               c.AutoSyncRates AS RateSyncEnabled,
               c.AutoSyncRestrictions AS RestrictionSyncEnabled,
               c.IsReservationImportEnabled AS BookingImportEnabled,
               c.IsReservationImportEnabled AS CancellationImportEnabled,
               c.AutoApplyOtaModifications AS ModificationImportEnabled,
               c.AutoConfirmOtaBookings AS AutoConfirmAgodaBookings,
               c.AutoCancelOnOtaCancellation AS AutoCancelOnAgodaCancellation,
               c.AutoApplyOtaModifications AS AutoApplyAgodaModifications,
               c.BookingPollingIntervalMinutes, c.MaxRequestsPerHour, c.MaxRequestsPerDay,
               c.AriBatchSizeLimitBytes, c.LastSuccessfulSyncOnUtc, c.LastSuccessfulImportOnUtc,
               c.RowVersion
        FROM dbo.OtaHotelConnections c
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
        """;

    private static string ExpediaSettingsSelect() =>
        """
        SELECT c.OtaConnectionId, c.HotelId, c.OtaChannelId, ch.ChannelCode,
               c.ExternalHotelCode, c.Status AS ConnectionStatus, c.Environment,
               COALESCE(NULLIF(c.ProviderMode, ''), 'EXPEDIA_CONNECT') AS ProviderMode,
               COALESCE(NULLIF(c.ExpediaReservationManagementMode, ''), 'BookingNotification') AS ReservationManagementMode,
               c.ApiBaseUrl, c.CredentialReference, c.WebhookSecretReference,
               COALESCE(c.ExpediaProductApiEnabled, 1) AS ProductApiEnabled,
               c.AutoSyncAvailability AS AvailabilitySyncEnabled,
               c.AutoSyncRates AS RateSyncEnabled,
               c.AutoSyncRestrictions AS RestrictionSyncEnabled,
               c.IsReservationImportEnabled AS BookingImportEnabled,
               c.IsReservationImportEnabled AS CancellationImportEnabled,
               c.AutoApplyOtaModifications AS ModificationImportEnabled,
               c.AutoConfirmOtaBookings AS AutoConfirmExpediaBookings,
               c.AutoCancelOnOtaCancellation AS AutoCancelOnExpediaCancellation,
               c.AutoApplyOtaModifications AS AutoApplyExpediaModifications,
               COALESCE(NULLIF(c.RateSyncMode, ''), 'SellRate') AS RateTransmissionType,
               c.BookingPollingIntervalMinutes, c.MaxRequestsPerHour, c.MaxRequestsPerDay,
               c.AriBatchSizeLimitBytes, c.LastSuccessfulSyncOnUtc, c.LastSuccessfulImportOnUtc,
               c.RowVersion
        FROM dbo.OtaHotelConnections c
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
        """;

    private static string GoMmtSettingsSelect() =>
        """
        SELECT c.OtaConnectionId, c.HotelId, c.OtaChannelId, ch.ChannelCode,
               c.ExternalHotelCode, c.GoMmtExternalHotelName AS ExternalHotelName,
               c.Status AS ConnectionStatus, c.Environment,
               COALESCE(NULLIF(c.ProviderMode, ''), 'Manual') AS ProviderMode,
               COALESCE(NULLIF(c.GoMmtBrandMappingMode, ''), 'PayloadBrand') AS BrandMappingMode,
               c.ApiBaseUrl, c.CredentialReference AS AccessTokenReference, c.WebhookSecretReference,
               c.GoMmtApprovedApiContractVersion AS ApprovedApiContractVersion,
               COALESCE(c.GoMmtEnableMakeMyTrip, 1) AS EnableMakeMyTrip,
               COALESCE(c.GoMmtEnableGoibibo, 1) AS EnableGoibibo,
               c.AutoSyncAvailability AS PushAvailabilityEnabled,
               c.AutoSyncRates AS PushRatesEnabled,
               c.AutoSyncRestrictions AS PushRestrictionsEnabled,
               c.IsReservationImportEnabled AS BookingImportEnabled,
               c.IsReservationImportEnabled AS CancellationImportEnabled,
               c.AutoApplyOtaModifications AS ModificationImportEnabled,
               COALESCE(c.GoMmtPaymentStatusImportEnabled, 0) AS PaymentStatusImportEnabled,
               COALESCE(c.GoMmtSettlementImportEnabled, 0) AS SettlementImportEnabled,
               COALESCE(c.GoMmtGstInvoiceUploadEnabled, 0) AS GstInvoiceUploadEnabled,
               COALESCE(c.GoMmtManualGstTrackingEnabled, 1) AS ManualGstTrackingEnabled,
               c.AutoCancelOnOtaCancellation, c.AutoApplyOtaModifications,
               c.BookingPollingIntervalMinutes, c.AriBatchSizeLimitBytes,
               c.LastSuccessfulSyncOnUtc, c.LastSuccessfulImportOnUtc,
               c.GoMmtLastPaymentStatusPullOnUtc AS LastPaymentStatusPullOnUtc,
               c.GoMmtLastInvoiceUploadOnUtc AS LastInvoiceUploadOnUtc,
               c.RowVersion
        FROM dbo.OtaHotelConnections c
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
        """;

    private static string AriSettingsSelect() =>
        """
        SELECT c.OtaConnectionId, c.HotelId, c.OtaChannelId, ch.ChannelCode, c.Status,
               c.IsAriSyncEnabled, c.AutoSyncAvailability, c.AutoSyncRates, c.AutoSyncRestrictions,
               c.AriSyncDelaySeconds, c.AriSyncHorizonDays, c.FullRefreshSchedule,
               c.AriRetryMaxAttempts, c.RateSyncMode, c.RestrictionSyncMode,
               c.SkipSourceOtaAfterOtaBookingImport, c.LastSuccessfulSyncOnUtc
        FROM dbo.OtaHotelConnections c
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
        """;

    private static string ModificationSettingsSelect() =>
        """
        SELECT c.OtaConnectionId, c.HotelId, c.OtaChannelId, ch.ChannelCode, c.Status,
               c.AutoApplyLowRiskModifications, c.AutoApplyMediumRiskModifications,
               c.AutoApplyHighRiskModifications, c.ModificationPriceToleranceAmount,
               c.ModificationPriceTolerancePercentage, c.RequireApprovalForDateChange,
               c.RequireApprovalForRoomTypeChange, c.RequireApprovalForPriceChange,
               c.RequireApprovalForCheckedInBooking, c.RowVersion
        FROM dbo.OtaHotelConnections c
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = c.OtaChannelId
        """;

    private static string RoomMappingSelect() =>
        """
        SELECT m.OtaRoomTypeMappingId, m.OtaConnectionId, m.HotelId, m.ExternalRoomTypeCode,
               m.ExternalRoomTypeName, m.ExternalProductCode, m.ExternalProductName,
               m.RoomTypeId, CAST(NULL AS nvarchar(150)) AS RoomTypeName,
               m.IsActive, m.LastVerifiedOnUtc
        FROM dbo.OtaRoomTypeMappings m
        """;

    private static string RateMappingSelect() =>
        """
        SELECT m.OtaRatePlanMappingId, m.OtaConnectionId, m.OtaRoomTypeMappingId, m.HotelId,
               m.ExternalRoomTypeCode, m.ExternalRatePlanCode, m.ExternalRatePlanName,
               m.ExternalProductCode, m.ExternalProductName,
               m.ExternalPackageCode, m.ExternalPackageName, m.ExternalMealPlanCode,
               m.ExternalInclusionCode, m.IsLinkedRate, m.LinkedRateRuleJson,
               m.RatePlanId, CAST(NULL AS nvarchar(150)) AS RatePlanName, m.OccupancyCode, m.PricingMode,
               m.IsActive, m.LastVerifiedOnUtc
        FROM dbo.OtaRatePlanMappings m
        """;

    private static string QueueSelect() =>
        """
        SELECT q.OtaSyncQueueId, q.OtaConnectionId, q.HotelId, q.OtaChannelId, ch.ChannelCode,
               q.SyncType, q.RoomTypeId, q.RatePlanId, q.FromDate, q.ToDate, q.PayloadHash,
               q.Priority, q.QueueStatus, q.AttemptCount, q.MaxAttempts, q.ScheduledOnUtc,
               q.ProcessingStartedOnUtc, q.CompletedOnUtc, q.LastErrorCode, q.LastErrorMessage,
               q.RelatedEntityType, q.RelatedEntityId, q.EntityType, q.EntityId, q.IdempotencyKey,
               q.PayloadScope, q.DebounceUntilUtc, q.LockedBy, q.LockExpiresOnUtc, q.ProviderBatchKey,
               q.LastProviderCorrelationId, q.CreatedOnUtc
        FROM dbo.OtaSyncQueue q
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = q.OtaChannelId
        """;

    private static string SyncLogSelect() =>
        """
        SELECT l.OtaSyncLogId, l.OtaSyncQueueId, l.OtaConnectionId, l.HotelId, l.OtaChannelId,
               ch.ChannelCode, l.AttemptNumber, l.RequestPayload, l.ResponsePayload, l.HttpStatusCode,
               l.ProviderErrorCode, l.ProviderErrorMessage, l.SyncStatus, l.StartedOnUtc,
               l.CompletedOnUtc, l.DurationMs, l.CorrelationId
        FROM dbo.OtaSyncLogs l
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = l.OtaChannelId
        """;

    private static string WebhookSelect() =>
        """
        SELECT e.OtaWebhookEventId, e.OtaConnectionId, e.OtaChannelId, e.HotelId, e.EventId,
               e.EventType, e.ExternalReservationId, e.RawPayload, e.HeadersJson, e.SignatureHeader,
               e.IsSignatureVerified, e.ProcessingStatus, e.ReceivedOnUtc, e.ProcessedOnUtc,
               e.ErrorCode, e.ErrorMessage, e.PayloadHash, e.CorrelationId
        FROM dbo.OtaWebhookEvents e
        """;

    private static string ImportSelect() =>
        """
        SELECT i.OtaReservationImportId, i.OtaWebhookEventId, i.OtaConnectionId, i.HotelId,
               i.OtaChannelId, ch.ChannelCode, i.ReservationAction, i.ExternalReservationId,
               i.ExternalReservationCode, i.OtaBookingBrandId, b.BrandCode,
               i.ExternalRoomTypeCode, i.ExternalRatePlanCode,
               i.CheckInDate, i.CheckoutDate, i.GuestName, i.GuestEmail, i.GuestMobile,
               i.Adults, i.Children, i.TotalAmount, i.CommissionAmount,
               i.ReferenceSellAmount, i.NetInclusiveAmount, i.AgodaPriceJson, i.CurrencyCode,
               i.GrossAmount, i.NetAmount, i.TaxOnCommissionAmount, i.ExpediaBusinessModel,
               i.VirtualCardStatus, i.VirtualCardTokenReference, i.MaskedCardNumber,
               i.VirtualCardActivationDate, i.VirtualCardExpiryDate,
               i.ProviderConfirmationStatus, i.ProviderConfirmationNumber,
               i.ProviderConfirmedOnUtc, i.ProviderConfirmationError,
               i.GoMmtBookingVoucherUrl, i.GoMmtPaymentStatus, i.GoMmtCustomerPaymentStatus,
               i.GoMmtInvoiceStatus, i.IsMyBizBooking, i.IsMyPartnerBooking, i.GoMmtRawPaymentJson,
               i.PaymentCollectType, i.ImportStatus, i.NeedsReviewReason, i.LinkedBookingId,
               i.ProcessedOnUtc, i.RawPayloadJson, i.NormalizedPayloadJson, i.ErrorMessage,
               i.CreatedOnUtc, i.ModifiedOnUtc
        FROM dbo.OtaReservationImports i
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = i.OtaChannelId
        LEFT JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = i.OtaBookingBrandId
        """;

    private static string GoMmtSettlementSelect() =>
        """
        SELECT s.OtaSettlementRecordId, s.HotelId, s.OtaConnectionId, s.OtaChannelId,
               s.OtaBookingBrandId, b.BrandCode, s.BookingId, s.ExternalReservationId,
               s.PaymentCollectType, s.GrossAmount, s.CommissionAmount, s.TdsAmount,
               s.GstOnCommissionAmount, s.NetSettlementAmount, s.SettlementStatus,
               s.BankReferenceNumber, s.SettlementDate, s.RawSettlementJson,
               s.CreatedOnUtc, s.ModifiedOnUtc, s.RowVersion
        FROM dbo.OtaSettlementRecords s
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = s.OtaChannelId
        LEFT JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = s.OtaBookingBrandId
        """;

    private static string GoMmtInvoiceUploadSelect() =>
        """
        SELECT i.OtaInvoiceUploadRecordId, i.HotelId, i.OtaConnectionId, i.OtaChannelId,
               i.OtaBookingBrandId, b.BrandCode, i.BookingId, i.InvoiceId,
               i.ExternalReservationId, i.UploadStatus, i.UploadedOnUtc, i.UploadedBy,
               i.ProviderReferenceNumber, i.ErrorMessage, i.RawRequestJson, i.RawResponseJson,
               CAST(CASE WHEN i.UploadStatus = 'Manual' THEN 1 ELSE 0 END AS bit) AS ManualTracking,
               i.CreatedOnUtc
        FROM dbo.OtaInvoiceUploadRecords i
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = i.OtaChannelId
        LEFT JOIN dbo.OtaBookingBrands b ON b.OtaBookingBrandId = i.OtaBookingBrandId
        """;

    private static string ModificationReviewSelect() =>
        """
        SELECT r.OtaModificationReviewId, r.OtaReservationImportId, r.OtaConnectionId, r.HotelId,
               r.OtaChannelId, ch.ChannelName AS OtaChannelName, r.BookingId, b.BookingNumber,
               r.ExternalReservationId, r.ExternalReservationCode, r.ExternalMessageId,
               r.ExternalModifiedOnUtc, r.ModificationType, r.RiskLevel, r.ReviewStatus,
               r.CanAutoApply, r.RequiresApproval, r.CurrentBookingSnapshotJson,
               r.OtaModifiedSnapshotJson, r.ImpactSummaryJson, r.ValidationStatus,
               r.ValidationErrorsJson, r.ReviewedBy, r.ReviewedOnUtc, r.ReviewRemarks,
               r.AppliedBy, r.AppliedOnUtc, r.ApplyErrorMessage, r.RawPayloadJson,
               r.CreatedOnUtc, r.ModifiedOnUtc, r.RowVersion
        FROM dbo.OtaModificationReviews r
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = r.OtaChannelId
        LEFT JOIN dbo.Bookings b ON b.BookingId = r.BookingId
        """;

    private static string NeedsReviewSelect() =>
        """
        SELECT n.NeedsReviewItemId, n.HotelId, n.OtaConnectionId, n.OtaReservationImportId,
               n.ReviewReason, n.SuggestedAction, n.ReviewStatus, n.AssignedToUserId,
               n.ResolutionAction, n.ResolutionNote, n.ResolvedBy, n.ResolvedOnUtc, n.CreatedOnUtc
        FROM dbo.OtaNeedsReviewItems n
        """;

    private static string ErrorSelect() =>
        """
        SELECT e.OtaErrorLogId, e.HotelId, e.OtaConnectionId, e.OtaChannelId, ch.ChannelCode,
               e.ErrorSource, e.Severity, e.ErrorCode, e.ErrorMessage, e.RelatedEntityType,
               e.RelatedEntityId, e.IsResolved, e.ResolvedBy, e.ResolvedOnUtc,
               e.ResolutionNote, e.CreatedOnUtc
        FROM dbo.OtaErrorLogs e
        LEFT JOIN dbo.OtaChannels ch ON ch.OtaChannelId = e.OtaChannelId
        """;

    private static string AriValidationErrorSelect() =>
        """
        SELECT v.OtaAriValidationErrorId, v.OtaConnectionId, v.HotelId, v.OtaChannelId,
               v.RoomTypeId, v.RatePlanId, v.FromDate, v.ToDate, v.ErrorCode, v.ErrorMessage,
               v.ResolutionStatus, v.ResolvedBy, v.ResolvedOnUtc, v.ResolutionRemarks, v.CreatedOnUtc
        FROM dbo.OtaAriValidationErrors v
        """;

    private static string GoLiveChecklistSelect() =>
        """
        SELECT g.ChecklistId, g.OtaConnectionId, g.HotelId, g.OtaChannelId,
               ch.ChannelCode, ch.ChannelName, c.ConnectionName, c.ExternalHotelCode, c.Environment,
               g.ChecklistStatus, g.ReadinessScore,
               COALESCE(items.TotalItems, 0) AS TotalItems,
               COALESCE(items.PassedItems, 0) AS PassedItems,
               COALESCE(items.FailedItems, 0) AS FailedItems,
               COALESCE(items.BlockedItems, 0) AS BlockedItems,
               COALESCE(items.RequiredItems, 0) AS RequiredItems,
               COALESCE(items.RequiredPassedItems, 0) AS RequiredPassedItems,
               g.LastValidatedOnUtc, g.ApprovedBy, g.ApprovedOnUtc, g.LiveOnUtc,
               g.SuspendedOnUtc, g.DisabledOnUtc, g.Notes, g.CreatedOnUtc, g.ModifiedOnUtc,
               COUNT(1) OVER() AS TotalCount
        FROM dbo.OtaGoLiveChecklists g
        INNER JOIN dbo.OtaHotelConnections c ON c.OtaConnectionId = g.OtaConnectionId
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = g.OtaChannelId
        OUTER APPLY
        (
            SELECT COUNT(1) AS TotalItems,
                   SUM(CASE WHEN i.ItemStatus = 'Passed' THEN 1 ELSE 0 END) AS PassedItems,
                   SUM(CASE WHEN i.ItemStatus = 'Failed' THEN 1 ELSE 0 END) AS FailedItems,
                   SUM(CASE WHEN i.ItemStatus = 'Blocked' THEN 1 ELSE 0 END) AS BlockedItems,
                   SUM(CASE WHEN i.IsRequired = 1 THEN 1 ELSE 0 END) AS RequiredItems,
                   SUM(CASE WHEN i.IsRequired = 1 AND i.ItemStatus = 'Passed' THEN 1 ELSE 0 END) AS RequiredPassedItems
            FROM dbo.OtaGoLiveChecklistItems i
            WHERE i.ChecklistId = g.ChecklistId
        ) items
        """;

    private static string TestScenarioRunSelect() =>
        """
        SELECT r.OtaTestScenarioRunId, r.OtaTestScenarioId, s.ScenarioCode, s.ScenarioName,
               r.OtaConnectionId, r.HotelId, r.RunStatus, r.StartedOnUtc, r.CompletedOnUtc,
               r.DurationMs, r.RequestPayload, r.ResponsePayload, r.ErrorMessage,
               r.ProviderCorrelationId, r.ExecutedBy, COUNT(1) OVER() AS TotalCount
        FROM dbo.OtaTestScenarioRuns r
        INNER JOIN dbo.OtaTestScenarios s ON s.OtaTestScenarioId = r.OtaTestScenarioId
        """;

    private static string ConnectionHealthSelect() =>
        """
        SELECT h.OtaConnectionHealthSnapshotId, h.OtaConnectionId, h.HotelId, h.OtaChannelId,
               ch.ChannelCode, ch.ChannelName, c.ConnectionName, h.HealthStatus,
               h.CredentialStatus, h.MappingStatus, h.AriStatus, h.BookingImportStatus,
               h.AlertCount, h.FailedSyncCount, h.PendingSyncCount, h.NeedsReviewCount,
               h.LastSuccessfulSyncOnUtc, h.LastSuccessfulImportOnUtc, h.LastFailureOnUtc,
               h.LatestErrorCode, h.LatestErrorMessage, h.CapturedOnUtc,
               COUNT(1) OVER() AS TotalCount
        FROM dbo.OtaConnectionHealthSnapshots h
        INNER JOIN dbo.OtaHotelConnections c ON c.OtaConnectionId = h.OtaConnectionId
        INNER JOIN dbo.OtaChannels ch ON ch.OtaChannelId = h.OtaChannelId
        """;

    private static string OperationalAlertSelect() =>
        """
        SELECT a.OtaOperationalAlertId, a.OtaConnectionId, a.HotelId, a.OtaChannelId,
               ch.ChannelCode, a.AlertType, a.Severity, a.AlertStatus, a.Title, a.Message,
               a.RelatedEntityType, a.RelatedEntityId, a.CreatedOnUtc, a.AcknowledgedBy,
               a.AcknowledgedOnUtc, a.ResolvedBy, a.ResolvedOnUtc, a.ResolutionNote,
               COUNT(1) OVER() AS TotalCount
        FROM dbo.OtaOperationalAlerts a
        LEFT JOIN dbo.OtaChannels ch ON ch.OtaChannelId = a.OtaChannelId
        """;

    private static string BuildGoLiveChecklistWhere(OtaGoLiveChecklistQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND g.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND g.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (query.OtaChannelId.HasValue) { where.Append(" AND g.OtaChannelId = @OtaChannelId"); parameters.Add("OtaChannelId", query.OtaChannelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ChannelCode)) { where.Append(" AND ch.ChannelCode = @ChannelCode"); parameters.Add("ChannelCode", query.ChannelCode.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(query.Environment)) { where.Append(" AND c.Environment = @Environment"); parameters.Add("Environment", query.Environment.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.ChecklistStatus)) { where.Append(" AND g.ChecklistStatus = @ChecklistStatus"); parameters.Add("ChecklistStatus", query.ChecklistStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (c.ConnectionName LIKE @Search OR c.ExternalHotelCode LIKE @Search OR ch.ChannelName LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        return where.ToString();
    }

    private static string BuildTestScenarioRunWhere(OtaTestScenarioRunQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND r.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND r.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (query.OtaTestScenarioId.HasValue) { where.Append(" AND r.OtaTestScenarioId = @ScenarioId"); parameters.Add("ScenarioId", query.OtaTestScenarioId.Value); }
        if (!string.IsNullOrWhiteSpace(query.RunStatus)) { where.Append(" AND r.RunStatus = @RunStatus"); parameters.Add("RunStatus", query.RunStatus.Trim()); }
        return where.ToString();
    }

    private static string BuildConnectionHealthWhere(OtaConnectionHealthQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE h.OtaConnectionHealthSnapshotId IN (SELECT TOP (1) hs.OtaConnectionHealthSnapshotId FROM dbo.OtaConnectionHealthSnapshots hs WHERE hs.OtaConnectionId = h.OtaConnectionId ORDER BY hs.CapturedOnUtc DESC)");
        if (query.HotelId.HasValue) { where.Append(" AND h.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND h.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (query.OtaChannelId.HasValue) { where.Append(" AND h.OtaChannelId = @OtaChannelId"); parameters.Add("OtaChannelId", query.OtaChannelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ChannelCode)) { where.Append(" AND ch.ChannelCode = @ChannelCode"); parameters.Add("ChannelCode", query.ChannelCode.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(query.HealthStatus)) { where.Append(" AND h.HealthStatus = @HealthStatus"); parameters.Add("HealthStatus", query.HealthStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (c.ConnectionName LIKE @Search OR ch.ChannelName LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        return where.ToString();
    }

    private static string BuildOperationalAlertWhere(OtaOperationalAlertQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND a.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND a.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (query.OtaChannelId.HasValue) { where.Append(" AND a.OtaChannelId = @OtaChannelId"); parameters.Add("OtaChannelId", query.OtaChannelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ChannelCode)) { where.Append(" AND ch.ChannelCode = @ChannelCode"); parameters.Add("ChannelCode", query.ChannelCode.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(query.AlertStatus)) { where.Append(" AND a.AlertStatus = @AlertStatus"); parameters.Add("AlertStatus", query.AlertStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Severity)) { where.Append(" AND a.Severity = @Severity"); parameters.Add("Severity", query.Severity.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.AlertType)) { where.Append(" AND a.AlertType = @AlertType"); parameters.Add("AlertType", query.AlertType.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (a.Title LIKE @Search OR a.Message LIKE @Search OR a.AlertType LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        return where.ToString();
    }

    private static string BuildConnectionWhere(OtaConnectionQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND c.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaChannelId.HasValue) { where.Append(" AND c.OtaChannelId = @OtaChannelId"); parameters.Add("OtaChannelId", query.OtaChannelId.Value); }
        if (!string.IsNullOrWhiteSpace(query.Status)) { where.Append(" AND c.Status = @Status"); parameters.Add("Status", query.Status.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (c.ExternalHotelCode LIKE @Search OR c.ConnectionName LIKE @Search OR ch.ChannelName LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        return where.ToString();
    }

    private static string BuildSyncQueueWhere(OtaSyncQueueQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND q.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND q.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.QueueStatus)) { where.Append(" AND q.QueueStatus = @QueueStatus"); parameters.Add("QueueStatus", query.QueueStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.SyncType)) { where.Append(" AND q.SyncType = @SyncType"); parameters.Add("SyncType", query.SyncType.Trim()); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, q.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, q.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildSyncLogWhere(OtaSyncLogQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND l.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND l.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.SyncStatus)) { where.Append(" AND l.SyncStatus = @SyncStatus"); parameters.Add("SyncStatus", query.SyncStatus.Trim()); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, l.StartedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, l.StartedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildImportWhere(OtaReservationImportQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND i.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND i.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ImportStatus)) { where.Append(" AND i.ImportStatus = @ImportStatus"); parameters.Add("ImportStatus", query.ImportStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (i.ExternalReservationId LIKE @Search OR i.ExternalReservationCode LIKE @Search OR i.GuestName LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, i.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, i.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildGoMmtSettlementWhere(GoMmtSettlementQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE ch.ChannelCode = 'GO_MMT'");
        if (query.HotelId.HasValue) { where.Append(" AND s.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND s.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.BrandCode)) { where.Append(" AND b.BrandCode = @BrandCode"); parameters.Add("BrandCode", query.BrandCode.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(query.SettlementStatus)) { where.Append(" AND s.SettlementStatus = @SettlementStatus"); parameters.Add("SettlementStatus", query.SettlementStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (s.ExternalReservationId LIKE @Search OR s.BankReferenceNumber LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        if (query.DateFrom.HasValue) { where.Append(" AND COALESCE(s.SettlementDate, CONVERT(date, s.CreatedOnUtc)) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND COALESCE(s.SettlementDate, CONVERT(date, s.CreatedOnUtc)) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildGoMmtInvoiceWhere(GoMmtInvoiceUploadQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE ch.ChannelCode = 'GO_MMT'");
        if (query.HotelId.HasValue) { where.Append(" AND i.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND i.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.BrandCode)) { where.Append(" AND b.BrandCode = @BrandCode"); parameters.Add("BrandCode", query.BrandCode.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(query.UploadStatus)) { where.Append(" AND i.UploadStatus = @UploadStatus"); parameters.Add("UploadStatus", query.UploadStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search)) { where.Append(" AND (i.ExternalReservationId LIKE @Search OR i.ProviderReferenceNumber LIKE @Search OR i.ErrorMessage LIKE @Search)"); parameters.Add("Search", $"%{query.Search.Trim()}%"); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, i.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, i.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildModificationReviewWhere(OtaModificationReviewQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND r.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND r.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ReviewStatus)) { where.Append(" AND r.ReviewStatus = @ReviewStatus"); parameters.Add("ReviewStatus", query.ReviewStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.RiskLevel)) { where.Append(" AND r.RiskLevel = @RiskLevel"); parameters.Add("RiskLevel", query.RiskLevel.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Append(" AND (r.ExternalReservationId LIKE @Search OR r.ExternalReservationCode LIKE @Search OR b.BookingNumber LIKE @Search)");
            parameters.Add("Search", $"%{query.Search.Trim()}%");
        }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, r.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, r.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildModificationReportWhere(OtaModificationReportQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND r.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND r.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ReviewStatus)) { where.Append(" AND r.ReviewStatus = @ReviewStatus"); parameters.Add("ReviewStatus", query.ReviewStatus.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.RiskLevel)) { where.Append(" AND r.RiskLevel = @RiskLevel"); parameters.Add("RiskLevel", query.RiskLevel.Trim()); }
        if (query.AppliedBy.HasValue) { where.Append(" AND r.AppliedBy = @AppliedBy"); parameters.Add("AppliedBy", query.AppliedBy.Value); }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Append(" AND (r.ExternalReservationId LIKE @Search OR r.ExternalReservationCode LIKE @Search OR b.BookingNumber LIKE @Search OR JSON_VALUE(r.OtaModifiedSnapshotJson, '$.guestName') LIKE @Search)");
            parameters.Add("Search", $"%{query.Search.Trim()}%");
        }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, r.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, r.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildNeedsReviewWhere(OtaNeedsReviewQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND n.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND n.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ReviewStatus)) { where.Append(" AND n.ReviewStatus = @ReviewStatus"); parameters.Add("ReviewStatus", query.ReviewStatus.Trim()); }
        return where.ToString();
    }

    private static string BuildErrorWhere(OtaErrorQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND e.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND e.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ErrorSource)) { where.Append(" AND e.ErrorSource = @ErrorSource"); parameters.Add("ErrorSource", query.ErrorSource.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.ErrorCode)) { where.Append(" AND e.ErrorCode = @ErrorCode"); parameters.Add("ErrorCode", query.ErrorCode.Trim()); }
        if (!string.IsNullOrWhiteSpace(query.ChannelCode))
        {
            where.Append(" AND e.OtaChannelId IN (SELECT ch.OtaChannelId FROM dbo.OtaChannels ch WHERE ch.ChannelCode = @ChannelCode)");
            parameters.Add("ChannelCode", query.ChannelCode.Trim().ToUpperInvariant());
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            where.Append(" AND (e.ErrorSource LIKE @Search OR e.ErrorCode LIKE @Search OR e.ErrorMessage LIKE @Search OR e.RelatedEntityType LIKE @Search OR e.OtaChannelId IN (SELECT ch.OtaChannelId FROM dbo.OtaChannels ch WHERE ch.ChannelCode LIKE @Search OR ch.ChannelName LIKE @Search))");
            parameters.Add("Search", $"%{query.Search.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(query.Severity)) { where.Append(" AND e.Severity = @Severity"); parameters.Add("Severity", query.Severity.Trim()); }
        if (query.IsResolved.HasValue) { where.Append(" AND e.IsResolved = @IsResolved"); parameters.Add("IsResolved", query.IsResolved.Value); }
        if (query.DateFrom.HasValue) { where.Append(" AND CONVERT(date, e.CreatedOnUtc) >= @DateFrom"); parameters.Add("DateFrom", query.DateFrom.Value); }
        if (query.DateTo.HasValue) { where.Append(" AND CONVERT(date, e.CreatedOnUtc) <= @DateTo"); parameters.Add("DateTo", query.DateTo.Value); }
        return where.ToString();
    }

    private static string BuildAriValidationErrorWhere(OtaAriValidationErrorQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND v.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND v.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (query.RoomTypeId.HasValue) { where.Append(" AND v.RoomTypeId = @RoomTypeId"); parameters.Add("RoomTypeId", query.RoomTypeId.Value); }
        if (query.RatePlanId.HasValue) { where.Append(" AND v.RatePlanId = @RatePlanId"); parameters.Add("RatePlanId", query.RatePlanId.Value); }
        if (!string.IsNullOrWhiteSpace(query.ResolutionStatus)) { where.Append(" AND v.ResolutionStatus = @ResolutionStatus"); parameters.Add("ResolutionStatus", query.ResolutionStatus.Trim()); }
        return where.ToString();
    }

    private static string BuildReconciliationWhere(OtaReconciliationQuery query, DynamicParameters parameters)
    {
        var where = new StringBuilder("WHERE 1 = 1");
        if (query.HotelId.HasValue) { where.Append(" AND r.HotelId = @HotelId"); parameters.Add("HotelId", query.HotelId.Value); }
        if (query.OtaConnectionId.HasValue) { where.Append(" AND r.OtaConnectionId = @OtaConnectionId"); parameters.Add("OtaConnectionId", query.OtaConnectionId.Value); }
        if (!string.IsNullOrWhiteSpace(query.RunStatus)) { where.Append(" AND r.RunStatus = @RunStatus"); parameters.Add("RunStatus", query.RunStatus.Trim()); }
        return where.ToString();
    }

    private static int NormalizePage(int page) => page < 1 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is < 1 or > 200 ? 25 : pageSize;

    private static string? ExtractJsonString(string? json, string property)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return TryGetJsonString(document.RootElement, property);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? TryGetJsonString(JsonElement element, string property)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var item in element.EnumerateObject())
            {
                if (item.NameEquals(property))
                {
                    return item.Value.ValueKind == JsonValueKind.String ? item.Value.GetString() : item.Value.ToString();
                }

                var nested = TryGetJsonString(item.Value, property);
                if (!string.IsNullOrWhiteSpace(nested))
                {
                    return nested;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = TryGetJsonString(item, property);
                if (!string.IsNullOrWhiteSpace(nested))
                {
                    return nested;
                }
            }
        }

        return null;
    }

    private static void RollbackQuietly(IDbTransaction transaction)
    {
        try { transaction.Rollback(); }
        catch { }
    }
}
