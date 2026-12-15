namespace GitHubPortfolio.Api.Configuration;

public sealed class GitHubOptions
{
    public string Username { get; init; } = "";
    public string? Token { get; init; }
}
