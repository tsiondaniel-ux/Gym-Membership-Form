using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymMembership.Data.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeMemberPhoneUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Members_Phone",
                table: "Members");

            // Hand-added: bring existing rows into the format PhoneNumber.Normalize produces
            // (whitespace and - . ( ) removed) so the unique index compares like with like.
            migrationBuilder.Sql(@"
UPDATE [Members]
SET [Phone] = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(
    [Phone], N' ', N''), NCHAR(9), N''), NCHAR(10), N''), NCHAR(13), N''), NCHAR(160), N''),
    N'-', N''), N'.', N''), N'(', N''), N')', N'');");

            // Hand-added: refuse to continue if normalizing produced duplicates. Members are
            // never merged or deleted automatically; resolve them by hand, then re-run.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [Members] GROUP BY [Phone] HAVING COUNT(*) > 1)
    THROW 50001, N'Cannot add unique index IX_Members_Phone: several members share a phone number. Find them with: SELECT [Phone], COUNT(*) FROM [Members] GROUP BY [Phone] HAVING COUNT(*) > 1', 1;");

            migrationBuilder.CreateIndex(
                name: "IX_Members_Phone",
                table: "Members",
                column: "Phone",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Phone numbers stay normalized: the original formatting is not recoverable.
            migrationBuilder.DropIndex(
                name: "IX_Members_Phone",
                table: "Members");

            migrationBuilder.CreateIndex(
                name: "IX_Members_Phone",
                table: "Members",
                column: "Phone");
        }
    }
}
