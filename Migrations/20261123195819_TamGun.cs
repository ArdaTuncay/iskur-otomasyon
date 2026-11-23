using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskurOtomasyon.Migrations
{
    /// <summary>
    /// Yarım gün kalktı (toplantı kararı, 23 Kasım): her plan günü tam gündür, izin her zaman 1 gün düşer.
    /// Vardiya (PlanDays.Shift) ve izin süresi (Leaves.Days) sütunları ile artık okunmayan ayar satırları silinir
    /// (yarım gün ayrımı; 140 gün de sabit oldu). Var olan yarım günler tam gün olarak kalır (örnek veri).
    /// </summary>
    public partial class TamGun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Shift",
                table: "PlanDays");

            migrationBuilder.DropColumn(
                name: "Days",
                table: "Leaves");

            migrationBuilder.DeleteData(table: "Settings", keyColumn: "Key", keyValue: "HalfDaySplit");
            migrationBuilder.DeleteData(table: "Settings", keyColumn: "Key", keyValue: "ProgramMaxDays");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Shift",
                table: "PlanDays",
                type: "int",
                nullable: false,
                defaultValue: 0);   // 0 = tam gün

            migrationBuilder.AddColumn<decimal>(
                name: "Days",
                table: "Leaves",
                type: "decimal(3,1)",
                precision: 3,
                scale: 1,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.InsertData(table: "Settings", columns: new[] { "Key", "Value" }, values: new object[] { "HalfDaySplit", "12:30" });
        }
    }
}
