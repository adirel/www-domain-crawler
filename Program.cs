using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using SiteMiner.Data;
using SiteMiner.Models;
using SiteMiner.Services;

namespace SiteMiner
{
    /// <summary>
    /// Main application class for Site Miner
    /// </summary>
    class Program
    {
        static async Task Main(string[] args)
        {
            // Initialize database
            await InitializeDatabaseAsync();

            // Check if running in interactive mode (no args) or if args indicate tree view
            if (args.Length == 0)
            {
                await RunInteractiveModeAsync();
            }
            else if (args.Length == 1 && args[0].Equals("--tree", StringComparison.OrdinalIgnoreCase))
            {
                // Show tree viewer directly
                await ShowDomainTreeViewerAsync();
            }
            else if (args.Length >= 2)
            {
                // Traditional mining mode with URL and level
                var url = args[0];
                if (!int.TryParse(args[1], out var level) || level < 0)
                {
                    Console.WriteLine("Invalid level. Using default level 1.");
                    level = 1;
                }
                await RunMiningProcessAsync(url, level);
            }
            else
            {
                ShowUsage();
            }
        }

        /// <summary>
        /// Runs the application in interactive menu mode
        /// </summary>
        private static async Task RunInteractiveModeAsync()
        {
            while (true)
            {
                AnsiConsole.Clear();
                AnsiConsole.Write(
                    new FigletText("Site Miner")
                        .LeftJustified()
                        .Color(Color.Cyan1));

                AnsiConsole.WriteLine();

                var choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[green]What would you like to do?[/]")
                        .PageSize(10)
                        .AddChoices(new[] {
                            "🌐 Start new mining session",
                            "🌲 View domain tree",
                            "📊 View database statistics",
                            "❌ Exit"
                        }));

                if (choice.Contains("Exit"))
                {
                    AnsiConsole.MarkupLine("[yellow]Goodbye![/]");
                    break;
                }
                else if (choice.Contains("Start new mining"))
                {
                    await RunInteractiveMiningAsync();
                }
                else if (choice.Contains("View domain tree"))
                {
                    await ShowDomainTreeViewerAsync();
                }
                else if (choice.Contains("View database statistics"))
                {
                    await ShowDetailedStatisticsAsync();
                }
            }
        }

        /// <summary>
        /// Runs an interactive mining session
        /// </summary>
        private static async Task RunInteractiveMiningAsync()
        {
            AnsiConsole.Clear();
            AnsiConsole.MarkupLine("[bold cyan]New Mining Session[/]");
            AnsiConsole.WriteLine();

            var url = AnsiConsole.Ask<string>("Enter the starting [green]URL[/] (e.g., https://example.com):");
            
            var level = AnsiConsole.Prompt(
                new TextPrompt<int>("Enter the mining [green]level[/] (0-3 recommended):")
                    .DefaultValue(1)
                    .ValidationErrorMessage("[red]Please enter a valid number[/]")
                    .Validate(level =>
                    {
                        return level switch
                        {
                            < 0 => ValidationResult.Error("[red]Level must be 0 or greater[/]"),
                            > 5 => ValidationResult.Error("[yellow]Warning: Level > 5 may take a very long time[/]"),
                            _ => ValidationResult.Success(),
                        };
                    }));

            await RunMiningProcessAsync(url, level);

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
            Console.ReadKey(true);
        }

        /// <summary>
        /// Shows the domain tree viewer
        /// </summary>
        private static async Task ShowDomainTreeViewerAsync()
        {
            using var context = new SiteMinerDbContext();
            var visualizer = new DomainTreeVisualizer(context);
            await visualizer.ShowInteractiveDomainTreeAsync();
        }

