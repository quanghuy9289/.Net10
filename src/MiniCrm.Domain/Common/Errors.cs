namespace MiniCrm.Domain.Common;

public enum ErrorType {
    Validation,
    NotFound,
    Conflict
}

public sealed record Error(string Code, string Message, ErrorType Type = ErrorType.Validation);

public static class CustomerErrors
{
    public static Error NotFound(Guid customerId) =>
        new("Customer.NotFound", $"Customer with ID '{customerId}' was not found.", ErrorType.NotFound);

    public static Error Conflict () =>
        new("Customer.Conflict", $"A customer with the same ID already edited by another user.", ErrorType.Conflict);

    public static Error MergeIntoSelf(Guid customerId) =>
        new("Customer.MergeIntoSelf", $"Cannot merge customer with ID '{customerId}' into itself.", ErrorType.Validation);
}