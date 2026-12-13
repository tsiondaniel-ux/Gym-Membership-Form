using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymMembership.Data.Migrations
{
    /// <inheritdoc />
    public partial class MemberCodeComputedAndAdminIsActiveDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Members_MemberCode",
                table: "Members");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "Admins",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: true);

            migrationBuilder.AlterColumn<string>(
                name: "MemberCode",
                table: "Members",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                computedColumnSql: "'MEM-' + CAST([Id] + 100 AS nvarchar(16))",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.CreateIndex(
                name: "IX_Members_MemberCode",
                table: "Members",
                column: "MemberCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Members_MemberCode",
                table: "Members");

            // Hand-edited: SQL Server cannot turn a computed column back into a regular one in
            // place, and adding a NOT NULL column fails on a non-empty table. Re-create it as
            // nullable, copy the codes back in, then make it NOT NULL.
            migrationBuilder.DropColumn(
                name: "MemberCode",
                table: "Members");

            migrationBuilder.AddColumn<string>(
                name: "MemberCode",
                table: "Members",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [Members] SET [MemberCode] = 'MEM-' + CAST([Id] + 100 AS nvarchar(16));");

            migrationBuilder.AlterColumn<string>(
                name: "MemberCode",
                table: "Members",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "Admins",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.CreateIndex(
                name: "IX_Members_MemberCode",
                table: "Members",
                column: "MemberCode");
        }
    }
}
