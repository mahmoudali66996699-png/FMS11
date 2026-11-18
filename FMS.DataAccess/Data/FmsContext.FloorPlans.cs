using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Data;

public partial class FmsContext
{
    public DbSet<FloorPlanHotspot> FloorPlanHotspots => Set<FloorPlanHotspot>();

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FloorPlanHotspot>(entity =>
        {
            entity.ToTable("FloorPlanHotspots", table =>
            {
                table.HasCheckConstraint("CK_FloorPlanHotspots_X", "[x] >= 0 AND [x] <= 100");
                table.HasCheckConstraint("CK_FloorPlanHotspots_Y", "[y] >= 0 AND [y] <= 100");
            });
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Id).HasColumnName("id").ValueGeneratedNever();
            entity.Property(h => h.FloorId).HasColumnName("floor_id");
            entity.Property(h => h.RoomId).HasColumnName("room_id");
            entity.Property(h => h.X).HasColumnName("x").HasPrecision(7, 4);
            entity.Property(h => h.Y).HasColumnName("y").HasPrecision(7, 4);
            entity.HasIndex(h => h.FloorId).HasDatabaseName("IX_FloorPlanHotspots_FloorId");
            entity.HasOne(h => h.Room).WithMany()
                .HasForeignKey(h => h.RoomId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_FloorPlanHotspots_Room");
            entity.HasOne<Floor>().WithMany()
                .HasForeignKey(h => h.FloorId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_FloorPlanHotspots_Floor");
        });
    }
}
