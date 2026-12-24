using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tasks.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectsWorkflowConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_task_type_statuses_TaskTypeId_Name",
                table: "task_type_statuses");

            migrationBuilder.AddColumn<string>(
                name: "NameNormalized",
                table: "task_type_statuses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """
                UPDATE task_type_statuses
                SET "NameNormalized" = lower("Name");
                """);

            migrationBuilder.CreateIndex(
                name: "IX_task_type_statuses_TaskTypeId_Initial",
                table: "task_type_statuses",
                column: "TaskTypeId",
                unique: true,
                filter: "\"IsInitial\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_task_type_statuses_TaskTypeId_NameNormalized",
                table: "task_type_statuses",
                columns: new[] { "TaskTypeId", "NameNormalized" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_project_members_ProjectId_Owner",
                table: "project_members",
                column: "ProjectId",
                unique: true,
                filter: "\"Role\" = 'Owner'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_task_type_statuses_TaskTypeId_Initial",
                table: "task_type_statuses");

            migrationBuilder.DropIndex(
                name: "IX_task_type_statuses_TaskTypeId_NameNormalized",
                table: "task_type_statuses");

            migrationBuilder.DropIndex(
                name: "IX_project_members_ProjectId_Owner",
                table: "project_members");

            migrationBuilder.DropColumn(
                name: "NameNormalized",
                table: "task_type_statuses");

            migrationBuilder.CreateIndex(
                name: "IX_task_type_statuses_TaskTypeId_Name",
                table: "task_type_statuses",
                columns: new[] { "TaskTypeId", "Name" },
                unique: true);
        }
    }
}
