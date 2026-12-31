using Sprout.Api.Features.Access;
using Sprout.Api.Features.Browser;
using Sprout.Api.Features.Health;
using Sprout.Api.Features.Items;
using Sprout.Api.Features.Lists;
using Sprout.Api.Features.ListTypes;
using Sprout.Api.Features.Members;
using Sprout.Api.Features.Telemetry;
using Sprout.Api.Features.Visits;

namespace Sprout.Api.Features;

internal static class FeatureEndpoints
{
    public static void MapFeatures(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("/api/v1");
        api.MapGetHealth();
        api.MapCheckDatabase();
        api.MapSignIn();
        api.MapDeleteAccount();
        api.MapRecordVisit();
        api.MapRecordPageLoad();
        api.MapRecordBrowserError();
        api.MapGetReport();

        var lists = api.MapGroup("/lists").WithTags("Lists");
        lists.MapGetLists();
        lists.MapCreateList();
        lists.MapGetList();
        lists.MapRenameList();
        lists.MapDeleteList();
        lists.MapSetListSort();
        lists.MapSetShowCompleted();

        var items = lists.MapGroup("/{listId:guid}/items").WithTags("Items");
        items.MapAddItem();
        items.MapEditItem();
        items.MapSetItemCompleted();
        items.MapSetItemQuantity();
        items.MapDeleteItem();

        var members = lists.MapGroup("/{listId:guid}/members").WithTags("Members");
        members.MapInviteMember();
        members.MapRemoveMember();

        var types = api.MapGroup("/list-types").WithTags("List types");
        types.MapGetListTypes();
        types.MapCreateListType();
        types.MapRenameListType();
        types.MapSetHasQuantities();
        types.MapDeleteListType();

        var categories = types.MapGroup("/{listTypeId:guid}/categories");
        categories.MapAddCategory();
        categories.MapRenameCategory();
        categories.MapMoveCategory();
        categories.MapDeleteCategory();
    }
}
