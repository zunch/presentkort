using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Presentkort.Listings.Migrations
{
    /// <inheritdoc />
    public partial class AddMerchantsAndListings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "listings_merchant",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AddedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_listings_merchant", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "listings_listing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false),
                    MerchantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Balance = table.Column<int>(type: "integer", nullable: false),
                    Price = table.Column<int>(type: "integer", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "date", nullable: false),
                    EncryptedCode = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CodeHmac = table.Column<byte[]>(type: "bytea", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_listings_listing", x => x.Id);
                    table.ForeignKey(
                        name: "FK_listings_listing_listings_merchant_MerchantId",
                        column: x => x.MerchantId,
                        principalTable: "listings_merchant",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_listings_listing_code_hmac_blocking",
                table: "listings_listing",
                column: "CodeHmac",
                unique: true,
                filter: "\"Status\" IN ('Active', 'Reserved', 'Sold')");

            migrationBuilder.CreateIndex(
                name: "IX_listings_listing_MerchantId",
                table: "listings_listing",
                column: "MerchantId");

            migrationBuilder.CreateIndex(
                name: "IX_listings_listing_SellerId",
                table: "listings_listing",
                column: "SellerId");

            migrationBuilder.CreateIndex(
                name: "IX_listings_listing_Status_CreatedAt",
                table: "listings_listing",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_listings_merchant_NormalizedName",
                table: "listings_merchant",
                column: "NormalizedName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "listings_listing");

            migrationBuilder.DropTable(
                name: "listings_merchant");
        }
    }
}
