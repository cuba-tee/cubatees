using CubaTee.API.Merchandise;
using Microsoft.EntityFrameworkCore;

namespace CubaTee.API.Infrastructure;

public class CubaTeeDbContext(DbContextOptions<CubaTeeDbContext> options) : DbContext(options)
{
    public DbSet<MerchandiseItem> MerchandiseItems { get; set; }
    public DbSet<MerchandiseImage> MerchandiseImages { get; set; }
    public DbSet<MerchandiseColor> MerchandiseColors { get; set; }
    public DbSet<MerchandiseSize> MerchandiseSizes { get; set; }
    public DbSet<MerchandiseVariant> MerchandiseVariants { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MerchandiseImage>()
            .HasOne(m => m.MerchandiseItem)
            .WithMany(i => i.ImageUrls)
            .HasForeignKey(m => m.MerchandiseItemId);

        modelBuilder.Entity<MerchandiseColor>()
            .HasOne(c => c.MerchandiseItem)
            .WithMany(i => i.Colors)
            .HasForeignKey(c => c.MerchandiseItemId);

        modelBuilder.Entity<MerchandiseSize>()
            .HasOne(s => s.MerchandiseItem)
            .WithMany(i => i.Sizes)
            .HasForeignKey(s => s.MerchandiseItemId);

        modelBuilder.Entity<MerchandiseColor>()
            .Property(c => c.Color)
            .HasConversion<string>();

        modelBuilder.Entity<MerchandiseSize>()
            .Property(s => s.Size)
            .HasConversion<string>();

        modelBuilder.Entity<MerchandiseVariant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Sku).IsUnique();
            entity.Property(e => e.Sku).IsRequired();
            entity.Property(e => e.Size).IsRequired();
            entity.Property(e => e.Color).IsRequired();

            entity
                .HasOne(e => e.MerchandiseItem)
                .WithMany(p => p.Variants)
                .HasForeignKey(e => e.MerchandiseItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
