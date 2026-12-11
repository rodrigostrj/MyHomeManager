using Microsoft.AspNetCore.Http;
using Shopping.Application.Ports;
using Shopping.Domain.Common;
using Shopping.Domain.ShoppingLists;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Api.Tests;

/// <summary>Each exception maps to one HTTP status. Tested directly, without a database.</summary>
public class ShoppingExceptionHandlerTests
{
    public static TheoryData<Exception, int> MappedExceptions => new()
    {
        { new ListNotFoundException(ShoppingListId.New()), StatusCodes.Status404NotFound },
        { new ItemNotFoundException(ItemId.New()), StatusCodes.Status404NotFound },
        { new NotAListMemberException(ShoppingListId.New()), StatusCodes.Status403Forbidden },
        { new OnlyOwnerException(ShoppingListId.New()), StatusCodes.Status403Forbidden },
        { new ListClosedException(ShoppingListId.New()), StatusCodes.Status409Conflict },
        { new ItemNotPendingException(ItemId.New()), StatusCodes.Status409Conflict },
        { new ItemNotBoughtException(ItemId.New()), StatusCodes.Status409Conflict },
        { new ConcurrencyConflictException("changed by another request"), StatusCodes.Status409Conflict },
        { new NothingBoughtException(), StatusCodes.Status422UnprocessableEntity },
        { new ItemAdditionRejectedException(ItemName.Create("Milk")), StatusCodes.Status422UnprocessableEntity },
        { new ArgumentException("bad name"), StatusCodes.Status400BadRequest },
        { new ArgumentOutOfRangeException("value"), StatusCodes.Status400BadRequest },
        { new BadHttpRequestException("malformed body"), StatusCodes.Status400BadRequest },
    };

    [Theory]
    [MemberData(nameof(MappedExceptions))]
    public async Task KnownException_IsHandledWithExpectedStatus(Exception exception, int expectedStatus)
    {
        var context = new DefaultHttpContext();

        var handled = await new ShoppingExceptionHandler()
            .TryHandleAsync(context, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }

    [Fact]
    public async Task UnknownException_IsNotHandled_SoTheDefaultErrorPathRuns()
    {
        var context = new DefaultHttpContext();

        var handled = await new ShoppingExceptionHandler()
            .TryHandleAsync(context, new InvalidOperationException("boom"), CancellationToken.None);

        Assert.False(handled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }
}
