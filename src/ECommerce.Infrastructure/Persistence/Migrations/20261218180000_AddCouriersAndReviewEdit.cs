using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ECommerceDbContext))]
[Migration("20261218180000_AddCouriersAndReviewEdit")]
public partial class AddCouriersAndReviewEdit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(name: "is_active", table: "users", type: "boolean", nullable: false, defaultValue: true);
        migrationBuilder.AddColumn<DateTime>(name: "updated_at", table: "reviews", type: "timestamp with time zone", nullable: true);
        migrationBuilder.AddColumn<Guid>(name: "courier_id", table: "orders", type: "uuid", nullable: true);
        migrationBuilder.AddColumn<string>(name: "delivery_note", table: "orders", type: "character varying(1000)", maxLength: 1000, nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "shipped_at", table: "orders", type: "timestamp with time zone", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "delivered_at", table: "orders", type: "timestamp with time zone", nullable: true);
        migrationBuilder.AddColumn<string>(name: "shipping_name", table: "orders", type: "character varying(150)", maxLength: 150, nullable: true);
        migrationBuilder.AddColumn<string>(name: "shipping_phone", table: "orders", type: "character varying(20)", maxLength: 20, nullable: true);
        migrationBuilder.CreateIndex(name: "ix_orders_courier_id", table: "orders", column: "courier_id");
        migrationBuilder.AddForeignKey(name: "fk_orders_users_courier_id", table: "orders", column: "courier_id", principalTable: "users", principalColumn: "id", onDelete: ReferentialAction.SetNull);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "fk_orders_users_courier_id", table: "orders");
        migrationBuilder.DropIndex(name: "ix_orders_courier_id", table: "orders");
        migrationBuilder.DropColumn(name: "is_active", table: "users");
        migrationBuilder.DropColumn(name: "updated_at", table: "reviews");
        migrationBuilder.DropColumn(name: "courier_id", table: "orders");
        migrationBuilder.DropColumn(name: "delivery_note", table: "orders");
        migrationBuilder.DropColumn(name: "shipped_at", table: "orders");
        migrationBuilder.DropColumn(name: "delivered_at", table: "orders");
        migrationBuilder.DropColumn(name: "shipping_name", table: "orders");
        migrationBuilder.DropColumn(name: "shipping_phone", table: "orders");
    }
}
