using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Tests.Common;

public class TestAuthOptions : AuthenticationSchemeOptions
{
    public string Role { get; set; } = "Admin";
}

public static class TestAuthExtensions
{
    public static WebApplicationFactory<Program> WithTestAuth(
        this IntegrationTestWebFactory factory,
        string role = "Admin")
    {
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services
                    .AddAuthentication(defaultScheme: TestAuthHandler.SchemeName)
                    .AddScheme<TestAuthOptions, TestAuthHandler>(
                        TestAuthHandler.SchemeName,
                        options => options.Role = role);
            });
        });
    }
}

public class TestAuthHandler(
    IOptionsMonitor<TestAuthOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<TestAuthOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestScheme";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Role, Options.Role),
            new Claim("sub", "test-user"),
            new Claim("email", "test@example.com")
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        var result = AuthenticateResult.Success(ticket);
        return Task.FromResult(result);
    }
}
