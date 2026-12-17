using System.Diagnostics.CodeAnalysis;
using MiniCrm.Domain.Validation;

namespace MiniCrm.Domain.Common;

/// <summary>
/// Kết quả của một thao tác: thành công kèm <see cref="Value"/>, hoặc thất bại kèm <see cref="Error"/>.
/// Mọi thất bại đều có <see cref="Error"/>; riêng thất bại do validation
/// (<see cref="ErrorType.Validation"/>) có thêm chi tiết từng field trong <see cref="Errors"/>.
/// </summary>
public sealed class Result<T> where T : notnull
{
    private readonly T? _value;

    private Result(T value)
    {
        IsSuccess = true;
        _value = value;
        Errors = [];
    }

    private Result(Error error, IReadOnlyList<ValidationError> validationErrors)
    {
        IsSuccess = false;
        Error = error;
        Errors = validationErrors;
    }

    // MemberNotNullWhen: sau `if (!result.IsSuccess)` compiler biết Error khác null
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access Value when the result is a failure.");

    /// <summary>Lỗi của thao tác; null khi và chỉ khi thành công.</summary>
    public Error? Error { get; }

    /// <summary>Chi tiết lỗi validation theo field; chỉ có phần tử khi <c>Error.Type</c> là Validation.</summary>
    public IReadOnlyList<ValidationError> Errors { get; }

    public static Result<T> Success(T value)
    {
        if (value is null) throw new ArgumentNullException(nameof(value)); // notnull chỉ là cảnh báo lúc compile
        return new(value);
    }

    public static Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(error, []);
    }

    public static Result<T> Failure(IReadOnlyList<ValidationError> validationErrors)
    {
        ArgumentNullException.ThrowIfNull(validationErrors);
        if (validationErrors.Count == 0)
            throw new ArgumentException("A validation failure needs at least one error.", nameof(validationErrors));

        return new(CommonErrors.Validation, [.. validationErrors]); // copy: caller sửa list gốc sau đó không ảnh hưởng result
    }
}
