using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskurOtomasyon.Migrations
{
    /// <inheritdoc />
    public partial class RolesAndProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Role_LoginNo",
                table: "Users");

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EnrollmentYear",
                table: "Students",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Iban",
                table: "Students",
                type: "nvarchar(26)",
                maxLength: 26,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NationalId",
                table: "Students",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RegisteredAt",
                table: "Students",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "AuditLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AdvisorAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    AdvisorUserId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    AssignedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdvisorAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdvisorAssignments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdvisorAssignments_Users_AdvisorUserId",
                        column: x => x.AdvisorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdvisorAssignments_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramPeriods",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndKind = table.Column<int>(type: "int", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EndedByUserId = table.Column<int>(type: "int", nullable: true),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProgramPeriods_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramPeriods_Users_EndedByUserId",
                        column: x => x.EndedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_DepartmentHead",
                table: "Users",
                column: "DepartmentId",
                unique: true,
                filter: "[Role] = 2 AND [DepartmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Users_LoginNo_Personnel",
                table: "Users",
                column: "LoginNo",
                unique: true,
                filter: "[Role] <> 0");

            migrationBuilder.CreateIndex(
                name: "IX_Users_LoginNo_Student",
                table: "Users",
                column: "LoginNo",
                unique: true,
                filter: "[Role] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Units_Name",
                table: "Units",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_NationalId",
                table: "Students",
                column: "NationalId",
                unique: true,
                filter: "[NationalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Name",
                table: "Departments",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_StudentId_CreatedAt",
                table: "AuditLogs",
                columns: new[] { "StudentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAssignments_AdvisorUserId",
                table: "AdvisorAssignments",
                column: "AdvisorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAssignments_AssignedByUserId",
                table: "AdvisorAssignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AdvisorAssignments_Current",
                table: "AdvisorAssignments",
                column: "StudentId",
                unique: true,
                filter: "[EndDate] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramPeriods_EndedByUserId",
                table: "ProgramPeriods",
                column: "EndedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramPeriods_Open",
                table: "ProgramPeriods",
                column: "StudentId",
                unique: true,
                filter: "[EndDate] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Students_StudentId",
                table: "AuditLogs",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Departments_DepartmentId",
                table: "Users",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Veri (elle eklendi, şema değil): mevcut öğrenciler programa aktif dönemin başından (aktif dönem yoksa
            // bugünden) başlamış sayılır; böylece hepsi açık bir katılım dönemiyle aktif kalır. Tek seferlik çalışır.
            migrationBuilder.Sql(@"
INSERT INTO ProgramPeriods (StudentId, StartDate, CreatedAt)
SELECT s.Id,
       COALESCE((SELECT TOP 1 t.StartDate FROM Terms t WHERE t.IsActive = 1), CAST(GETDATE() AS date)),
       SYSUTCDATETIME()
FROM Students s;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_Students_StudentId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Departments_DepartmentId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "AdvisorAssignments");

            migrationBuilder.DropTable(
                name: "ProgramPeriods");

            migrationBuilder.DropIndex(
                name: "IX_Users_DepartmentHead",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_LoginNo_Personnel",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_LoginNo_Student",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Units_Name",
                table: "Units");

            migrationBuilder.DropIndex(
                name: "IX_Students_NationalId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Departments_Name",
                table: "Departments");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_StudentId_CreatedAt",
                table: "AuditLogs");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EnrollmentYear",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "Iban",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "NationalId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "RegisteredAt",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "AuditLogs");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Role_LoginNo",
                table: "Users",
                columns: new[] { "Role", "LoginNo" },
                unique: true);
        }
    }
}
