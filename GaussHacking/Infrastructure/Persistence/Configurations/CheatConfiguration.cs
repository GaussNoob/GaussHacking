using GaussHacking.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GaussHacking.Infrastructure.Persistence.Configurations
{
    internal sealed class CheatConfiguration : IEntityTypeConfiguration<Cheat>
    {
        public void Configure(EntityTypeBuilder<Cheat> builder)
        {
            builder.ToTable("Cheats");
            builder.HasKey(cheat => cheat.Id);

            builder.Property(cheat => cheat.Name).IsRequired().HasMaxLength(200);
            builder.Property(cheat => cheat.Pointer).IsRequired().HasMaxLength(300);
            builder.Property(cheat => cheat.ValueType).IsRequired().HasConversion<string>();
            builder.Property(cheat => cheat.RawValue).IsRequired().HasMaxLength(500);

            builder.HasIndex(cheat => cheat.GameId);
        }
    }
}
