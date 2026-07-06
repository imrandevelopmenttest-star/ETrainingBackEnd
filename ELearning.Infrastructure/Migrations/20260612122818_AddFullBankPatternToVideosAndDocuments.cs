using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFullBankPatternToVideosAndDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "Videos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceVideoId",
                table: "Videos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TrainingId",
                table: "Videos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceDocumentId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TrainingId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Videos_SectionId",
                table: "Videos",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_SourceVideoId",
                table: "Videos",
                column: "SourceVideoId");

            migrationBuilder.CreateIndex(
                name: "IX_Videos_TrainingId",
                table: "Videos",
                column: "TrainingId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SectionId",
                table: "Documents",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_SourceDocumentId",
                table: "Documents",
                column: "SourceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_TrainingId",
                table: "Documents",
                column: "TrainingId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Documents_SourceDocumentId",
                table: "Documents",
                column: "SourceDocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Sections_SectionId",
                table: "Documents",
                column: "SectionId",
                principalTable: "Sections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Trainings_TrainingId",
                table: "Documents",
                column: "TrainingId",
                principalTable: "Trainings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_Sections_SectionId",
                table: "Videos",
                column: "SectionId",
                principalTable: "Sections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_Trainings_TrainingId",
                table: "Videos",
                column: "TrainingId",
                principalTable: "Trainings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Videos_Videos_SourceVideoId",
                table: "Videos",
                column: "SourceVideoId",
                principalTable: "Videos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Documents_SourceDocumentId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Sections_SectionId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Trainings_TrainingId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Videos_Sections_SectionId",
                table: "Videos");

            migrationBuilder.DropForeignKey(
                name: "FK_Videos_Trainings_TrainingId",
                table: "Videos");

            migrationBuilder.DropForeignKey(
                name: "FK_Videos_Videos_SourceVideoId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_SectionId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_SourceVideoId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Videos_TrainingId",
                table: "Videos");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SectionId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_SourceDocumentId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_TrainingId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "SourceVideoId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "TrainingId",
                table: "Videos");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SourceDocumentId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "TrainingId",
                table: "Documents");
        }
    }
}
