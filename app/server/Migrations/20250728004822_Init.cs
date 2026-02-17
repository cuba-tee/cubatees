using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CubaTee.API.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MerchandiseItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    PriceInCents = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    ThumbnailUrl = table.Column<string>(type: "text", nullable: true),
                    RegularImageUrl = table.Column<string>(type: "text", nullable: true),
                    LargeImageUrl = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MerchandiseItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MerchandiseColors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Color = table.Column<string>(type: "text", nullable: false),
                    MerchandiseItemId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MerchandiseColors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MerchandiseColors_MerchandiseItems_MerchandiseItemId",
                        column: x => x.MerchandiseItemId,
                        principalTable: "MerchandiseItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MerchandiseImages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Url = table.Column<string>(type: "text", nullable: false),
                    MerchandiseItemId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MerchandiseImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MerchandiseImages_MerchandiseItems_MerchandiseItemId",
                        column: x => x.MerchandiseItemId,
                        principalTable: "MerchandiseItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MerchandiseSizes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Size = table.Column<string>(type: "text", nullable: false),
                    MerchandiseItemId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MerchandiseSizes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MerchandiseSizes_MerchandiseItems_MerchandiseItemId",
                        column: x => x.MerchandiseItemId,
                        principalTable: "MerchandiseItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MerchandiseVariants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Sku = table.Column<string>(type: "text", nullable: false),
                    Size = table.Column<int>(type: "integer", nullable: false),
                    Color = table.Column<int>(type: "integer", nullable: false),
                    MerchandiseItemId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MerchandiseVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MerchandiseVariants_MerchandiseItems_MerchandiseItemId",
                        column: x => x.MerchandiseItemId,
                        principalTable: "MerchandiseItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MerchandiseColors_MerchandiseItemId",
                table: "MerchandiseColors",
                column: "MerchandiseItemId");

            migrationBuilder.CreateIndex(
                name: "IX_MerchandiseImages_MerchandiseItemId",
                table: "MerchandiseImages",
                column: "MerchandiseItemId");

            migrationBuilder.CreateIndex(
                name: "IX_MerchandiseSizes_MerchandiseItemId",
                table: "MerchandiseSizes",
                column: "MerchandiseItemId");

            migrationBuilder.CreateIndex(
                name: "IX_MerchandiseVariants_MerchandiseItemId",
                table: "MerchandiseVariants",
                column: "MerchandiseItemId");

            migrationBuilder.CreateIndex(
                name: "IX_MerchandiseVariants_Sku",
                table: "MerchandiseVariants",
                column: "Sku",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MerchandiseColors");

            migrationBuilder.DropTable(
                name: "MerchandiseImages");

            migrationBuilder.DropTable(
                name: "MerchandiseSizes");

            migrationBuilder.DropTable(
                name: "MerchandiseVariants");

            migrationBuilder.DropTable(
                name: "MerchandiseItems");
        }
    }
}
