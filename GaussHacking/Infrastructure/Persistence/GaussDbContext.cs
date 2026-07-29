using GaussHacking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GaussHacking.Infrastructure.Persistence
{
    public sealed class GaussDbContext : DbContext
    {
        public GaussDbContext(DbContextOptions<GaussDbContext> options)
            : base(options)
        {
        }

        public DbSet<Game> Games => Set<Game>();

        public DbSet<Cheat> Cheats => Set<Cheat>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(GaussDbContext).Assembly);
    }
}
