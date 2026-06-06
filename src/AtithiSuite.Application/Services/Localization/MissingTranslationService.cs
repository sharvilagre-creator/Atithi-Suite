using System.Collections.Concurrent;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services.Localization;

public interface IMissingTranslationService
{
    Task<bool> LogMissingAsync(MissingTranslationLogCommand command, CancellationToken cancellationToken = default);
    Task<MissingTranslationLogListResult> GetLogsAsync(MissingTranslationLogListCommand command, CancellationToken cancellationToken = default);
}

public sealed class MissingTranslationService : IMissingTranslationService
{
    private readonly ILocalizationRepository _repository;
    private readonly ConcurrentDictionary<string, DateTime> _recentLogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<DateTime> _rateWindow = new();
    private readonly object _rateLock = new();
    private readonly TimeSpan _dedupeWindow;
    private readonly int _maxLogsPerMinute;
    private readonly Func<DateTime> _utcNow;

    public MissingTranslationService(ILocalizationRepository repository)
        : this(repository, TimeSpan.FromHours(1), 100, () => DateTime.UtcNow)
    {
    }

    public MissingTranslationService(
        ILocalizationRepository repository,
        TimeSpan dedupeWindow,
        int maxLogsPerMinute,
        Func<DateTime> utcNow)
    {
        _repository = repository;
        _dedupeWindow = dedupeWindow <= TimeSpan.Zero ? TimeSpan.FromHours(1) : dedupeWindow;
        _maxLogsPerMinute = maxLogsPerMinute < 1 ? 100 : maxLogsPerMinute;
        _utcNow = utcNow;
    }

    public async Task<bool> LogMissingAsync(MissingTranslationLogCommand command, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(command);
        if (string.IsNullOrWhiteSpace(normalized.ResourceType) || string.IsNullOrWhiteSpace(normalized.ResourceKey))
        {
            return false;
        }

        var now = _utcNow();
        var dedupeKey = BuildDedupeKey(normalized);
        if (_recentLogs.TryGetValue(dedupeKey, out var lastSeen) && now - lastSeen < _dedupeWindow)
        {
            return false;
        }

        if (!TryAcquireRateSlot(now))
        {
            return false;
        }

        _recentLogs[dedupeKey] = now;
        await _repository.InsertMissingTranslationLogAsync(normalized, cancellationToken);
        return true;
    }

    public Task<MissingTranslationLogListResult> GetLogsAsync(MissingTranslationLogListCommand command, CancellationToken cancellationToken = default) =>
        _repository.GetMissingTranslationLogsAsync(new MissingTranslationLogListCommand
        {
            Page = command.Page < 1 ? 1 : command.Page,
            PageSize = command.PageSize is < 1 or > 200 ? 50 : command.PageSize,
            LanguageCode = NormalizeOptional(command.LanguageCode),
            ResourceType = NormalizeOptional(command.ResourceType),
            ModuleName = NormalizeOptional(command.ModuleName),
            Search = NormalizeOptional(command.Search)
        }, cancellationToken);

    private bool TryAcquireRateSlot(DateTime now)
    {
        lock (_rateLock)
        {
            while (_rateWindow.Count > 0 && now - _rateWindow.Peek() >= TimeSpan.FromMinutes(1))
            {
                _rateWindow.Dequeue();
            }

            if (_rateWindow.Count >= _maxLogsPerMinute)
            {
                return false;
            }

            _rateWindow.Enqueue(now);
            return true;
        }
    }

    private static MissingTranslationLogCommand Normalize(MissingTranslationLogCommand command) => new()
    {
        LanguageCode = LocalizationService.NormalizeLanguageCode(command.LanguageCode),
        ResourceType = NormalizeRequired(command.ResourceType),
        ResourceKey = NormalizeRequired(command.ResourceKey),
        ModuleName = NormalizeOptional(command.ModuleName)
    };

    private static string BuildDedupeKey(MissingTranslationLogCommand command) =>
        string.Join('|', command.LanguageCode, command.ResourceType, command.ResourceKey, command.ModuleName ?? string.Empty);

    private static string NormalizeRequired(string? value) =>
        value?.Trim() ?? string.Empty;

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
