using Microsoft.EntityFrameworkCore;
using Sprout.Domain.Common;
using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Users;

namespace Sprout.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>Compares text without regard to case, so a unique index on "Dairy" also refuses "dairy".</summary>
    internal const string CaseInsensitive = "case_insensitive";

    public DbSet<User> Users => Set<User>();

    public DbSet<ApprovedEmail> ApprovedEmails => Set<ApprovedEmail>();

    public DbSet<ListType> ListTypes => Set<ListType>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<TodoList> TodoLists => Set<TodoList>();

    public DbSet<TodoItem> TodoItems => Set<TodoItem>();

    public DbSet<ListMember> ListMembers => Set<ListMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasCollation(CaseInsensitive, locale: "und-u-ks-level2", provider: "icu", deterministic: false);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Entities create their own ids. Without this, EF takes a new item on an existing list for a saved one,
        // and updates it instead of inserting it.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            modelBuilder.Entity(entity.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }

        modelBuilder.UseSnakeCaseNames();
    }
}
