using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarbonKickers.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTripXpAndChallengeXp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "XpEarned",
                table: "TripLogs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ChallengerXp",
                table: "Challenges",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OpponentXp",
                table: "Challenges",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                WITH std AS (
                    SELECT COALESCE(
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
                    ) AS factor
                )
                UPDATE "TripLogs" AS t
                SET "XpEarned" = CASE
                    WHEN std.factor <= 0 OR tm."EmissionFactorPerKm" >= std.factor OR t."DistanceKm" <= 0 THEN 0
                    ELSE FLOOR(
                        (
                            CASE
                                WHEN t."DistanceKm" <= 10.0 THEN t."DistanceKm"
                                ELSE 10.0 + SQRT(t."DistanceKm" - 10.0)
                            END
                        )
                        * (std.factor - tm."EmissionFactorPerKm")
                        * 10.0
                        * ((std.factor - tm."EmissionFactorPerKm") / std.factor)
                    )::integer
                END
                FROM "TransportModes" AS tm, std
                WHERE t."TransportModeId" = tm."Id";

                UPDATE "Challenges" AS c
                SET
                    "ChallengerXp" = COALESCE((
                        SELECT SUM(t."XpEarned")
                        FROM "TripLogs" AS t
                        WHERE t."UserId" = c."ChallengerId"
                          AND t."LoggedAt" >= c."StartDate"
                          AND t."LoggedAt" < c."EndDate"
                    ), 0),
                    "OpponentXp" = COALESCE((
                        SELECT SUM(t."XpEarned")
                        FROM "TripLogs" AS t
                        WHERE t."UserId" = c."OpponentId"
                          AND t."LoggedAt" >= c."StartDate"
                          AND t."LoggedAt" < c."EndDate"
                    ), 0);
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "XpEarned",
                table: "TripLogs");

            migrationBuilder.DropColumn(
                name: "ChallengerXp",
                table: "Challenges");

            migrationBuilder.DropColumn(
                name: "OpponentXp",
                table: "Challenges");
        }
    }
}
