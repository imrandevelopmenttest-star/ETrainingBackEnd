using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionTrainingIdAndSourceQuestionId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SourceQuestionId",
                table: "Questions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TrainingId",
                table: "Questions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_SourceQuestionId",
                table: "Questions",
                column: "SourceQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_TrainingId",
                table: "Questions",
                column: "TrainingId");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Questions_SourceQuestionId",
                table: "Questions",
                column: "SourceQuestionId",
                principalTable: "Questions",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Trainings_TrainingId",
                table: "Questions",
                column: "TrainingId",
                principalTable: "Trainings",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Questions_SourceQuestionId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Trainings_TrainingId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_SourceQuestionId",
                table: "Questions");

            migrationBuilder.DropIndex(
                name: "IX_Questions_TrainingId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "SourceQuestionId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "TrainingId",
                table: "Questions");
        }
    }
}
