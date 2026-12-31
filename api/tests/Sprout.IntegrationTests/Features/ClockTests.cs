using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Lists.GetLists;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

/// <summary>Every saved time comes from the clock that the API is given.</summary>
public sealed class ClockTests(SproutApi api)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Saved_times_and_sample_dates_come_from_the_clock()
    {
        var clock = new FakeClock();
        var start = clock.Now;
        await using var dev = api.WithWebHostBuilder(builder => builder
            .UseSetting("Access:SampleLists", "true")
            .ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        var person = api.NewPerson();
        await api.ApproveAsync(person.Email);
        var maya = new Person(dev.CreateClient(), person.SignInId, person.Email);
        maya.UseToken(SignInProvider.TokenFor(person.SignInId));

        await maya.SignInAsync();
        var jobs = (await maya.GetAsync<List<ListSummaryResponse>>("lists")).Single(list => list.Name == "Weekend jobs");
        var plants = (await maya.GetListAsync(jobs.Id)).Items.Single(item => item.Text == "Water the plants");
        plants.DueOn.ShouldBe(new DateOnly(2027, 3, 10));

        clock.Now = start.AddDays(1);
        await maya.SendAsync(HttpMethod.Put, $"lists/{jobs.Id}/items/{plants.Id}/completed", new { isCompleted = true });

        await api.WithDbAsync(async db =>
        {
            var list = await db.TodoLists.Include(list => list.Items).SingleAsync(list => list.Id == jobs.Id, Ct);
            var ticked = list.Items.Single(item => item.Id == plants.Id);
            (ticked.CreatedAt, ticked.UpdatedAt, ticked.CompletedAt).ShouldBe((start, clock.Now, clock.Now));
            (list.CreatedAt, list.UpdatedAt).ShouldBe((start, clock.Now));
            list.Items.Where(item => item != ticked).ShouldAllBe(item => item.UpdatedAt == start);
        });
    }
}
