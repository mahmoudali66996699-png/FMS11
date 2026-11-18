using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace FMS.DataAccess.Repositories.PhaseTransition;

public sealed class PhaseTransitionRepository : IPhaseTransitionRepository
{
    private readonly string _connectionString;

    public PhaseTransitionRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is required for phase transitions.");
    }

    public async Task<List<int>> GetExpiredRoomIdsAsync(CancellationToken cancellationToken)
    {
        var rooms = new List<int>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var query = connection.CreateCommand();
        query.CommandText = "SELECT room_id FROM dbo.RoomPhaseState WHERE current_phase_run_id IS NOT NULL AND phase_ends_at <= SYSUTCDATETIME() ORDER BY phase_ends_at, room_id";
        await using var reader = await query.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) rooms.Add(reader.GetInt32(0));
        return rooms;
    }

    public async Task TransitionPhaseAsync(int roomId, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transition = connection.CreateCommand();
        transition.CommandText = "dbo.usp_TransitionPhase";
        transition.CommandType = CommandType.StoredProcedure;
        transition.Parameters.Add("@room_id", SqlDbType.Int).Value = roomId;
        await transition.ExecuteNonQueryAsync(cancellationToken);
    }
}
