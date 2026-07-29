using GaussHacking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaussHacking.Infrastructure.Persistence.Configurations
{
    internal sealed class GameConfiguration : IEntityTypeConfiguration<Game>
    {
        public void Configure(EntityTypeBuilder<Game> builder)
        {
            builder.ToTable("Games");
            builder.HasKey(game => game.Id);

            builder.Property(game => game.Name).IsRequired().HasMaxLength(200);
            builder.Property(game => game.Description).HasMaxLength(1000);
            builder.Property(game => game.ExecutablePath).IsRequired().HasMaxLength(1000);
            builder.Property(game => game.IconPath).HasMaxLength(1000);
            builder.Property(game => game.Architecture).IsRequired().HasConversion<string>();
            builder.Property(game => game.AddedAt).IsRequired();

            builder.HasIndex(game => game.ExecutablePath).IsUnique();

            // Derivados do caminho do executável: não devem ser persistidos.
            builder.Ignore(game => game.ProcessName);
            builder.Ignore(game => game.ModuleName);

            builder
                .HasMany(game => game.Cheats)
                .WithOne()
                .HasForeignKey(cheat => cheat.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .Metadata
                .FindNavigation(nameof(Game.Cheats))!
                .SetPropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
