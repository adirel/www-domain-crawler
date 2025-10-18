# Developer Quick Reference

## Building and Running

```bash
# Build the project
dotnet build

# Run with arguments
dotnet run <url> <level>

# Run interactively
dotnet run

# Clean build
dotnet clean
dotnet build

# Restore packages
dotnet restore
```

## Code Organization

### Models (`Models/Domain.cs`)
```csharp
// Represents a discovered domain with WHOIS information
public class Domain
{
    public int Id { get; set; }
    public string DomainName { get; set; }
    public string? Owner { get; set; }
    public DateTime? ExpirationDate { get; set; }
    // ... more properties
}
```

### Services

#### WebCrawler (`Services/WebCrawler.cs`)
```csharp
using var crawler = new WebCrawler();
var domains = await crawler.CrawlAsync("https://example.com", level: 2);
// Returns HashSet<string> of discovered domains
```

#### WhoisService (`Services/WhoisService.cs`)
```csharp
var whoisService = new WhoisService();
var info = await whoisService.GetWhoisInfoAsync("example.com");
// Returns WhoisInfo with owner, expiration, etc.
```

#### DomainRepository (`Services/DomainRepository.cs`)
```csharp
var repo = new DomainRepository(dbContext);

// Check which domains are new
var newDomains = await repo.GetNewDomainsAsync(domainList);

// Add domains in batch
await repo.AddDomainsAsync(domains);

// Get statistics
var stats = await repo.GetStatisticsAsync();
```

## Customization Points

### 1. Adjust Crawling Behavior
Edit `Services/WebCrawler.cs`:
```csharp
private const int MaxConcurrentRequests = 5;  // Increase for faster crawling
private const int RequestTimeoutSeconds = 10; // Adjust timeout
```

Or in `Program.cs` line ~119:
```csharp
foreach (var link in links.Take(10)) // Change 10 to follow more/fewer links
```

### 2. WHOIS Query Limits
Edit `Program.cs` line ~157:
```csharp
foreach (var domainName in newDomains.Take(20)) // Change 20 to process more domains
```

And line ~179:
```csharp
await Task.Delay(1000); // Adjust delay between WHOIS queries (milliseconds)
```

### 3. Database Connection
Edit `Data/SiteMinerDbContext.cs`:
```csharp
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    optionsBuilder.UseSqlite("Data Source=siteminer.db"); // Change database name
}
```

### 4. User Agent
Edit `Services/WebCrawler.cs` line ~33:
```csharp
_httpClient.DefaultRequestHeaders.Add("User-Agent", 
    "Your-Custom-User-Agent");
```

## Adding New Features

### Add New Domain Property
1. Add property to `Models/Domain.cs`:
```csharp
public string? NameServers { get; set; }
```

2. Update WHOIS parsing in `Services/WhoisService.cs`:
```csharp
// In ParseWhoisResponse method
if (TryParseField(trimmedLine, new[] { "Name Server:" }, out var ns))
{
    whoisInfo.NameServers = ns;
}
```

3. Update WhoisInfo class:
```csharp
public class WhoisInfo
{
    // ... existing properties
    public string? NameServers { get; set; }
}
```

4. Update domain creation in `Program.cs`:
```csharp
var domain = new Domain
{
    // ... existing properties
    NameServers = whoisInfo.NameServers
};
```

5. Create migration (or delete database to recreate):
```bash
rm siteminer.db
dotnet run
```

### Add Custom Filtering
In `Services/WebCrawler.cs`, modify `ExtractDomains`:
```csharp
private HashSet<string> ExtractDomains(List<string> urls)
{
    var domains = new HashSet<string>();

    foreach (var url in urls)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            var domain = uri.Host.ToLowerInvariant();
            
            // Add custom filtering
            if (domain.EndsWith(".edu") || domain.EndsWith(".gov"))
            {
                continue; // Skip .edu and .gov domains
            }
            
            domains.Add(domain);
        }
    }

    return domains;
}
```

## Debugging Tips

### Enable SQL Logging
In `Data/SiteMinerDbContext.cs`:
```csharp
protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
{
    optionsBuilder
        .UseSqlite("Data Source=siteminer.db")
        .LogTo(Console.WriteLine); // Add SQL logging
}
```

### Test Individual Components
```csharp
// Test WebCrawler
using var crawler = new WebCrawler();
var domains = await crawler.CrawlAsync("https://example.com", 0);
Console.WriteLine($"Found {domains.Count} domains");

// Test WhoisService
var whois = new WhoisService();
var info = await whois.GetWhoisInfoAsync("example.com");
Console.WriteLine($"Owner: {info.Owner}");

// Test DomainRepository
using var context = new SiteMinerDbContext();
var repo = new DomainRepository(context);
var count = await repo.GetTotalDomainsCountAsync();
Console.WriteLine($"Total domains: {count}");
```

## Common Issues

### Issue: "Rate limited by WHOIS server"
**Solution**: Increase delay in `Program.cs`:
```csharp
await Task.Delay(2000); // 2 seconds instead of 1
```

### Issue: "Too many HTTP requests"
**Solution**: Reduce concurrent requests in `WebCrawler.cs`:
```csharp
private const int MaxConcurrentRequests = 3; // Reduced from 5
```

### Issue: "Database locked"
**Solution**: Ensure only one instance is running, or close database connections properly

### Issue: "No WHOIS data found"
**Solution**: Some TLDs don't support WHOIS. The domain will be saved without WHOIS info.

## Testing

### Unit Test Example (requires xUnit)
```csharp
[Fact]
public async Task GetNewDomainsAsync_FiltersExisting()
{
    // Arrange
    var options = new DbContextOptionsBuilder<SiteMinerDbContext>()
        .UseInMemoryDatabase(databaseName: "TestDb")
        .Options;
    
    using var context = new SiteMinerDbContext(options);
    var repo = new DomainRepository(context);
    
    await repo.AddDomainAsync(new Domain { DomainName = "existing.com" });
    
    // Act
    var newDomains = await repo.GetNewDomainsAsync(new[] { "existing.com", "new.com" });
    
    // Assert
    Assert.Single(newDomains);
    Assert.Equal("new.com", newDomains[0]);
}
```

## Performance Tuning

### For Speed
1. Increase `MaxConcurrentRequests` to 10+
2. Reduce `RequestTimeoutSeconds` to 5
3. Disable WHOIS queries (comment out WHOIS section)
4. Increase `MaxLinksPerPage` to 20+

### For Stability
1. Decrease `MaxConcurrentRequests` to 2-3
2. Increase `RequestTimeoutSeconds` to 30
3. Add delay between page requests
4. Reduce `MaxLinksPerPage` to 5

### For Politeness
1. Set `MaxConcurrentRequests` to 1
2. Add delays between requests
3. Set proper User-Agent
4. Respect robots.txt (requires implementation)

## Database Queries

```sql
-- View all domains
SELECT * FROM Domains ORDER BY DiscoveredAt DESC;

-- Domains with WHOIS info
SELECT * FROM Domains WHERE Owner IS NOT NULL;

-- Domains by level
SELECT DiscoveryLevel, COUNT(*) as Count 
FROM Domains 
GROUP BY DiscoveryLevel;

-- Domains expiring soon
SELECT DomainName, ExpirationDate 
FROM Domains 
WHERE ExpirationDate < date('now', '+30 days')
ORDER BY ExpirationDate;

-- Most common registrars
SELECT Registrar, COUNT(*) as Count 
FROM Domains 
WHERE Registrar IS NOT NULL 
GROUP BY Registrar 
ORDER BY Count DESC;
```
