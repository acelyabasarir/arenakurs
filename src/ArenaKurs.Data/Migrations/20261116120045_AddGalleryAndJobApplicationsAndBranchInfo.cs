using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArenaKurs.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGalleryAndJobApplicationsAndBranchInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Branch",
                table: "ExamSchedules",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "Her İki Şube");

            migrationBuilder.AddColumn<string>(
                name: "ExamTime",
                table: "ExamSchedules",
                type: "TEXT",
                maxLength: 30,
                nullable: false,
                defaultValue: "10:00");

            migrationBuilder.CreateTable(
                name: "GalleryPhotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ImageUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Branch = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    DisplayOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    IsFeatured = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GalleryPhotos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    PhoneNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Position = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    PreferredBranch = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ExperienceYears = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    EducationLevel = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    GraduationSchool = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CvFilePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CoverLetter = table.Column<string>(type: "TEXT", nullable: true),
                    KvkkConsent = table.Column<bool>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false, defaultValue: "Yeni"),
                    AdminNotes = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobApplications", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GalleryPhotos");

            migrationBuilder.DropTable(
                name: "JobApplications");

            migrationBuilder.DropColumn(
                name: "Branch",
                table: "ExamSchedules");

            migrationBuilder.DropColumn(
                name: "ExamTime",
                table: "ExamSchedules");
        }
    }
}
