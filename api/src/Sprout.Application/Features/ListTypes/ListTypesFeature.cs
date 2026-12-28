using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.ListTypes.AddCategory;
using Sprout.Application.Features.ListTypes.CreateListType;
using Sprout.Application.Features.ListTypes.DeleteCategory;
using Sprout.Application.Features.ListTypes.DeleteListType;
using Sprout.Application.Features.ListTypes.GetListTypes;
using Sprout.Application.Features.ListTypes.MoveCategory;
using Sprout.Application.Features.ListTypes.RenameCategory;
using Sprout.Application.Features.ListTypes.RenameListType;
using Sprout.Application.Features.ListTypes.SetHasQuantities;

namespace Sprout.Application.Features.ListTypes;

internal static class ListTypesFeature
{
    public static IServiceCollection AddListTypesFeature(this IServiceCollection services) =>
        services
            .AddQueryHandler<GetListTypesQuery, IReadOnlyList<ListTypeResponse>, GetListTypesHandler>()
            .AddCommandHandler<CreateListTypeCommand, ListTypeResponse, CreateListTypeHandler>()
            .AddValidator<CreateListTypeCommand, CreateListTypeValidator>()
            .AddCommandHandler<RenameListTypeCommand, RenameListTypeHandler>()
            .AddValidator<RenameListTypeCommand, RenameListTypeValidator>()
            .AddCommandHandler<SetHasQuantitiesCommand, SetHasQuantitiesHandler>()
            .AddCommandHandler<DeleteListTypeCommand, DeleteListTypeHandler>()
            .AddCommandHandler<AddCategoryCommand, IReadOnlyList<CategoryResponse>, AddCategoryHandler>()
            .AddValidator<AddCategoryCommand, AddCategoryValidator>()
            .AddCommandHandler<RenameCategoryCommand, IReadOnlyList<CategoryResponse>, RenameCategoryHandler>()
            .AddValidator<RenameCategoryCommand, RenameCategoryValidator>()
            .AddCommandHandler<MoveCategoryCommand, IReadOnlyList<CategoryResponse>, MoveCategoryHandler>()
            .AddCommandHandler<DeleteCategoryCommand, IReadOnlyList<CategoryResponse>, DeleteCategoryHandler>();
}
