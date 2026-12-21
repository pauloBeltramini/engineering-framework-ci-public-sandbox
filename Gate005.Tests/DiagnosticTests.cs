using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Gate005.Core;
using Gate005.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace Gate005.Tests;

public sealed class DiagnosticTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(0, 1, false)]
    [InlineData(2, 1, false)]
    [InlineData(0, 0, false)]
    public void Diagnostico_SoFicaProntoComTodasAsVerificacoes(int completed, int required, bool expected)
    {
        Assert.Equal(expected, Diagnostic.IsReady(completed, required));
    }

    [Fact]
    public void Nucleo_NaoReferenciaAplicacaoWebNemFrameworksDeInfraestrutura()
    {
        var references = typeof(Diagnostic).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, reference =>
            reference.Name!.StartsWith("Gate005.", StringComparison.Ordinal) ||
            reference.Name.StartsWith("Microsoft.AspNetCore.", StringComparison.Ordinal) ||
            reference.Name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Infraestrutura_NaoReferenciaAplicacaoWeb()
    {
        var references = typeof(DiagnosticDbContext).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, reference => reference.Name == "Gate005.Web");
    }

    [Fact]
    public void Identity_ResolveStoresEOContextoConfiguraProviderSqlServer()
    {
        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IUserStore<IdentityUser>>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IRoleStore<IdentityRole>>());
        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer",
            scope.ServiceProvider.GetRequiredService<DiagnosticDbContext>().Database.ProviderName);
    }

    [Fact]
    public async Task Diagnostico_SolicitaLoginAoUsuarioAnonimo()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/diagnostico");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
    }

    [Theory]
    [InlineData("Member", HttpStatusCode.Redirect)]
    [InlineData("Reviewer", HttpStatusCode.OK)]
    public async Task Diagnostico_ExigePapelDeRevisor(string role, HttpStatusCode expected)
    {
        using var authenticated = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(new TestIdentity(role));
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "Test")
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            }));
        using var client = authenticated.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/diagnostico");

        Assert.Equal(expected, response.StatusCode);

        if (expected == HttpStatusCode.OK)
        {
            Assert.Contains("Verificação local concluída", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        }
        else
        {
            Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);
        }
    }

    public sealed record TestIdentity(string Role);

    public sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        TestIdentity user) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, user.Role)], Scheme.Name);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
