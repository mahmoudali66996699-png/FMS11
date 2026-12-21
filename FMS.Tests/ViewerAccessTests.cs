using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Text;
using FMS.BusinessLogic.DTOs.Viewer;
using FMS.BusinessLogic.Services;
using FMS.BusinessLogic.Services.Scan;
using FMS.BusinessLogic.Services.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using FMS.BusinessLogic.Services.Viewer;
using FMS.Common;
using FMS.Controllers;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.Rooms;
using FMS.DataAccess.Repositories.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FMS.Tests;

public sealed class ViewerAccessTests
{
    private const string ValidToken = "0123456789abcdef0123456789abcdef";

    private sealed class MemoryRooms : IRoomRepository
    {
        public int Lookups { get; private set; }
        public Room Room { get; } = new()
        {
            Id = 42, Name = "Chiller", QrCodeToken = ValidToken, Floor = new Floor { Id = 1, Code = "L04", Name = "L04" }
        };

        public Task<Room?> GetByQrTokenWithFloorAsync(string qrCodeToken)
        {
            Lookups++;
            return Task.FromResult<Room?>(qrCodeToken == Room.QrCodeToken ? Room : null);
        }
        public Task<Room?> GetByIdWithFloorAsync(int roomId) => Task.FromResult<Room?>(roomId == Room.Id ? Room : null);
        public Task<RoomPhaseSummary?> GetPhaseSummaryAsync(int roomId) =>
            Task.FromResult<RoomPhaseSummary?>(new RoomPhaseSummary { PhaseName = "Pressure", PhaseType = "Test" });

        public Task<List<FloorRoomsDto>> GetAllRoomsAsync() => throw new NotSupportedException();
        public Task<Room?> GetTrackedRoomWithPhasesAsync(int roomId) => throw new NotSupportedException();
        public Task<bool> RoomExistsAsync(int floorId, string name, int? excludeRoomId = null) => throw new NotSupportedException();
        public Task<bool> CategoryBelongsToFloorAsync(int categoryId, int floorId) => throw new NotSupportedException();
        public Task<bool> FloorExistsAsync(int floorId) => throw new NotSupportedException();
        public Task<Room> CreateRoomWithPhasesAsync(Room room, List<Phase> phases) => throw new NotSupportedException();
        public Task DeleteRoomWithRelatedDataAsync(Room room) => throw new NotSupportedException();
        public Task<List<RoomTaskColumn>> GetActiveTaskColumnsAsync(int roomId) => throw new NotSupportedException();
        public Task<Room> CreateRoomCopyAsync(Room room, List<Phase> phases, List<RoomTaskColumn> taskColumns) => throw new NotSupportedException();
        public Task<Room?> GetByIdAsync(int id) => throw new NotSupportedException();
        public Task<IEnumerable<Room>> GetAllAsync() => throw new NotSupportedException();
        public Task AddAsync(Room entity) => throw new NotSupportedException();
        public void Update(Room entity) => throw new NotSupportedException();
        public void Delete(Room entity) => throw new NotSupportedException();
        public Task SaveChangesAsync() => throw new NotSupportedException();
    }

    private sealed class MemoryTasks : ITaskRepository
    {
        public Task<List<RoomTaskDto>> GetAllTasksByRoomAsync(int roomId) => Task.FromResult(new List<RoomTaskDto>
        {
            new() { RoomTaskColumnId = 1, Description = "Check valve", Status = "Done", CompletedAt = new DateTime(2026, 12, 15, 4, 58, 0), Note = "secret note", ExecutorId = 9, ExecutorName = "Sara" },
            new() { RoomTaskColumnId = 2, Description = "Log pressure", Status = "Pending", Note = "internal", ExecutorId = null }
        });
        public Task<TaskInstance?> GetTaskInstanceByIdAsync(int taskInstanceId) => throw new NotSupportedException();
        public Task AddCompletionLogAsync(TaskCompletionLog log) => throw new NotSupportedException();
        public Task VoidActiveCompletionLogAsync(int roomTaskColumnId, int? phaseRunId) => throw new NotSupportedException();
        public Task<int?> GetCurrentPhaseRunIdAsync(int roomId) => throw new NotSupportedException();
        public Task<RoomTaskColumn> AddTaskColumnAsync(RoomTaskColumn column) => throw new NotSupportedException();
        public Task<TaskInstance> AddTaskInstanceAsync(TaskInstance instance) => throw new NotSupportedException();
        public Task<RoomTaskColumn?> GetTaskColumnByIdAsync(int roomTaskColumnId) => throw new NotSupportedException();
        public Task SaveChangesAsync() => throw new NotSupportedException();
    }

