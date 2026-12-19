namespace DevFlow.Application.Common;

/// <summary>
/// Exception thrown when a requested resource cannot be found.
/// </summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>
/// Exception thrown when an operation conflicts with existing state.
/// </summary>
public class ConflictException(string message) : Exception(message);
