using AtithiSuite.Core.Interfaces;

namespace AtithiSuite.Application.Services;

public interface ICustomerIdentityScopeService
{
    Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class CustomerIdentityScopeService : ICustomerIdentityScopeService
{
    private readonly ICustomerBookingRepository _repository;

    public CustomerIdentityScopeService(ICustomerBookingRepository repository) => _repository = repository;

    public async Task<CustomerIdentityScopeRecord> ResolveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new CustomerApiForbiddenException("Customer identity is missing.");
        }

        var scope = await _repository.GetCustomerScopeAsync(userId, cancellationToken);
        if (scope.UserId != userId)
        {
            throw new CustomerApiForbiddenException("Customer identity scope does not match the current user.");
        }

        if (!scope.HasLinkedIdentity)
        {
            throw new CustomerApiForbiddenException("No customer profile is linked to the current user.");
        }

        return scope;
    }
}
