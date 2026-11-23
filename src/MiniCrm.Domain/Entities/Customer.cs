using MiniCrm.Domain.Validation;

namespace MiniCrm.Domain.Entities;

public sealed class Customer
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public required string Email { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateOnly? FirstContactedAt { get; init; }
    public bool IsActive { get; set; } = true;

    private readonly List<Contact> _contacts = [];
    public IReadOnlyList<Contact> Contacts => _contacts;

    private readonly List<Note> _notes = [];
    public IReadOnlyList<Note> Notes => _notes;

    public IReadOnlyList<ValidationError> AddContacts(List<Contact> contacts)
    {
        var validationErrors = new List<ValidationError>();

        foreach (var contact in contacts)
        {
            var errors = AddContact(contact);
            validationErrors.AddRange(errors);
        }

        return validationErrors;
    }

    public IReadOnlyList<ValidationError> AddContact(Contact contact)
    {
        if (contact.CustomerId != Id)
        {
            return [new ValidationError(nameof(Contact.CustomerId), "Contact's CustomerId does not match the Customer's Id.")];
        }

        ContactValidator contactValidator = new ContactValidator();
        var validationErrors = contactValidator.Validate(contact);
        if (validationErrors.Any())
        {
            return validationErrors;
        }

        _contacts.Add(contact);
        return [];
    }

    public IReadOnlyList<ValidationError> AddNotes(List<Note> notes)
    {
        var validationErrors = new List<ValidationError>();

        foreach (var note in notes)
        {
            var errors = AddNote(note);
            validationErrors.AddRange(errors);
        }

        return validationErrors;
    }

    public IReadOnlyList<ValidationError> AddNote(Note note)
    {
        if (note.CustomerId != Id)
        {
            return [new ValidationError(nameof(Note.CustomerId), "Note's CustomerId does not match the Customer's Id.")];
        }
        
        _notes.Add(note);
        return [];
    }
}
