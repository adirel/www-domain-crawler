using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using SiteMiner.Data;
using SiteMiner.Models;

namespace SiteMiner.Services
{
    /// <summary>
    /// Service for visualizing domain relationships in a tree structure
    /// </summary>
    public class DomainTreeVisualizer
    {
        private readonly SiteMinerDbContext _context;

        public DomainTreeVisualizer(SiteMinerDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Displays an interactive menu to select a root domain and shows its tree
        /// </summary>
        public async Task ShowInteractiveDomainTreeAsync()
        {
            // Get top-level domains (those that were directly crawled, not discovered from other pages)
            var topLevelDomains = await GetTopLevelDomainsAsync();

            if (!topLevelDomains.Any())
            {
                AnsiConsole.MarkupLine("[yellow]No domains found in the database.[/]");
                return;
            }

            AnsiConsole.Clear();
            AnsiConsole.Write(
                new FigletText("Domain Tree Viewer")
                    .LeftJustified()
                    .Color(Color.Cyan1));

            AnsiConsole.WriteLine();
            
            // Create a selection menu
            var selectedDomain = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[green]Select a root domain to view its tree:[/]")
                    .PageSize(10)
                    .MoreChoicesText("[grey](Move up and down to reveal more domains)[/]")
                    .AddChoices(topLevelDomains.Select(d => $"{d.DomainName} ({d.SourceUrl})"))
            );

            // Extract domain name from selection
            var domainName = selectedDomain.Split(" (")[0];
            var rootDomain = topLevelDomains.First(d => d.DomainName == domainName);

            // Show the tree
            await ShowDomainTreeAsync(rootDomain);
        }

        /// <summary>
        /// Gets top-level domains (those that were source URLs, not discovered)
        /// </summary>
        private async Task<List<Domain>> GetTopLevelDomainsAsync()
        {
            // Get distinct source URLs
            var sourceUrls = await _context.Domains
                .Where(d => d.SourceUrl != null)
                .Select(d => d.SourceUrl)
                .Distinct()
                .ToListAsync();

            var topLevelDomains = new List<Domain>();

            foreach (var sourceUrl in sourceUrls)
            {
                if (string.IsNullOrEmpty(sourceUrl))
                    continue;

                // Extract domain from source URL
                if (Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri))
                {
                    var sourceDomain = uri.Host.ToLowerInvariant();
                    if (sourceDomain.StartsWith("www."))
                    {
                        sourceDomain = sourceDomain.Substring(4);
                    }

                    // Get the domain record
                    var domain = await _context.Domains
                        .FirstOrDefaultAsync(d => d.DomainName == sourceDomain);

                    if (domain != null && !topLevelDomains.Any(d => d.DomainName == domain.DomainName))
                    {
                        topLevelDomains.Add(domain);
                    }
                }
            }

            return topLevelDomains.OrderBy(d => d.DomainName).ToList();
        }

