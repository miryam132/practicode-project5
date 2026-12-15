namespace GitHubPortfolio.Api.Models;

public sealed record Portfolio(string Username, IReadOnlyList<PortfolioRepository> Repositories);

public sealed record PortfolioRepository(
    string Name, string? Description, string GitHubUrl, string? HomepageUrl,
    IReadOnlyList<string> Languages, DateTime? LastCommitAt, int Stars, int PullRequestsCount);

public sealed record SearchResponse(
    int TotalCount, int Page, int PageSize, IReadOnlyList<SearchRepository> Items);

public sealed record SearchRepository(
    string Name, string Owner, string? Description, string GitHubUrl, string? HomepageUrl,
    string? PrimaryLanguage, int Stars, DateTime UpdatedAt);
