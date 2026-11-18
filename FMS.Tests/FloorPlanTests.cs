using FMS.BusinessLogic.DTOs.FloorPlans;
using FMS.BusinessLogic.Services.FloorPlans;
using FMS.Controllers;
using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.FloorPlans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;
using Xunit;

namespace FMS.Tests;

public sealed class FloorPlanTests
{
    private static readonly CancellationToken Token = CancellationToken.None;

    private static FloorPlanService CreateService(IFloorPlanRepository repository) =>
        new(repository, NullLogger<FloorPlanService>.Instance);

    [Fact]
    public async Task SavesSharedCoordinatesAndUpdatesOnlyTheSelectedHotspot()
    {
        var repository = new MemoryRepository();
        var service = CreateService(repository);
        var first = await service.SaveAsync("B", null, new() { RoomId = 7, X = 24.5m, Y = 34m }, Token);
        var second = await service.SaveAsync("B", null, new() { RoomId = 8, X = 70m, Y = 20m }, Token);
        Assert.True(first.Success);
        Assert.True(second.Success);
        var updated = await service.SaveAsync("B", first.Data!.Id, new() { RoomId = 8, X = 25m, Y = 35m }, Token);
        Assert.True(updated.Success);
        Assert.Equal(25m, updated.Data!.X);
        Assert.Equal(8, updated.Data.RoomId);
        Assert.Equal(70m, repository.Hotspots.Single(h => h.Id == second.Data!.Id).X);
        var read = await CreateService(repository).GetAllAsync("B", Token);
        Assert.Equal(2, read.Data!.Count);
    }

    [Theory]
    [InlineData(-0.01, 30)]
    [InlineData(100.01, 30)]
    [InlineData(10, -1)]
    [InlineData(10, 101)]
    public async Task RejectsCoordinatesOutsideImage(double x, double y)
    {
        var repository = new MemoryRepository();
        var result = await CreateService(repository).SaveAsync("B", null,
            new() { RoomId = 7, X = (decimal)x, Y = (decimal)y }, Token);
        Assert.False(result.Success);
        Assert.Empty(repository.Hotspots);
    }

    [Fact]
    public async Task RejectsMissingCoordinatesAndCrossFloorRoomLinks()
    {
        var repository = new MemoryRepository();
        var service = CreateService(repository);
        Assert.False((await service.SaveAsync("B", null, new() { RoomId = 7, Y = 1 }, Token)).Success);
        var result = await service.SaveAsync("B", null, new() { RoomId = 99, X = 10, Y = 20 }, Token);
        Assert.False(result.Success);
        Assert.Contains("does not belong", result.Message);
        Assert.Empty(repository.Hotspots);
    }

    [Fact]
    public async Task CannotReadUpdateOrDeleteAnotherFloorsHotspot()
    {
        var repository = new MemoryRepository();
        var service = CreateService(repository);
        var created = await service.SaveAsync("L01", null, new() { RoomId = 99, X = 0, Y = 100 }, Token);
        var id = created.Data!.Id;
        Assert.Empty((await service.GetAllAsync("B", Token)).Data!);
        var changed = await service.SaveAsync("B", id, new() { RoomId = 7, X = 20, Y = 20 }, Token);
        Assert.False(changed.Success);
        Assert.Equal("Hotspot not found.", changed.Message);
        Assert.False((await service.DeleteAsync("B", id, Token)).Success);
        Assert.Single(repository.Hotspots);
        Assert.True((await service.DeleteAsync("L01", id, Token)).Success);
        Assert.Empty(repository.Hotspots);
    }

    [Fact]
    public async Task RejectsUnknownFloorAndMissingHotspot()
    {
        var service = CreateService(new MemoryRepository());
        Assert.False((await service.GetAllAsync("unknown", Token)).Success);
        Assert.False((await service.DeleteAsync("unknown", Guid.NewGuid(), Token)).Success);
        Assert.False((await service.DeleteAsync("B", Guid.NewGuid(), Token)).Success);
    }

    [Fact]
    public void ReadRequiresAuthenticationAndEveryWriteRequiresAdmin()
    {
        var controller = typeof(FloorPlansController);
        Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
        foreach (var method in new[] { "Create", "Update", "Delete" })
            Assert.Equal("Admin", controller.GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        Assert.Null(controller.GetMethod("GetAll")!.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void DatabaseModelPreservesExistingRoomKeyAndCascadesRoomDeletion()
    {
        using var context = new FmsContext(new DbContextOptionsBuilder<FmsContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options);
        var marker = context.Model.FindEntityType(typeof(FloorPlanHotspot))!;
        var foreignKey = Assert.Single(marker.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Room));
        Assert.Equal(new[] { "RoomId" }, foreignKey.Properties.Select(p => p.Name));
        Assert.Equal(DeleteBehavior.Cascade, foreignKey.DeleteBehavior);
        Assert.Single(marker.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(Floor));
        Assert.Single(context.Model.FindEntityType(typeof(Room))!.GetKeys());
        Assert.Equal(4, marker.FindProperty("X")!.GetScale());
    }

    private sealed class MemoryRepository : IFloorPlanRepository
    {
        public List<FloorPlanHotspot> Hotspots { get; } = [];
        public Task<int?> GetFloorIdAsync(string code, CancellationToken token) => Task.FromResult<int?>(code switch { "B" => 1, "L01" => 2, _ => null });
        public Task<bool> RoomBelongsToFloorAsync(int roomId, int floorId, CancellationToken token) => Task.FromResult(floorId == 1 ? roomId is 7 or 8 : floorId == 2 && roomId == 99);
        public Task<List<FloorPlanHotspot>> GetAllAsync(int floorId, CancellationToken token) => Task.FromResult(Hotspots.Where(h => h.FloorId == floorId).ToList());
        public Task<FloorPlanHotspot?> FindAsync(int floorId, Guid id, CancellationToken token) => Task.FromResult(Hotspots.FirstOrDefault(h => h.FloorId == floorId && h.Id == id));
        public Task AddAsync(FloorPlanHotspot hotspot, CancellationToken token) { Hotspots.Add(hotspot); return Task.CompletedTask; }
        public void Remove(FloorPlanHotspot hotspot) => Hotspots.Remove(hotspot);
        public Task SaveAsync(CancellationToken token) => Task.CompletedTask;
    }
}
