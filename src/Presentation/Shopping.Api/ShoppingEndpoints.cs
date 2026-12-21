using System.Security.Claims;
using Shopping.Api.Authentication;
using Shopping.Application.Commands;
using Shopping.Application.Queries;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Api;

public static class ShoppingEndpoints
{
    public static IEndpointRouteBuilder MapShoppingEndpoints(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/me")
            .WithTags("Me")
            .RequireAuthorization();

        // Opens the signed-in user's list if they have none, and returns it. Call this first.
        me.MapPost("/shopping-list", async (ClaimsPrincipal user, OpenMyListHandler open, GetListHandler get, CancellationToken ct) =>
        {
            var listId = await open.HandleAsync(new OpenMyListCommand(user.GetUserId()), ct);

            return Results.Ok(await get.HandleAsync(new GetListQuery(listId, user.GetUserId()), ct));
        });

        // The signed-in user's own open list.
        me.MapGet("/shopping-list", async (ClaimsPrincipal user, GetCurrentListHandler handler, CancellationToken ct) =>
        {
            var list = await handler.HandleAsync(new GetCurrentListQuery(user.GetUserId()), ct);

            return list is null ? Results.NotFound() : Results.Ok(list);
        });

        // Every open list the user owns or was given access to.
        me.MapGet("/lists", async (ClaimsPrincipal user, GetAccessibleListsHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(new GetAccessibleListsQuery(user.GetUserId()), ct)));

        // Every closed list the user owned or was shared with when it closed, newest first.
        me.MapGet("/history", async (ClaimsPrincipal user, GetHistoryHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(new GetHistoryQuery(user.GetUserId()), ct)));

        var lists = app.MapGroup("/lists")
            .WithTags("Lists")
            .RequireAuthorization();

        lists.MapGet("/{listId:guid}", async (Guid listId, ClaimsPrincipal user, GetListHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(new GetListQuery(new ShoppingListId(listId), user.GetUserId()), ct)));

        // Renames the list. Any member can do it while the list is open.
        lists.MapPatch("/{listId:guid}", async (Guid listId, RenameListRequest request, ClaimsPrincipal user, RenameListHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new RenameListCommand(new ShoppingListId(listId), user.GetUserId(), request.Name),
                ct);

            return Results.NoContent();
        });

        lists.MapPatch("/{listId:guid}/items/{itemId:guid}", async (Guid listId, Guid itemId, EditItemRequest request, ClaimsPrincipal user, EditItemHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new EditItemCommand(new ShoppingListId(listId), new ItemId(itemId), user.GetUserId(), request.Name, request.Quantity),
                ct);

            return Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/items", async (Guid listId, AddItemRequest request, ClaimsPrincipal user, AddItemHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new AddItemCommand(new ShoppingListId(listId), user.GetUserId(), request.Name, request.Quantity),
                ct);

            return Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/items/{itemId:guid}/remove", async (Guid listId, Guid itemId, ClaimsPrincipal user, RemoveItemHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new RemoveItemCommand(new ShoppingListId(listId), new ItemId(itemId), user.GetUserId()),
                ct);

            return Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/items/{itemId:guid}/bought", async (Guid listId, Guid itemId, ClaimsPrincipal user, MarkItemAsBoughtHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new MarkItemAsBoughtCommand(new ShoppingListId(listId), new ItemId(itemId), user.GetUserId()),
                ct);

            return Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/items/{itemId:guid}/undo-bought", async (Guid listId, Guid itemId, ClaimsPrincipal user, UndoItemBoughtHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new UndoItemBoughtCommand(new ShoppingListId(listId), new ItemId(itemId), user.GetUserId()),
                ct);

            return Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/close", async (Guid listId, CloseListRequest request, ClaimsPrincipal user, CloseShoppingListHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new CloseShoppingListCommand(new ShoppingListId(listId), user.GetUserId(), request.Store),
                ct);

            return Results.NoContent();
        });

        // Only the owner can share or unshare. The target is identified by email.
        lists.MapPost("/{listId:guid}/share", async (Guid listId, ShareListRequest request, ClaimsPrincipal user, ShareListHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new ShareListCommand(new ShoppingListId(listId), user.GetUserId(), UserId.FromEmail(request.Email)),
                ct);

            return Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/unshare", async (Guid listId, ShareListRequest request, ClaimsPrincipal user, UnshareListHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(
                new UnshareListCommand(new ShoppingListId(listId), user.GetUserId(), UserId.FromEmail(request.Email)),
                ct);

            return Results.NoContent();
        });

        return app;
    }
}

public sealed record AddItemRequest(string Name, int? Quantity);

public sealed record RenameListRequest(string Name);

/// <summary>Both fields are optional, but at least one must be given.</summary>
public sealed record EditItemRequest(string? Name, int? Quantity);

public sealed record CloseListRequest(string? Store);

public sealed record ShareListRequest(string Email);
