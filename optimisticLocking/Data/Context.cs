using Microsoft.EntityFrameworkCore;
using optimisticLocking.Models;

public class Context : DbContext
{
    public Context(DbContextOptions<Context> options) : base(options) { }

    public DbSet<Product> Products { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.ProductId);
            entity.Property(p => p.ProductId).ValueGeneratedOnAdd();

            entity.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(p => p.Description)
                .HasMaxLength(1000);

            entity.Property(p => p.Price)
                .IsRequired()
                .HasPrecision(10, 0);

            entity.Property(p => p.Stock)
                .IsRequired()
                .HasDefaultValue(0);

            entity.Property(p => p.Version)
                .IsRequired()
                .HasDefaultValue(1)
                .IsConcurrencyToken();
        });
    }
}
