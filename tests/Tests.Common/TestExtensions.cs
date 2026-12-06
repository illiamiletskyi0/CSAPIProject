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
    public string Email { get; set; } = "test@example.com";
    public string UserId { get; set; } = "test-user";
}

public static class TestAuthExtensions
{
    public static WebApplicationFactory<Program> WithTestAuth(
        this IntegrationTestWebFactory factory,
        string role = "Admin",
        string email = "test@example.com",
        string userId = "test-user")
    {
        return factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services
                    .AddAuthentication(defaultScheme: TestAuthHandler.SchemeName)
                    .AddScheme<TestAuthOptions, TestAuthHandler>(
                        TestAuthHandler.SchemeName,
                        options =>
                        {
                            options.Role = role;
                            options.Email = email;
                            options.UserId = userId;
                        });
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
            new Claim("sub", Options.UserId),
            new Claim("email", Options.Email)
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        var result = AuthenticateResult.Success(ticket);
        return Task.FromResult(result);
    }
}
