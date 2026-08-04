using HashProcessing.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HashProcessing.Infrastructure.Data;

public sealed class HashesDbContext(DbContextOptions<HashesDbContext> options) : DbContext(options)
{
    public DbSet<HashEntry> Hashes => Set<HashEntry>();

    public DbSet<DailyHashCount> DailyHashCounts => Set<DailyHashCount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HashEntry>(entity =>
        {
            entity.ToTable("hashes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Date).HasColumnName("date").HasColumnType("date");
            entity.Property(e => e.Sha1).HasColumnName("sha1").HasColumnType("char(40)").IsRequired();
            entity.HasIndex(e => e.Date).HasDatabaseName("ix_hashes_date");
        });

        modelBuilder.Entity<DailyHashCount>(entity =>
        {
            entity.ToTable("daily_hash_counts");
            entity.HasKey(e => e.Date);
            entity.Property(e => e.Date).HasColumnName("date").HasColumnType("date");
            entity.Property(e => e.Count).HasColumnName("count");
        });
    }
}
