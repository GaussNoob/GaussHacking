using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace GaussHacking.Infrastructure.Persistence
{
    /// <summary>
    /// Cria o arquivo SQLite na primeira execução e alinha o esquema de bancos antigos.
    /// </summary>
    public sealed class DatabaseInitializer
    {
        private readonly IDbContextFactory<GaussDbContext> _contextFactory;

        public DatabaseInitializer(IDbContextFactory<GaussDbContext> contextFactory) =>
            _contextFactory = contextFactory;

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            await context.Database.EnsureCreatedAsync(cancellationToken);
            await UpgradeCheatsTableAsync(context, cancellationToken);
        }

        /// <summary>
        /// O cheat passou a guardar tipo e valor textual. Bancos criados antes disso têm a
        /// tabela antiga, que é recriada aqui — a biblioteca de jogos é preservada.
        /// </summary>
        private static async Task UpgradeCheatsTableAsync(
            GaussDbContext context,
            CancellationToken cancellationToken)
        {
            if (await HasColumnAsync(context, "Cheats", "ValueType", cancellationToken))
                return;

            await context.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS \"Cheats\";", cancellationToken);

            await context.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE "Cheats" (
                    "Id" TEXT NOT NULL CONSTRAINT "PK_Cheats" PRIMARY KEY,
                    "GameId" TEXT NOT NULL,
                    "Name" TEXT NOT NULL,
                    "Pointer" TEXT NOT NULL,
                    "ValueType" TEXT NOT NULL,
                    "RawValue" TEXT NOT NULL,
                    CONSTRAINT "FK_Cheats_Games_GameId" FOREIGN KEY ("GameId")
                        REFERENCES "Games" ("Id") ON DELETE CASCADE
                );
                """,
                cancellationToken);

            await context.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS \"IX_Cheats_GameId\" ON \"Cheats\" (\"GameId\");",
                cancellationToken);
        }

        private static async Task<bool> HasColumnAsync(
            GaussDbContext context,
            string table,
            string column,
            CancellationToken cancellationToken)
        {
            await using var command = context.Database.GetDbConnection().CreateCommand();
            command.CommandText = $"PRAGMA table_info(\"{table}\");";

            await context.Database.OpenConnectionAsync(cancellationToken);

            try
            {
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                while (await reader.ReadAsync(cancellationToken))
                {
                    if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                return false;
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }
    }
}
