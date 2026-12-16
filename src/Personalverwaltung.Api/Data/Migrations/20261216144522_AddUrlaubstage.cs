using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Personalverwaltung.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUrlaubstage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // R7: Neue Pflichtspalte. Mitarbeiter, die schon in der Datenbank stehen, bekommen den
            // Startwert 30 (wie SeedDaten.StartUrlaubstage). Von Hand geändert: Erzeugt wurde hier 0.
            // Bewusst als feste Zahl und ohne HasDefaultValue im Modell: Sonst würde EF Core beim Anlegen
            // eine eingegebene 0 als "nicht gesetzt" ansehen und still durch 30 ersetzen.
            migrationBuilder.AddColumn<int>(
                name: "Urlaubstage",
                table: "Mitarbeiter",
                type: "INTEGER",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 1,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 2,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 3,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 4,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 5,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 6,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 7,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 8,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 9,
                column: "Urlaubstage",
                value: 30);

            migrationBuilder.UpdateData(
                table: "Mitarbeiter",
                keyColumn: "Id",
                keyValue: 10,
                column: "Urlaubstage",
                value: 30);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Urlaubstage",
                table: "Mitarbeiter");
        }
    }
}
