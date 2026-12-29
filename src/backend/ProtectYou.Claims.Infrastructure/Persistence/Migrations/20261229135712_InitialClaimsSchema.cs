using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProtectYou.Claims.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialClaimsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Claimants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 320, nullable: true),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Claimants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Policies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PolicyReference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Policies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Claims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClaimReference = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Summary = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    ReportedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    AssignedAdjuster = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ClaimantId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PolicyId = table.Column<Guid>(type: "TEXT", nullable: true),
                    OutstandingLiabilityAmount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                    OutstandingLiabilityCurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Claims_Claimants_ClaimantId",
                        column: x => x.ClaimantId,
                        principalTable: "Claimants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Claims_Policies_PolicyId",
                        column: x => x.PolicyId,
                        principalTable: "Policies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClaimActivities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClaimId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Summary = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    ActorDisplayName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    OccurredAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaimActivities_Claims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "Claims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaimDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClaimId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OriginalFilename = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    SizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    StorageKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimDocuments", x => x.Id);
                    table.CheckConstraint("CK_ClaimDocuments_Size", "SizeBytes >= 0 AND SizeBytes <= 10485760");
                    table.ForeignKey(
                        name: "FK_ClaimDocuments_Claims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "Claims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaimNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClaimId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Body = table.Column<string>(type: "TEXT", maxLength: 8000, nullable: false),
                    AuthorDisplayName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaimNotes_Claims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "Claims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Fictional local demo records. No real claimant information is stored here.
            var reportedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero).UtcDateTime.Ticks;
            migrationBuilder.InsertData("Claimants", new[] { "Id", "FullName", "Email", "Phone" }, new object[,]
            {
                { new Guid("10000000-0000-0000-0000-000000000001"), "Avery Morgan", "avery@example.test", "555-0101" },
                { new Guid("10000000-0000-0000-0000-000000000002"), "Jordan Lee", "jordan@example.test", "555-0102" },
                { new Guid("10000000-0000-0000-0000-000000000003"), "Riley Patel", "riley@example.test", "555-0103" },
                { new Guid("10000000-0000-0000-0000-000000000004"), "Casey Reed", "casey@example.test", "555-0104" }
            });
            migrationBuilder.InsertData("Policies", new[] { "Id", "PolicyReference" }, new object[,]
            {
                { new Guid("20000000-0000-0000-0000-000000000001"), "POL-DEMO-1001" },
                { new Guid("20000000-0000-0000-0000-000000000002"), "POL-DEMO-1002" },
                { new Guid("20000000-0000-0000-0000-000000000003"), "POL-DEMO-1003" },
                { new Guid("20000000-0000-0000-0000-000000000004"), "POL-DEMO-1004" }
            });
            migrationBuilder.InsertData("Claims",
                new[] { "Id", "ClaimReference", "Type", "Status", "Summary", "ReportedAt", "AssignedAdjuster", "ClaimantId", "PolicyId", "OutstandingLiabilityAmount", "OutstandingLiabilityCurrencyCode", "Version" },
                new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), "CLM-DEMO-2401", "Motor", "Open", "Rear-end collision at a city intersection.", reportedAt, "adjuster.alex", new Guid("10000000-0000-0000-0000-000000000001"), new Guid("20000000-0000-0000-0000-000000000001"), 8500m, "USD", 0 },
                    { new Guid("30000000-0000-0000-0000-000000000002"), "CLM-DEMO-2402", "Property", "InReview", "Water damage reported after a kitchen supply line leak.", reportedAt - TimeSpan.FromDays(2).Ticks, "adjuster.sam", new Guid("10000000-0000-0000-0000-000000000002"), new Guid("20000000-0000-0000-0000-000000000002"), 14500m, "USD", 1 },
                    { new Guid("30000000-0000-0000-0000-000000000003"), "CLM-DEMO-2403", "Motor", "Closed", "Parked vehicle sustained storm-related body damage.", reportedAt - TimeSpan.FromDays(5).Ticks, "adjuster.taylor", new Guid("10000000-0000-0000-0000-000000000003"), new Guid("20000000-0000-0000-0000-000000000003"), 185000m, "INR", 2 },
                    { new Guid("30000000-0000-0000-0000-000000000004"), "CLM-DEMO-2404", "Property", "InReview", "Temporary accommodation requested after a small fire.", reportedAt - TimeSpan.FromDays(8).Ticks, "adjuster.alex", new Guid("10000000-0000-0000-0000-000000000004"), new Guid("20000000-0000-0000-0000-000000000004"), 12000m, "EUR", 1 }
                });
            migrationBuilder.InsertData("ClaimActivities", new[] { "Id", "ClaimId", "Type", "Summary", "ActorDisplayName", "OccurredAt" }, new object[,]
            {
                { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("30000000-0000-0000-0000-000000000001"), "StatusChanged", "Demo claim opened in Open status.", "adjuster.alex", reportedAt },
                { new Guid("40000000-0000-0000-0000-000000000002"), new Guid("30000000-0000-0000-0000-000000000002"), "StatusChanged", "Demo claim opened in InReview status.", "adjuster.sam", reportedAt },
                { new Guid("40000000-0000-0000-0000-000000000003"), new Guid("30000000-0000-0000-0000-000000000003"), "StatusChanged", "Demo claim opened in Closed status.", "adjuster.taylor", reportedAt },
                { new Guid("40000000-0000-0000-0000-000000000004"), new Guid("30000000-0000-0000-0000-000000000004"), "StatusChanged", "Demo claim opened in InReview status.", "adjuster.alex", reportedAt }
            });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimActivities_ClaimId_OccurredAt",
                table: "ClaimActivities",
                columns: new[] { "ClaimId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimDocuments_ClaimId",
                table: "ClaimDocuments",
                column: "ClaimId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimDocuments_StorageKey",
                table: "ClaimDocuments",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClaimNotes_ClaimId_CreatedAt",
                table: "ClaimNotes",
                columns: new[] { "ClaimId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Claims_ClaimantId",
                table: "Claims",
                column: "ClaimantId");

            migrationBuilder.CreateIndex(
                name: "IX_Claims_ClaimReference",
                table: "Claims",
                column: "ClaimReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Claims_PolicyId",
                table: "Claims",
                column: "PolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_Policies_PolicyReference",
                table: "Policies",
                column: "PolicyReference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClaimActivities");

            migrationBuilder.DropTable(
                name: "ClaimDocuments");

            migrationBuilder.DropTable(
                name: "ClaimNotes");

            migrationBuilder.DropTable(
                name: "Claims");

            migrationBuilder.DropTable(
                name: "Claimants");

            migrationBuilder.DropTable(
                name: "Policies");
        }
    }
}
