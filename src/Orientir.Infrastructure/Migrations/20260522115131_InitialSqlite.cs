using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Orientir.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialSqlite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "scales",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    is_system = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_scales", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    full_name = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    login = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    password_hash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    psychologist_visible_password = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "psychologist_student_bookmarks",
                columns: table => new
                {
                    psychologist_user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    student_user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    is_favorite = table.Column<bool>(type: "INTEGER", nullable: false),
                    note = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_psychologist_student_bookmarks", x => new { x.psychologist_user_id, x.student_user_id });
                    table.ForeignKey(
                        name: "fk_psychologist_student_bookmarks_users_psychologist_user_id",
                        column: x => x.psychologist_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_psychologist_student_bookmarks_users_student_user_id",
                        column: x => x.student_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "students",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    gender = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    birth_date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    enrollment_year = table.Column<int>(type: "INTEGER", nullable: false),
                    class_letter = table.Column<char>(type: "TEXT", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_students", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_students_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tests",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    access_code = table.Column<string>(type: "TEXT", maxLength: 6, nullable: false),
                    owner_id = table.Column<int>(type: "INTEGER", nullable: false),
                    description = table.Column<string>(type: "TEXT", nullable: true),
                    mode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    time_per_question = table.Column<int>(type: "INTEGER", nullable: true),
                    min_age = table.Column<int>(type: "INTEGER", nullable: false),
                    max_age = table.Column<int>(type: "INTEGER", nullable: false),
                    gender = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tests", x => x.id);
                    table.ForeignKey(
                        name: "fk_tests_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "questions",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    test_id = table.Column<int>(type: "INTEGER", nullable: false),
                    number = table.Column<int>(type: "INTEGER", nullable: false),
                    text = table.Column<string>(type: "TEXT", nullable: false),
                    direction = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_questions", x => x.id);
                    table.ForeignKey(
                        name: "fk_questions_tests_test_id",
                        column: x => x.test_id,
                        principalTable: "tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "test_keys",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    test_id = table.Column<int>(type: "INTEGER", nullable: false),
                    check_number = table.Column<int>(type: "INTEGER", nullable: false),
                    check_name = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    show_in_result = table.Column<bool>(type: "INTEGER", nullable: false),
                    check_type = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    parameter = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    score_low = table.Column<decimal>(type: "TEXT", precision: 10, scale: 4, nullable: true),
                    score_high = table.Column<decimal>(type: "TEXT", precision: 10, scale: 4, nullable: true),
                    gender = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    min_age = table.Column<int>(type: "INTEGER", nullable: false),
                    max_age = table.Column<int>(type: "INTEGER", nullable: false),
                    interpretation = table.Column<string>(type: "TEXT", nullable: false),
                    priority = table.Column<int>(type: "INTEGER", nullable: false),
                    color = table.Column<string>(type: "TEXT", maxLength: 7, nullable: true),
                    risk = table.Column<decimal>(type: "TEXT", precision: 10, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_test_keys", x => x.id);
                    table.ForeignKey(
                        name: "fk_test_keys_tests_test_id",
                        column: x => x.test_id,
                        principalTable: "tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "test_sessions",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    test_id = table.Column<int>(type: "INTEGER", nullable: false),
                    student_id = table.Column<int>(type: "INTEGER", nullable: false),
                    started_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    finished_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    is_checked = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_test_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_test_sessions_tests_test_id",
                        column: x => x.test_id,
                        principalTable: "tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_test_sessions_users_student_id",
                        column: x => x.student_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "answer_options",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    question_id = table.Column<int>(type: "INTEGER", nullable: false),
                    scale_id = table.Column<int>(type: "INTEGER", nullable: false),
                    text = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    score = table.Column<decimal>(type: "TEXT", precision: 10, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_answer_options", x => x.id);
                    table.ForeignKey(
                        name: "fk_answer_options_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_answer_options_scales_scale_id",
                        column: x => x.scale_id,
                        principalTable: "scales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "question_scales",
                columns: table => new
                {
                    question_id = table.Column<int>(type: "INTEGER", nullable: false),
                    scale_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_question_scales", x => new { x.question_id, x.scale_id });
                    table.ForeignKey(
                        name: "fk_question_scales_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_question_scales_scales_scale_id",
                        column: x => x.scale_id,
                        principalTable: "scales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "scale_scores",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    session_id = table.Column<int>(type: "INTEGER", nullable: false),
                    scale_id = table.Column<int>(type: "INTEGER", nullable: false),
                    score = table.Column<decimal>(type: "TEXT", precision: 10, scale: 4, nullable: false),
                    risk_score = table.Column<decimal>(type: "TEXT", precision: 10, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_scale_scores", x => x.id);
                    table.ForeignKey(
                        name: "fk_scale_scores_scales_scale_id",
                        column: x => x.scale_id,
                        principalTable: "scales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_scale_scores_test_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "test_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_answers",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    session_id = table.Column<int>(type: "INTEGER", nullable: false),
                    question_id = table.Column<int>(type: "INTEGER", nullable: false),
                    answer_option_id = table.Column<int>(type: "INTEGER", nullable: false),
                    answered_in_sec = table.Column<decimal>(type: "TEXT", precision: 8, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_session_answers", x => x.id);
                    table.ForeignKey(
                        name: "fk_session_answers_answer_options_answer_option_id",
                        column: x => x.answer_option_id,
                        principalTable: "answer_options",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_session_answers_questions_question_id",
                        column: x => x.question_id,
                        principalTable: "questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_session_answers_test_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "test_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "scales",
                columns: new[] { "id", "code", "is_system", "name" },
                values: new object[,]
                {
                    { 1, "ОСН", true, "Основная" },
                    { 2, "ВРЕМЯ_Б", true, "Слишком быстро" },
                    { 3, "ВРЕМЯ_Д", true, "Слишком долго" },
                    { 4, "РИСК", true, "Суммарный риск" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_answer_options_question_id",
                table: "answer_options",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_answer_options_scale_id",
                table: "answer_options",
                column: "scale_id");

            migrationBuilder.CreateIndex(
                name: "ix_psychologist_student_bookmarks_student_user_id",
                table: "psychologist_student_bookmarks",
                column: "student_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_question_scales_scale_id",
                table: "question_scales",
                column: "scale_id");

            migrationBuilder.CreateIndex(
                name: "ix_questions_test_id_number",
                table: "questions",
                columns: new[] { "test_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_scale_scores_scale_id",
                table: "scale_scores",
                column: "scale_id");

            migrationBuilder.CreateIndex(
                name: "ix_scale_scores_session_id",
                table: "scale_scores",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ix_scales_code",
                table: "scales",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_session_answers_answer_option_id",
                table: "session_answers",
                column: "answer_option_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_answers_question_id",
                table: "session_answers",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_answers_session_id_question_id",
                table: "session_answers",
                columns: new[] { "session_id", "question_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_students_birth_date_enrollment_year_class_letter",
                table: "students",
                columns: new[] { "birth_date", "enrollment_year", "class_letter" });

            migrationBuilder.CreateIndex(
                name: "ix_test_keys_test_id_check_number",
                table: "test_keys",
                columns: new[] { "test_id", "check_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_test_sessions_student_id",
                table: "test_sessions",
                column: "student_id");

            migrationBuilder.CreateIndex(
                name: "ix_test_sessions_test_id",
                table: "test_sessions",
                column: "test_id");

            migrationBuilder.CreateIndex(
                name: "ix_tests_access_code",
                table: "tests",
                column: "access_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tests_name",
                table: "tests",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tests_owner_id",
                table: "tests",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_login",
                table: "users",
                column: "login",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "psychologist_student_bookmarks");

            migrationBuilder.DropTable(
                name: "question_scales");

            migrationBuilder.DropTable(
                name: "scale_scores");

            migrationBuilder.DropTable(
                name: "session_answers");

            migrationBuilder.DropTable(
                name: "students");

            migrationBuilder.DropTable(
                name: "test_keys");

            migrationBuilder.DropTable(
                name: "answer_options");

            migrationBuilder.DropTable(
                name: "test_sessions");

            migrationBuilder.DropTable(
                name: "questions");

            migrationBuilder.DropTable(
                name: "scales");

            migrationBuilder.DropTable(
                name: "tests");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
