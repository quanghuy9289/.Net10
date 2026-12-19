using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniCrm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerProcs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE dbo.usp_SearchCustomers @keyword NVARCHAR(100)
                AS
                BEGIN
                    SELECT * FROM Customers                 -- all columns, can use FromSql in DbContext
                    WHERE Name LIKE '%' + @keyword + '%';
                END
            ");

            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE dbo.usp_CustomersPerMonth
                AS
                BEGIN
                    SELECT YEAR(CreatedAt) AS Year, MONTH(CreatedAt) AS Month, COUNT(*) AS Total
                    FROM Customers
                    GROUP BY YEAR(CreatedAt), MONTH(CreatedAt);
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_SearchCustomers");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.usp_CustomersPerMonth");
        }
    }
}
