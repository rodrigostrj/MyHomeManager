using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shopping.Application.Ports;
using Shopping.Domain.ShoppingLists;

namespace Shopping.Api;

/// <summary>Maps domain and application exceptions to HTTP problem responses.</summary>
internal sealed class ShoppingExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ListNotFoundException => (StatusCodes.Status404NotFound, "List not found"),
            ItemNotFoundException => (StatusCodes.Status404NotFound, "Item not found"),
            NotAListMemberException => (StatusCodes.Status403Forbidden, "No access to this list"),
            OnlyOwnerException => (StatusCodes.Status403Forbidden, "Only the owner can do this"),
            ListClosedException => (StatusCodes.Status409Conflict, "The shopping list is closed"),
            ItemNotPendingException or ItemNotBoughtException => (StatusCodes.Status409Conflict, "Invalid item state"),
            DuplicateItemNameException => (StatusCodes.Status409Conflict, "Duplicate item name"),
            ConcurrencyConflictException => (StatusCodes.Status409Conflict, "Concurrent change"),
            NothingBoughtException or ItemAdditionRejectedException => (StatusCodes.Status422UnprocessableEntity, "Rule violated"),
            BadHttpRequestException bad => (bad.StatusCode, "Invalid request"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request"),
            _ => (0, string.Empty)
        };

        if (status == 0)
            return false;

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = status, Title = title, Detail = exception.Message },
            cancellationToken);

        return true;
    }
}
