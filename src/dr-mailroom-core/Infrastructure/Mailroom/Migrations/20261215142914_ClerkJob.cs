using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dr_mailroom_core.Infrastructure.Mailroom.Migrations;

/// <inheritdoc />
public partial class ClerkJob : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ClerkJob",
            table: "Filter",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ClerkJob",
            table: "ExtractedAttachment",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ClerkNotifiedAtUtc",
            table: "ExtractedAttachment",
            type: "datetime2",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExtractedAttachment_ClerkPending",
            table: "ExtractedAttachment",
            columns: new[] { "ClerkJob", "Id" },
            filter: "[ClerkJob] IS NOT NULL AND [ClerkNotifiedAtUtc] IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ExtractedAttachment_ClerkPending",
            table: "ExtractedAttachment");

        migrationBuilder.DropColumn(
            name: "ClerkJob",
            table: "Filter");

        migrationBuilder.DropColumn(
            name: "ClerkJob",
            table: "ExtractedAttachment");

        migrationBuilder.DropColumn(
            name: "ClerkNotifiedAtUtc",
            table: "ExtractedAttachment");
    }
}
