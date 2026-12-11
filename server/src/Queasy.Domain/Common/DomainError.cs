namespace Queasy.Domain.Common;

/// <summary>
/// An expected, recoverable rule violation. <see cref="Code"/> is stable and
/// machine-readable so clients can translate it; <see cref="Message"/> is for logs.
/// </summary>
public sealed record DomainError(string Code, string Message);
