using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Teatime.Configuration;
using Teatime.Services;

namespace Teatime.Tests;

public sealed class AltchaSessionTests
{
    [Fact]
    public void CookieIsScopedToMountSchemeAndPort()
    {
        var protection = new EphemeralDataProtectionProvider();
        var root = IssueCookie("", "http", "example.test", protection);
        var nested = IssueCookie("/docs", "http", "example.test:80", protection);
        var https = IssueCookie("/docs", "https", "example.test:80", protection);
        var otherPort = IssueCookie("/docs", "http", "example.test:8080", protection);

        Assert.Equal("/", root.Path.Value);
        Assert.Equal("/docs", nested.Path.Value);
        Assert.True(nested.HttpOnly);
        Assert.False(nested.Secure);
        Assert.True(https.Secure);
        Assert.NotEqual(root.Name, nested.Name);
        Assert.NotEqual(nested.Name, https.Name);
        Assert.NotEqual(nested.Name, otherPort.Name);
        Assert.Equal(nested.Name, IssueCookie("/docs", "http", "example.test", protection).Name);
    }

    [Fact]
    public void UnwritableKeysPathStillIssuesSessions()
    {
        // A file as parent makes the folder impossible to create, even for root.
        var file = Path.GetTempFileName();
        try
        {
            using var services = new ServiceCollection()
                .AddLogging()
                .AddAltchaGate(new AltchaOptions(KeysPath: Path.Combine(file, "keys")))
                .BuildServiceProvider();

            var cookie = IssueCookie("", "http", "example.test", services.GetRequiredService<IDataProtectionProvider>());

            Assert.False(string.IsNullOrEmpty(cookie.Value.Value));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void WritableKeysPathPersistsKeys()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var keys = Path.Combine(root.FullName, "keys");
            using var services = new ServiceCollection()
                .AddLogging()
                .AddAltchaGate(new AltchaOptions(KeysPath: keys))
                .BuildServiceProvider();

            IssueCookie("", "http", "example.test", services.GetRequiredService<IDataProtectionProvider>());

            Assert.EndsWith(".xml", Assert.Single(Directory.GetFiles(keys)));
        }
        finally
        {
            root.Delete(true);
        }
    }

    private static SetCookieHeaderValue IssueCookie(string basePath, string scheme, string host, IDataProtectionProvider protection)
    {
        using var services = new ServiceCollection()
            .AddSingleton(new PageRequestSettings(basePath, null, "", "", "", null))
            .AddSingleton(new AltchaOptions())
            .AddSingleton(protection)
            .BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);

        AltchaGate.IssueSessionCookie(context);

        return SetCookieHeaderValue.Parse(Assert.Single(context.Response.Headers.SetCookie)!);
    }
}
