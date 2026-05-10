using AtithiSuite.Core.Entities;

namespace AtithiSuite.Core.Interfaces;

public interface IGuestCustomerRepository
{
    IQueryable<Hotel> Hotels { get; }
    IQueryable<RatePlan> RatePlans { get; }
    IQueryable<CustomerType> CustomerTypes { get; }
    IQueryable<GuestType> GuestTypes { get; }
    IQueryable<GuestCategory> GuestCategories { get; }
    IQueryable<DocumentType> DocumentTypes { get; }
    IQueryable<CorporateCustomer> CorporateCustomers { get; }

    void AddCustomerType(CustomerType customerType);
    void AddGuestType(GuestType guestType);
    void AddGuestCategory(GuestCategory guestCategory);
    void AddDocumentType(DocumentType documentType);
    void AddCorporateCustomer(CorporateCustomer corporateCustomer);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
