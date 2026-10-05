using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SourceGrader.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGrading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GradedAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TotalPointsReceived = table.Column<int>(type: "integer", nullable: false),
                    SubmissionId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradedAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GradedAssignments_Submissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "Submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GradedCriterias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PointsReceived = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: true),
                    RubricCriteriaId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradedCriterias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GradedCriterias_RubricCriterias_RubricCriteriaId",
                        column: x => x.RubricCriteriaId,
                        principalTable: "RubricCriterias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GradedAssignmentCriterias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GradedCriteriaId = table.Column<int>(type: "integer", nullable: false),
                    GradedAssignmentId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradedAssignmentCriterias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GradedAssignmentCriterias_GradedAssignments_GradedAssignmen~",
                        column: x => x.GradedAssignmentId,
                        principalTable: "GradedAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GradedAssignmentCriterias_GradedCriterias_GradedCriteriaId",
                        column: x => x.GradedCriteriaId,
                        principalTable: "GradedCriterias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GradedAssignmentCriterias_GradedAssignmentId",
                table: "GradedAssignmentCriterias",
                column: "GradedAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_GradedAssignmentCriterias_GradedCriteriaId",
                table: "GradedAssignmentCriterias",
                column: "GradedCriteriaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GradedAssignmentCriterias_GradedCriteriaId_GradedAssignment~",
                table: "GradedAssignmentCriterias",
                columns: new[] { "GradedCriteriaId", "GradedAssignmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GradedAssignments_SubmissionId",
                table: "GradedAssignments",
                column: "SubmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GradedCriterias_RubricCriteriaId",
                table: "GradedCriterias",
                column: "RubricCriteriaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GradedAssignmentCriterias");

            migrationBuilder.DropTable(
                name: "GradedAssignments");

            migrationBuilder.DropTable(
                name: "GradedCriterias");
        }
    }
}
