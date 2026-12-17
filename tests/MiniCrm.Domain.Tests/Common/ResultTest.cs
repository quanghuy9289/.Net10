using MiniCrm.Domain.Common;
using MiniCrm.Domain.Validation;

namespace MiniCrm.Domain.Tests.Common;

public class ResultTest
{
    [Fact]
    public void Success_returns_a_successful_result()
    {
        var result = Result<int>.Success(1);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(1, result.Value);
        Assert.Null(result.Error);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Failure_returns_a_failed_result_with_the_error()
    {
        IReadOnlyList<ValidationError> validationErrors = new List<ValidationError>
        {
            new("Field1", "Error message 1"),
            new("Field2", "Error message 2")
        };
        var result = Result<int>.Failure(validationErrors);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(validationErrors.Count, result.Errors.Count);
        Assert.Same(CommonErrors.Validation, result.Error); // mọi thất bại đều có Error
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void Failure_with_business_error_has_error_and_no_validation_errors()
    {
        var error = new Error("Customer.NotFound", "not found", ErrorType.NotFound);

        var result = Result<int>.Failure(error);

        Assert.True(result.IsFailure);
        Assert.Same(error, result.Error);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Accessing_Value_of_a_failure_throws()
    {
        var result = Result<int>.Failure(new Error("X", "x"));

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Failure_copies_the_validation_errors()
    {
        var errors = new List<ValidationError> { new("Name", "required") };
        var result = Result<int>.Failure(errors);

        errors.Add(new ValidationError("Email", "invalid"));

        Assert.Single(result.Errors);
    }

    [Fact]
    public void Failure_without_any_validation_error_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => Result<int>.Failure(new List<ValidationError>()));
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => Result<string>.Success(null!));
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure((Error)null!));
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure((IReadOnlyList<ValidationError>)null!));
    }
}
