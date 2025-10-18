using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SiteMiner.Data;
using SiteMiner.Models;

namespace SiteMiner.Services
{
    /// <summary>
    /// Service for managing domain data persistence
    /// Implements efficient algorithms for checking and storing domains
    /// </summary>
    public class DomainRepository
    {
        private readonly SiteMinerDbContext _context;

        public DomainRepository(SiteMinerDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Filters out already existing domains from the provided list
        /// Uses efficient bulk query for performance
        /// </summary>
        /// <param name="domainNames">List of domain names to check</param>
        /// <returns>List of new domain names that don't exist in the database</returns>
        public async Task<List<string>> GetNewDomainsAsync(IEnumerable<string> domainNames)
        {
            var domainList = domainNames.ToList();
            
            if (!domainList.Any())
                return new List<string>();

            // Bulk query to check existing domains - single database roundtrip
            var existingDomains = await _context.Domains
                .Where(d => domainList.Contains(d.DomainName))
                .Select(d => d.DomainName)
                .ToListAsync();

            // Use HashSet for O(1) lookup performance
            var existingSet = new HashSet<string>(existingDomains);
            
            return domainList.Where(d => !existingSet.Contains(d)).ToList();
        }

        /// <summary>
        /// Adds a new domain to the database
        /// </summary>
        public async Task<Domain> AddDomainAsync(Domain domain)
        {
            if (domain == null)
                throw new ArgumentNullException(nameof(domain));

            domain.DiscoveredAt = DateTime.UtcNow;
            
            _context.Domains.Add(domain);
            await _context.SaveChangesAsync();
            
            return domain;
        }

        /// <summary>
        /// Adds multiple domains in a batch for better performance
        /// </summary>
        public async Task<int> AddDomainsAsync(IEnumerable<Domain> domains)
        {
            var domainList = domains.ToList();
            
            if (!domainList.Any())
                return 0;

            var now = DateTime.UtcNow;
            foreach (var domain in domainList)
            {
                domain.DiscoveredAt = now;
            }

            await _context.Domains.AddRangeAsync(domainList);
            await _context.SaveChangesAsync();
            
            return domainList.Count;
        }

        /// <summary>
        /// Updates WHOIS information for an existing domain
        /// </summary>
        public async Task<bool> UpdateDomainWhoisAsync(string domainName, string? owner, 
            DateTime? expirationDate, DateTime? registrationDate, string? registrar)
        {
            var domain = await _context.Domains
                .FirstOrDefaultAsync(d => d.DomainName == domainName);

            if (domain == null)
                return false;

            domain.Owner = owner;
            domain.ExpirationDate = expirationDate;
            domain.RegistrationDate = registrationDate;
            domain.Registrar = registrar;
            domain.LastUpdated = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Gets all domains discovered at a specific level
        /// </summary>
        public async Task<List<Domain>> GetDomainsByLevelAsync(int level)
        {
            return await _context.Domains
                .Where(d => d.DiscoveryLevel == level)
                .OrderBy(d => d.DomainName)
                .ToListAsync();
        }

        /// <summary>
        /// Gets total count of domains in the database
        /// </summary>
        public async Task<int> GetTotalDomainsCountAsync()
        {
            return await _context.Domains.CountAsync();
        }

        /// <summary>
        /// Gets domains that need WHOIS information update
        /// (domains without owner or with expired WHOIS data)
        /// </summary>
        public async Task<List<Domain>> GetDomainsNeedingWhoisUpdateAsync(int limit = 100)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-30); // Update if older than 30 days

            return await _context.Domains
                .Where(d => d.Owner == null || d.LastUpdated == null || d.LastUpdated < cutoffDate)
                .Take(limit)
                .ToListAsync();
        }

        /// <summary>
        /// Gets statistics about the mined domains
        /// </summary>
        public async Task<DomainStatistics> GetStatisticsAsync()
        {
            var stats = new DomainStatistics
            {
                TotalDomains = await _context.Domains.CountAsync(),
                DomainsWithWhoisInfo = await _context.Domains.CountAsync(d => d.Owner != null),
                DomainsByLevel = await _context.Domains
                    .GroupBy(d => d.DiscoveryLevel)
                    .Select(g => new { Level = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Level, x => x.Count)
            };

            return stats;
        }
    }

    /// <summary>
    /// Statistics about mined domains
    /// </summary>
    public class DomainStatistics
    {
        public int TotalDomains { get; set; }
        public int DomainsWithWhoisInfo { get; set; }
        public Dictionary<int, int> DomainsByLevel { get; set; } = new();
    }
}
