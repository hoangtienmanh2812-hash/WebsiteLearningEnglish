using EnglishLearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishLearning.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261212165200_AddEightToWordleWords")]
public partial class AddEightToWordleWords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF OBJECT_ID(N'[dbo].[WordleWords]', N'U') IS NULL
            BEGIN
                THROW 51000, 'The WordleWords table must exist before applying this migration.', 1;
            END;

            IF NOT EXISTS
            (
                SELECT 1
                FROM [dbo].[WordleWords]
                WHERE [Word] = 'EIGHT'
            )
            BEGIN
                INSERT INTO [dbo].[WordleWords] ([Word], [Meaning], [IsActive], [IsAnswer])
                VALUES ('EIGHT', N'số tám; tám', 1, 0);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
