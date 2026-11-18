# Stored Procedures (dbo)

These `.sql` files are a point-in-time export of the stored procedures that live in the
`FMS` SQL Server database. They are **documentation**, not build artifacts — nothing in the
.NET build compiles or runs them. The database itself is still the source of truth.

Keep a file here in sync whenever its procedure changes in the database (re-export it), so the
business logic that currently lives outside the C# layers stays reviewable in source control.

| File | Called from |
|---|---|
| `usp_TransitionPhase` | `FMS.DataAccess.Repositories.PhaseTransition.PhaseTransitionRepository` |
| `usp_StaffCleanupPreviousMonths` | `FMS.DataAccess.Repositories.StaffCleanup.StaffCleanupRepository` |
| `usp_DashboardFull`, `usp_EmployeesToday`, `usp_TodayStats` | `FMS.DataAccess.Repositories.Dashboard.DashboardRepository` |
| `usp_BootstrapRoom`, `usp_GetFloorsWithRooms` | `FMS.DataAccess.Repositories.Rooms.RoomRepository` |
| `usp_GetRoomTasksCurrentPhase` | `FMS.DataAccess.Repositories.Tasks.TaskRepository` |
| `usp_GetStaffCompletedRooms` | `FMS.DataAccess.Repositories.Staff.StaffRepository` |
| `usp_DeleteRoom`, `usp_ArchiveCleanup`, `usp_GetFloorHistogram` | **Not referenced** by any C# code in the current codebase at export time. Room deletion now goes through `RoomRepository.DeleteRoomWithRelatedDataAsync` (plain EF Core), and archive retention is driven by phase transitions rather than a cleanup job — these three look like leftovers from an earlier design. Verify with the team before relying on them or dropping them. |
