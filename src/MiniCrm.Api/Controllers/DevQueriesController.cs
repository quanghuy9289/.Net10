
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using MiniCrm.Domain.Entities;
using MiniCrm.Infrastructure.Persistence;
using System.Diagnostics;
using Microsoft.IdentityModel.Tokens;

[ApiController]
[Route("dev/queries")]
public sealed class DevQueriesController(
    MiniCrmDbContext dbContext, 
    IWebHostEnvironment env, 
    ILogger<DevQueriesController> logger) : ControllerBase
{
    [HttpPost("seed")]
    public async Task<IActionResult> Seed(CancellationToken cancellationToken)
    {
        logger.LogInformation("Start seeding data...");
        if (!env.IsDevelopment())
        {
            return Forbid();
        }

        if (await dbContext.Customers.AnyAsync(cancellationToken))
        {
            return Ok("Database already seeded.");
        }

        for (int i = 1; i <= 200; i++)
        {
            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                Name = $"Customer {i}",
                Email = $"c{i}@{(i % 10 == 0 ? "vip" : "mail")}.com",
                IsActive = i % 3 != 0,
            };

            for (int j = 1; j <= 5; j++)
            {
                customer.AddContact(new Contact
                {
                    CustomerId = customer.Id,
                    Type = ContactType.Phone,
                    Value = $"090{i:D4}{j:D3}"
                });
            }

            for (int k = 1; k <= 20; k++)
            {
                customer.AddNote(new Note
                {
                    CustomerId = customer.Id,
                    AuthorId = $"Author {k}",
                    Content = $"Note {k} for Customer {i}",
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-k)
                });
            }

            dbContext.Customers.Add(customer);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        
        return Ok("200 customers, 1000 contacts, and 4000 notes have been seeded.");
    }

    [HttpGet("include")]
    public async Task<IActionResult> IncludeAll(CancellationToken ct)
    {
        var customers = await dbContext.Customers
                .Include(c => c.Contacts)
                .Include(c => c.Notes)
                .AsSplitQuery()
                .ToListAsync(ct);
        
        return Ok(customers.Count);
    }

    public sealed record CustomerSummaryDto(
        Guid Id, 
        string Name, 
        int ContactCount,
        string?LatestNote);

    [HttpGet("projection")]
    public async Task<IActionResult> Projection(CancellationToken ct)
    {
        var result = await dbContext.Customers
            .Include(c => c.Notes)
            .Select(c => new CustomerSummaryDto(
                c.Id,
                c.Name,
                c.Contacts.Count,
                c.Notes.OrderByDescending(n => n.CreatedAt).Select(n => n.Content).FirstOrDefault()
            ))
            .ToListAsync(ct);
        
        return Ok(result);
    }

    private static bool IsVip(Customer c) => c.Email.EndsWith("@vip.com");
    private static bool IsVip(string email) => email.EndsWith("@vip.com");

    [HttpGet("client-eval")]
    public async Task<IActionResult> ClientEval(CancellationToken ct)
    {
        //var vips = await dbContext.Customers.Where(c => IsVip(c)).ToListAsync(ct); // exception .Where(c => DevQueriesController.IsVip(c))' could not be translated
        
        // fix 1: avoid using untranslated methods in linq => right fix
        var vips = await dbContext.Customers.Where(c => c.Email.EndsWith("@vip.com")).ToListAsync(ct);

        // fix 2 => anti-pattern: enumerable load all records in db => bad
        //var vips = await dbContext.Customers.AsAsyncEnumerable().Where(c => IsVip(c)).ToListAsync(ct);

        // fix 3: projection in the last Select with property in method instead of entity, however still get full records => bad
        //var vips = await dbContext.Customers.Select(c => new {c.Name, Vip=IsVip(c.Email)}).ToListAsync(ct);

        return Ok(vips);
    }


    [HttpGet("n-plus-one")]
    public async Task<IActionResult> NPlusOne(CancellationToken ct)
    {
        // N+1 query
        // var customers = await dbContext.Customers
        //     .Where(c => c.IsActive)
        //     .ToListAsync(ct);
        // var result = new List<object>();
        // foreach(var c in customers)
        // {
        //     var noteCount = await dbContext.Notes.CountAsync(n => n.CustomerId == c.Id, ct);
        //     result.Add(new {c.Name, noteCount});
        // }

        // fix
        return Ok(await dbContext.Customers
            .Where(c => c.IsActive)
            .Select(c => new {Name = c.Name, NoteCount = c.Notes.Count})
            .ToListAsync(ct));
    }

    private sealed record MeasureResult(long Ms, int TrackedEntries);

    [HttpGet("tracking")]
    public async Task<IActionResult> Tracking([FromServices] IServiceScopeFactory scopeFactory, CancellationToken ct)
    {
        async Task<MeasureResult> Measure(bool noTracking)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var ctx = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
            var query = noTracking ? ctx.Notes.AsNoTracking() : ctx.Notes;

            var sw = Stopwatch.StartNew();
            _ = await query.ToListAsync(ct);
            sw.Stop();
            return new MeasureResult(sw.ElapsedMilliseconds, ctx.ChangeTracker.Entries().Count());
        }

        async Task<MeasureResult> UpdateNote(bool noTracking)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var ctx = scope.ServiceProvider.GetRequiredService<MiniCrmDbContext>();
            var query = noTracking ? ctx.Notes.AsNoTracking() : ctx.Notes;

            var sw = Stopwatch.StartNew();
            var note = await query.FirstOrDefaultAsync(ct);
            if (note != null)
            {
                note.Content = "update content";
            }
            sw.Stop();
            ctx.SaveChanges();
            return new MeasureResult(sw.ElapsedMilliseconds, ctx.ChangeTracker.Entries().Count());
        }

        await Measure(false); // warm-up: take time to compile the first query

        var tracked = await Measure(false);
        var noTrack = await Measure(true);

        var updateNoteTracked = await UpdateNote(false);
        var updateNoteNoTrack = await UpdateNote(true);

        return Ok(new {tracked, noTrack, updateNoteTracked, updateNoteNoTrack});
    }
}