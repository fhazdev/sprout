using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sprout.Domain.Users;

namespace Sprout.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("ck_users_email_lower_case", "email = lower(email)"));

        builder.Property(user => user.SignInId).HasMaxLength(User.MaxSignInIdLength);
        builder.Property(user => user.Email).HasMaxLength(EmailAddress.MaxLength);
        builder.Property(user => user.DisplayName).HasMaxLength(User.MaxDisplayNameLength);

        builder.HasIndex(user => user.SignInId).IsUnique();
        builder.HasIndex(user => user.Email).IsUnique();
    }
}

internal sealed class ApprovedEmailConfiguration : IEntityTypeConfiguration<ApprovedEmail>
{
    public void Configure(EntityTypeBuilder<ApprovedEmail> builder)
    {
        // Rows may be added by hand, and one with a capital letter would never match.
        builder.ToTable(table => table.HasCheckConstraint("ck_approved_emails_lower_case", "email = lower(email)"));

        builder.Property(approved => approved.Email).HasMaxLength(EmailAddress.MaxLength);
        builder.HasIndex(approved => approved.Email).IsUnique();
    }
}
