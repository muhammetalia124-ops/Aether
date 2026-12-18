using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ECommerceDbContext))]
[Migration("20261218170000_AddImagesCouponsAndPayment")]
public partial class AddImagesCouponsAndPayment : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(name: "url", table: "product_images", type: "text", nullable: false, oldClrType: typeof(string), oldType: "character varying(1000)", oldMaxLength: 1000);
        migrationBuilder.AlterColumn<string>(name: "image_url", table: "banners", type: "text", nullable: false, oldClrType: typeof(string), oldType: "character varying(1000)", oldMaxLength: 1000);
        migrationBuilder.AlterColumn<string>(name: "image_url", table: "order_items", type: "text", nullable: true, oldClrType: typeof(string), oldType: "character varying(1000)", oldMaxLength: 1000, oldNullable: true);
        migrationBuilder.AddColumn<Guid>(name: "category_id", table: "coupons", type: "uuid", nullable: true);
        migrationBuilder.AddColumn<string>(name: "image_url", table: "categories", type: "text", nullable: true);
        migrationBuilder.AddColumn<string>(name: "payment_provider", table: "orders", type: "character varying(40)", maxLength: 40, nullable: true);
        migrationBuilder.AddColumn<string>(name: "payment_reference", table: "orders", type: "character varying(200)", maxLength: 200, nullable: true);
        migrationBuilder.CreateIndex(name: "ix_coupons_category_id", table: "coupons", column: "category_id");
        migrationBuilder.AddForeignKey(name: "fk_coupons_categories_category_id", table: "coupons", column: "category_id", principalTable: "categories", principalColumn: "id", onDelete: ReferentialAction.SetNull);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "fk_coupons_categories_category_id", table: "coupons");
        migrationBuilder.DropIndex(name: "ix_coupons_category_id", table: "coupons");
        migrationBuilder.DropColumn(name: "category_id", table: "coupons");
        migrationBuilder.DropColumn(name: "image_url", table: "categories");
        migrationBuilder.DropColumn(name: "payment_provider", table: "orders");
        migrationBuilder.DropColumn(name: "payment_reference", table: "orders");
        migrationBuilder.AlterColumn<string>(name: "url", table: "product_images", type: "character varying(1000)", maxLength: 1000, nullable: false, oldClrType: typeof(string), oldType: "text");
        migrationBuilder.AlterColumn<string>(name: "image_url", table: "banners", type: "character varying(1000)", maxLength: 1000, nullable: false, oldClrType: typeof(string), oldType: "text");
        migrationBuilder.AlterColumn<string>(name: "image_url", table: "order_items", type: "character varying(1000)", maxLength: 1000, nullable: true, oldClrType: typeof(string), oldType: "text", oldNullable: true);
    }
}
