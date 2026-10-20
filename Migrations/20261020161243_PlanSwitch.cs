using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskurOtomasyon.Migrations
{
    /// <inheritdoc />
    public partial class PlanSwitch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Veri (elle eklendi, şema değil): ilk sürümün haftalık seçimlerine bağlı devam kayıtları plan gününe bağlanamaz
            // (yalnız örnek veriydi, docs/VERITABANI.md §6). Devam kaydı artık zorunlu olarak plan gününe bağlı olduğu için
            // bağlanmamış kayıtlar silinir; WorkDaySelections tablosu aşağıda kalkar. Örnek veri seeder'dan yeniden gelir.
            migrationBuilder.Sql("DELETE FROM Attendances WHERE PlanDayId IS NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_Students_StudentId",
                table: "Attendances");

            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_Units_UnitId",
                table: "Attendances");

            migrationBuilder.DropForeignKey(
                name: "FK_Students_Units_UnitId",
                table: "Students");

            migrationBuilder.DropTable(
                name: "WorkDaySelections");

            migrationBuilder.DropIndex(
                name: "IX_Students_UnitId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_PlanDayId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_StudentId_WorkDate",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_UnitId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "UnitId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "StudentId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "UnitId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "WorkDate",
                table: "Attendances");

            migrationBuilder.AlterColumn<int>(
                name: "PlanDayId",
                table: "Attendances",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_PlanDayId",
                table: "Attendances",
                column: "PlanDayId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendances_PlanDayId",
                table: "Attendances");

            migrationBuilder.AddColumn<int>(
                name: "UnitId",
                table: "Students",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "PlanDayId",
                table: "Attendances",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "StudentId",
                table: "Attendances",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UnitId",
                table: "Attendances",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "WorkDate",
                table: "Attendances",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateTable(
                name: "WorkDaySelections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DecidedByUserId = table.Column<int>(type: "int", nullable: true),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    TermId = table.Column<int>(type: "int", nullable: false),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkDaySelections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkDaySelections_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkDaySelections_Terms_TermId",
                        column: x => x.TermId,
                        principalTable: "Terms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkDaySelections_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkDaySelections_Users_DecidedByUserId",
                        column: x => x.DecidedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Students_UnitId",
                table: "Students",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_PlanDayId",
                table: "Attendances",
                column: "PlanDayId",
                unique: true,
                filter: "[PlanDayId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_StudentId_WorkDate",
                table: "Attendances",
                columns: new[] { "StudentId", "WorkDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_UnitId",
                table: "Attendances",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkDaySelections_DecidedByUserId",
                table: "WorkDaySelections",
                column: "DecidedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkDaySelections_StudentId_WorkDate",
                table: "WorkDaySelections",
                columns: new[] { "StudentId", "WorkDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkDaySelections_TermId",
                table: "WorkDaySelections",
                column: "TermId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkDaySelections_UnitId",
                table: "WorkDaySelections",
                column: "UnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_Students_StudentId",
                table: "Attendances",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_Units_UnitId",
                table: "Attendances",
                column: "UnitId",
                principalTable: "Units",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Students_Units_UnitId",
                table: "Students",
                column: "UnitId",
                principalTable: "Units",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
