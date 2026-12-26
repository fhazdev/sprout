using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Users;

namespace Sprout.Infrastructure.Persistence.Configurations;

internal sealed class ListTypeConfiguration : IEntityTypeConfiguration<ListType>
{
    public void Configure(EntityTypeBuilder<ListType> builder)
    {
        builder.Property(type => type.Name)
            .HasMaxLength(ListType.MaxNameLength)
            .UseCollation(AppDbContext.CaseInsensitive);
        builder.Property(type => type.Blurb).HasMaxLength(ListType.MaxBlurbLength);
        builder.Ignore(type => type.OrderedCategories);

        // Each category change also updates its type. If two happen at once, the second is refused, because saving
        // both could mix up the order. Postgres keeps this version in a system column.
        builder.Property<uint>("Version").HasColumnName("xmin").IsRowVersion();

        builder.HasOne<User>().WithMany().HasForeignKey(type => type.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(type => type.Categories).WithOne().HasForeignKey(category => category.ListTypeId);

        builder.HasIndex(type => new { type.OwnerId, type.Name }).IsUnique();
        builder.HasIndex(type => type.OwnerId, "ix_list_types_one_default").IsUnique().HasFilter("is_default");
    }
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.Property(category => category.Name)
            .HasMaxLength(Category.MaxNameLength)
            .UseCollation(AppDbContext.CaseInsensitive);

        builder.HasIndex(category => new { category.ListTypeId, category.Name }).IsUnique();
    }
}
