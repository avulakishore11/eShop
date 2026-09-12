using Microsoft.Data.SqlClient;

namespace eShop.OrderProcessor.Services;

public interface IGracePeriodOrdersRepository
{
    ValueTask<List<int>> GetConfirmedGracePeriodOrdersAsync(
        TimeSpan gracePeriod,
        CancellationToken cancellationToken);
}

internal sealed class GracePeriodOrdersRepository(
    SqlConnection connection,
    ILogger<GracePeriodOrdersRepository> logger) : IGracePeriodOrdersRepository
{
    public async ValueTask<List<int>> GetConfirmedGracePeriodOrdersAsync(
        TimeSpan gracePeriod,
        CancellationToken cancellationToken)
    {
        try
        {
            // SQL Server has no direct equivalent of Postgres' "now() - column >= interval"
            // arithmetic against a TimeSpan parameter, so the cutoff is computed here instead.
            var cutoffTime = DateTime.UtcNow - gracePeriod;

            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT [Id]
                FROM ordering.Orders
                WHERE [OrderDate] <= @CutoffTime AND [OrderStatus] = 'Submitted'
                """;
            command.Parameters.AddWithValue("@CutoffTime", cutoffTime);

            List<int> ids = [];
            await connection.OpenAsync(cancellationToken);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                ids.Add(reader.GetInt32(0));
            }

            return ids;
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Error querying confirmed grace period orders after grace period {GracePeriod}", gracePeriod);
            return [];
        }
        finally
        {
            if (connection.State != System.Data.ConnectionState.Closed)
            {
                await connection.CloseAsync();
            }
        }
    }
}
