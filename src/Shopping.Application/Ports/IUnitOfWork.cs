namespace Shopping.Application.Ports;

/// <summary>
/// Makes every change of one command durable in a single transaction. Closing a list and
/// opening the next one must commit together, so "exactly one open list per household" holds.
/// </summary>
public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken);
}
