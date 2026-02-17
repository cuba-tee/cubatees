using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CubaTee.API.Migrations
{
    /// <inheritdoc />
    public partial class AddVariantImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageName",
                table: "MerchandiseVariants",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "MerchandiseVariants",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RegularImageUrl",
                table: "MerchandiseItems",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageName",
                table: "MerchandiseVariants");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "MerchandiseVariants");

            migrationBuilder.AlterColumn<string>(
                name: "RegularImageUrl",
                table: "MerchandiseItems",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
