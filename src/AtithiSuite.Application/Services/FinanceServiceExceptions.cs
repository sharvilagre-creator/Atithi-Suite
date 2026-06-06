namespace AtithiSuite.Application.Services;

public sealed class FinanceValidationException : Exception
{
    public FinanceValidationException(string message, Dictionary<string, string[]>? errors = null) : base(message)
    {
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public Dictionary<string, string[]> Errors { get; }
}

public sealed class FinanceNotFoundException : Exception
{
    public FinanceNotFoundException(string message) : base(message)
    {
    }
}

public sealed class FinanceConflictException : Exception
{
    public FinanceConflictException(string message) : base(message)
    {
    }
}
