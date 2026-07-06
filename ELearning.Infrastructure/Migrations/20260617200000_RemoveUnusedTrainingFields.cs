using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUnusedTrainingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScoreType",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "RunningTime",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "HasValidDuration",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "UpdateProfile",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "ExcludeFromTMatrix",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "IsTemplate",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "Visibility",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "PassStateText",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "FailStateText",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "ValidDurationMonths",
                table: "Trainings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScoreType",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Percentage");

            migrationBuilder.AddColumn<string>(
                name: "RunningTime",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasValidDuration",
                table: "Trainings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "UpdateProfile",
                table: "Trainings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ExcludeFromTMatrix",
                table: "Trainings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsTemplate",
                table: "Trainings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Visibility",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Public");

            migrationBuilder.AddColumn<string>(
                name: "PassStateText",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FailStateText",
                table: "Trainings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ValidDurationMonths",
                table: "Trainings",
                type: "int",
                nullable: true);
        }
    }
}
