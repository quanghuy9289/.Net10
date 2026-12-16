using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MiniCrm.Domain.Entities;

namespace MiniCrm.Infrastructure.Persistence;

public sealed class MiniCrmDbContext(DbContextOptions<MiniCrmDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Contact> Contacts => Set<Contact>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(MiniCrmDbContext).Assembly);

    // datetime2 không lưu Kind → EF đọc ra DateTimeKind.Unspecified.
    // Quy ước: mọi DateTime trong DB là UTC, nên gắn lại Kind = Utc khi đọc
    // (JSON trả về có hậu tố "Z", client không hiểu nhầm thành giờ địa phương).
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
