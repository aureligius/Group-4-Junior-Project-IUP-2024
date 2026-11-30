using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarbonKickers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileBaselineAndStandardizedSavings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DefaultBaselineTransportModeId",
                table: "Users",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "StandardizedCo2SavedKg",
                table: "TripLogs",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.CreateIndex(
                name: "IX_Users_DefaultBaselineTransportModeId",
                table: "Users",
                column: "DefaultBaselineTransportModeId");

            migrationBuilder.CreateIndex(
                name: "IX_Leagues_TierName_StartDate_EndDate",
                table: "Leagues",
                columns: new[] { "TierName", "StartDate", "EndDate" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_TransportModes_DefaultBaselineTransportModeId",
                table: "Users",
                column: "DefaultBaselineTransportModeId",
                principalTable: "TransportModes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                """
                UPDATE "Users"
                SET "DefaultBaselineTransportModeId" = (
                    SELECT "Id"
                    FROM "TransportModes"
                    WHERE LOWER("ModeName") = 'car' AND "IsActive" = TRUE
                    LIMIT 1
                )
                WHERE "DefaultBaselineTransportModeId" IS NULL;

                UPDATE "TripLogs"
                SET "StandardizedCo2SavedKg" = GREATEST(
                    0.0,
                    ("DistanceKm" * COALESCE(
                        (
                            SELECT "EmissionFactorPerKm"
                            FROM "TransportModes"
                            WHERE LOWER("ModeName") = 'car' AND "IsActive" = TRUE
                            LIMIT 1
                        ),
                        (
                            SELECT MAX("EmissionFactorPerKm")
                            FROM "TransportModes"
                            WHERE "IsActive" = TRUE
                        ),
                        0.0
                    )) - "Co2EmittedKg"
                );
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_TransportModes_DefaultBaselineTransportModeId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_DefaultBaselineTransportModeId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Leagues_TierName_StartDate_EndDate",
                table: "Leagues");

            migrationBuilder.DropColumn(
                name: "DefaultBaselineTransportModeId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "StandardizedCo2SavedKg",
                table: "TripLogs");
        }
    }
}
