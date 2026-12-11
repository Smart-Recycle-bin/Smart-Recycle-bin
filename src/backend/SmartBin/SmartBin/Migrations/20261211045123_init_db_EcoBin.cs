using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmartBin.Migrations
{
    /// <inheritdoc />
    public partial class init_db_EcoBin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ProfilePhoto = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AccountStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "active"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WarningCount = table.Column<int>(type: "int", nullable: false),
                    LastActiveAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    District = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    DeactivatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivatedByAdminId = table.Column<int>(type: "int", nullable: true),
                    SuspendedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SuspensionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SuspendedByAdminId = table.Column<int>(type: "int", nullable: true),
                    UnsuspendedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UnsuspensionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UnsuspendedByAdminId = table.Column<int>(type: "int", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BADGE_DEFINITION",
                columns: table => new
                {
                    BadgeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RequiredPoints = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "trophy"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BADGE_DEFINITION", x => x.BadgeId);
                });

            migrationBuilder.CreateTable(
                name: "REWARD_CATEGORY",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REWARD_CATEGORY", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "WASTE_TYPE",
                columns: table => new
                {
                    WasteTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    BasePoints = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WASTE_TYPE", x => x.WasteTypeId);
                    table.CheckConstraint("CK_WASTE_TYPE_BasePoints_NonNegative", "[BasePoints] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AUDIT_LOG",
                columns: table => new
                {
                    AuditId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdminId = table.Column<int>(type: "int", nullable: false),
                    AdminName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ResourceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ResourceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Justification = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AUDIT_LOG", x => x.AuditId);
                    table.ForeignKey(
                        name: "FK_AUDIT_LOG_AspNetUsers_AdminId",
                        column: x => x.AdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AUTH_OTP",
                columns: table => new
                {
                    OtpId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OtpHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FailedAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ConsumedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InvalidatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AUTH_OTP", x => x.OtpId);
                    table.ForeignKey(
                        name: "FK_AUTH_OTP_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NOTIFICATION",
                columns: table => new
                {
                    NotificationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "info"),
                    TargetType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false, defaultValue: "ADMIN_BROADCAST"),
                    ResourceType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ResourceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApplicationUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NOTIFICATION", x => x.NotificationId);
                    table.ForeignKey(
                        name: "FK_NOTIFICATION_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "REFRESH_TOKEN",
                columns: table => new
                {
                    RefreshTokenId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FamilyId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenId = table.Column<int>(type: "int", nullable: true),
                    CreatedByIp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REFRESH_TOKEN", x => x.RefreshTokenId);
                    table.ForeignKey(
                        name: "FK_REFRESH_TOKEN_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_REFRESH_TOKEN_REFRESH_TOKEN_ReplacedByTokenId",
                        column: x => x.ReplacedByTokenId,
                        principalTable: "REFRESH_TOKEN",
                        principalColumn: "RefreshTokenId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SMART_BIN",
                columns: table => new
                {
                    BinId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Area = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    QRCode = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(10,7)", nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(10,7)", nullable: true),
                    District = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FillLevel = table.Column<decimal>(type: "decimal(5,2)", nullable: false, defaultValue: 0m),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "AVAILABLE"),
                    CapacityThreshold = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    CollectorId = table.Column<int>(type: "int", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastHeartbeatAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SMART_BIN", x => x.BinId);
                    table.CheckConstraint("CK_SMART_BIN_FillLevel_Range", "[FillLevel] >= 0 AND [FillLevel] <= 100");
                    table.ForeignKey(
                        name: "FK_SMART_BIN_AspNetUsers_CollectorId",
                        column: x => x.CollectorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "SUPPORT_TICKET",
                columns: table => new
                {
                    SupportTicketId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TicketCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SessionId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "open"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SUPPORT_TICKET", x => x.SupportTicketId);
                    table.ForeignKey(
                        name: "FK_SUPPORT_TICKET_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateTable(
                name: "WALLET",
                columns: table => new
                {
                    WalletId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AvailablePoints = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LifetimeEarnedPoints = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WALLET", x => x.WalletId);
                    table.CheckConstraint("CK_WALLET_AvailablePoints_NonNegative", "[AvailablePoints] >= 0");
                    table.CheckConstraint("CK_WALLET_LifetimeEarnedPoints_NonNegative", "[LifetimeEarnedPoints] >= 0");
                    table.ForeignKey(
                        name: "FK_WALLET_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "REWARD",
                columns: table => new
                {
                    RewardId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    PointsCost = table.Column<int>(type: "int", nullable: false),
                    StockQuantity = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ImageUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VoucherCodeType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValidUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REWARD", x => x.RewardId);
                    table.CheckConstraint("CK_REWARD_PointsCost_Positive", "[PointsCost] > 0");
                    table.CheckConstraint("CK_REWARD_StockQuantity_NonNegative", "[StockQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_REWARD_REWARD_CATEGORY_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "REWARD_CATEGORY",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NOTIFICATION_RECIPIENT",
                columns: table => new
                {
                    NotificationId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NOTIFICATION_RECIPIENT", x => new { x.NotificationId, x.UserId });
                    table.ForeignKey(
                        name: "FK_NOTIFICATION_RECIPIENT_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NOTIFICATION_RECIPIENT_NOTIFICATION_NotificationId",
                        column: x => x.NotificationId,
                        principalTable: "NOTIFICATION",
                        principalColumn: "NotificationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DISPOSAL_SESSION",
                columns: table => new
                {
                    SessionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "active"),
                    TotalPoints = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    BinId = table.Column<int>(type: "int", nullable: false),
                    WindowExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PointsStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "pending")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DISPOSAL_SESSION", x => x.SessionId);
                    table.ForeignKey(
                        name: "FK_DISPOSAL_SESSION_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DISPOSAL_SESSION_SMART_BIN_BinId",
                        column: x => x.BinId,
                        principalTable: "SMART_BIN",
                        principalColumn: "BinId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SERVICE_RECORD",
                columns: table => new
                {
                    ServiceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BinId = table.Column<int>(type: "int", nullable: false),
                    CollectorId = table.Column<int>(type: "int", nullable: false),
                    ServicedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PreviousFillLevel = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SERVICE_RECORD", x => x.ServiceId);
                    table.ForeignKey(
                        name: "FK_SERVICE_RECORD_AspNetUsers_CollectorId",
                        column: x => x.CollectorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICE_RECORD_SMART_BIN_BinId",
                        column: x => x.BinId,
                        principalTable: "SMART_BIN",
                        principalColumn: "BinId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VOUCHER",
                columns: table => new
                {
                    VoucherId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RedemptionId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RewardId = table.Column<int>(type: "int", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RedeemedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "unused"),
                    PointsSpent = table.Column<int>(type: "int", nullable: false),
                    ValueEgpAtRedemption = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VOUCHER", x => x.VoucherId);
                    table.ForeignKey(
                        name: "FK_VOUCHER_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VOUCHER_REWARD_RewardId",
                        column: x => x.RewardId,
                        principalTable: "REWARD",
                        principalColumn: "RewardId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DISPOSAL_ITEM",
                columns: table => new
                {
                    ItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    WasteTypeId = table.Column<int>(type: "int", nullable: false),
                    Image = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EstimatedPoints = table.Column<int>(type: "int", nullable: false),
                    AIConfidence = table.Column<decimal>(type: "decimal(5,4)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DISPOSAL_ITEM", x => x.ItemId);
                    table.ForeignKey(
                        name: "FK_DISPOSAL_ITEM_DISPOSAL_SESSION_SessionId",
                        column: x => x.SessionId,
                        principalTable: "DISPOSAL_SESSION",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DISPOSAL_ITEM_WASTE_TYPE_WasteTypeId",
                        column: x => x.WasteTypeId,
                        principalTable: "WASTE_TYPE",
                        principalColumn: "WasteTypeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DISPOSAL_SURVEY",
                columns: table => new
                {
                    SurveyId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    TotalCalculatedPoints = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "waiting"),
                    Outcome = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DISPOSAL_SURVEY", x => x.SurveyId);
                    table.ForeignKey(
                        name: "FK_DISPOSAL_SURVEY_DISPOSAL_SESSION_SessionId",
                        column: x => x.SessionId,
                        principalTable: "DISPOSAL_SESSION",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LEDGER_TRANSACTION",
                columns: table => new
                {
                    TransactionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WalletId = table.Column<int>(type: "int", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: true),
                    VoucherId = table.Column<int>(type: "int", nullable: true),
                    TransactionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PointsDelta = table.Column<int>(type: "int", nullable: false),
                    RunningBalance = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedByAdminId = table.Column<int>(type: "int", nullable: true),
                    ReasonCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReasonNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LEDGER_TRANSACTION", x => x.TransactionId);
                    table.ForeignKey(
                        name: "FK_LEDGER_TRANSACTION_AspNetUsers_CreatedByAdminId",
                        column: x => x.CreatedByAdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LEDGER_TRANSACTION_DISPOSAL_SESSION_SessionId",
                        column: x => x.SessionId,
                        principalTable: "DISPOSAL_SESSION",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LEDGER_TRANSACTION_WALLET_WalletId",
                        column: x => x.WalletId,
                        principalTable: "WALLET",
                        principalColumn: "WalletId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "INSPECTION_REPORT",
                columns: table => new
                {
                    ReportId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    SurveyId = table.Column<int>(type: "int", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    BinId = table.Column<int>(type: "int", nullable: false),
                    PredictedWasteTypeId = table.Column<int>(type: "int", nullable: false),
                    UserSelectedWasteTypeId = table.Column<int>(type: "int", nullable: false),
                    PredictedConfidence = table.Column<decimal>(type: "decimal(5,4)", nullable: true),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AiRating = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "pending"),
                    ReviewDecision = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ConfirmedWasteTypeId = table.Column<int>(type: "int", nullable: true),
                    AdminJustification = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReviewedByAdminId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RetrainingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "not_sent"),
                    RetrainingRequestedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RetrainingRequestedByAdminId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INSPECTION_REPORT", x => x.ReportId);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_DISPOSAL_ITEM_ItemId",
                        column: x => x.ItemId,
                        principalTable: "DISPOSAL_ITEM",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_DISPOSAL_SESSION_SessionId",
                        column: x => x.SessionId,
                        principalTable: "DISPOSAL_SESSION",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_DISPOSAL_SURVEY_SurveyId",
                        column: x => x.SurveyId,
                        principalTable: "DISPOSAL_SURVEY",
                        principalColumn: "SurveyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_SMART_BIN_BinId",
                        column: x => x.BinId,
                        principalTable: "SMART_BIN",
                        principalColumn: "BinId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_WASTE_TYPE_ConfirmedWasteTypeId",
                        column: x => x.ConfirmedWasteTypeId,
                        principalTable: "WASTE_TYPE",
                        principalColumn: "WasteTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_WASTE_TYPE_PredictedWasteTypeId",
                        column: x => x.PredictedWasteTypeId,
                        principalTable: "WASTE_TYPE",
                        principalColumn: "WasteTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INSPECTION_REPORT_WASTE_TYPE_UserSelectedWasteTypeId",
                        column: x => x.UserSelectedWasteTypeId,
                        principalTable: "WASTE_TYPE",
                        principalColumn: "WasteTypeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SURVEY_RESPONSE",
                columns: table => new
                {
                    ResponseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SurveyId = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    UserSelectedTypeId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SURVEY_RESPONSE", x => x.ResponseId);
                    table.ForeignKey(
                        name: "FK_SURVEY_RESPONSE_DISPOSAL_ITEM_ItemId",
                        column: x => x.ItemId,
                        principalTable: "DISPOSAL_ITEM",
                        principalColumn: "ItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SURVEY_RESPONSE_DISPOSAL_SURVEY_SurveyId",
                        column: x => x.SurveyId,
                        principalTable: "DISPOSAL_SURVEY",
                        principalColumn: "SurveyId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SURVEY_RESPONSE_WASTE_TYPE_UserSelectedTypeId",
                        column: x => x.UserSelectedTypeId,
                        principalTable: "WASTE_TYPE",
                        principalColumn: "WasteTypeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LEDGER_ADJUSTMENT_IDEMPOTENCY",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RequestHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AdminUserId = table.Column<int>(type: "int", nullable: false),
                    TransactionId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LEDGER_ADJUSTMENT_IDEMPOTENCY", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LEDGER_ADJUSTMENT_IDEMPOTENCY_AspNetUsers_AdminUserId",
                        column: x => x.AdminUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LEDGER_ADJUSTMENT_IDEMPOTENCY_LEDGER_TRANSACTION_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "LEDGER_TRANSACTION",
                        principalColumn: "TransactionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "BADGE_DEFINITION",
                columns: new[] { "BadgeId", "Description", "DisplayOrder", "Icon", "IsActive", "Name", "RequiredPoints" },
                values: new object[,]
                {
                    { 1, "500 pts · First 500 lifetime points", 1, "trophy", true, "Seedling", 500 },
                    { 2, "2,000 pts · Reach 2,000 lifetime points", 2, "trophy", true, "Green Starter", 2000 },
                    { 3, "5,000 pts · Reach 5,000 lifetime points", 3, "shield", true, "Eco Warrior", 5000 },
                    { 4, "10,000 pts · Reach 10,000 lifetime points", 4, "trophy", true, "Nile Guardian", 10000 },
                    { 5, "25,000 pts · Reach 25,000 lifetime points", 5, "sparkles", true, "Planet Hero", 25000 }
                });

            migrationBuilder.InsertData(
                table: "WASTE_TYPE",
                columns: new[] { "WasteTypeId", "BasePoints", "Description", "Name" },
                values: new object[,]
                {
                    { 1, 15, "Plastic bottles and containers", "PLASTIC" },
                    { 2, 20, "Aluminum cans and metals", "METAL" },
                    { 3, 10, "Paper and cardboard", "PAPER" },
                    { 4, 5, "Organic waste", "ORGANIC" },
                    { 5, 1, "General non-recyclable trash", "TRASH" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_UserId",
                table: "AspNetUserRoles",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_District",
                table: "AspNetUsers",
                column: "District");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_LOG_ActionType_CreatedAt",
                table: "AUDIT_LOG",
                columns: new[] { "ActionType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_LOG_AdminId_CreatedAt",
                table: "AUDIT_LOG",
                columns: new[] { "AdminId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_LOG_CreatedAt",
                table: "AUDIT_LOG",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_LOG_ResourceId",
                table: "AUDIT_LOG",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_LOG_ResourceType_ResourceId",
                table: "AUDIT_LOG",
                columns: new[] { "ResourceType", "ResourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_AUTH_OTP_ExpiresAt",
                table: "AUTH_OTP",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AUTH_OTP_UserId_Purpose_CreatedAt",
                table: "AUTH_OTP",
                columns: new[] { "UserId", "Purpose", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BADGE_DEFINITION_Name",
                table: "BADGE_DEFINITION",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_ITEM_SessionId",
                table: "DISPOSAL_ITEM",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_ITEM_WasteTypeId",
                table: "DISPOSAL_ITEM",
                column: "WasteTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_SESSION_BinId_Status",
                table: "DISPOSAL_SESSION",
                columns: new[] { "BinId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_SESSION_Status_WindowExpiresAt",
                table: "DISPOSAL_SESSION",
                columns: new[] { "Status", "WindowExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_SESSION_UserId_StartTime",
                table: "DISPOSAL_SESSION",
                columns: new[] { "UserId", "StartTime" });

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_SURVEY_SessionId",
                table: "DISPOSAL_SURVEY",
                column: "SessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DISPOSAL_SURVEY_Status",
                table: "DISPOSAL_SURVEY",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_BinId",
                table: "INSPECTION_REPORT",
                column: "BinId");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_ConfirmedWasteTypeId",
                table: "INSPECTION_REPORT",
                column: "ConfirmedWasteTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_ItemId",
                table: "INSPECTION_REPORT",
                column: "ItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_PredictedWasteTypeId",
                table: "INSPECTION_REPORT",
                column: "PredictedWasteTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_SessionId",
                table: "INSPECTION_REPORT",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_Status_CreatedAt",
                table: "INSPECTION_REPORT",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_SurveyId",
                table: "INSPECTION_REPORT",
                column: "SurveyId");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_UserId",
                table: "INSPECTION_REPORT",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_INSPECTION_REPORT_UserSelectedWasteTypeId",
                table: "INSPECTION_REPORT",
                column: "UserSelectedWasteTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_ADJUSTMENT_IDEMPOTENCY_AdminUserId",
                table: "LEDGER_ADJUSTMENT_IDEMPOTENCY",
                column: "AdminUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_ADJUSTMENT_IDEMPOTENCY_IdempotencyKey",
                table: "LEDGER_ADJUSTMENT_IDEMPOTENCY",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_ADJUSTMENT_IDEMPOTENCY_TransactionId",
                table: "LEDGER_ADJUSTMENT_IDEMPOTENCY",
                column: "TransactionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_TRANSACTION_CreatedByAdminId",
                table: "LEDGER_TRANSACTION",
                column: "CreatedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_TRANSACTION_SessionId",
                table: "LEDGER_TRANSACTION",
                column: "SessionId",
                unique: true,
                filter: "[SessionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_TRANSACTION_VoucherId",
                table: "LEDGER_TRANSACTION",
                column: "VoucherId",
                unique: true,
                filter: "[VoucherId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LEDGER_TRANSACTION_WalletId_CreatedAt_TransactionId",
                table: "LEDGER_TRANSACTION",
                columns: new[] { "WalletId", "CreatedAt", "TransactionId" });

            migrationBuilder.CreateIndex(
                name: "IX_NOTIFICATION_ApplicationUserId",
                table: "NOTIFICATION",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_NOTIFICATION_RECIPIENT_UserId",
                table: "NOTIFICATION_RECIPIENT",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_REFRESH_TOKEN_ReplacedByTokenId",
                table: "REFRESH_TOKEN",
                column: "ReplacedByTokenId",
                unique: true,
                filter: "[ReplacedByTokenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_REFRESH_TOKEN_TokenHash",
                table: "REFRESH_TOKEN",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_REFRESH_TOKEN_UserId",
                table: "REFRESH_TOKEN",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_REWARD_CategoryId",
                table: "REWARD",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_REWARD_CATEGORY_Name",
                table: "REWARD_CATEGORY",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_RECORD_BinId",
                table: "SERVICE_RECORD",
                column: "BinId");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICE_RECORD_CollectorId",
                table: "SERVICE_RECORD",
                column: "CollectorId");

            migrationBuilder.CreateIndex(
                name: "IX_SMART_BIN_CollectorId",
                table: "SMART_BIN",
                column: "CollectorId");

            migrationBuilder.CreateIndex(
                name: "IX_SMART_BIN_District",
                table: "SMART_BIN",
                column: "District");

            migrationBuilder.CreateIndex(
                name: "IX_SMART_BIN_QRCode",
                table: "SMART_BIN",
                column: "QRCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SMART_BIN_SerialNumber",
                table: "SMART_BIN",
                column: "SerialNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SMART_BIN_Status",
                table: "SMART_BIN",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SUPPORT_TICKET_TicketCode",
                table: "SUPPORT_TICKET",
                column: "TicketCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SUPPORT_TICKET_UserId_CreatedAt",
                table: "SUPPORT_TICKET",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SURVEY_RESPONSE_ItemId",
                table: "SURVEY_RESPONSE",
                column: "ItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SURVEY_RESPONSE_SurveyId",
                table: "SURVEY_RESPONSE",
                column: "SurveyId");

            migrationBuilder.CreateIndex(
                name: "IX_SURVEY_RESPONSE_UserSelectedTypeId",
                table: "SURVEY_RESPONSE",
                column: "UserSelectedTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_USER_DEVICE_TOKEN_DeviceTokenHash",
                table: "USER_DEVICE_TOKEN",
                column: "DeviceTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_USER_DEVICE_TOKEN_UserId",
                table: "USER_DEVICE_TOKEN",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_VOUCHER_Code",
                table: "VOUCHER",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VOUCHER_RedemptionId",
                table: "VOUCHER",
                column: "RedemptionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VOUCHER_RewardId",
                table: "VOUCHER",
                column: "RewardId");

            migrationBuilder.CreateIndex(
                name: "IX_VOUCHER_UserId_RedeemedAt",
                table: "VOUCHER",
                columns: new[] { "UserId", "RedeemedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WALLET_UserId",
                table: "WALLET",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WASTE_TYPE_Name",
                table: "WASTE_TYPE",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AUDIT_LOG");

            migrationBuilder.DropTable(
                name: "AUTH_OTP");

            migrationBuilder.DropTable(
                name: "BADGE_DEFINITION");

            migrationBuilder.DropTable(
                name: "INSPECTION_REPORT");

            migrationBuilder.DropTable(
                name: "LEDGER_ADJUSTMENT_IDEMPOTENCY");

            migrationBuilder.DropTable(
                name: "NOTIFICATION_RECIPIENT");

            migrationBuilder.DropTable(
                name: "REFRESH_TOKEN");

            migrationBuilder.DropTable(
                name: "SERVICE_RECORD");

            migrationBuilder.DropTable(
                name: "SUPPORT_TICKET");

            migrationBuilder.DropTable(
                name: "SURVEY_RESPONSE");

            migrationBuilder.DropTable(
                name: "USER_DEVICE_TOKEN");

            migrationBuilder.DropTable(
                name: "VOUCHER");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "LEDGER_TRANSACTION");

            migrationBuilder.DropTable(
                name: "NOTIFICATION");

            migrationBuilder.DropTable(
                name: "DISPOSAL_ITEM");

            migrationBuilder.DropTable(
                name: "DISPOSAL_SURVEY");

            migrationBuilder.DropTable(
                name: "REWARD");

            migrationBuilder.DropTable(
                name: "WALLET");

            migrationBuilder.DropTable(
                name: "WASTE_TYPE");

            migrationBuilder.DropTable(
                name: "DISPOSAL_SESSION");

            migrationBuilder.DropTable(
                name: "REWARD_CATEGORY");

            migrationBuilder.DropTable(
                name: "SMART_BIN");

            migrationBuilder.DropTable(
                name: "AspNetUsers");
        }
    }
}
