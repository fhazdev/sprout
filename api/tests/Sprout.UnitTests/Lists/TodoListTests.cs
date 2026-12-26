using Sprout.Domain.Common;
using Sprout.Domain.Lists;

namespace Sprout.UnitTests.Lists;

public sealed class TodoListTests
{
    private static readonly Guid _owner = Guid.CreateVersion7();
    private static readonly Guid _friend = Guid.CreateVersion7();

    private readonly TodoList _list = TodoList.Create(_owner, "Weekend at the cabin", Guid.CreateVersion7());

    [Fact]
    public void The_person_who_creates_a_list_owns_it()
    {
        var member = _list.Members.ShouldHaveSingleItem();

        member.UserId.ShouldBe(_owner);
        member.Role.ShouldBe(ListRole.Owner);
        member.Status.ShouldBe(MembershipStatus.Active);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData(null)]
    public void A_list_without_a_name_is_called_Untitled_list(string? name)
    {
        TodoList.Create(_owner, name, Guid.CreateVersion7()).Name.ShouldBe("Untitled list");

        _list.Rename(name);
        _list.Name.ShouldBe("Untitled list");
    }

    [Fact]
    public void A_list_name_has_a_limit() =>
        Should.Throw<DomainException>(() => _list.Rename(new string('a', TodoList.MaxNameLength + 1)));

    [Fact]
    public void New_items_go_after_the_last_one_even_when_others_were_removed()
    {
        var first = _list.AddItem("Book the ferry", null, null, _owner);
        var second = _list.AddItem("Pack the cooler", null, null, _owner);
        _list.RemoveItem(first);

        var third = _list.AddItem("Charge the camera", null, null, _owner);

        third.Position.ShouldBeGreaterThan(second.Position);
        _list.Items.ShouldBe([second, third]);
    }

    [Fact]
    public void An_invitation_waits_for_the_person_to_accept()
    {
        var invitation = _list.Invite(" Sam.Oyelaran@Example.com ");

        invitation.InvitedEmail.ShouldBe("sam.oyelaran@example.com");
        invitation.Status.ShouldBe(MembershipStatus.Invited);
        _list.MemberFor(_friend).ShouldBeNull();

        invitation.Accept(_friend);

        invitation.Status.ShouldBe(MembershipStatus.Active);
        invitation.Role.ShouldBe(ListRole.Editor);
        _list.MemberFor(_friend).ShouldBe(invitation);
    }

    [Fact]
    public void An_accepted_invitation_cannot_be_taken_by_someone_else()
    {
        var invitation = _list.Invite("nina@example.com");
        invitation.Accept(_friend);

        Should.Throw<DomainException>(() => invitation.Accept(Guid.CreateVersion7()));

        invitation.UserId.ShouldBe(_friend);
    }

    [Fact]
    public void The_same_address_cannot_be_invited_twice()
    {
        _list.Invite("nina@example.com");

        Should.Throw<DomainException>(() => _list.Invite("NINA@example.com"));
    }

    [Fact]
    public void Members_can_be_removed_but_not_the_owner()
    {
        _list.RemoveMember(_list.Invite("nina@example.com"));

        var owner = _list.Members.ShouldHaveSingleItem();
        Should.Throw<DomainException>(() => _list.RemoveMember(owner));
    }

    [Fact]
    public void Each_member_has_their_own_view_settings()
    {
        var friend = _list.Invite("nina@example.com");
        friend.Accept(_friend);

        friend.SetSort(SortMode.DueDate);
        friend.SetShowCompleted(true);

        var owner = _list.MemberFor(_owner)!;
        (friend.Sort, friend.ShowCompleted).ShouldBe((SortMode.DueDate, true));
        (owner.Sort, owner.ShowCompleted).ShouldBe((SortMode.Category, false));
    }
}
