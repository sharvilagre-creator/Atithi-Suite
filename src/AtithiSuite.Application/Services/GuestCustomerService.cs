using System.Globalization;
using System.Linq.Expressions;
using AtithiSuite.Application.DTOs.GuestCustomer;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AtithiSuite.Application.Services;

public interface IGuestCustomerService
{
    Task<IReadOnlyList<GuestCustomerLookupDto>> GetHotelsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuestCustomerLookupDto>> GetRatePlansAsync(Guid? hotelId, CancellationToken cancellationToken = default);
    Task<GuestCustomerPagedResult<CustomerTypeDto>> GetCustomerTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default);
    Task<CustomerTypeDto> CreateCustomerTypeAsync(UpsertCustomerTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCustomerTypeAsync(int id, UpsertCustomerTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteCustomerTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<GuestCustomerPagedResult<GuestTypeDto>> GetGuestTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default);
    Task<GuestTypeDto> CreateGuestTypeAsync(UpsertGuestTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateGuestTypeAsync(int id, UpsertGuestTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteGuestTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<GuestCustomerPagedResult<GuestCategoryDto>> GetGuestCategoriesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default);
    Task<GuestCategoryDto> CreateGuestCategoryAsync(UpsertGuestCategoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateGuestCategoryAsync(int id, UpsertGuestCategoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteGuestCategoryAsync(int id, CancellationToken cancellationToken = default);
    Task<GuestCustomerPagedResult<DocumentTypeDto>> GetDocumentTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default);
    Task<DocumentTypeDto> CreateDocumentTypeAsync(UpsertDocumentTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateDocumentTypeAsync(int id, UpsertDocumentTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<GuestCustomerPagedResult<CorporateCustomerDto>> GetCorporateCustomersAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default);
    Task<CorporateCustomerDto> CreateCorporateCustomerAsync(UpsertCorporateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCorporateCustomerAsync(Guid id, UpsertCorporateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteCorporateCustomerAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class GuestCustomerService : IGuestCustomerService
{
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] CorporateStatuses = ["Active", "Inactive", "Blocked"];
    private readonly IGuestCustomerRepository _repo;
    private readonly IMasterDataTranslationService _translations;

    public GuestCustomerService(IGuestCustomerRepository repo, IMasterDataTranslationService translations)
    {
        _repo = repo;
        _translations = translations;
    }

    public async Task<IReadOnlyList<GuestCustomerLookupDto>> GetHotelsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        CancellationToken cancellationToken = default)
    {
        var hotels = _repo.Hotels.Where(x => !x.IsDeleted);
        if (!canViewAll)
        {
            if (currentUserId is not { } userId || userId == Guid.Empty)
            {
                return [];
            }

            hotels = hotels.Where(AccessibleToUser(userId));
        }

        var items = await hotels
            .OrderBy(x => x.Name)
            .Select(x => new GuestCustomerLookupDto
            {
                Id = x.HotelId.ToString(),
                Code = x.HotelCode ?? string.Empty,
                Name = x.Name,
                Status = x.Status
            })
            .ToListAsync(cancellationToken);
        await LocalizeLookupNamesAsync(items, "Hotels", "DisplayName", cancellationToken);
        return items;
    }

    private static Expression<Func<Hotel, bool>> AccessibleToUser(Guid userId) => hotel =>
        hotel.OwnerId == userId ||
        hotel.StaffAssignments.Any(assignment =>
            assignment.UserId == userId &&
            assignment.CanAccessHotel &&
            assignment.Status == "Active");

    public async Task<IReadOnlyList<GuestCustomerLookupDto>> GetRatePlansAsync(Guid? hotelId, CancellationToken cancellationToken = default)
    {
        var ratePlans = _repo.RatePlans.Where(x => !x.IsDeleted);
        if (hotelId is { } value && value != Guid.Empty)
        {
            ratePlans = ratePlans.Where(x => x.HotelId == value);
        }

        var items = await ratePlans
            .OrderBy(x => x.RatePlanName)
            .Select(x => new GuestCustomerLookupDto
            {
                Id = x.Id.ToString(),
                Code = x.RatePlanCode,
                Name = x.RatePlanName,
                Status = x.Status,
                ParentId = x.HotelId.ToString()
            })
            .ToListAsync(cancellationToken);
        await LocalizeLookupNamesAsync(items, "RatePlans", "RatePlanName", cancellationToken);
        return items;
    }

    public async Task<GuestCustomerPagedResult<CustomerTypeDto>> GetCustomerTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = ApplySimpleFilters(_repo.CustomerTypes.Where(x => !x.IsDeleted), query, "CustomerTypeCode", "CustomerTypeName", "Description");
        var result = await ToPagedResultAsync(rows.Select(x => new CustomerTypeDto
        {
            Id = x.Id,
            CustomerTypeCode = x.CustomerTypeCode,
            CustomerTypeName = x.CustomerTypeName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeCustomerTypesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<CustomerTypeDto> CreateCustomerTypeAsync(UpsertCustomerTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.CustomerTypeCode, "Customer type code is required.");
        ValidateRequired(request.CustomerTypeName, "Customer type name is required.");
        var code = NormalizeCode(request.CustomerTypeCode);
        if (await _repo.CustomerTypes.AnyAsync(x => !x.IsDeleted && x.CustomerTypeCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("customerTypeCode", $"Customer type code '{code}' already exists.");
        }

        var row = new CustomerType
        {
            CustomerTypeCode = code,
            CustomerTypeName = request.CustomerTypeName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        _repo.AddCustomerType(row);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdateCustomerTypeAsync(int id, UpsertCustomerTypeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.CustomerTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.CustomerTypeCode, "Customer type code is required.");
        ValidateRequired(request.CustomerTypeName, "Customer type name is required.");
        var code = NormalizeCode(request.CustomerTypeCode);
        if (await _repo.CustomerTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.CustomerTypeCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("customerTypeCode", $"Customer type code '{code}' already exists.");
        }

        row.CustomerTypeCode = code;
        row.CustomerTypeName = request.CustomerTypeName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteCustomerTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.CustomerTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<GuestCustomerPagedResult<GuestTypeDto>> GetGuestTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = ApplySimpleFilters(_repo.GuestTypes.Where(x => !x.IsDeleted), query, "GuestTypeCode", "GuestTypeName", "Description");
        var result = await ToPagedResultAsync(rows.Select(x => new GuestTypeDto
        {
            Id = x.Id,
            GuestTypeCode = x.GuestTypeCode,
            GuestTypeName = x.GuestTypeName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeGuestTypesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<GuestTypeDto> CreateGuestTypeAsync(UpsertGuestTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.GuestTypeCode, "Guest type code is required.");
        ValidateRequired(request.GuestTypeName, "Guest type name is required.");
        var code = NormalizeCode(request.GuestTypeCode);
        if (await _repo.GuestTypes.AnyAsync(x => !x.IsDeleted && x.GuestTypeCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestTypeCode", $"Guest type code '{code}' already exists.");
        }

        var row = new GuestType
        {
            GuestTypeCode = code,
            GuestTypeName = request.GuestTypeName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        _repo.AddGuestType(row);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdateGuestTypeAsync(int id, UpsertGuestTypeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GuestTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.GuestTypeCode, "Guest type code is required.");
        ValidateRequired(request.GuestTypeName, "Guest type name is required.");
        var code = NormalizeCode(request.GuestTypeCode);
        if (await _repo.GuestTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.GuestTypeCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestTypeCode", $"Guest type code '{code}' already exists.");
        }

        row.GuestTypeCode = code;
        row.GuestTypeName = request.GuestTypeName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteGuestTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GuestTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<GuestCustomerPagedResult<GuestCategoryDto>> GetGuestCategoriesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = ApplySimpleFilters(_repo.GuestCategories.Where(x => !x.IsDeleted), query, "GuestCategoryCode", "GuestCategoryName", "Description");
        var result = await ToPagedResultAsync(rows.Select(x => new GuestCategoryDto
        {
            Id = x.Id,
            GuestCategoryCode = x.GuestCategoryCode,
            GuestCategoryName = x.GuestCategoryName,
            Description = x.Description,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeGuestCategoriesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<GuestCategoryDto> CreateGuestCategoryAsync(UpsertGuestCategoryRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.GuestCategoryCode, "Guest category code is required.");
        ValidateRequired(request.GuestCategoryName, "Guest category name is required.");
        var code = NormalizeCode(request.GuestCategoryCode);
        if (await _repo.GuestCategories.AnyAsync(x => !x.IsDeleted && x.GuestCategoryCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestCategoryCode", $"Guest category code '{code}' already exists.");
        }

        var row = new GuestCategory
        {
            GuestCategoryCode = code,
            GuestCategoryName = request.GuestCategoryName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        _repo.AddGuestCategory(row);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdateGuestCategoryAsync(int id, UpsertGuestCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GuestCategories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.GuestCategoryCode, "Guest category code is required.");
        ValidateRequired(request.GuestCategoryName, "Guest category name is required.");
        var code = NormalizeCode(request.GuestCategoryCode);
        if (await _repo.GuestCategories.AnyAsync(x => x.Id != id && !x.IsDeleted && x.GuestCategoryCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestCategoryCode", $"Guest category code '{code}' already exists.");
        }

        row.GuestCategoryCode = code;
        row.GuestCategoryName = request.GuestCategoryName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteGuestCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GuestCategories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<GuestCustomerPagedResult<DocumentTypeDto>> GetDocumentTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _repo.DocumentTypes.Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.DocumentTypeCode.ToLower().Contains(search) ||
                x.DocumentTypeName.ToLower().Contains(search) ||
                (x.Country != null && x.Country.ToLower().Contains(search)));
        }
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeStatus(query.Status);
            rows = rows.Where(x => x.Status == status);
        }

        rows = rows.OrderBy(x => x.DisplayOrder).ThenBy(x => x.DocumentTypeCode);
        var result = await ToPagedResultAsync(rows.Select(x => new DocumentTypeDto
        {
            Id = x.Id,
            DocumentTypeCode = x.DocumentTypeCode,
            DocumentTypeName = x.DocumentTypeName,
            Country = x.Country,
            IsMandatory = x.IsMandatory,
            DisplayOrder = x.DisplayOrder,
            Status = x.Status
        }), query, cancellationToken);
        await LocalizeDocumentTypesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<DocumentTypeDto> CreateDocumentTypeAsync(UpsertDocumentTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.DocumentTypeCode, "Document type code is required.");
        ValidateRequired(request.DocumentTypeName, "Document type name is required.");
        var code = NormalizeCode(request.DocumentTypeCode);
        if (await _repo.DocumentTypes.AnyAsync(x => !x.IsDeleted && x.DocumentTypeCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("documentTypeCode", $"Document type code '{code}' already exists.");
        }

        var row = new DocumentType
        {
            DocumentTypeCode = code,
            DocumentTypeName = request.DocumentTypeName!.Trim(),
            Country = TrimToNull(request.Country),
            IsMandatory = request.IsMandatory,
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        _repo.AddDocumentType(row);
        await _repo.SaveChangesAsync(cancellationToken);
        return ToDto(row);
    }

    public async Task<bool> UpdateDocumentTypeAsync(int id, UpsertDocumentTypeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.DocumentTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.DocumentTypeCode, "Document type code is required.");
        ValidateRequired(request.DocumentTypeName, "Document type name is required.");
        var code = NormalizeCode(request.DocumentTypeCode);
        if (await _repo.DocumentTypes.AnyAsync(x => x.Id != id && !x.IsDeleted && x.DocumentTypeCode == code, cancellationToken))
        {
            throw GuestCustomerConflictException.For("documentTypeCode", $"Document type code '{code}' already exists.");
        }

        row.DocumentTypeCode = code;
        row.DocumentTypeName = request.DocumentTypeName!.Trim();
        row.Country = TrimToNull(request.Country);
        row.IsMandatory = request.IsMandatory;
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.DocumentTypes.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<GuestCustomerPagedResult<CorporateCustomerDto>> GetCorporateCustomersAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var rows = _repo.CorporateCustomers
            .Include(x => x.Hotel)
            .Include(x => x.ContractRatePlan)
            .Where(x => !x.IsDeleted);

        if (query.HotelId is { } hotelId && hotelId != Guid.Empty) rows = rows.Where(x => x.HotelId == hotelId);
        if (query.ContractRatePlanId is { } ratePlanId && ratePlanId != Guid.Empty) rows = rows.Where(x => x.ContractRatePlanId == ratePlanId);
        if (!string.IsNullOrWhiteSpace(query.CompanyName))
        {
            var companyName = query.CompanyName.Trim().ToLower();
            rows = rows.Where(x => x.CompanyName.ToLower().Contains(companyName));
        }
        if (!string.IsNullOrWhiteSpace(query.CorporateCode))
        {
            var code = query.CorporateCode.Trim().ToLower();
            rows = rows.Where(x => x.CorporateCode.ToLower().Contains(code));
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            rows = rows.Where(x =>
                x.CorporateCode.ToLower().Contains(search) ||
                x.CompanyName.ToLower().Contains(search) ||
                (x.ContactPersonName != null && x.ContactPersonName.ToLower().Contains(search)) ||
                (x.Email != null && x.Email.ToLower().Contains(search)) ||
                (x.Phone != null && x.Phone.ToLower().Contains(search)));
        }
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = NormalizeChoice(query.Status, CorporateStatuses, "status");
            rows = rows.Where(x => x.Status == status);
        }

        rows = rows.OrderBy(x => x.Hotel.Name).ThenBy(x => x.CompanyName).ThenBy(x => x.CorporateCode);
        var result = await ToPagedResultAsync(rows.Select(ToCorporateDtoExpression()), query, cancellationToken);
        await LocalizeCorporateCustomersAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<CorporateCustomerDto> CreateCorporateCustomerAsync(UpsertCorporateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateCorporateRequestAsync(request, null, cancellationToken);
        var row = new CorporateCustomer
        {
            Id = Guid.NewGuid(),
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(row, request);
        _repo.AddCorporateCustomer(row);
        await _repo.SaveChangesAsync(cancellationToken);
        return await _repo.CorporateCustomers
            .Include(x => x.Hotel)
            .Include(x => x.ContractRatePlan)
            .Where(x => x.Id == row.Id)
            .Select(ToCorporateDtoExpression())
            .FirstAsync(cancellationToken);
    }

    public async Task<bool> UpdateCorporateCustomerAsync(Guid id, UpsertCorporateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.CorporateCustomers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        await ValidateCorporateRequestAsync(request, id, cancellationToken);
        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteCorporateCustomerAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.CorporateCustomers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (row is null) return false;
        row.IsDeleted = true;
        row.Status = "Inactive";
        row.ModifiedOnUtc = DateTime.UtcNow;
        await _repo.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task LocalizeCustomerTypesAsync(IEnumerable<CustomerTypeDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            var entityId = item.Id.ToString(CultureInfo.InvariantCulture);
            item.CustomerTypeName = await _translations.TranslateOrDefaultAsync("CustomerTypes", entityId, "CustomerTypeName", item.CustomerTypeName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("CustomerTypes", entityId, "Description", item.Description, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeGuestTypesAsync(IEnumerable<GuestTypeDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            var entityId = item.Id.ToString(CultureInfo.InvariantCulture);
            item.GuestTypeName = await _translations.TranslateOrDefaultAsync("GuestTypes", entityId, "GuestTypeName", item.GuestTypeName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("GuestTypes", entityId, "Description", item.Description, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeGuestCategoriesAsync(IEnumerable<GuestCategoryDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            var entityId = item.Id.ToString(CultureInfo.InvariantCulture);
            item.GuestCategoryName = await _translations.TranslateOrDefaultAsync("GuestCategories", entityId, "GuestCategoryName", item.GuestCategoryName, languageCode, cancellationToken);
            item.Description = await _translations.TranslateOrDefaultAsync("GuestCategories", entityId, "Description", item.Description, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeDocumentTypesAsync(IEnumerable<DocumentTypeDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.DocumentTypeName = await _translations.TranslateOrDefaultAsync("DocumentTypes", item.Id.ToString(CultureInfo.InvariantCulture), "DocumentTypeName", item.DocumentTypeName, languageCode, cancellationToken);
        }
    }

    private async Task LocalizeCorporateCustomersAsync(IEnumerable<CorporateCustomerDto> items, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.HotelName = await _translations.TranslateOrDefaultAsync("Hotels", item.HotelId.ToString(), "DisplayName", item.HotelName, languageCode, cancellationToken);
            if (item.ContractRatePlanId is { } ratePlanId)
            {
                item.ContractRatePlanName = await _translations.TranslateOrDefaultAsync("RatePlans", ratePlanId.ToString(), "RatePlanName", item.ContractRatePlanName, languageCode, cancellationToken);
            }
        }
    }

    private async Task LocalizeLookupNamesAsync(IEnumerable<GuestCustomerLookupDto> items, string entityType, string fieldName, CancellationToken cancellationToken)
    {
        var languageCode = CurrentLanguageCode();
        foreach (var item in items)
        {
            item.Name = await _translations.TranslateOrDefaultAsync(entityType, item.Id, fieldName, item.Name, languageCode, cancellationToken);
        }
    }

    private static string CurrentLanguageCode() =>
        LocalizationService.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name);

    private async Task ValidateCorporateRequestAsync(UpsertCorporateCustomerRequest request, Guid? id, CancellationToken cancellationToken)
    {
        if (request.HotelId == Guid.Empty) throw GuestCustomerValidationException.For("hotelId", "Hotel is required.");
        ValidateRequired(request.CorporateCode, "Corporate code is required.");
        ValidateRequired(request.CompanyName, "Company name is required.");
        ValidateRequired(request.ContactPersonName, "Contact person name is required.");
        ValidateRequired(request.ContactEmail, "Contact email is required.");
        ValidateRequired(request.ContactPhone, "Contact phone is required.");
        if (!request.ContactEmail!.Contains('@', StringComparison.Ordinal))
        {
            throw GuestCustomerValidationException.For("contactEmail", "Contact email must be valid.");
        }
        if (request.CreditLimit is < 0) throw GuestCustomerValidationException.For("creditLimit", "Credit limit cannot be negative.");
        if (request.PaymentTermsDays is < 0) throw GuestCustomerValidationException.For("paymentTermsDays", "Payment terms days cannot be negative.");

        var hotelExists = await _repo.Hotels.AnyAsync(x => x.HotelId == request.HotelId && !x.IsDeleted, cancellationToken);
        if (!hotelExists) throw GuestCustomerValidationException.For("hotelId", "Hotel is invalid.");

        if (request.ContractRatePlanId is { } ratePlanId && ratePlanId != Guid.Empty)
        {
            var ratePlanExists = await _repo.RatePlans.AnyAsync(x => x.Id == ratePlanId && x.HotelId == request.HotelId && !x.IsDeleted, cancellationToken);
            if (!ratePlanExists) throw GuestCustomerValidationException.For("contractRatePlanId", "Contract rate plan must belong to the selected hotel.");
        }

        var code = NormalizeCode(request.CorporateCode);
        var duplicate = await _repo.CorporateCustomers.AnyAsync(x =>
            x.Id != id &&
            x.HotelId == request.HotelId &&
            !x.IsDeleted &&
            x.CorporateCode == code,
            cancellationToken);
        if (duplicate)
        {
            throw GuestCustomerConflictException.For("corporateCode", $"Corporate code '{code}' already exists for this hotel.");
        }
    }

    private static IQueryable<T> ApplySimpleFilters<T>(
        IQueryable<T> query,
        GuestCustomerListQuery filters,
        string codeProperty,
        string nameProperty,
        string descriptionProperty)
        where T : class
    {
        if (!string.IsNullOrWhiteSpace(filters.Search))
        {
            var search = filters.Search.Trim().ToLower();
            query = query.Where(x =>
                EF.Property<string>(x, codeProperty).ToLower().Contains(search) ||
                EF.Property<string>(x, nameProperty).ToLower().Contains(search) ||
                (EF.Property<string?>(x, descriptionProperty) != null && EF.Property<string>(x, descriptionProperty).ToLower().Contains(search)));
        }
        if (!string.IsNullOrWhiteSpace(filters.Status))
        {
            var status = NormalizeStatus(filters.Status);
            query = query.Where(x => EF.Property<string>(x, "Status") == status);
        }

        return query.OrderBy(x => EF.Property<int>(x, "DisplayOrder")).ThenBy(x => EF.Property<string>(x, codeProperty));
    }

    private static async Task<GuestCustomerPagedResult<T>> ToPagedResultAsync<T>(IQueryable<T> query, GuestCustomerListQuery listQuery, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, listQuery.Page);
        var size = Math.Clamp(listQuery.Size, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return new GuestCustomerPagedResult<T>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            Size = size,
            PageSize = size
        };
    }

    private static System.Linq.Expressions.Expression<Func<CorporateCustomer, CorporateCustomerDto>> ToCorporateDtoExpression() =>
        x => new CorporateCustomerDto
        {
            Id = x.Id,
            HotelId = x.HotelId,
            HotelName = x.Hotel.Name,
            CorporateCode = x.CorporateCode,
            CompanyName = x.CompanyName,
            ContactPersonName = x.ContactPersonName,
            ContactEmail = x.Email,
            ContactPhone = x.Phone,
            BillingAddress = x.BillingAddress,
            TaxRegistrationNumber = x.TaxRegistrationNumber,
            CreditLimit = x.CreditLimit,
            PaymentTermsDays = x.PaymentTermsDays,
            ContractRatePlanId = x.ContractRatePlanId,
            ContractRatePlanName = x.ContractRatePlan != null ? x.ContractRatePlan.RatePlanName : null,
            Status = x.Status,
            Remarks = x.Remarks
        };

    private static void Apply(CorporateCustomer row, UpsertCorporateCustomerRequest request)
    {
        row.HotelId = request.HotelId;
        row.CorporateCode = NormalizeCode(request.CorporateCode);
        row.CompanyName = request.CompanyName!.Trim();
        row.ContactPersonName = request.ContactPersonName!.Trim();
        row.Email = request.ContactEmail!.Trim();
        row.Phone = request.ContactPhone!.Trim();
        row.BillingAddress = TrimToNull(request.BillingAddress);
        row.TaxRegistrationNumber = TrimToNull(request.TaxRegistrationNumber);
        row.CreditLimit = request.CreditLimit;
        row.PaymentTermsDays = request.PaymentTermsDays;
        row.ContractRatePlanId = request.ContractRatePlanId == Guid.Empty ? null : request.ContractRatePlanId;
        row.Status = NormalizeChoice(request.Status, CorporateStatuses, "status");
        row.Remarks = TrimToNull(request.Remarks);
    }

    private static CustomerTypeDto ToDto(CustomerType row) => new()
    {
        Id = row.Id,
        CustomerTypeCode = row.CustomerTypeCode,
        CustomerTypeName = row.CustomerTypeName,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static GuestTypeDto ToDto(GuestType row) => new()
    {
        Id = row.Id,
        GuestTypeCode = row.GuestTypeCode,
        GuestTypeName = row.GuestTypeName,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static GuestCategoryDto ToDto(GuestCategory row) => new()
    {
        Id = row.Id,
        GuestCategoryCode = row.GuestCategoryCode,
        GuestCategoryName = row.GuestCategoryName,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static DocumentTypeDto ToDto(DocumentType row) => new()
    {
        Id = row.Id,
        DocumentTypeCode = row.DocumentTypeCode,
        DocumentTypeName = row.DocumentTypeName,
        Country = row.Country,
        IsMandatory = row.IsMandatory,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static string NormalizeCode(string? value) => value?.Trim().ToUpperInvariant() ?? string.Empty;
    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string NormalizeStatus(string? value) => NormalizeChoice(value, Statuses, "status");

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> allowed, string field)
    {
        var candidate = string.IsNullOrWhiteSpace(value) ? allowed.First() : value.Trim();
        var normalized = allowed.FirstOrDefault(x => x.Equals(candidate, StringComparison.OrdinalIgnoreCase));
        if (normalized is null)
        {
            throw GuestCustomerValidationException.For(field, $"{field} must be one of: {string.Join(", ", allowed)}.");
        }

        return normalized;
    }

    private static void ValidateRequired(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw GuestCustomerValidationException.For("required", message);
        }
    }
}

public class GuestCustomerValidationException : Exception
{
    public GuestCustomerValidationException(Dictionary<string, string[]> errors, string message) : base(message) =>
        Errors = errors;

    public Dictionary<string, string[]> Errors { get; }

    public static GuestCustomerValidationException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}

public sealed class GuestCustomerConflictException : GuestCustomerValidationException
{
    private GuestCustomerConflictException(Dictionary<string, string[]> errors, string message) : base(errors, message) { }

    public static new GuestCustomerConflictException For(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] }, message);
}
