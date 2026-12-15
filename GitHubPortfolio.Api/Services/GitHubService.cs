using System.Net;
using GitHubPortfolio.Api.Configuration;
using GitHubPortfolio.Api.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Octokit;

namespace GitHubPortfolio.Api.Services;

public sealed class GitHubService(
    GitHubClient portfolioClient,
    [FromKeyedServices("public-search")] GitHubClient searchClient,
    IOptions<GitHubOptions> options,
    IMemoryCache cache) : IDisposable
{
    private readonly SemaphoreSlim portfolioLock = new(1, 1);

    public bool HasPortfolioUsername => !string.IsNullOrWhiteSpace(options.Value.Username);

    public async Task<Portfolio> GetPortfolio(CancellationToken cancellationToken)
    {
        var username = options.Value.Username.Trim();
        var key = (typeof(Portfolio), username);
        if (cache.Get<Portfolio>(key) is { } cached)
            return cached;

        await portfolioLock.WaitAsync(cancellationToken);
        try
        {
            if (cache.Get<Portfolio>(key) is { } refreshed)
                return refreshed;

            var repositories = await portfolioClient.Repository.GetAllForUser(username);
            var items = new List<PortfolioRepository>();
            foreach (var repository in repositories.Where(IsPublic))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var languages = await portfolioClient.Repository.GetAllLanguages(repository.Id);
                var lastCommitAt = await GetLastCommitAt(repository);
                var pullRequests = await portfolioClient.PullRequest.GetAllForRepository(repository.Id,
                    new PullRequestRequest { State = ItemStateFilter.All });
                items.Add(new PortfolioRepository(repository.Name, repository.Description, repository.HtmlUrl,
                    OptionalUrl(repository.Homepage), languages.Select(language => language.Name).ToArray(),
                    lastCommitAt, repository.StargazersCount, pullRequests.Count));
            }

            var portfolio = new Portfolio(username, items);
            cache.Set(key, portfolio, TimeSpan.FromMinutes(5));
            return portfolio;
        }
        finally
        {
            portfolioLock.Release();
        }
    }

    public async Task<SearchResponse> SearchRepositories(string? name, string? language, string? username, int page, int pageSize)
    {
        var qualifiers = new List<string> { "is:public", "fork:true" };
        if (name is not null)
        {
            qualifiers.Add($"\"{name}\"");
            qualifiers.Add("in:name");
        }
        if (language is not null)
            qualifiers.Add($"language:\"{language}\"");
        if (username is not null)
            qualifiers.Add($"user:{username}");

        var result = await searchClient.Search.SearchRepo(new SearchRepositoriesRequest(string.Join(' ', qualifiers))
        {
            Page = page,
            PerPage = pageSize
        });
        var items = result.Items.Where(IsPublic).Select(repository => new SearchRepository(
            repository.Name, repository.Owner.Login, repository.Description, repository.HtmlUrl,
            OptionalUrl(repository.Homepage), repository.Language, repository.StargazersCount,
            repository.UpdatedAt.UtcDateTime)).ToArray();
        return new SearchResponse(result.TotalCount, page, pageSize, items);
    }

    private async Task<DateTime?> GetLastCommitAt(Repository repository)
    {
        if (string.IsNullOrWhiteSpace(repository.DefaultBranch))
            return null;

        try
        {
            var commits = await portfolioClient.Repository.Commit.GetAll(repository.Id,
                new CommitRequest { Sha = repository.DefaultBranch },
                new ApiOptions { PageSize = 1, PageCount = 1 });
            return commits.FirstOrDefault()?.Commit.Committer?.Date.UtcDateTime;
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Conflict ||
                                              exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private static bool IsPublic(Repository repository) =>
        !repository.Private && repository.Visibility is null or RepositoryVisibility.Public;

    private static string? OptionalUrl(string? url) => string.IsNullOrWhiteSpace(url) ? null : url;

    public void Dispose() => portfolioLock.Dispose();
}


