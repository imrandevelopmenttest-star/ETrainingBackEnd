using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionMandatoryAndScoringFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserTrainings_UserFolders_UserFolderId",
                table: "UserTrainings");

            migrationBuilder.AddColumn<bool>(
                name: "IsMandatory",
                table: "Questions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsScoring",
                table: "Questions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_UserTrainings_UserFolders_UserFolderId",
                table: "UserTrainings",
                column: "UserFolderId",
                principalTable: "UserFolders",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserTrainings_UserFolders_UserFolderId",
                table: "UserTrainings");

            migrationBuilder.DropColumn(
                name: "IsMandatory",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "IsScoring",
                table: "Questions");

            migrationBuilder.AddForeignKey(
                name: "FK_UserTrainings_UserFolders_UserFolderId",
                table: "UserTrainings",
                column: "UserFolderId",
                principalTable: "UserFolders",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
