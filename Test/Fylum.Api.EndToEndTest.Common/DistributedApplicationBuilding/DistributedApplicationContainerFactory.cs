using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Fylum.Api.EndToEndTest.Common.DistributedApplicationBuilding;

public class DistributedApplicationContainerFactory
{
    private const string NonPersistentArgument = "NonPersistent=true";
    private const string MigrationPerformingKeyFallback = "AnyRandomMigrationPerformingKey";
    private const string JwtSigningKeyFallback = "Any sufficiently long enough key to sign the JWT Access Token with";

    public static async Task<DistributedApplicationContainer> CreateAsync(CancellationToken cancellationToken,
        bool migrate = true, bool persistent = false)
    {
        string[] args = persistent ? [] : [NonPersistentArgument];
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Fylum_AppHost>(args, cancellationToken);

        appHost.Configuration["Parameters:MigrationPerformingKey"] ??= MigrationPerformingKeyFallback;
        appHost.Configuration["Parameters:JwtSigningKey"] ??= JwtSigningKeyFallback;

        appHost.Services.AddLogging(options => options.SetMinimumLevel(LogLevel.Debug));

        var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        if (migrate)
        {
            var migrateResult = await app.ResourceCommands.ExecuteCommandAsync("migrations-api", "perform-all", cancellationToken);
            if (migrateResult == null || !migrateResult.Success)
                throw new Exception("Could not perform the migrations to the temporary database");
        }

        return new DistributedApplicationContainer(app);
    }
}
