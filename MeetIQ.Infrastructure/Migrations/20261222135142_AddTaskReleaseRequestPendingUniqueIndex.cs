using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeetIQ.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskReleaseRequestPendingUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE r
SET r.Status = 3,
    r.RespondedAt = COALESCE(r.RespondedAt, GETUTCDATE())
FROM TaskReleaseRequests r
INNER JOIN TaskItems t ON t.Id = r.TaskId
WHERE r.Status = 0
  AND (t.IsDeleted = 1 OR t.Status = 2 OR t.AssigneeId IS NULL OR t.AssigneeId <> r.RequestedByUserId);

;WITH RankedPending AS (
    SELECT Id,
           ROW_NUMBER() OVER (PARTITION BY TaskId ORDER BY RequestedAt DESC, Id DESC) AS rn
    FROM TaskReleaseRequests
    WHERE Status = 0
)
UPDATE r
SET r.Status = 3,
    r.RespondedAt = COALESCE(r.RespondedAt, GETUTCDATE())
FROM TaskReleaseRequests r
INNER JOIN RankedPending rp ON rp.Id = r.Id
WHERE rp.rn > 1;
");

            migrationBuilder.CreateIndex(
                name: "IX_TaskReleaseRequests_TaskId_Pending",
                table: "TaskReleaseRequests",
                column: "TaskId",
                unique: true,
                filter: "[Status] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaskReleaseRequests_TaskId_Pending",
                table: "TaskReleaseRequests");
        }
    }
}