    private static TokenService Tokens() => new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Jwt:Key"] = new string('k', 48),
        ["Jwt:Issuer"] = "FMS.API",
        ["Jwt:Audience"] = "FMS.Client"
    }).Build());

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("0123456789abcdef0123456789abcde'")]
    [InlineData("0123456789abcdef0123456789abcdef0")]
    public async Task MalformedTokensAreRejectedWithoutTouchingTheDatabase(string token)
    {
        var rooms = new MemoryRooms();
        var scan = new ScanService(rooms, Tokens());

        var room = await scan.GetRoomAsync(token);
        var session = await scan.CreateViewerSessionAsync(token);

        Assert.False(room.Success);
        Assert.Equal(ErrorType.NotFound, room.ErrorType);
        Assert.False(session.Success);
        Assert.Equal(0, rooms.Lookups);
    }

    [Fact]
    public async Task UnknownButWellFormedTokenIsNotFound()
    {
        var scan = new ScanService(new MemoryRooms(), Tokens());
        var result = await scan.CreateViewerSessionAsync(new string('a', 32));
        Assert.False(result.Success);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task ViewerSessionIsAReadOnlyTokenBoundToTheScannedRoom()
    {
        var scan = new ScanService(new MemoryRooms(), Tokens());

        var result = await scan.CreateViewerSessionAsync(ValidToken);

        Assert.True(result.Success);
        Assert.Equal(42, result.Data!.RoomId);
        Assert.Equal("L04", result.Data.FloorCode);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Data.Token);
        Assert.Contains(jwt.Claims, c => c.Value == AppRoles.Viewer);
        Assert.Equal("42", jwt.Claims.Single(c => c.Type == AppRoles.RoomIdClaim).Value);
        Assert.DoesNotContain(jwt.Claims, c => c.Value == AppRoles.Admin || c.Value == AppRoles.User);
        Assert.True(jwt.ValidTo > DateTime.UtcNow && jwt.ValidTo < DateTime.UtcNow.AddHours(3));
    }

    [Fact]
    public async Task ViewerSeesTheSameTaskDetailsAsTheRoomPageButNoAccountIds()
    {
        var viewer = new ViewerService(new MemoryRooms(), new MemoryTasks());

        var result = await viewer.GetRoomViewAsync(42);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.TotalTasks);
        Assert.Equal(1, result.Data.DoneTasks);
        Assert.Equal("Pressure", result.Data.PhaseName);
        Assert.Equal(ValidToken, result.Data.QrCodeToken);
        var done = result.Data.Tasks[0];
        Assert.Equal("secret note", done.Note);
        Assert.Equal("Sara", done.ExecutorName);
        var exposed = typeof(ViewerTaskDto).GetProperties().Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(
            new[] { "CompletedAt", "Description", "ExecutorName", "Note", "RoomTaskColumnId", "Status" },
            exposed);
    }

    [Fact]
    public async Task CompletionTimesAreSentAsUtc()
    {
        var viewer = new ViewerService(new MemoryRooms(), new MemoryTasks());
        var tasks = new TaskService(new MemoryTasks(), NullLogger<TaskService>.Instance);

        var fromViewer = (await viewer.GetRoomViewAsync(42)).Data!.Tasks;
        var fromRoom = (await tasks.GetAllTasksByRoomAsync(42)).Data!;

        Assert.Equal(DateTimeKind.Utc, fromViewer[0].CompletedAt!.Value.Kind);
        Assert.Equal(DateTimeKind.Utc, fromRoom[0].CompletedAt!.Value.Kind);
        Assert.Equal(4, fromRoom[0].CompletedAt!.Value.Hour);
        Assert.Null(fromViewer[1].CompletedAt);
        Assert.Null(fromRoom[1].CompletedAt);
    }

    [Fact]
    public async Task UnknownRoomIsNotFoundForTheViewerService()
    {
        var viewer = new ViewerService(new MemoryRooms(), new MemoryTasks());
        Assert.False((await viewer.GetRoomViewAsync(999)).Success);
    }

    [Fact]
    public void OnlyTheViewerControllerUsesTheViewerPolicyAndTheRoomComesFromTheToken()
    {
        var policy = typeof(ViewerController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.Equal("ViewerOnly", policy!.Policy);

        var actions = typeof(ViewerController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.All(actions, a => Assert.Empty(a.GetParameters()));
    }

    [Fact]
    public void EveryOtherControllerStillDemandsAnAuthenticatedStaffAccount()
    {
        var anonymousByDesign = new[] { typeof(AuthController), typeof(ScanController) };
        var controllers = typeof(AuthController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .Except(anonymousByDesign)
            .Except(new[] { typeof(ViewerController) });

        foreach (var controller in controllers)
        {
            Assert.True(
                controller.GetCustomAttributes<AuthorizeAttribute>().Any(),
                $"{controller.Name} must be protected with [Authorize]");
            Assert.DoesNotContain(
                controller.GetMethods().SelectMany(m => m.GetCustomAttributes<AllowAnonymousAttribute>()),
                _ => true);
        }
    }
}
