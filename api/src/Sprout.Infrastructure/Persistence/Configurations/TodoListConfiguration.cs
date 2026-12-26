using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Users;

namespace Sprout.Infrastructure.Persistence.Configurations;

internal sealed class TodoListConfiguration : IEntityTypeConfiguration<TodoList>
{
    public void Configure(EntityTypeBuilder<TodoList> builder)
    {
        builder.Property(list => list.Name).HasMaxLength(TodoList.MaxNameLength);

        builder.HasOne<User>().WithMany().HasForeignKey(list => list.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(list => list.ListType).WithMany()
            .HasForeignKey(list => list.ListTypeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(list => list.Items).WithOne().HasForeignKey(item => item.TodoListId);
        builder.HasMany(list => list.Members).WithOne().HasForeignKey(member => member.TodoListId);
    }
}

internal sealed class TodoItemConfiguration : IEntityTypeConfiguration<TodoItem>
{
    public void Configure(EntityTypeBuilder<TodoItem> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_todo_items_quantity", $"quantity BETWEEN {TodoItem.MinQuantity} AND {TodoItem.MaxQuantity}");
            table.HasCheckConstraint("ck_todo_items_completed_at", "is_completed = (completed_at IS NOT NULL)");
        });

        builder.Property(item => item.Text).HasMaxLength(TodoItem.MaxTextLength);

        // When two people tick an item at once, the second save is refused, so it keeps who ticked it first.
        builder.Property(item => item.IsCompleted).IsConcurrencyToken();

        // The database refuses to delete a category in use. With Restrict, EF would first clear it from any items
        // it has loaded, and hide a missing step.
        builder.HasOne<Category>().WithMany()
            .HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.ClientNoAction);

        // Items stay on other people's lists after the person who added them deletes their account.
        builder.HasOne<User>().WithMany().HasForeignKey(item => item.CreatedBy).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<User>().WithMany().HasForeignKey(item => item.CompletedBy).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(item => new { item.TodoListId, item.Position });
    }
}

internal sealed class ListMemberConfiguration : IEntityTypeConfiguration<ListMember>
{
    public void Configure(EntityTypeBuilder<ListMember> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_list_members_role", "role IN (0, 1)");
            table.HasCheckConstraint("ck_list_members_sort", "sort BETWEEN 0 AND 3");

            // Active members have an account. Invitations have an address and no account yet.
            table.HasCheckConstraint(
                "ck_list_members_status",
                "(status = 1 AND user_id IS NOT NULL) OR (status = 0 AND user_id IS NULL AND invited_email IS NOT NULL)");
        });

        builder.Property(member => member.InvitedEmail).HasMaxLength(EmailAddress.MaxLength);

        builder.HasOne<User>().WithMany().HasForeignKey(member => member.UserId).OnDelete(DeleteBehavior.Cascade);

        // Postgres allows any number of nulls in a unique index, so members and invitations do not clash.
        builder.HasIndex(member => new { member.TodoListId, member.UserId }).IsUnique();
        builder.HasIndex(member => new { member.TodoListId, member.InvitedEmail }).IsUnique();
        builder.HasIndex(member => member.TodoListId, "ix_list_members_one_owner").IsUnique().HasFilter("role = 0");

        // Finds the invitations waiting for someone when they sign in.
        builder.HasIndex(member => member.InvitedEmail);
    }
}
