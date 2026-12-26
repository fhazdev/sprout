using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Lists.CreateList;
using Sprout.Application.Features.Lists.DeleteList;
using Sprout.Application.Features.Lists.GetList;
using Sprout.Application.Features.Lists.GetLists;
using Sprout.Application.Features.Lists.RenameList;
using Sprout.Application.Features.Lists.SetListSort;
using Sprout.Application.Features.Lists.SetShowCompleted;

namespace Sprout.Application.Features.Lists;

internal static class ListsFeature
{
    public static IServiceCollection AddListsFeature(this IServiceCollection services) =>
        services
            .AddQueryHandler<GetListsQuery, IReadOnlyList<ListSummaryResponse>, GetListsHandler>()
            .AddQueryHandler<GetListQuery, ListResponse, GetListHandler>()
            .AddCommandHandler<CreateListCommand, CreateListResponse, CreateListHandler>()
            .AddValidator<CreateListCommand, CreateListValidator>()
            .AddCommandHandler<RenameListCommand, RenameListHandler>()
            .AddValidator<RenameListCommand, RenameListValidator>()
            .AddCommandHandler<DeleteListCommand, DeleteListHandler>()
            .AddCommandHandler<SetListSortCommand, SetListSortHandler>()
            .AddCommandHandler<SetShowCompletedCommand, SetShowCompletedHandler>();
}
