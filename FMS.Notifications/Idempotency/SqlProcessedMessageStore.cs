using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace FMS.Notifications.Idempotency;

// Plain ADO.NET on purpose: this service stays independent of FMS.DataAccess
// and the main domain model — it only ever touches this one small table.
public class SqlProcessedMessageStore : IProcessedMessageStore
{
    private readonly string _connectionString;

    public SqlProcessedMessageStore(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
    }

    public async Task<bool> IsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(
            "SELECT 1 FROM dbo.ProcessedNotificationMessages WHERE message_id = @MessageId", connection);
        command.Parameters.AddWithValue("@MessageId", messageId);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }

    public async Task<bool> TryMarkProcessedAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        // IGNORE_DUP_KEY-free approach: catch the primary-key violation instead,
        // so a concurrent duplicate delivery never throws past this method.
        await using var command = new SqlCommand(
            "INSERT INTO dbo.ProcessedNotificationMessages (message_id) VALUES (@MessageId)", connection);
        command.Parameters.AddWithValue("@MessageId", messageId);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return false;
        }
    }
}
