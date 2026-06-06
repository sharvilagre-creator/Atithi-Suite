using System.Globalization;
using AtithiSuite.Application.DTOs.GuestCustomer;
using AtithiSuite.Application.Services.Localization;
using AtithiSuite.Core.Entities;
using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface IGuestCustomerService
{
    Task<IReadOnlyList<GuestCustomerLookupDto>> GetHotelsAsync(
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuestCustomerLookupDto>> GetRatePlansAsync(
        Guid? hotelId,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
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
    Task<GuestCustomerPagedResult<CorporateCustomerDto>> GetCorporateCustomersAsync(
        GuestCustomerListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<CorporateCustomerDto> CreateCorporateCustomerAsync(
        UpsertCorporateCustomerRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<bool> UpdateCorporateCustomerAsync(
        Guid id,
        UpsertCorporateCustomerRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteCorporateCustomerAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default);
}

public sealed class GuestCustomerService : IGuestCustomerService
{
    private static readonly string[] Statuses = ["Active", "Inactive"];
    private static readonly string[] CorporateStatuses = ["Active", "Inactive", "Blocked"];
    private const string CustomerTypeMaster = "CustomerType";
    private const string GuestTypeMaster = "GuestType";
    private const string GuestCategoryMaster = "GuestCategory";
    private const string DocumentTypeMaster = "DocumentType";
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
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var items = (await _repo.ListHotelsAsync(AccessScope(currentUserId, canViewAll, hotelAccessIds), cancellationToken))
            .Select(x => new GuestCustomerLookupDto
            {
                Id = x.HotelId.ToString(),
                Code = x.HotelCode ?? string.Empty,
                Name = x.Name,
                Status = x.Status
            })
            .ToList();
        await LocalizeLookupNamesAsync(items, "Hotels", "DisplayName", cancellationToken);
        return items;
    }

    private static GuestCustomerAccessScope AccessScope(
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds) =>
        new(currentUserId, canViewAll, hotelAccessIds);

    public async Task<IReadOnlyList<GuestCustomerLookupDto>> GetRatePlansAsync(
        Guid? hotelId,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveHotelId = hotelId is { } value && value != Guid.Empty ? value : (Guid?)null;
        var items = (await _repo.ListRatePlansAsync(effectiveHotelId, AccessScope(currentUserId, canViewAll, hotelAccessIds), cancellationToken))
            .Select(x => new GuestCustomerLookupDto
            {
                Id = x.Id.ToString(),
                Code = x.Code,
                Name = x.Name,
                Status = x.Status,
                ParentId = x.HotelId.ToString()
            })
            .ToList();
        await LocalizeLookupNamesAsync(items, "RatePlans", "RatePlanName", cancellationToken);
        return items;
    }

    public async Task<GuestCustomerPagedResult<CustomerTypeDto>> GetCustomerTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await ListSimpleMastersAsync(CustomerTypeMaster, query, ToCustomerTypeDto, cancellationToken);
        await LocalizeCustomerTypesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<CustomerTypeDto> CreateCustomerTypeAsync(UpsertCustomerTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.CustomerTypeCode, "Customer type code is required.");
        ValidateRequired(request.CustomerTypeName, "Customer type name is required.");
        var code = NormalizeCode(request.CustomerTypeCode);
        if (await _repo.SimpleMasterCodeExistsAsync(CustomerTypeMaster, code, cancellationToken: cancellationToken))
        {
            throw GuestCustomerConflictException.For("customerTypeCode", $"Customer type code '{code}' already exists.");
        }

        var row = new GuestCustomerSimpleMasterRow
        {
            MasterType = CustomerTypeMaster,
            Code = code,
            Name = request.CustomerTypeName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        row.Id = await _repo.CreateSimpleMasterAsync(row, cancellationToken);
        return ToCustomerTypeDto(row);
    }

    public async Task<bool> UpdateCustomerTypeAsync(int id, UpsertCustomerTypeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(CustomerTypeMaster, id, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.CustomerTypeCode, "Customer type code is required.");
        ValidateRequired(request.CustomerTypeName, "Customer type name is required.");
        var code = NormalizeCode(request.CustomerTypeCode);
        if (await _repo.SimpleMasterCodeExistsAsync(CustomerTypeMaster, code, id, cancellationToken))
        {
            throw GuestCustomerConflictException.For("customerTypeCode", $"Customer type code '{code}' already exists.");
        }

        row.Code = code;
        row.Name = request.CustomerTypeName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        return await _repo.UpdateSimpleMasterAsync(row, cancellationToken);
    }

    public async Task<bool> DeleteCustomerTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(CustomerTypeMaster, id, cancellationToken);
        if (row is null) return false;
        return await _repo.SoftDeleteSimpleMasterAsync(CustomerTypeMaster, id, cancellationToken);
    }

    public async Task<GuestCustomerPagedResult<GuestTypeDto>> GetGuestTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await ListSimpleMastersAsync(GuestTypeMaster, query, ToGuestTypeDto, cancellationToken);
        await LocalizeGuestTypesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<GuestTypeDto> CreateGuestTypeAsync(UpsertGuestTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.GuestTypeCode, "Guest type code is required.");
        ValidateRequired(request.GuestTypeName, "Guest type name is required.");
        var code = NormalizeCode(request.GuestTypeCode);
        if (await _repo.SimpleMasterCodeExistsAsync(GuestTypeMaster, code, cancellationToken: cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestTypeCode", $"Guest type code '{code}' already exists.");
        }

        var row = new GuestCustomerSimpleMasterRow
        {
            MasterType = GuestTypeMaster,
            Code = code,
            Name = request.GuestTypeName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        row.Id = await _repo.CreateSimpleMasterAsync(row, cancellationToken);
        return ToGuestTypeDto(row);
    }

    public async Task<bool> UpdateGuestTypeAsync(int id, UpsertGuestTypeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(GuestTypeMaster, id, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.GuestTypeCode, "Guest type code is required.");
        ValidateRequired(request.GuestTypeName, "Guest type name is required.");
        var code = NormalizeCode(request.GuestTypeCode);
        if (await _repo.SimpleMasterCodeExistsAsync(GuestTypeMaster, code, id, cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestTypeCode", $"Guest type code '{code}' already exists.");
        }

        row.Code = code;
        row.Name = request.GuestTypeName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        return await _repo.UpdateSimpleMasterAsync(row, cancellationToken);
    }

    public async Task<bool> DeleteGuestTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(GuestTypeMaster, id, cancellationToken);
        if (row is null) return false;
        return await _repo.SoftDeleteSimpleMasterAsync(GuestTypeMaster, id, cancellationToken);
    }

    public async Task<GuestCustomerPagedResult<GuestCategoryDto>> GetGuestCategoriesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await ListSimpleMastersAsync(GuestCategoryMaster, query, ToGuestCategoryDto, cancellationToken);
        await LocalizeGuestCategoriesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<GuestCategoryDto> CreateGuestCategoryAsync(UpsertGuestCategoryRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.GuestCategoryCode, "Guest category code is required.");
        ValidateRequired(request.GuestCategoryName, "Guest category name is required.");
        var code = NormalizeCode(request.GuestCategoryCode);
        if (await _repo.SimpleMasterCodeExistsAsync(GuestCategoryMaster, code, cancellationToken: cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestCategoryCode", $"Guest category code '{code}' already exists.");
        }

        var row = new GuestCustomerSimpleMasterRow
        {
            MasterType = GuestCategoryMaster,
            Code = code,
            Name = request.GuestCategoryName!.Trim(),
            Description = TrimToNull(request.Description),
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        row.Id = await _repo.CreateSimpleMasterAsync(row, cancellationToken);
        return ToGuestCategoryDto(row);
    }

    public async Task<bool> UpdateGuestCategoryAsync(int id, UpsertGuestCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(GuestCategoryMaster, id, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.GuestCategoryCode, "Guest category code is required.");
        ValidateRequired(request.GuestCategoryName, "Guest category name is required.");
        var code = NormalizeCode(request.GuestCategoryCode);
        if (await _repo.SimpleMasterCodeExistsAsync(GuestCategoryMaster, code, id, cancellationToken))
        {
            throw GuestCustomerConflictException.For("guestCategoryCode", $"Guest category code '{code}' already exists.");
        }

        row.Code = code;
        row.Name = request.GuestCategoryName!.Trim();
        row.Description = TrimToNull(request.Description);
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        return await _repo.UpdateSimpleMasterAsync(row, cancellationToken);
    }

    public async Task<bool> DeleteGuestCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(GuestCategoryMaster, id, cancellationToken);
        if (row is null) return false;
        return await _repo.SoftDeleteSimpleMasterAsync(GuestCategoryMaster, id, cancellationToken);
    }

    public async Task<GuestCustomerPagedResult<DocumentTypeDto>> GetDocumentTypesAsync(GuestCustomerListQuery query, CancellationToken cancellationToken = default)
    {
        var result = await ListSimpleMastersAsync(DocumentTypeMaster, query, ToDocumentTypeDto, cancellationToken);
        await LocalizeDocumentTypesAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<DocumentTypeDto> CreateDocumentTypeAsync(UpsertDocumentTypeRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequired(request.DocumentTypeCode, "Document type code is required.");
        ValidateRequired(request.DocumentTypeName, "Document type name is required.");
        var code = NormalizeCode(request.DocumentTypeCode);
        if (await _repo.SimpleMasterCodeExistsAsync(DocumentTypeMaster, code, cancellationToken: cancellationToken))
        {
            throw GuestCustomerConflictException.For("documentTypeCode", $"Document type code '{code}' already exists.");
        }

        var row = new GuestCustomerSimpleMasterRow
        {
            MasterType = DocumentTypeMaster,
            Code = code,
            Name = request.DocumentTypeName!.Trim(),
            Country = TrimToNull(request.Country),
            IsMandatory = request.IsMandatory,
            DisplayOrder = Math.Max(0, request.DisplayOrder),
            Status = NormalizeStatus(request.Status),
            CreatedOnUtc = DateTime.UtcNow
        };
        row.Id = await _repo.CreateSimpleMasterAsync(row, cancellationToken);
        return ToDocumentTypeDto(row);
    }

    public async Task<bool> UpdateDocumentTypeAsync(int id, UpsertDocumentTypeRequest request, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(DocumentTypeMaster, id, cancellationToken);
        if (row is null) return false;
        ValidateRequired(request.DocumentTypeCode, "Document type code is required.");
        ValidateRequired(request.DocumentTypeName, "Document type name is required.");
        var code = NormalizeCode(request.DocumentTypeCode);
        if (await _repo.SimpleMasterCodeExistsAsync(DocumentTypeMaster, code, id, cancellationToken))
        {
            throw GuestCustomerConflictException.For("documentTypeCode", $"Document type code '{code}' already exists.");
        }

        row.Code = code;
        row.Name = request.DocumentTypeName!.Trim();
        row.Country = TrimToNull(request.Country);
        row.IsMandatory = request.IsMandatory;
        row.DisplayOrder = Math.Max(0, request.DisplayOrder);
        row.Status = NormalizeStatus(request.Status);
        return await _repo.UpdateSimpleMasterAsync(row, cancellationToken);
    }

    public async Task<bool> DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await _repo.GetSimpleMasterAsync(DocumentTypeMaster, id, cancellationToken);
        if (row is null) return false;
        return await _repo.SoftDeleteSimpleMasterAsync(DocumentTypeMaster, id, cancellationToken);
    }

    public async Task<GuestCustomerPagedResult<CorporateCustomerDto>> GetCorporateCustomersAsync(
        GuestCustomerListQuery query,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var (page, size) = PageAndSize(query);
        var resultRows = await _repo.ListCorporateCustomersAsync(new GuestCustomerCorporateCustomerListQuery(
            query.HotelId is { } hotelId && hotelId != Guid.Empty ? hotelId : null,
            query.ContractRatePlanId is { } ratePlanId && ratePlanId != Guid.Empty ? ratePlanId : null,
            TrimToNull(query.CompanyName),
            TrimToNull(query.CorporateCode),
            TrimToNull(query.Search),
            string.IsNullOrWhiteSpace(query.Status) ? null : NormalizeChoice(query.Status, CorporateStatuses, "status"),
            page,
            size,
            AccessScope(currentUserId, canViewAll, hotelAccessIds)),
            cancellationToken);
        var result = ToPagedResult(resultRows.Items.Select(ToDto).ToList(), resultRows.TotalCount, page, size);
        await LocalizeCorporateCustomersAsync(result.Items, cancellationToken);
        return result;
    }

    public async Task<CorporateCustomerDto> CreateCorporateCustomerAsync(
        UpsertCorporateCustomerRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        await ValidateCorporateRequestAsync(request, null, currentUserId, canViewAll, hotelAccessIds, cancellationToken);
        var row = new CorporateCustomer
        {
            Id = Guid.NewGuid(),
            CreatedOnUtc = DateTime.UtcNow
        };
        Apply(row, request);
        await _repo.CreateCorporateCustomerAsync(row, cancellationToken);
        var created = await _repo.GetCorporateCustomerAsync(
            row.Id,
            AccessScope(currentUserId, canViewAll, hotelAccessIds),
            cancellationToken);
        return ToDto(created ?? ToRepositoryRow(row));
    }

    public async Task<bool> UpdateCorporateCustomerAsync(
        Guid id,
        UpsertCorporateCustomerRequest request,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var existing = await _repo.GetCorporateCustomerAsync(id, accessScope, cancellationToken);
        if (existing is null) return false;
        await ValidateCorporateRequestAsync(request, id, currentUserId, canViewAll, hotelAccessIds, cancellationToken);
        var row = ToEntity(existing);
        Apply(row, request);
        row.ModifiedOnUtc = DateTime.UtcNow;
        return await _repo.UpdateCorporateCustomerAsync(row, cancellationToken);
    }

    public async Task<bool> DeleteCorporateCustomerAsync(
        Guid id,
        Guid? currentUserId = null,
        bool canViewAll = true,
        IReadOnlyCollection<Guid>? hotelAccessIds = null,
        CancellationToken cancellationToken = default)
    {
        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var row = await _repo.GetCorporateCustomerAsync(id, accessScope, cancellationToken);
        if (row is null) return false;
        return await _repo.SoftDeleteCorporateCustomerAsync(id, DateTime.UtcNow, accessScope, cancellationToken);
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

    private async Task ValidateCorporateRequestAsync(
        UpsertCorporateCustomerRequest request,
        Guid? id,
        Guid? currentUserId,
        bool canViewAll,
        IReadOnlyCollection<Guid>? hotelAccessIds,
        CancellationToken cancellationToken)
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

        var accessScope = AccessScope(currentUserId, canViewAll, hotelAccessIds);
        var hotelExists = await _repo.HotelExistsAsync(request.HotelId, accessScope, cancellationToken);
        if (!hotelExists) throw GuestCustomerValidationException.For("hotelId", "Hotel is invalid.");

        if (request.ContractRatePlanId is { } ratePlanId && ratePlanId != Guid.Empty)
        {
            var ratePlanExists = await _repo.RatePlanExistsAsync(request.HotelId, ratePlanId, accessScope, cancellationToken);
            if (!ratePlanExists) throw GuestCustomerValidationException.For("contractRatePlanId", "Contract rate plan must belong to the selected hotel.");
        }

        var code = NormalizeCode(request.CorporateCode);
        var duplicate = await _repo.CorporateCustomerCodeExistsAsync(request.HotelId, code, id, cancellationToken);
        if (duplicate)
        {
            throw GuestCustomerConflictException.For("corporateCode", $"Corporate code '{code}' already exists for this hotel.");
        }
    }

    private async Task<GuestCustomerPagedResult<T>> ListSimpleMastersAsync<T>(
        string masterType,
        GuestCustomerListQuery query,
        Func<GuestCustomerSimpleMasterRow, T> mapper,
        CancellationToken cancellationToken)
    {
        var (page, size) = PageAndSize(query);
        var rows = await _repo.ListSimpleMastersAsync(new GuestCustomerSimpleMasterListQuery(
            masterType,
            TrimToNull(query.Search),
            string.IsNullOrWhiteSpace(query.Status) ? null : NormalizeStatus(query.Status),
            page,
            size),
            cancellationToken);

        return ToPagedResult(rows.Items.Select(mapper).ToList(), rows.TotalCount, page, size);
    }

    private static (int Page, int Size) PageAndSize(GuestCustomerListQuery query) =>
        (Math.Max(1, query.Page), Math.Clamp(query.Size, 1, 100));

    private static GuestCustomerPagedResult<T> ToPagedResult<T>(IReadOnlyList<T> items, int total, int page, int size) => new()
    {
        Items = items,
        TotalCount = total,
        Page = page,
        Size = size,
        PageSize = size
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

    private static CustomerTypeDto ToCustomerTypeDto(GuestCustomerSimpleMasterRow row) => new()
    {
        Id = row.Id,
        CustomerTypeCode = row.Code,
        CustomerTypeName = row.Name,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static GuestTypeDto ToGuestTypeDto(GuestCustomerSimpleMasterRow row) => new()
    {
        Id = row.Id,
        GuestTypeCode = row.Code,
        GuestTypeName = row.Name,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static GuestCategoryDto ToGuestCategoryDto(GuestCustomerSimpleMasterRow row) => new()
    {
        Id = row.Id,
        GuestCategoryCode = row.Code,
        GuestCategoryName = row.Name,
        Description = row.Description,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static DocumentTypeDto ToDocumentTypeDto(GuestCustomerSimpleMasterRow row) => new()
    {
        Id = row.Id,
        DocumentTypeCode = row.Code,
        DocumentTypeName = row.Name,
        Country = row.Country,
        IsMandatory = row.IsMandatory,
        DisplayOrder = row.DisplayOrder,
        Status = row.Status
    };

    private static CorporateCustomerDto ToDto(CorporateCustomerRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        HotelName = row.HotelName,
        CorporateCode = row.CorporateCode,
        CompanyName = row.CompanyName,
        ContactPersonName = row.ContactPersonName,
        ContactEmail = row.Email,
        ContactPhone = row.Phone,
        BillingAddress = row.BillingAddress,
        TaxRegistrationNumber = row.TaxRegistrationNumber,
        CreditLimit = row.CreditLimit,
        PaymentTermsDays = row.PaymentTermsDays,
        ContractRatePlanId = row.ContractRatePlanId,
        ContractRatePlanName = row.ContractRatePlanName,
        Status = row.Status,
        Remarks = row.Remarks
    };

    private static CorporateCustomer ToEntity(CorporateCustomerRepositoryRow row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        CorporateCode = row.CorporateCode,
        CompanyName = row.CompanyName,
        ContactPersonName = row.ContactPersonName,
        Email = row.Email,
        Phone = row.Phone,
        BillingAddress = row.BillingAddress,
        TaxRegistrationNumber = row.TaxRegistrationNumber,
        CreditLimit = row.CreditLimit,
        PaymentTermsDays = row.PaymentTermsDays,
        ContractRatePlanId = row.ContractRatePlanId,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted,
        Remarks = row.Remarks,
        RowVersion = row.RowVersion
    };

    private static CorporateCustomerRepositoryRow ToRepositoryRow(CorporateCustomer row) => new()
    {
        Id = row.Id,
        HotelId = row.HotelId,
        CorporateCode = row.CorporateCode,
        CompanyName = row.CompanyName,
        ContactPersonName = row.ContactPersonName,
        Email = row.Email,
        Phone = row.Phone,
        BillingAddress = row.BillingAddress,
        TaxRegistrationNumber = row.TaxRegistrationNumber,
        CreditLimit = row.CreditLimit,
        PaymentTermsDays = row.PaymentTermsDays,
        ContractRatePlanId = row.ContractRatePlanId,
        Status = row.Status,
        CreatedBy = row.CreatedBy,
        CreatedOnUtc = row.CreatedOnUtc,
        ModifiedBy = row.ModifiedBy,
        ModifiedOnUtc = row.ModifiedOnUtc,
        IsDeleted = row.IsDeleted,
        Remarks = row.Remarks,
        RowVersion = row.RowVersion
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
