using Microsoft.AspNetCore.Mvc;
using MiniCrm.Api.Contracts;
using MiniCrm.Domain.Abstractions;

[ApiController]
[Route("api/customers/{customerId:int}/contacts")]
public sealed class ContactsController(ICustomerRepository repository) : ControllerBase
{
    // GET api/customers/5/contacts
    [HttpGet]
    public async Task<ActionResult<List<ContactResponse>>> GetAll(int customerId, CancellationToken ct)
    {
        var customer = await repository.GetByIdAsync(customerId, ct);
        if (customer is null)
        {
            return NotFound();
        }

        return customer.Contacts.Select(c => c.ToResponse()).ToList();
    }

    // GET api/customers/5/contacts/12
    [HttpGet("{contactId:int}")]
    public async Task<ActionResult<ContactResponse>> GetById(int customerId, int contactId, CancellationToken ct)
    {
        var customer = await repository.GetByIdAsync(customerId, ct);
        if (customer is null)
        {
            return NotFound();
        }

        var contact = customer.Contacts.FirstOrDefault(c => c.Id == contactId);
        if (contact is null)
        {
            return NotFound();
        }

        return contact.ToResponse();
    }
}