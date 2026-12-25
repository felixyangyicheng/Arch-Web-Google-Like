using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Google_Like_Blazor.Utils;

/// <summary>Real MongoDB reachability probe (was a fake "always healthy" endpoint).</summary>
public sealed class MongoPingHealthCheck(MongoClient client, IOptions<ConnectionStringModel> settings) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(2000);
            await client.GetDatabase(settings.Value.DatabaseName)
                .RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1),
                    cancellationToken: timeout.Token);
            return HealthCheckResult.Healthy("MongoDB ping OK");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("MongoDB unreachable", exception: ex);
        }
    }
}

/// <summary>Real PostgreSQL reachability probe (SELECT 1).</summary>
public sealed class PostgresHealthCheck(IOptions<PgConnectionModel> settings) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(2000);
            await using var conn = new NpgsqlConnection(settings.Value.ConnectionString);
            await conn.OpenAsync(timeout.Token);
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1";
            await cmd.ExecuteScalarAsync(timeout.Token);
            return HealthCheckResult.Healthy("PostgreSQL SELECT 1 OK");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("PostgreSQL unreachable", exception: ex);
        }
    }
}
