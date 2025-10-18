using Microsoft.EntityFrameworkCore;
using SiteMiner.Models;

namespace SiteMiner.Data
{
    /// <summary>
    /// Database context for the Site Miner application
    /// </summary>
    public class SiteMinerDbContext : DbContext
    {
        /// <summary>
        /// Domains table
        /// </summary>
        public DbSet<Domain> Domains { get; set; } = null!;

        /// <summary>
        /// Configures the database connection
        /// </summary>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite("Data Source=siteminer.db");
        }

        /// <summary>
        /// Configures the entity models
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Create index on DomainName for faster lookups
            modelBuilder.Entity<Domain>()
                .HasIndex(d => d.DomainName)
                .IsUnique();

            // Create index on DiscoveredAt for time-based queries
            modelBuilder.Entity<Domain>()
                .HasIndex(d => d.DiscoveredAt);
        }
    }
}
