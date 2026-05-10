using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using AtithiSuite.Infrastructure.Data;

namespace AtithiSuite.Infrastructure.Repositories;

public sealed class GuestCustomerRepository : IGuestCustomerRepository
{
    private readonly AppDbContext _context;

    public GuestCustomerRepository(AppDbContext context) => _context = context;

    public IQueryable<Hotel> Hotels => _context.Hotels;
    public IQueryable<RatePlan> RatePlans => _context.RatePlans;
    public IQueryable<CustomerType> CustomerTypes => _context.CustomerTypes;
    public IQueryable<GuestType> GuestTypes => _context.GuestTypes;
    public IQueryable<GuestCategory> GuestCategories => _context.GuestCategories;
    public IQueryable<DocumentType> DocumentTypes => _context.DocumentTypes;
    public IQueryable<CorporateCustomer> CorporateCustomers => _context.CorporateCustomers;

    public void AddCustomerType(CustomerType customerType) => _context.CustomerTypes.Add(customerType);
    public void AddGuestType(GuestType guestType) => _context.GuestTypes.Add(guestType);
    public void AddGuestCategory(GuestCategory guestCategory) => _context.GuestCategories.Add(guestCategory);
    public void AddDocumentType(DocumentType documentType) => _context.DocumentTypes.Add(documentType);
    public void AddCorporateCustomer(CorporateCustomer corporateCustomer) => _context.CorporateCustomers.Add(corporateCustomer);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
