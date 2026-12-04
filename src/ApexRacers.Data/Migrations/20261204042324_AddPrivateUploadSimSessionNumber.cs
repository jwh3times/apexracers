using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ApexRacers.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPrivateUploadSimSessionNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PrivateUploadSessions_Provenance_UserId_CustomerId_CarId_Tr~",
                schema: "iracing",
                table: "PrivateUploadSessions");

            migrationBuilder.AddColumn<int>(
                name: "SimSessionNumber",
                schema: "iracing",
                table: "PrivateUploadSessions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrivateUploadSessions_Provenance_UserId_CustomerId_CarId_Tr~",
                schema: "iracing",
                table: "PrivateUploadSessions",
                columns: new[] { "Provenance", "UserId", "CustomerId", "CarId", "TrackId", "RecordedAt", "SimSessionNumber" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.Sql(PrivateUploadDatabaseFences.SimSessionNumberImmutableSql);
        }

        /// <inheritdoc />
        /// <remarks>Once one recording is stored as several Sim Session records, the older per-recording
        /// unique index cannot be restored without discarding private laps.</remarks>
        protected override void Down(MigrationBuilder migrationBuilder) =>
            throw new NotSupportedException("Per-Sim-Session private uploads are forward-only; recover with current migrations.");
    }
}
