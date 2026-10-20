using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskurOtomasyon.Migrations
{
    /// <inheritdoc />
    public partial class LeaveAllowance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "AbsenceRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<decimal>(
                name: "DurationDays",
                table: "AbsenceRequests",
                type: "decimal(4,1)",
                precision: 4,
                scale: 1,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "AbsenceRequests",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            // Veri (elle eklendi): eski talepte açıklama zorunluydu, artık gerekçe olur (200 karakteri aşanın açıklaması kalır).
            // Süre, öğrencinin gönderilmiş/onaylı plan günlerinden hesaplanır (tam gün 1, yarım gün 0,5; tatil sayılmaz).
            migrationBuilder.Sql(@"
UPDATE AbsenceRequests
SET Reason = LEFT(Description, 200),
    Description = CASE WHEN LEN(Description) > 200 THEN Description ELSE NULL END;

UPDATE r SET DurationDays = ISNULL((
    SELECT SUM(CASE WHEN d.Shift = 0 THEN 1.0 ELSE 0.5 END)
    FROM PlanDays d JOIN MonthlyPlans p ON p.Id = d.MonthlyPlanId
    WHERE p.StudentId = r.StudentId AND p.Status <> 2
      AND d.WorkDate BETWEEN r.StartDate AND r.EndDate
      AND NOT EXISTS (SELECT 1 FROM Holidays h WHERE d.WorkDate BETWEEN h.StartDate AND h.EndDate)), 0)
FROM AbsenceRequests r;");

            migrationBuilder.CreateTable(
                name: "AttendanceCorrections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceId = table.Column<int>(type: "int", nullable: false),
                    OldCheckInAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OldCheckOutAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NewCheckInAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NewCheckOutAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CorrectedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrections_Attendances_AttendanceId",
                        column: x => x.AttendanceId,
                        principalTable: "Attendances",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceCorrections_Users_CorrectedByUserId",
                        column: x => x.CorrectedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrections_AttendanceId",
                table: "AttendanceCorrections",
                column: "AttendanceId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceCorrections_CorrectedByUserId",
                table: "AttendanceCorrections",
                column: "CorrectedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceCorrections");

            migrationBuilder.DropColumn(
                name: "DurationDays",
                table: "AbsenceRequests");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "AbsenceRequests");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "AbsenceRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