        /// <summary>
        /// Shows detailed database statistics
        /// </summary>
        private static async Task ShowDetailedStatisticsAsync()
        {
            using var context = new SiteMinerDbContext();
            var repository = new DomainRepository(context);

            AnsiConsole.Clear();
            AnsiConsole.Write(
                new FigletText("Statistics")
                    .LeftJustified()
                    .Color(Color.Yellow));

            AnsiConsole.WriteLine();

            await AnsiConsole.Status()
                .StartAsync("Loading statistics...", async ctx =>
                {
                    var stats = await repository.GetStatisticsAsync();

                    // Create a table for statistics
                    var table = new Table()
                        .Border(TableBorder.Rounded)
                        .BorderColor(Color.Cyan1)
                        .AddColumn(new TableColumn("[bold]Metric[/]").Centered())
                        .AddColumn(new TableColumn("[bold]Value[/]").Centered());

                    table.AddRow("[cyan]Total Domains[/]", $"[white]{stats.TotalDomains}[/]");
                    table.AddRow("[green]With WHOIS Info[/]", $"[white]{stats.DomainsWithWhoisInfo}[/]");
                    table.AddRow("[yellow]Without WHOIS Info[/]", $"[white]{stats.TotalDomains - stats.DomainsWithWhoisInfo}[/]");

                    AnsiConsole.Write(table);
                    AnsiConsole.WriteLine();

                    // Domains by level chart
                    if (stats.DomainsByLevel.Any())
                    {
                        AnsiConsole.MarkupLine("[bold cyan]Domains by Discovery Level:[/]");
                        AnsiConsole.WriteLine();

                        var chart = new BarChart()
                            .Width(60)
                            .Label("[bold]Distribution by Level[/]")
                            .CenterLabel();

                        foreach (var kvp in stats.DomainsByLevel.OrderBy(x => x.Key))
                        {
                            chart.AddItem($"Level {kvp.Key}", kvp.Value, Color.Blue);
                        }

                        AnsiConsole.Write(chart);
                    }
                });

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
            Console.ReadKey(true);
        }

        /// <summary>
        /// Initializes the database and creates schema if needed
        /// </summary>
        private static async Task InitializeDatabaseAsync()
        {
            using var context = new SiteMinerDbContext();
            
            Console.WriteLine("Initializing database...");
            await context.Database.EnsureCreatedAsync();
            Console.WriteLine("Database ready.");
            Console.WriteLine();
        }

