namespace Shopping.Application.Ports;

/// <summary>
/// Another change was committed first: the list was modified concurrently, or a household
/// got a second open list at the same time. The caller may retry the command.
/// Repositories translate their storage-specific conflicts into this exception.
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception? inner = null)
    : Exception(message, inner);
