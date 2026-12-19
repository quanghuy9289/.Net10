using Microsoft.AspNetCore.Mvc;
using MiniCrm.Api.Contracts;
using MiniCrm.Domain.Abstractions;
using MiniCrm.Domain.Validation;
using MiniCrm.Domain.Common;
using MiniCrm.Domain.Entities;
using MiniCrm.Infrastructure;

namespace MiniCrm.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController(ICustomerRepository repository) : ControllerBase
{
    // GET api/customers → 200
    [HttpGet]
    public async Task<ActionResult<List<CustomerResponse>>> GetAll(CancellationToken ct)
    {
        var customers = await repository.GetAllAsync(ct);
        return customers.Select(customer => customer.ToResponse()).ToList();
    }

    // GET api/customers/5 → 200 | 404
    [HttpGet("{id:int}")]
    //[ServiceFilter<CustomerExistsFilter>] // Apply the CustomerExistsFilter to this action
    public async Task<ActionResult<CustomerResponse>> GetById(int id, CancellationToken ct)
    {
        var customer = await repository.GetByIdAsync(id, ct);
        if (customer is null)
        {
            return NotFound();
        }

        return customer.ToResponse(); // implicit -> 200 OK
    }

    // POST api/customers → 201 + Location | 400 (tự động)
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(CreateCustomerRequest request, CancellationToken ct)
    {
        var customer = request.ToDomain();

        await repository.AddAsync(customer, ct);

        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer.ToResponse());
    }

    // PUT api/customers/5 → 204 | 404 | 400
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateCustomerRequest request, [FromServices] CustomerCommands commands, CancellationToken ct)
    {
        var result = await commands.UpdateAsync(id, request.Name, request.Email, request.RowVersion, ct);
        return result.IsSuccess
            ? Ok(CustomerMappings.ToResponse(result.Value))
            : ToFailure(result);
        // var existing = await repository.GetByIdAsync(id, ct);
        // if (existing is null)
        //     return NotFound();

        // // Nếu Customer là record: dùng `with`. Nếu là class có setter: gán trực tiếp.
        // existing.Name = request.Name;
        // existing.Email = request.Email;
        // existing.IsActive = request.IsActive;
        // existing.UpdatedAt = DateTime.UtcNow;

        // await repository.UpdateAsync(existing, ct);

        // return NoContent();
    }

    // DELETE api/customers/5 → 204 | 404
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => await repository.DeleteAsync(id, ct) ? NoContent() : NotFound();
    
    // Mọi thất bại đều có Error; lỗi validation theo field (Errors) → ValidationProblem 400,
    // còn lại map theo Error.Type (vd. MergeIntoSelf: Validation nhưng không có field → Problem 400)
    private ActionResult ToFailure<T>(Result<T> result) where T : notnull
    {
        if (result.IsSuccess)
            throw new InvalidOperationException("ToFailure called with a successful result.");

        return result.Error.Type == ErrorType.Validation && result.Errors.Count > 0
            ? ToValidationProblem(result.Errors)
            : ToProblem(result.Error);
    }

    private ObjectResult ToProblem(Error error) => error.Type switch
    {
        ErrorType.NotFound => Problem(statusCode: StatusCodes.Status404NotFound, title: error.Message),
        ErrorType.Conflict => Problem(statusCode: StatusCodes.Status409Conflict, title: error.Message, detail: "Retry the operation with the latest data."),
        _ => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Message)
    };

    private ActionResult ToValidationProblem(IReadOnlyList<ValidationError> errors)
    {
        foreach (var e in errors)
            ModelState.AddModelError(e.Field, e.Message);
        return ValidationProblem(ModelState);
    }

    [HttpPost("{id:int}/merge-into/{targetId:int}")]
    public async Task<IActionResult> Merge(int id, int targetId, [FromServices] CustomerCommands commands, CancellationToken ct)
    {
        var result = await commands.MergeAsync(id, targetId, ct);
        return result.IsSuccess
            ? Ok(new { moved = result.Value })
            : ToFailure(result); // trước đây đọc Value khi thất bại → InvalidOperationException → 500
    }

    [HttpPost("deactivate-by-domain-A/{domain}")]
    public async Task<IActionResult> DeactivateByDomainA(string domain, [FromServices] CustomerCommands commands, CancellationToken ct)
    {
        var result = await commands.DeactivateByDomain_LoadAndModifyAsync(domain, ct);
        return Ok(new { deactivated = result });
    }

    [HttpPost("deactivate-by-domain-B/{domain}")]
    public async Task<IActionResult> DeactivateByDomainB(string domain, [FromServices] CustomerCommands commands, CancellationToken ct)
    {
        var result = await commands.DeactivateByDomain_BulkAsync(domain, ct);
        return Ok(new { deactivated = result });
    }

    [HttpGet("keyword={keyword}")]
    public async Task<ActionResult<List<CustomerResponse>>> SearchCustomers(string keyword, CancellationToken ct)
    {
        var rows = await repository.SearchAsync(keyword, ct);

        return Ok(rows.Select(c => c.ToResponse()).ToList());
    }
}
