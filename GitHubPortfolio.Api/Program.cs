using GitHubPortfolio.Api.Configuration;
using GitHubPortfolio.Api.Services;
using Microsoft.Extensions.Options;
using Octokit;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = _ => new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
        new { error = "Invalid request parameters" });
});
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.Configure<GitHubOptions>(builder.Configuration.GetSection("GitHub"));
builder.Services.AddSingleton<GitHubClient>(provider =>
{
    var settings = provider.GetRequiredService<IOptions<GitHubOptions>>().Value;
    var client = new GitHubClient(new ProductHeaderValue("GitHubPortfolio"));
    if (!string.IsNullOrWhiteSpace(settings.Token))
        client.Credentials = new Credentials(settings.Token);

    return client;
});
builder.Services.AddKeyedSingleton<GitHubClient>("public-search", (_, _) =>
    new GitHubClient(new ProductHeaderValue("GitHubPortfolio")));
builder.Services.AddSingleton<GitHubService>();

var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(context =>
{
    context.Response.StatusCode = 500;
    return context.Response.WriteAsJsonAsync(new { error = "Internal server error" });
}));
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapControllers();
app.Run();


