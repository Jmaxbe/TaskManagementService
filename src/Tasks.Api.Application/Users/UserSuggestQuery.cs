namespace Tasks.Api.Application.Users;

/// <summary>
/// Autocomplete query for active users.
/// </summary>
/// <param name="Term">Search term; at least two characters.</param>
/// <param name="Limit">Maximum number of results.</param>
public sealed record UserSuggestQuery(string Term, int Limit);
