using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LastLink.Receivables.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RenameActorToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ActorType",
                table: "advance_histories",
                newName: "UserType");

            migrationBuilder.RenameColumn(
                name: "ActorId",
                table: "advance_histories",
                newName: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "UserType",
                table: "advance_histories",
                newName: "ActorType");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "advance_histories",
                newName: "ActorId");
        }
    }
}
