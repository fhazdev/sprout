using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sprout.Application.Features.Lists.GetLists;
using Sprout.Application.Features.ListTypes;
using Sprout.Domain.Lists;
using Sprout.Domain.Users;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed partial class AccessTests(SproutApi api)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_private_endpoint_needs_a_token()
    {
        var nobody = api.NewPerson();
        nobody.UseToken(null);

        foreach (var (method, path) in Endpoints())
        {
            await nobody.ShouldBeRefusedAsync(HttpStatusCode.Unauthorized, "not_signed_in", method, path);
        }
    }

    [Fact]
    public async Task Every_private_endpoint_refuses_someone_who_is_not_approved()
    {
        var stranger = api.NewPerson();

        foreach (var (method, path) in Endpoints())
        {
            await stranger.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", method, path);
        }

        await api.WithDbAsync(async db =>
            (await db.Users.AnyAsync(user => user.Email == stranger.Email, Ct)).ShouldBeFalse());
    }

    [Fact]
    public async Task Every_private_endpoint_refuses_someone_whose_approval_was_removed()
    {
        var person = await api.NewMemberAsync();
        await api.WithDbAsync(db =>
            db.ApprovedEmails.Where(approved => approved.Email == person.Email).ExecuteDeleteAsync(Ct));

        foreach (var (method, path) in Endpoints())
        {
            await person.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", method, path);
        }
    }

    [Fact]
    public async Task Only_a_valid_access_token_for_Sprout_is_accepted()
    {
        var person = await api.NewMemberAsync();
        var id = person.SignInId;
        using var otherKey = RSA.Create(2048);

        await ShouldBeRefusedAsync("not a token");
        await ShouldBeRefusedAsync(SignInProvider.TokenFor(id, use: "id"));
        await ShouldBeRefusedAsync(SignInProvider.TokenFor(id, clientId: "another-app"));
        await ShouldBeRefusedAsync(SignInProvider.TokenFor(id, issuer: "https://sign-in.test/another-pool"));
        await ShouldBeRefusedAsync(SignInProvider.TokenFor(id, validFor: TimeSpan.FromMinutes(-10)));
        await ShouldBeRefusedAsync(
            SignInProvider.TokenFor(id, key: new RsaSecurityKey(otherKey) { KeyId = "test" }));

        person.UseToken(SignInProvider.TokenFor(id));
        await person.SendAsync(HttpMethod.Get, "lists");

        async Task ShouldBeRefusedAsync(string token)
        {
            person.UseToken(token);
            await person.ShouldBeRefusedAsync(HttpStatusCode.Unauthorized, "not_signed_in", HttpMethod.Get, "lists");
        }
    }

    [Fact]
    public async Task The_first_sign_in_creates_an_account_with_starter_types()
    {
        var person = api.NewPerson("Maya Kern");
        await api.ApproveAsync(person.Email);

        var account = await person.SignInAsync();

        (account.Email, account.DisplayName, account.Initials, account.IsAppOwner)
            .ShouldBe((person.Email, "Maya Kern", "MK", false));
        var types = await person.GetAsync<List<ListTypeResponse>>("list-types");
        types.Select(type => (type.Name, type.IsDefault, type.Categories.Count, type.ListCount)).ShouldBe(
            [("Default list", true, 0, 0), ("Grocery list", false, 5, 0), ("Movie & show list", false, 4, 0)]);
    }

    [Fact]
    public async Task Signing_in_again_returns_the_same_account()
    {
        var person = await api.NewMemberAsync();

        (await person.SignInAsync()).ShouldBe(await person.SignInAsync());

        (await person.GetAsync<List<ListTypeResponse>>("list-types")).Count.ShouldBe(3);
    }

    [Fact]
    public async Task Several_first_sign_ins_at_once_create_one_account()
    {
        var person = api.NewPerson();
        await api.ApproveAsync(person.Email);

        var accounts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => person.SignInAsync()));

        accounts.Select(account => account.Id).Distinct().ShouldHaveSingleItem();
        (await person.GetAsync<List<ListTypeResponse>>("list-types")).Count.ShouldBe(3);
    }

    [Fact]
    public async Task The_same_address_with_a_new_sign_in_id_keeps_the_account()
    {
        var before = await api.NewMemberAsync();
        var account = await before.SignInAsync();
        await before.CreateListAsync("Groceries");
        var after = api.NewPerson(email: before.Email);

        (await after.SignInAsync()).ShouldBe(account);

        (await after.GetAsync<List<ListSummaryResponse>>("lists")).ShouldHaveSingleItem().Name.ShouldBe("Groceries");
    }

    [Theory]
    [InlineData("false")]
    [InlineData(false)]
    [InlineData("")]
    public async Task An_address_that_is_not_verified_is_refused(object emailVerified)
    {
        var person = api.NewPerson(emailVerified: emailVerified);
        await api.ApproveAsync(person.Email);

        await person.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Post, "sign-in");
    }

    [Fact]
    public async Task Verified_can_be_a_boolean_and_the_address_can_have_capitals()
    {
        var email = $"{Guid.NewGuid()}@example.com";
        await api.ApproveAsync(email);

        var account = await api.NewPerson(name: null, email.ToUpperInvariant(), emailVerified: true).SignInAsync();

        (account.Email, account.DisplayName).ShouldBe((email, email.Split('@')[0]));
    }

    [Fact]
    public async Task Someone_without_an_address_is_refused()
    {
        var person = api.NewPerson();
        api.SignInProvider.Add(person.SignInId, email: null, "Maya Kern");

        await person.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Post, "sign-in");
    }

    [Fact]
    public async Task The_app_owner_is_always_approved()
    {
        var owner = await api.GetAppOwnerAsync();

        (await owner.SignInAsync()).IsAppOwner.ShouldBeTrue();
        await owner.SendAsync(HttpMethod.Get, "lists");
    }

    [Theory]
    [InlineData("")]
    [InlineData("owner")]
    [InlineData("Francis Hale <owner@example.com>")]
    public void The_api_does_not_start_without_a_plain_owner_address(string address)
    {
        using var other = api.WithWebHostBuilder(builder => builder.UseSetting("Access:OwnerEmail", address));

        Should.Throw<OptionsValidationException>(() => other.CreateClient());
    }

    [Fact]
    public async Task A_new_account_has_no_lists() =>
        (await (await api.NewMemberAsync()).GetAsync<List<ListSummaryResponse>>("lists")).ShouldBeEmpty();

    [Fact]
    public async Task A_new_account_has_sample_lists_when_they_are_turned_on()
    {
        await using var dev = api.WithWebHostBuilder(builder => builder.UseSetting("Access:SampleLists", "true"));
        var maya = api.NewPerson();
        await api.ApproveAsync(maya.Email);
        var mayaOnDev = new Person(dev.CreateClient(), maya.SignInId, maya.Email);
        mayaOnDev.UseToken(SignInProvider.TokenFor(maya.SignInId));

        await mayaOnDev.SignInAsync();
        await mayaOnDev.SignInAsync();

        var lists = await mayaOnDev.GetAsync<List<ListSummaryResponse>>("lists");
        lists.Select(list => list.Name).ShouldBe(["Weekly shop", "Movie night", "Weekend jobs"], ignoreOrder: true);
        var shop = await mayaOnDev.GetListAsync(lists.Single(list => list.Name == "Weekly shop").Id);
        shop.Items.Where(item => !item.IsCompleted).Select(item => item.Text).ShouldBe(
            ["Bananas", "Spinach", "Sourdough loaf", "Oat milk", "Pasta", "Birthday candles"]);
    }

    [Fact]
    public async Task An_invitation_that_just_missed_the_first_sign_in_is_accepted_at_the_next()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var nina = api.NewPerson();
        await api.ApproveAsync(nina.Email);
        api.BeforeSave.Once(db => IsNewAccount(db, nina), () => maya.InviteAsync(list, nina.Email));

        await nina.SignInAsync();
        (await maya.GetListAsync(list)).Members[1].Status.ShouldBe(MembershipStatus.Invited);

        await nina.SignInAsync();
        (await nina.GetListAsync(list)).MyRole.ShouldBe(ListRole.Editor);
    }

    [Fact]
    public async Task An_invitation_withdrawn_during_the_first_sign_in_does_not_look_like_a_refusal()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var nina = api.NewPerson();
        await api.ApproveAsync(nina.Email);
        var invitation = await maya.InviteAsync(list, nina.Email);
        api.BeforeSave.Once(
            db => IsNewAccount(db, nina),
            () => maya.SendAsync(HttpMethod.Delete, $"lists/{list}/members/{invitation.Id}"));

        await nina.ShouldBeRefusedAsync(HttpStatusCode.Conflict, "conflict", HttpMethod.Post, "sign-in");

        await nina.SignInAsync();
        (await nina.GetAsync<List<ListSummaryResponse>>("lists")).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_token_that_Cognito_no_longer_accepts_means_signing_in_again()
    {
        var person = api.NewPerson();
        api.SignInProvider.Fail(person.SignInId, () => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        await person.ShouldBeRefusedAsync(HttpStatusCode.Unauthorized, "not_signed_in", HttpMethod.Post, "sign-in");
    }

    [Fact]
    public async Task A_problem_at_Cognito_is_reported_as_one()
    {
        await ShouldBeUnavailableAsync(() => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        await ShouldBeUnavailableAsync(() => new HttpResponseMessage { Content = new StringContent("null") });
        await ShouldBeUnavailableAsync(() => new HttpResponseMessage { Content = new StringContent("<html>") });
        await ShouldBeUnavailableAsync(() => throw new HttpRequestException("No connection."));
        await ShouldBeUnavailableAsync(() => throw new TaskCanceledException("Timed out."));

        Task ShouldBeUnavailableAsync(Func<HttpResponseMessage> respond)
        {
            var person = api.NewPerson();
            api.SignInProvider.Fail(person.SignInId, respond);
            return person.ShouldBeRefusedAsync(
                HttpStatusCode.ServiceUnavailable, "sign_in_unavailable", HttpMethod.Post, "sign-in");
        }
    }

    private static bool IsNewAccount(DbContext db, Person person) =>
        db.ChangeTracker.Entries<User>().Any(user => user.State == EntityState.Added && user.Entity.Email == person.Email);

    /// <summary>Every endpoint except health and what the web app records, with made-up ids. A new endpoint is covered without being added here.</summary>
    private List<(HttpMethod Method, string Path)> Endpoints()
    {
        var endpoints = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(endpoint => (
                HttpMethod.Parse(endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single()),
                Path: RouteId().Replace(endpoint.RoutePattern.RawText!, Guid.NewGuid().ToString())["/api/v1/".Length..]))
            .Where(endpoint => endpoint.Path is not ("health" or "health/database" or "visits" or "page-loads" or "browser-errors"))
            .ToList();
        endpoints.Count.ShouldBeGreaterThan(20);
        return endpoints;
    }

    [GeneratedRegex(@"\{\w+:guid\}")]
    private static partial Regex RouteId();
}
