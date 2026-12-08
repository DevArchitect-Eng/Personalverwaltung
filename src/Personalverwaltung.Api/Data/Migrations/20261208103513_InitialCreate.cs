using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Personalverwaltung.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Abteilung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Abteilung", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mitarbeiter",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Vorname = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Nachname = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Position = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Eintrittsdatum = table.Column<string>(type: "TEXT", nullable: false),
                    AbteilungId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mitarbeiter", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Mitarbeiter_Abteilung_AbteilungId",
                        column: x => x.AbteilungId,
                        principalTable: "Abteilung",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Urlaubsantrag",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MitarbeiterId = table.Column<int>(type: "INTEGER", nullable: false),
                    Startdatum = table.Column<string>(type: "TEXT", nullable: false),
                    Enddatum = table.Column<string>(type: "TEXT", nullable: false),
                    Kommentar = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    ErstelltAm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urlaubsantrag", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Urlaubsantrag_Mitarbeiter_MitarbeiterId",
                        column: x => x.MitarbeiterId,
                        principalTable: "Mitarbeiter",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Abteilung",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Vertrieb" },
                    { 2, "Personal" },
                    { 3, "IT" }
                });

            migrationBuilder.InsertData(
                table: "Mitarbeiter",
                columns: new[] { "Id", "AbteilungId", "Eintrittsdatum", "Email", "Nachname", "Position", "Vorname" },
                values: new object[,]
                {
                    { 1, 1, "01-04-2018", "anna.schmidt@firma.de", "Schmidt", "Vertriebsleiterin", "Anna" },
                    { 2, 1, "15-09-2020", "thomas.mueller@firma.de", "Müller", "Außendienst", "Thomas" },
                    { 3, 1, "10-01-2022", "laura.becker@firma.de", "Becker", "Innendienst", "Laura" },
                    { 4, 1, "01-08-2025", "jonas.wagner@firma.de", "Wagner", null, "Jonas" },
                    { 5, 2, "01-03-2015", "sabine.fischer@firma.de", "Fischer", "Personalleiterin", "Sabine" },
                    { 6, 2, "01-06-2019", "michael.weber@firma.de", "Weber", "Sachbearbeiter", "Michael" },
                    { 7, 2, "15-02-2023", "julia.hoffmann@firma.de", "Hoffmann", "Sachbearbeiterin", "Julia" },
                    { 8, 3, "01-10-2017", "daniel.schulz@firma.de", "Schulz", "IT-Leiter", "Daniel" },
                    { 9, 3, "03-05-2021", "lena.koch@firma.de", "Koch", "Softwareentwicklerin", "Lena" },
                    { 10, 3, "04-11-2024", "felix.richter@firma.de", "Richter", "Systemadministrator", "Felix" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Abteilung_Name",
                table: "Abteilung",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mitarbeiter_AbteilungId",
                table: "Mitarbeiter",
                column: "AbteilungId");

            migrationBuilder.CreateIndex(
                name: "IX_Mitarbeiter_Email",
                table: "Mitarbeiter",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Urlaubsantrag_MitarbeiterId",
                table: "Urlaubsantrag",
                column: "MitarbeiterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Urlaubsantrag");

            migrationBuilder.DropTable(
                name: "Mitarbeiter");

            migrationBuilder.DropTable(
                name: "Abteilung");
        }
    }
}
