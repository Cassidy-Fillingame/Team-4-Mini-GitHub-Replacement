using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniGitHub.Data.Migrations
{
    /// <inheritdoc />
    public partial class LatestSubmissionConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM "Submissions" AS submission
                USING (
                    SELECT "SubmissionId",
                           ROW_NUMBER() OVER (
                               PARTITION BY "StudentId", "AssignmentId"
                               ORDER BY "SubmittedAt" DESC, "SubmissionId" DESC
                           ) AS row_number
                    FROM "Submissions"
                ) AS duplicates
                WHERE submission."SubmissionId" = duplicates."SubmissionId"
                  AND duplicates.row_number > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_StudentId_AssignmentId",
                table: "Submissions",
                columns: new[] { "StudentId", "AssignmentId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Submissions_StudentId_AssignmentId",
                table: "Submissions");
        }
    }
}
