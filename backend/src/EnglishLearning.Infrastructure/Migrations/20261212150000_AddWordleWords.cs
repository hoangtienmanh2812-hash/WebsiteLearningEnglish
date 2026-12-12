using EnglishLearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishLearning.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261212150000_AddWordleWords")]
public partial class AddWordleWords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF OBJECT_ID(N'[dbo].[WordleWords]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[WordleWords]
                (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [Word] varchar(5) NOT NULL,
                    [Meaning] nvarchar(500) NOT NULL,
                    [Phonetic] varchar(100) NULL,
                    [Example] nvarchar(500) NULL,
                    [IsActive] bit NOT NULL
                        CONSTRAINT [DF_WordleWords_IsActive] DEFAULT ((1)),
                    CONSTRAINT [PK_WordleWords] PRIMARY KEY ([Id])
                );

                CREATE UNIQUE INDEX [IX_WordleWords_Word]
                    ON [dbo].[WordleWords] ([Word]);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // The table may predate this migration, so rollback must preserve it and its data.
    }
}
