using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IRateInventoryRepository
{
    IQueryable<Hotel> Hotels { get; }
    IQueryable<RoomType> RoomTypes { get; }
    IQueryable<Room> Rooms { get; }
    IQueryable<BedType> BedTypes { get; }
    IQueryable<MealPlan> MealPlans { get; }
    IQueryable<CancellationPolicy> CancellationPolicies { get; }
    IQueryable<RatePlan> RatePlans { get; }
    IQueryable<TaxProfile> TaxProfiles { get; }
    IQueryable<RoomRateCalendar> RoomRateCalendars { get; }
    IQueryable<RoomInventory> RoomInventories { get; }
    void AddMealPlan(MealPlan mealPlan);
    void AddCancellationPolicy(CancellationPolicy cancellationPolicy);
    void AddRatePlan(RatePlan ratePlan);
    void AddTaxProfile(TaxProfile taxProfile);
    void AddRoomRateCalendar(RoomRateCalendar rateCalendar);
    void AddRoomInventory(RoomInventory roomInventory);
    void RemoveRoomRateCalendar(RoomRateCalendar rateCalendar);
    void RemoveRoomInventory(RoomInventory roomInventory);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
