using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using ApexRacers.Api.Dtos;
using ApexRacers.Api.Services;
using ApexRacers.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace ApexRacers.Tests.Helpers;

/// <summary>
/// The actual ordinary API (Program, controllers, limiter, migrations) in its own process over a
/// disposable loopback PostgreSQL database, with Development mail written to a temporary drop.
/// Nothing in the host is replaced; a test seeds through <see cref="Options"/> and talks HTTP.
/// </summary>
internal sealed class OrdinaryApiHost(Process child, HttpClient client, string connection,
    DbContextOptions<AppDbContext> options, string mailDrop, Task<string> output, Task<string> errors) : IAsyncDisposable
{
    public HttpClient Client => client;
    public string Connection => connection;
    public DbContextOptions<AppDbContext> Options => options;
    public string MailDrop => mailDrop;

    /// <summary>Posts a sign-in, with the known-device cookie when one is given.</summary>
    public async Task<HttpResponseMessage> LoginAsync(string email, string password, string? cookie, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password)),
        };
        if (cookie is not null) request.Headers.Add("Cookie", KnownDeviceCookie.DevelopmentName + "=" + cookie);
        return await client.SendAsync(request, ct);
    }

    /// <summary>Creates a fresh database on the fixture and starts the API over it. The API applies
    /// every migration on startup; <paramref name="applicationName"/> labels its sessions in
    /// <c>pg_stat_activity</c>.</summary>
    public static async Task<OrdinaryApiHost> StartAsync(PostgreSqlFixture postgres, string applicationName, CancellationToken ct)
    {
        var initial = await postgres.CreateOptionsAsync(ct);
        await using var empty = new AppDbContext(initial);
        var connection = new NpgsqlConnectionStringBuilder(empty.Database.GetConnectionString())
        {
            Host = "127.0.0.1", ApplicationName = applicationName, Pooling = false,
        }.ConnectionString;
        await empty.Database.EnsureDeletedAsync(ct);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).Options;
        return await StartAsync(connection, options, ct);
    }

    private static async Task<OrdinaryApiHost> StartAsync(string connection, DbContextOptions<AppDbContext> options, CancellationToken ct)
    {
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Database?.StartsWith("apexracers_test_", StringComparison.Ordinal) != true)
            throw new InvalidOperationException("Only a disposable loopback PostgreSQL fixture may host ordinary API tests.");
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root.Parent is not null && !File.Exists(Path.Combine(root.FullName, "global.json"))) root = root.Parent;
        var drop = Path.Combine(Path.GetTempPath(), "apexracers-ordinary-http-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(drop);
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root.FullName, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        info.ArgumentList.Add(typeof(JwtSettings).Assembly.Location);
        info.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        info.Environment["DATABASE_CONNECTION_STRING"] = connection;
        info.Environment["JWT_SIGNING_KEY"] = "synthetic-http-only-signing-key-at-least-32-bytes";
        info.Environment["JWT_ISSUER"] = "SyntheticAdmission";
        info.Environment["JWT_AUDIENCE"] = "SyntheticAdmission";
        info.Environment["DEV_MAIL_DROP_PATH"] = drop;
        foreach (var name in new[] { "AZURE_KEY_VAULT_URL", "ACS_CONNECTION_STRING", "ADMIN_SEED_EMAILS",
            "ASPNETCORE_FORWARDEDHEADERS_ENABLED", "AUTH_RATE_LIMIT_PERMIT_PER_MINUTE",
            "GLOBAL_RATE_LIMIT_PERMIT_PER_MINUTE", "SIGNIN_MAX_FAILURES_PER_ADDRESS",
            "SIGNIN_MAX_FAILURES_PER_ADDRESS_UNDER_ATTACK", "SIGNIN_ACCOUNT_HIGH_WATER_FAILURES",
            "SIGNIN_ADDRESS_WINDOW_MINUTES", "SIGNIN_ACCOUNT_WINDOW_MINUTES", "SIGNIN_NOTICE_INTERVAL_MINUTES",
            "IRACING_USERNAME", "IRACING_PASSWORD", "IRACING_CLIENT_ID", "IRACING_CLIENT_SECRET" })
            info.Environment.Remove(name);
        var child = Process.Start(info)!;
        var host = new OrdinaryApiHost(child, new HttpClient(new SocketsHttpHandler { UseProxy = false, UseCookies = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}"),
        }, connection, options, drop, child.StandardOutput.ReadToEndAsync(), child.StandardError.ReadToEndAsync());
        try
        {
            await WaitAsync(async () =>
            {
                if (child.HasExited) throw new InvalidOperationException("Synthetic ordinary API failed startup (exit " + child.ExitCode + ").");
                try { using var ready = await host.Client.GetAsync("/ready", ct); return ready.IsSuccessStatusCode; }
                catch (HttpRequestException) { return false; }
            }, ct);
            return host;
        }
        catch { await host.DisposeAsync(); throw; }
    }

    /// <summary>Polls <paramref name="predicate"/> until it holds, for at most 20 seconds.</summary>
    public static async Task WaitAsync(Func<Task<bool>> predicate, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        while (!await predicate()) await Task.Delay(20, deadline.Token);
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        if (!child.HasExited) child.Kill(entireProcessTree: true);
        await child.WaitForExitAsync(CancellationToken.None);
        await output;
        await errors;
        child.Dispose();
        Directory.Delete(mailDrop, recursive: true);
    }
}