        /// <summary>
        /// Displays a tree view for a specific root domain
        /// </summary>
        private async Task ShowDomainTreeAsync(Domain rootDomain)
        {
            AnsiConsole.Clear();
            
            // Create a panel for the header
            var headerPanel = new Panel(
                new Markup($"[bold cyan]Domain Tree for:[/] [yellow]{rootDomain.DomainName}[/]\n" +
                          $"[grey]Source URL:[/] {rootDomain.SourceUrl}\n" +
                          $"[grey]Discovery Level:[/] {rootDomain.DiscoveryLevel}\n" +
                          $"[grey]Discovered:[/] {rootDomain.DiscoveredAt:yyyy-MM-dd HH:mm:ss}"))
                .BorderColor(Color.Cyan1)
                .Header("[bold]Root Domain Information[/]");
            
            AnsiConsole.Write(headerPanel);
            AnsiConsole.WriteLine();

            // Build the tree
            var tree = await BuildDomainTreeAsync(rootDomain);
            
            if (tree.Nodes.Count == 0)
            {
                AnsiConsole.MarkupLine("[yellow]No child domains found for this root domain.[/]");
            }
            else
            {
                AnsiConsole.Write(tree);
                
                // Show statistics
                var stats = await GetTreeStatisticsAsync(rootDomain);
                AnsiConsole.WriteLine();
                
                var statsPanel = new Panel(
                    new Markup($"[cyan]Total Domains:[/] {stats.TotalDomains}\n" +
                              $"[green]With WHOIS Info:[/] {stats.WithWhoisInfo}\n" +
                              $"[yellow]Without WHOIS Info:[/] {stats.WithoutWhoisInfo}\n" +
                              $"[blue]Max Depth Level:[/] {stats.MaxLevel}"))
                    .BorderColor(Color.Green)
                    .Header("[bold]Tree Statistics[/]");
                
                AnsiConsole.Write(statsPanel);
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
            Console.ReadKey(true);
        }

        /// <summary>
        /// Builds a tree structure for domains discovered from a root domain
        /// </summary>
        private async Task<Tree> BuildDomainTreeAsync(Domain rootDomain)
        {
            // Create root node
            var tree = new Tree($"[bold cyan]{rootDomain.DomainName}[/] {GetDomainIcon(rootDomain)}");

            // Get all domains that were discovered from this root's source URL
            var relatedDomains = await _context.Domains
                .Where(d => d.SourceUrl == rootDomain.SourceUrl && d.DomainName != rootDomain.DomainName)
                .OrderBy(d => d.DiscoveryLevel)
                .ThenBy(d => d.DomainName)
                .ToListAsync();

            // Group by discovery level
            var domainsByLevel = relatedDomains
                .GroupBy(d => d.DiscoveryLevel)
                .OrderBy(g => g.Key)
                .ToList();

            // Build tree level by level
            IHasTreeNodes currentLevelNode = tree;
            int previousLevel = rootDomain.DiscoveryLevel;

            foreach (var levelGroup in domainsByLevel)
            {
                var level = levelGroup.Key;
                
                // Create a level node if there's a jump in levels
                if (level > previousLevel + 1)
                {
                    for (int i = previousLevel + 1; i < level; i++)
                    {
                        currentLevelNode = currentLevelNode.AddNode($"[grey]Level {i} (no domains)[/]");
                    }
                }

                // Add a level group node
                var levelNode = currentLevelNode.AddNode($"[bold yellow]Level {level}[/] [grey]({levelGroup.Count()} domains)[/]");

                // Add domains at this level
                foreach (var domain in levelGroup.Take(50)) // Limit to 50 per level for readability
                {
                    var domainNode = levelNode.AddNode(FormatDomainNode(domain));
                }

                if (levelGroup.Count() > 50)
                {
                    levelNode.AddNode($"[grey italic]... and {levelGroup.Count() - 50} more domains[/]");
                }

                currentLevelNode = levelNode;
                previousLevel = level;
            }

            return tree;
        }

        /// <summary>
        /// Formats a domain node with its information
        /// </summary>
        private string FormatDomainNode(Domain domain)
        {
            var parts = new List<string>();
            
            // Domain name with icon
            parts.Add($"[cyan]{domain.DomainName}[/] {GetDomainIcon(domain)}");

            // Owner info if available
            if (!string.IsNullOrEmpty(domain.Owner))
            {
                var owner = domain.Owner.Length > 30 
                    ? domain.Owner.Substring(0, 27) + "..." 
                    : domain.Owner;
                parts.Add($"[green]Owner:[/] {owner}");
            }

            // Expiration date if available
            if (domain.ExpirationDate.HasValue)
            {
                var daysUntilExpiry = (domain.ExpirationDate.Value - DateTime.UtcNow).Days;
                var expiryColor = daysUntilExpiry < 30 ? "red" : daysUntilExpiry < 90 ? "yellow" : "green";
                parts.Add($"[{expiryColor}]Expires:[/] {domain.ExpirationDate.Value:yyyy-MM-dd} ({daysUntilExpiry} days)");
            }

            // Registrar if available
            if (!string.IsNullOrEmpty(domain.Registrar))
            {
                var registrar = domain.Registrar.Length > 25 
                    ? domain.Registrar.Substring(0, 22) + "..." 
                    : domain.Registrar;
                parts.Add($"[blue]Registrar:[/] {registrar}");
            }

            return string.Join(" | ", parts);
        }

        /// <summary>
        /// Gets an icon representing the domain's WHOIS status
        /// </summary>
        private string GetDomainIcon(Domain domain)
        {
            if (!string.IsNullOrEmpty(domain.Owner))
                return "[green]✓[/]"; // Has WHOIS info
            else
                return "[grey]○[/]"; // No WHOIS info
        }

        /// <summary>
        /// Gets statistics for the domain tree
        /// </summary>
        private async Task<TreeStatistics> GetTreeStatisticsAsync(Domain rootDomain)
        {
            var relatedDomains = await _context.Domains
                .Where(d => d.SourceUrl == rootDomain.SourceUrl)
                .ToListAsync();

            return new TreeStatistics
            {
                TotalDomains = relatedDomains.Count,
                WithWhoisInfo = relatedDomains.Count(d => !string.IsNullOrEmpty(d.Owner)),
                WithoutWhoisInfo = relatedDomains.Count(d => string.IsNullOrEmpty(d.Owner)),
                MaxLevel = relatedDomains.Any() ? relatedDomains.Max(d => d.DiscoveryLevel) : 0
            };
        }
    }

    /// <summary>
    /// Statistics for a domain tree
    /// </summary>
    public class TreeStatistics
    {
        public int TotalDomains { get; set; }
        public int WithWhoisInfo { get; set; }
        public int WithoutWhoisInfo { get; set; }
        public int MaxLevel { get; set; }
    }
}
