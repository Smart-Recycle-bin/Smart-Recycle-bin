using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartBin.Migrations
{
    /// <inheritdoc />
    public partial class notification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApplicationUserId",
                table: "NOTIFICATION",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "USER_DEVICE_TOKEN",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    DeviceToken = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    DeviceTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DeviceType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER_DEVICE_TOKEN", x => x.Id);
                    table.ForeignKey(
                        name: "FK_USER_DEVICE_TOKEN_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NOTIFICATION_ApplicationUserId",
                table: "NOTIFICATION",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_USER_DEVICE_TOKEN_DeviceTokenHash",
                table: "USER_DEVICE_TOKEN",
                column: "DeviceTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_USER_DEVICE_TOKEN_UserId",
                table: "USER_DEVICE_TOKEN",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_NOTIFICATION_AspNetUsers_ApplicationUserId",
                table: "NOTIFICATION",
                column: "ApplicationUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NOTIFICATION_AspNetUsers_ApplicationUserId",
                table: "NOTIFICATION");

            migrationBuilder.DropTable(
                name: "USER_DEVICE_TOKEN");

            migrationBuilder.DropIndex(
                name: "IX_NOTIFICATION_ApplicationUserId",
                table: "NOTIFICATION");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "NOTIFICATION");
        }
    }
}
