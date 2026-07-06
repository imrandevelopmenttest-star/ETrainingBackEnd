using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELearning.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationIdToTrainingAndQuestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Trainings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                table: "Questions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Trainings_OrganizationId",
                table: "Trainings",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_OrganizationId",
                table: "Questions",
                column: "OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Organizations_OrganizationId",
                table: "Questions",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Trainings_Organizations_OrganizationId",
                table: "Trainings",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Organizations_OrganizationId",
                table: "Questions");

            migrationBuilder.DropForeignKey(
                name: "FK_Trainings_Organizations_OrganizationId",
                table: "Trainings");

            migrationBuilder.DropIndex(
                name: "IX_Trainings_OrganizationId",
                table: "Trainings");

            migrationBuilder.DropIndex(
                name: "IX_Questions_OrganizationId",
                table: "Questions");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Trainings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Questions");
        }
    }
}
