using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamTask.Api.Migrations;

public partial class AddWorkloadIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WorkItems_AssignedUserId",
            table: "WorkItems");

        migrationBuilder.DropIndex(
            name: "IX_StatusHistories_WorkItemId",
            table: "StatusHistories");

        migrationBuilder.CreateIndex(
            name: "IX_WorkItems_AssignedUserId_Status_DueDate",
            table: "WorkItems",
            columns: new[] { "AssignedUserId", "Status", "DueDate" });

        migrationBuilder.CreateIndex(
            name: "IX_StatusHistories_OldStatus_NewStatus_ChangedAt_WorkItemId",
            table: "StatusHistories",
            columns: new[] { "OldStatus", "NewStatus", "ChangedAt", "WorkItemId" });

        migrationBuilder.CreateIndex(
            name: "IX_StatusHistories_WorkItemId_OldStatus_NewStatus_ChangedAt",
            table: "StatusHistories",
            columns: new[] { "WorkItemId", "OldStatus", "NewStatus", "ChangedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WorkItems_AssignedUserId_Status_DueDate",
            table: "WorkItems");

        migrationBuilder.DropIndex(
            name: "IX_StatusHistories_OldStatus_NewStatus_ChangedAt_WorkItemId",
            table: "StatusHistories");

        migrationBuilder.DropIndex(
            name: "IX_StatusHistories_WorkItemId_OldStatus_NewStatus_ChangedAt",
            table: "StatusHistories");

        migrationBuilder.CreateIndex(
            name: "IX_WorkItems_AssignedUserId",
            table: "WorkItems",
            column: "AssignedUserId");

        migrationBuilder.CreateIndex(
            name: "IX_StatusHistories_WorkItemId",
            table: "StatusHistories",
            column: "WorkItemId");
    }
}
