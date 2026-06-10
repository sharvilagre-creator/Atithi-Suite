using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace AtithiSuite.Application.Services;

public interface IWalkInRoomHoldService
{
    WalkInRoomHold CreateOrRefresh(WalkInRoomHoldCommand command);
    bool IsRoomHeldByAnother(WalkInRoomHoldLookup lookup);
    void EnsureHoldIsValid(WalkInRoomHoldValidationCommand command);
    void Consume(Guid? holdId, string? holdToken);
}

public sealed class WalkInRoomHoldCommand
{
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public Guid? ExistingHoldId { get; set; }
    public string? ExistingHoldToken { get; set; }
    public TimeSpan Duration { get; set; }
}

public sealed class WalkInRoomHoldLookup
{
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public string? CurrentHoldToken { get; set; }
}

public sealed class WalkInRoomHoldValidationCommand
{
    public Guid HotelId { get; set; }
    public Guid RoomId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckoutDate { get; set; }
    public Guid? HoldId { get; set; }
    public string? HoldToken { get; set; }
}

public sealed record WalkInRoomHold(
    Guid HoldId,
    string HoldToken,
    Guid HotelId,
    Guid RoomId,
    DateOnly CheckInDate,
    DateOnly CheckoutDate,
    DateTimeOffset CreatedOnUtc,
    DateTimeOffset ExpiresOnUtc);

public sealed class InMemoryWalkInRoomHoldService : IWalkInRoomHoldService
{
    private readonly ConcurrentDictionary<Guid, WalkInRoomHold> _holds = new();
    private readonly TimeProvider _timeProvider;

    public InMemoryWalkInRoomHoldService(TimeProvider? timeProvider = null) =>
        _timeProvider = timeProvider ?? TimeProvider.System;

    public WalkInRoomHold CreateOrRefresh(WalkInRoomHoldCommand command)
    {
        if (command.HotelId == Guid.Empty || command.RoomId == Guid.Empty || command.CheckoutDate <= command.CheckInDate)
        {
            throw new WalkInBookingConflictException(
                "Selected room cannot be held for the requested stay.",
                new Dictionary<string, string[]> { ["roomHold"] = ["Refresh room availability before confirming."] });
        }

        var now = _timeProvider.GetUtcNow();
        RemoveExpired(now);

        if (command.ExistingHoldId.HasValue && !string.IsNullOrWhiteSpace(command.ExistingHoldToken))
        {
            if (_holds.TryGetValue(command.ExistingHoldId.Value, out var current)
                && IsActive(current, now)
                && SameToken(current.HoldToken, command.ExistingHoldToken)
                && IsSameStay(current, command.HotelId, command.RoomId, command.CheckInDate, command.CheckoutDate))
            {
                var refreshed = current with { ExpiresOnUtc = now.Add(NormalizedDuration(command.Duration)) };
                _holds[current.HoldId] = refreshed;
                return refreshed;
            }
        }

        var conflictingHold = _holds.Values.FirstOrDefault(hold =>
            IsActive(hold, now)
            && hold.HotelId == command.HotelId
            && hold.RoomId == command.RoomId
            && DatesOverlap(hold.CheckInDate, hold.CheckoutDate, command.CheckInDate, command.CheckoutDate));

        if (conflictingHold is not null)
        {
            throw new WalkInBookingConflictException(
                "Selected room is temporarily held by another booking flow.",
                new Dictionary<string, string[]> { ["roomHold"] = ["Choose another room or refresh availability when the hold expires."] });
        }

        var hold = new WalkInRoomHold(
            Guid.NewGuid(),
            CreateToken(),
            command.HotelId,
            command.RoomId,
            command.CheckInDate,
            command.CheckoutDate,
            now,
            now.Add(NormalizedDuration(command.Duration)));

        _holds[hold.HoldId] = hold;
        return hold;
    }

    public bool IsRoomHeldByAnother(WalkInRoomHoldLookup lookup)
    {
        var now = _timeProvider.GetUtcNow();
        RemoveExpired(now);

        return _holds.Values.Any(hold =>
            IsActive(hold, now)
            && hold.HotelId == lookup.HotelId
            && hold.RoomId == lookup.RoomId
            && !SameToken(hold.HoldToken, lookup.CurrentHoldToken)
            && DatesOverlap(hold.CheckInDate, hold.CheckoutDate, lookup.CheckInDate, lookup.CheckoutDate));
    }

    public void EnsureHoldIsValid(WalkInRoomHoldValidationCommand command)
    {
        var now = _timeProvider.GetUtcNow();
        RemoveExpired(now);

        if (!command.HoldId.HasValue || string.IsNullOrWhiteSpace(command.HoldToken))
        {
            throw HoldConflict("Hold the selected room again before confirming.");
        }

        if (!_holds.TryGetValue(command.HoldId.Value, out var hold) || !IsActive(hold, now))
        {
            throw HoldConflict("Room hold expired. Refresh availability and price before confirming.");
        }

        if (!SameToken(hold.HoldToken, command.HoldToken)
            || !IsSameStay(hold, command.HotelId, command.RoomId, command.CheckInDate, command.CheckoutDate))
        {
            throw HoldConflict("Room hold does not match the selected stay. Refresh availability and price before confirming.");
        }
    }

    public void Consume(Guid? holdId, string? holdToken)
    {
        if (!holdId.HasValue || string.IsNullOrWhiteSpace(holdToken))
        {
            return;
        }

        if (_holds.TryGetValue(holdId.Value, out var hold) && SameToken(hold.HoldToken, holdToken))
        {
            _holds.TryRemove(holdId.Value, out _);
        }
    }

    private static WalkInBookingConflictException HoldConflict(string message) => new(
        "Selected room hold is no longer valid.",
        new Dictionary<string, string[]> { ["roomHold"] = [message] });

    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (var hold in _holds.Values)
        {
            if (!IsActive(hold, now))
            {
                _holds.TryRemove(hold.HoldId, out _);
            }
        }
    }

    private static bool IsActive(WalkInRoomHold hold, DateTimeOffset now) => hold.ExpiresOnUtc > now;

    private static bool IsSameStay(WalkInRoomHold hold, Guid hotelId, Guid roomId, DateOnly checkInDate, DateOnly checkoutDate) =>
        hold.HotelId == hotelId
        && hold.RoomId == roomId
        && hold.CheckInDate == checkInDate
        && hold.CheckoutDate == checkoutDate;

    private static bool DatesOverlap(DateOnly leftCheckIn, DateOnly leftCheckout, DateOnly rightCheckIn, DateOnly rightCheckout) =>
        leftCheckIn < rightCheckout && leftCheckout > rightCheckIn;

    private static TimeSpan NormalizedDuration(TimeSpan duration) =>
        duration <= TimeSpan.Zero ? TimeSpan.FromMinutes(10) : duration;

    private static bool SameToken(string? left, string? right) =>
        !string.IsNullOrWhiteSpace(left)
        && !string.IsNullOrWhiteSpace(right)
        && string.Equals(left.Trim(), right.Trim(), StringComparison.Ordinal);

    private static string CreateToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
