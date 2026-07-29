using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GaussHacking.Application.Abstractions;
using GaussHacking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GaussHacking.Infrastructure.Persistence
{
    /// <summary>
    /// Repositório sobre o EF Core. Cada operação usa seu próprio <see cref="GaussDbContext"/>,
    /// evitando o contexto de longa duração que quebra em apps desktop.
    /// </summary>
    public sealed class EfGameRepository : IGameRepository
    {
        private readonly IDbContextFactory<GaussDbContext> _contextFactory;

        public EfGameRepository(IDbContextFactory<GaussDbContext> contextFactory) =>
            _contextFactory = contextFactory;

        public async Task<IReadOnlyList<Game>> ListAsync(CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Games
                .Include(game => game.Cheats)
                .AsNoTracking()
                .OrderBy(game => game.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<Game?> FindAsync(Guid gameId, CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Games
                .Include(game => game.Cheats)
                .AsNoTracking()
                .FirstOrDefaultAsync(game => game.Id == gameId, cancellationToken);
        }

        public async Task<bool> ExistsByExecutableAsync(
            string executablePath,
            CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            return await context.Games.AnyAsync(
                game => game.ExecutablePath == executablePath,
                cancellationToken);
        }

        public async Task AddAsync(Game game, CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            context.Games.Add(game);
            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(Game game, CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            Game? tracked = await context.Games
                .Include(existing => existing.Cheats)
                .FirstOrDefaultAsync(existing => existing.Id == game.Id, cancellationToken);

            if (tracked is null)
                return;

            context.Entry(tracked).CurrentValues.SetValues(game);
            SynchronizeCheats(context, tracked, game);

            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveAsync(Game game, CancellationToken cancellationToken = default)
        {
            await using GaussDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            Game? tracked = await context.Games
                .Include(existing => existing.Cheats)
                .FirstOrDefaultAsync(existing => existing.Id == game.Id, cancellationToken);

            if (tracked is null)
                return;

            context.Games.Remove(tracked);
            await context.SaveChangesAsync(cancellationToken);
        }

        private static void SynchronizeCheats(GaussDbContext context, Game tracked, Game source)
        {
            var sourceCheats = source.Cheats.ToDictionary(cheat => cheat.Id);

            foreach (Cheat existing in tracked.Cheats.ToList())
            {
                if (sourceCheats.Remove(existing.Id, out Cheat? updated))
                    context.Entry(existing).CurrentValues.SetValues(updated);
                else
                    context.Remove(existing);
            }

            foreach (Cheat added in sourceCheats.Values)
                context.Add(added);
        }
    }
}