        /// <summary>
        /// Shows usage information
        /// </summary>
        private static void ShowUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine("  SiteMiner                      - Interactive mode with menu");
            Console.WriteLine("  SiteMiner <url> <level>        - Start mining directly");
            Console.WriteLine("  SiteMiner --tree               - View domain tree directly");
            Console.WriteLine();
            Console.WriteLine("Arguments:");
            Console.WriteLine("  url    - The starting URL to mine (e.g., https://example.com)");
            Console.WriteLine("  level  - The depth level to crawl (0-5 recommended)");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("  SiteMiner");
            Console.WriteLine("  SiteMiner https://example.com 2");
            Console.WriteLine("  SiteMiner https://news.ycombinator.com 1");
            Console.WriteLine("  SiteMiner --tree");
        }

        /// <summary>
        /// Runs the complete mining process
        /// </summary>
        private static async Task RunMiningProcessAsync(string startUrl, int maxLevel)
        {
            var stopwatch = Stopwatch.StartNew();

            using var context = new SiteMinerDbContext();
            var repository = new DomainRepository(context);
            var whoisService = new WhoisService();

            // Step 1: Crawl the website
            Console.WriteLine("Step 1: Crawling website...");
            Console.WriteLine(new string('-', 60));
            
            HashSet<string> discoveredDomains;
            using (var crawler = new WebCrawler())
            {
                discoveredDomains = await crawler.CrawlAsync(startUrl, maxLevel);
            }

            Console.WriteLine();
            Console.WriteLine($"Discovered {discoveredDomains.Count} unique domains.");
            Console.WriteLine();

            // Step 2: Filter new domains
            Console.WriteLine("Step 2: Filtering new domains...");
            Console.WriteLine(new string('-', 60));
            
            var newDomains = await repository.GetNewDomainsAsync(discoveredDomains);
            
            Console.WriteLine($"Found {newDomains.Count} new domains (not in database).");
            Console.WriteLine($"Skipped {discoveredDomains.Count - newDomains.Count} existing domains.");
            Console.WriteLine();

            if (newDomains.Count == 0)
            {
                Console.WriteLine("No new domains to process.");
                await ShowStatisticsAsync(repository);
                return;
            }

            // Step 3: Retrieve WHOIS information
            Console.WriteLine("Step 3: Retrieving WHOIS information...");
            Console.WriteLine(new string('-', 60));
            Console.WriteLine("Note: WHOIS queries may take time and some may fail due to rate limiting.");
            Console.WriteLine();

            var domainsToAdd = new System.Collections.Generic.List<Domain>();
            int processedCount = 0;

            foreach (var domainName in newDomains.Take(20)) // Limit to avoid rate limiting
            {
                processedCount++;
                Console.Write($"[{processedCount}/{Math.Min(newDomains.Count, 20)}] Processing {domainName}... ");

                try
                {
                    var whoisInfo = await whoisService.GetWhoisInfoAsync(domainName);

                    var domain = new Domain
                    {
                        DomainName = domainName,
                        SourceUrl = startUrl,
                        Owner = whoisInfo.Owner,
                        ExpirationDate = whoisInfo.ExpirationDate,
                        RegistrationDate = whoisInfo.RegistrationDate,
                        Registrar = whoisInfo.Registrar,
                        DiscoveryLevel = maxLevel,
                        LastUpdated = DateTime.UtcNow
                    };

                    domainsToAdd.Add(domain);
                    Console.WriteLine("✓");

                    // Small delay to avoid overwhelming WHOIS servers
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"✗ ({ex.Message})");
                    
                    // Add domain without WHOIS info
                    domainsToAdd.Add(new Domain
                    {
                        DomainName = domainName,
                        SourceUrl = startUrl,
                        DiscoveryLevel = maxLevel
                    });
                }
            }

            // Add remaining domains without WHOIS info (to avoid long processing times)
            if (newDomains.Count > 20)
            {
                Console.WriteLine();
                Console.WriteLine($"Adding {newDomains.Count - 20} remaining domains without WHOIS info...");
                
                foreach (var domainName in newDomains.Skip(20))
                {
                    domainsToAdd.Add(new Domain
                    {
                        DomainName = domainName,
                        SourceUrl = startUrl,
                        DiscoveryLevel = maxLevel
                    });
                }
            }

            // Step 4: Save to database
            Console.WriteLine();
            Console.WriteLine("Step 4: Saving to database...");
            Console.WriteLine(new string('-', 60));
            
            var savedCount = await repository.AddDomainsAsync(domainsToAdd);
            
            Console.WriteLine($"Saved {savedCount} domains to database.");
            Console.WriteLine();

            stopwatch.Stop();

            // Show statistics
            await ShowStatisticsAsync(repository);

            Console.WriteLine();
            Console.WriteLine($"Mining completed in {stopwatch.Elapsed.TotalSeconds:F2} seconds.");
        }

        /// <summary>
        /// Displays database statistics
        /// </summary>
        private static async Task ShowStatisticsAsync(DomainRepository repository)
        {
            Console.WriteLine();
            Console.WriteLine("=== Database Statistics ===");
            Console.WriteLine(new string('-', 60));
            
            var stats = await repository.GetStatisticsAsync();
            
            Console.WriteLine($"Total domains in database: {stats.TotalDomains}");
            Console.WriteLine($"Domains with WHOIS info: {stats.DomainsWithWhoisInfo}");
            Console.WriteLine();
            Console.WriteLine("Domains by discovery level:");
            
            foreach (var kvp in stats.DomainsByLevel.OrderBy(x => x.Key))
            {
                Console.WriteLine($"  Level {kvp.Key}: {kvp.Value} domains");
            }
        }
    }
}
