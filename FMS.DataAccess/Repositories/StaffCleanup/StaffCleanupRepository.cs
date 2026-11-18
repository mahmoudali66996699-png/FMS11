using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace FMS.DataAccess.Repositories.StaffCleanup;

public sealed class StaffCleanupRepository : IStaffCleanupRepository
{
    private readonly string _connectionString;

    public StaffCleanupRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is required for monthly cleanup.");
    }

    public async Task CleanupPreviousMonthsAsync(DateTime monthStartUtc, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "dbo.usp_StaffCleanupPreviousMonths";
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.Add("@month_start", SqlDbType.DateTime2).Value = monthStartUtc;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
