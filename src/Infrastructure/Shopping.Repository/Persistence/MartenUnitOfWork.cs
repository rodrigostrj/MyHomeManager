using Marten;
using Shopping.Application.Ports;

namespace Shopping.Repository.Persistence;

/// <summary>Commits the Marten session in one transaction and maps conflicts to the application's exception.</summary>
internal sealed class MartenUnitOfWork(IDocumentSession session) : IUnitOfWork
{
    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        try
        {
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (IsConflict(exception))
        {
            throw new ConcurrencyConflictException(
                "The shopping list was changed by another request. Please try again.",
                exception);
        }
    }

    private static bool IsConflict(Exception exception) =>
        exception is JasperFx.Events.EventStreamUnexpectedMaxEventIdException
            or JasperFx.Events.ExistingStreamIdCollisionException
            or JasperFx.DocumentAlreadyExistsException;
}
