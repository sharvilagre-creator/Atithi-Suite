using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class RateInventoryRepository : IRateInventoryRepository
{
    private readonly AppDbContext _context;

    public RateInventoryRepository(AppDbContext context) => _context = context;

    public IQueryable<Hotel> Hotels => _context.Hotels;
    public IQueryable<RoomType> RoomTypes => _context.RoomTypes;
    public IQueryable<Room> Rooms => _context.Rooms;
    public IQueryable<BedType> BedTypes => _context.BedTypes;
    public IQueryable<MealPlan> MealPlans => _context.MealPlans;
    public IQueryable<CancellationPolicy> CancellationPolicies => _context.CancellationPolicies;
    public IQueryable<RatePlan> RatePlans => _context.RatePlans;
    public IQueryable<TaxProfile> TaxProfiles => _context.TaxProfiles;
    public IQueryable<RoomRateCalendar> RoomRateCalendars => _context.RoomRateCalendars;
    public IQueryable<RoomInventory> RoomInventories => _context.RoomInventories;

    public void AddMealPlan(MealPlan mealPlan) => _context.MealPlans.Add(mealPlan);
    public void AddCancellationPolicy(CancellationPolicy cancellationPolicy) => _context.CancellationPolicies.Add(cancellationPolicy);
    public void AddRatePlan(RatePlan ratePlan) => _context.RatePlans.Add(ratePlan);
    public void AddTaxProfile(TaxProfile taxProfile) => _context.TaxProfiles.Add(taxProfile);
    public void AddRoomRateCalendar(RoomRateCalendar rateCalendar) => _context.RoomRateCalendars.Add(rateCalendar);
    public void AddRoomInventory(RoomInventory roomInventory) => _context.RoomInventories.Add(roomInventory);
    public void RemoveRoomRateCalendar(RoomRateCalendar rateCalendar) => _context.RoomRateCalendars.Remove(rateCalendar);
    public void RemoveRoomInventory(RoomInventory roomInventory) => _context.RoomInventories.Remove(roomInventory);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
