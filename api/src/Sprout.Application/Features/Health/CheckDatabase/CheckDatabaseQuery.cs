namespace Sprout.Application.Features.Health.CheckDatabase;

/// <summary>Returns true if the API can sign in to the database and read a table. Fails if it cannot.</summary>
public sealed record CheckDatabaseQuery : IQuery<bool>;
