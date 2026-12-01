using Microsoft.EntityFrameworkCore;
using ZhunanChurch.Api.Models;

namespace ZhunanChurch.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Testimony> Testimonies => Set<Testimony>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var testimony = modelBuilder.Entity<Testimony>();
        testimony.ToTable("testimonies", "public", table => table.HasCheckConstraint("ck_testimonies_category", "category IN ('得救', '醫治', '特會心得')"));
        testimony.HasKey(item => item.Id);
        testimony.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
        testimony.Property(item => item.Title).HasColumnName("title").HasColumnType("text").IsRequired();
        testimony.Property(item => item.Excerpt).HasColumnName("excerpt").HasColumnType("text").IsRequired();
        testimony.Property(item => item.Author).HasColumnName("author").HasColumnType("text").IsRequired();
        testimony.Property(item => item.Category).HasColumnName("category").HasColumnType("text").IsRequired();
        testimony.Property(item => item.Date).HasColumnName("date").HasColumnType("date").IsRequired();
        testimony.Property(item => item.Image).HasColumnName("image").HasColumnType("text");
        testimony.Property(item => item.Featured).HasColumnName("featured").HasDefaultValue(false).IsRequired();
        testimony.Property(item => item.Content).HasColumnName("content").HasColumnType("text[]").IsRequired();
        testimony.Property(item => item.IsPublished).HasColumnName("is_published").HasDefaultValue(false).IsRequired();
        testimony.Property(item => item.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
        testimony.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
        testimony.HasIndex(item => item.Category).HasDatabaseName("ix_testimonies_category");
        testimony.HasIndex(item => new { item.IsPublished, item.Featured, item.Date }).HasDatabaseName("ix_testimonies_published_featured_date");
        testimony.HasIndex(item => item.UpdatedAt).HasDatabaseName("ix_testimonies_updated_at");
    }
}
