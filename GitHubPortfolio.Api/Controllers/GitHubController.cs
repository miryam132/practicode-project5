using System.Net;
using System.Text.RegularExpressions;
using GitHubPortfolio.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Octokit;

namespace GitHubPortfolio.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class GitHubController(GitHubService service, ILogger<GitHubController> logger) : ControllerBase
{
    [HttpGet("portfolio")]
    public async Task<IActionResult> GetPortfolio(CancellationToken cancellationToken)
    {
        if (!service.HasPortfolioUsername)
            return StatusCode(500, new { error = "Portfolio username is not configured" });

        return await FromGitHub(() => service.GetPortfolio(cancellationToken));
    }

    [HttpGet("repositories/search")]
    public async Task<IActionResult> SearchRepositories(string? name, string? language, string? username,
        int page = 1, int pageSize = 20)
    {
        name = Normalize(name);
        language = Normalize(language);
        username = Normalize(username);
        if (name is null && language is null && username is null)
            return BadRequest(new { error = "Provide at least one search filter" });

        if (!IsSearchText(name) || !IsSearchText(language) ||
            (username is not null && !Regex.IsMatch(username, @"\A[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,37}[a-zA-Z0-9])?\z")))
            return BadRequest(new { error = "Invalid search filter" });

        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize >= 1000)
            return BadRequest(new { error = "Invalid page or page size for GitHub search" });

        return await FromGitHub(() => service.SearchRepositories(name, language, username, page, pageSize));
    }

    private async Task<IActionResult> FromGitHub<T>(Func<Task<T>> fetch)
    {
        try
        {
            return Ok(await fetch());
        }
        catch (ApiException exception) when (exception is RateLimitExceededException or SecondaryRateLimitExceededException ||
                                             exception.StatusCode == HttpStatusCode.TooManyRequests)
        {
            logger.LogWarning("GitHub rate-limited the request");
            return StatusCode(429, new { error = "GitHub rate limit exceeded" });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException ||
                                          exception is OperationCanceledException && !HttpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogWarning("GitHub request failed ({ExceptionType})", exception.GetType().Name);
            return StatusCode(502, new { error = "GitHub service is temporarily unavailable" });
        }
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSearchText(string? value) =>
        value is null || (value.Length <= 100 && !value.Any(char.IsControl) && !value.Contains('"') && !value.Contains('\\'));
}

