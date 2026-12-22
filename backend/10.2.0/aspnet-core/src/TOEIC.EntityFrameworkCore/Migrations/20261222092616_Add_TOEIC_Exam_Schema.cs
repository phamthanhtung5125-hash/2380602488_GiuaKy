using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TOEIC.Migrations
{
    /// <inheritdoc />
    public partial class Add_TOEIC_Exam_Schema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TOEICExams",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    TotalQuestions = table.Column<int>(type: "int", nullable: false),
                    MaxScore = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SourceFileName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierUserId = table.Column<long>(type: "bigint", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeleterUserId = table.Column<long>(type: "bigint", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICExams", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TOEICExamParts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    PartNumber = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Directions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICExamParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICExamParts_TOEICExams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "TOEICExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TOEICPublishedExamVersions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICPublishedExamVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICPublishedExamVersions_TOEICExams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "TOEICExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TOEICPassageGroups",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamPartId = table.Column<long>(type: "bigint", nullable: false),
                    GroupOrder = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ContentText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImageUrlsJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICPassageGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICPassageGroups_TOEICExamParts_ExamPartId",
                        column: x => x.ExamPartId,
                        principalTable: "TOEICExamParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TOEICExamAttempts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    PublishedExamVersionId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TimeSpentSeconds = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: false),
                    WrongCount = table.Column<int>(type: "int", nullable: false),
                    SkippedCount = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICExamAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICExamAttempts_AbpUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AbpUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TOEICExamAttempts_TOEICExams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "TOEICExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TOEICExamAttempts_TOEICPublishedExamVersions_PublishedExamVersionId",
                        column: x => x.PublishedExamVersionId,
                        principalTable: "TOEICPublishedExamVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TOEICQuestions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    ExamPartId = table.Column<long>(type: "bigint", nullable: false),
                    PassageGroupId = table.Column<long>(type: "bigint", nullable: true),
                    QuestionNumber = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CorrectOptionKey = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    Hint = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AllowShuffleQuestion = table.Column<bool>(type: "bit", nullable: false),
                    AllowShuffleAnswer = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICQuestions_TOEICExamParts_ExamPartId",
                        column: x => x.ExamPartId,
                        principalTable: "TOEICExamParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TOEICQuestions_TOEICExams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "TOEICExams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TOEICQuestions_TOEICPassageGroups_PassageGroupId",
                        column: x => x.PassageGroupId,
                        principalTable: "TOEICPassageGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TOEICPublishedQuestionOrders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PublishedExamVersionId = table.Column<long>(type: "bigint", nullable: false),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    DisplayQuestionNumber = table.Column<int>(type: "int", nullable: false),
                    OptionOrderJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICPublishedQuestionOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICPublishedQuestionOrders_TOEICPublishedExamVersions_PublishedExamVersionId",
                        column: x => x.PublishedExamVersionId,
                        principalTable: "TOEICPublishedExamVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TOEICPublishedQuestionOrders_TOEICQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "TOEICQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TOEICQuestionOptions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    OptionKey = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICQuestionOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICQuestionOptions_TOEICQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "TOEICQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TOEICAttemptAnswers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamAttemptId = table.Column<long>(type: "bigint", nullable: false),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    SelectedOptionId = table.Column<long>(type: "bigint", nullable: true),
                    SelectedDisplayKey = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TOEICAttemptAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TOEICAttemptAnswers_TOEICExamAttempts_ExamAttemptId",
                        column: x => x.ExamAttemptId,
                        principalTable: "TOEICExamAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TOEICAttemptAnswers_TOEICQuestionOptions_SelectedOptionId",
                        column: x => x.SelectedOptionId,
                        principalTable: "TOEICQuestionOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TOEICAttemptAnswers_TOEICQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "TOEICQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TOEICAttemptAnswers_ExamAttemptId_QuestionId",
                table: "TOEICAttemptAnswers",
                columns: new[] { "ExamAttemptId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TOEICAttemptAnswers_QuestionId_IsCorrect",
                table: "TOEICAttemptAnswers",
                columns: new[] { "QuestionId", "IsCorrect" });

            migrationBuilder.CreateIndex(
                name: "IX_TOEICAttemptAnswers_SelectedOptionId",
                table: "TOEICAttemptAnswers",
                column: "SelectedOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_TOEICExamAttempts_ExamId_Status",
                table: "TOEICExamAttempts",
                columns: new[] { "ExamId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_TOEICExamAttempts_PublishedExamVersionId",
                table: "TOEICExamAttempts",
                column: "PublishedExamVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_TOEICExamAttempts_UserId_ExamId",
                table: "TOEICExamAttempts",
                columns: new[] { "UserId", "ExamId" });

            migrationBuilder.CreateIndex(
                name: "IX_TOEICExamParts_ExamId_PartNumber",
                table: "TOEICExamParts",
                columns: new[] { "ExamId", "PartNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TOEICExams_Status",
                table: "TOEICExams",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TOEICPassageGroups_ExamPartId_GroupOrder",
                table: "TOEICPassageGroups",
                columns: new[] { "ExamPartId", "GroupOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_TOEICPublishedExamVersions_ExamId_IsActive",
                table: "TOEICPublishedExamVersions",
                columns: new[] { "ExamId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_TOEICPublishedQuestionOrders_PublishedExamVersionId_DisplayOrder",
                table: "TOEICPublishedQuestionOrders",
                columns: new[] { "PublishedExamVersionId", "DisplayOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TOEICPublishedQuestionOrders_QuestionId",
                table: "TOEICPublishedQuestionOrders",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_TOEICQuestionOptions_QuestionId_OptionKey",
                table: "TOEICQuestionOptions",
                columns: new[] { "QuestionId", "OptionKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TOEICQuestions_ExamId_QuestionNumber",
                table: "TOEICQuestions",
                columns: new[] { "ExamId", "QuestionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TOEICQuestions_ExamPartId",
                table: "TOEICQuestions",
                column: "ExamPartId");

            migrationBuilder.CreateIndex(
                name: "IX_TOEICQuestions_PassageGroupId",
                table: "TOEICQuestions",
                column: "PassageGroupId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TOEICAttemptAnswers");

            migrationBuilder.DropTable(
                name: "TOEICPublishedQuestionOrders");

            migrationBuilder.DropTable(
                name: "TOEICExamAttempts");

            migrationBuilder.DropTable(
                name: "TOEICQuestionOptions");

            migrationBuilder.DropTable(
                name: "TOEICPublishedExamVersions");

            migrationBuilder.DropTable(
                name: "TOEICQuestions");

            migrationBuilder.DropTable(
                name: "TOEICPassageGroups");

            migrationBuilder.DropTable(
                name: "TOEICExamParts");

            migrationBuilder.DropTable(
                name: "TOEICExams");
        }
    }
}
