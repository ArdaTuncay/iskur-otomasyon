using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskurOtomasyon.Migrations
{
    /// <inheritdoc />
    public partial class MonthlyPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "FinalEnd",
                table: "Terms",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FinalStart",
                table: "Terms",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MidtermEnd",
                table: "Terms",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MidtermStart",
                table: "Terms",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Hours",
                table: "Attendances",
                type: "decimal(3,1)",
                precision: 3,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PlanDayId",
                table: "Attendances",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MonthlyPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StudentNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedByUserId = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RejectReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonthlyPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MonthlyPlans_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MonthlyPlans_Users_DecidedByUserId",
                        column: x => x.DecidedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UnitAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AssignedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnitAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UnitAssignments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UnitAssignments_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UnitAssignments_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlanDays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MonthlyPlanId = table.Column<int>(type: "int", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Shift = table.Column<int>(type: "int", nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    HasLessonConflict = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanDays", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanDays_MonthlyPlans_MonthlyPlanId",
                        column: x => x.MonthlyPlanId,
                        principalTable: "MonthlyPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlanDays_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_PlanDayId",
                table: "Attendances",
                column: "PlanDayId",
                unique: true,
                filter: "[PlanDayId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MonthlyPlans_DecidedByUserId",
                table: "MonthlyPlans",
                column: "DecidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MonthlyPlans_StudentId_Year_Month",
                table: "MonthlyPlans",
                columns: new[] { "StudentId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanDays_MonthlyPlanId_WorkDate",
                table: "PlanDays",
                columns: new[] { "MonthlyPlanId", "WorkDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanDays_UnitId_WorkDate",
                table: "PlanDays",
                columns: new[] { "UnitId", "WorkDate" });

            migrationBuilder.CreateIndex(
                name: "IX_UnitAssignments_AssignedByUserId",
                table: "UnitAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UnitAssignments_Current",
                table: "UnitAssignments",
                column: "StudentId",
                unique: true,
                filter: "[EndDate] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UnitAssignments_UnitId",
                table: "UnitAssignments",
                column: "UnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_PlanDays_PlanDayId",
                table: "Attendances",
                column: "PlanDayId",
                principalTable: "PlanDays",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Veri (elle eklendi, şema değil): öğrencilerin mevcut birimi, aktif dönemin başından (yoksa bugünden) başlayan
            // güncel birim ataması olarak kopyalanır. Students.UnitId, kod birim geçmişine geçince (C4) kaldırılacak.
            migrationBuilder.Sql(@"
INSERT INTO UnitAssignments (StudentId, UnitId, StartDate, CreatedAt)
SELECT s.Id, s.UnitId,
       COALESCE((SELECT TOP 1 t.StartDate FROM Terms t WHERE t.IsActive = 1), CAST(GETDATE() AS date)),
       SYSUTCDATETIME()
FROM Students s
WHERE s.UnitId IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_PlanDays_PlanDayId",
                table: "Attendances");

            migrationBuilder.DropTable(
                name: "PlanDays");

            migrationBuilder.DropTable(
                name: "UnitAssignments");

            migrationBuilder.DropTable(
                name: "MonthlyPlans");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_PlanDayId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "FinalEnd",
                table: "Terms");

            migrationBuilder.DropColumn(
                name: "FinalStart",
                table: "Terms");

            migrationBuilder.DropColumn(
                name: "MidtermEnd",
                table: "Terms");

            migrationBuilder.DropColumn(
                name: "MidtermStart",
                table: "Terms");

            migrationBuilder.DropColumn(
                name: "Hours",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "PlanDayId",
                table: "Attendances");
        }
    }
}
