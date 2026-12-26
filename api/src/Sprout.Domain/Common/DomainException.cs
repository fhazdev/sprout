namespace Sprout.Domain.Common;

/// <summary>An operation would break a domain rule. The message is safe to show to the user.</summary>
public sealed class DomainException(string message) : Exception(message);
