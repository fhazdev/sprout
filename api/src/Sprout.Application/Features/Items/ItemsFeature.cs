using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Items.AddItem;
using Sprout.Application.Features.Items.DeleteItem;
using Sprout.Application.Features.Items.EditItem;
using Sprout.Application.Features.Items.SetItemCompleted;
using Sprout.Application.Features.Items.SetItemQuantity;

namespace Sprout.Application.Features.Items;

internal static class ItemsFeature
{
    public static IServiceCollection AddItemsFeature(this IServiceCollection services) =>
        services
            .AddCommandHandler<AddItemCommand, ItemResponse, AddItemHandler>()
            .AddValidator<AddItemCommand, AddItemValidator>()
            .AddCommandHandler<EditItemCommand, ItemResponse, EditItemHandler>()
            .AddValidator<EditItemCommand, EditItemValidator>()
            .AddCommandHandler<SetItemCompletedCommand, ItemResponse, SetItemCompletedHandler>()
            .AddCommandHandler<SetItemQuantityCommand, ItemResponse, SetItemQuantityHandler>()
            .AddValidator<SetItemQuantityCommand, SetItemQuantityValidator>()
            .AddCommandHandler<DeleteItemCommand, DeleteItemHandler>();
}
