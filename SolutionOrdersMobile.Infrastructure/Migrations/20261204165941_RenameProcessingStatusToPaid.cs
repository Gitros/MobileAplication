using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SolutionOrdersMobile.Infrastructure.Migrations
{
    /// <summary>
    /// Status jest zapisywany jako tekst, więc schemat się nie zmienia: przepisujemy tylko dane
    /// po zamianie statusu Processing na Paid w enumie OrderStatus.
    /// </summary>
    public partial class RenameProcessingStatusToPaid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE "Orders" SET "Status" = 'Paid' WHERE "Status" = 'Processing';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE "Orders" SET "Status" = 'Processing' WHERE "Status" = 'Paid';""");
        }
    }
}
