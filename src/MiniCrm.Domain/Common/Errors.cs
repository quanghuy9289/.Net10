namespace MiniCrm.Domain.Common;

public enum ErrorType {
    Validation,
    NotFound,
    Conflict
}

public sealed record Error(string Code, string Message, ErrorType Type = ErrorType.Validation);

public static class CommonErrors
{
    // Error chung cho Result<T>.Failure(validationErrors); chi tiết nằm trong Result<T>.Errors
    public static readonly Error Validation =
        new("Validation", "One or more validation errors occurred.", ErrorType.Validation);
}

public static class CustomerErrors
{
    public static Error AlreadyExists(int customerId) =>
        new("Customer.AlreadyExists", $"Customer with ID '{customerId}' already exists.", ErrorType.Conflict);

    public static Error NotFound(int customerId) =>
        new("Customer.NotFound", $"Customer with ID '{customerId}' was not found.", ErrorType.NotFound);

    public static Error Conflict () =>
        new("Customer.Conflict", $"A customer with the same ID already edited by another user.", ErrorType.Conflict);

    public static Error MergeIntoSelf(int customerId) =>
        new("Customer.MergeIntoSelf", $"Cannot merge customer with ID '{customerId}' into itself.", ErrorType.Validation);
}