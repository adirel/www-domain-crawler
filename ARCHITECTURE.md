# Site Miner - Project Structure

## Overview
A high-performance .NET Core console application for web crawling, domain discovery, and WHOIS information retrieval.

## Project Structure

```
SiteMiner/
├── Configuration/
│   └── AppConfig.cs              # Central configuration settings
├── Data/
│   └── SiteMinerDbContext.cs     # Entity Framework SQLite database context
├── Models/
│   └── Domain.cs                 # Domain entity model
├── Services/
│   ├── WebCrawler.cs             # Concurrent web crawler with throttling
│   ├── WhoisService.cs           # WHOIS information retrieval
│   └── DomainRepository.cs       # Data access layer with optimized queries
├── Program.cs                    # Main application entry point
├── README.md                     # User documentation
├── .gitignore                    # Git ignore rules
└── SiteMiner.csproj              # Project file with dependencies
```

## Key Features

### 1. **Performance Optimizations**

#### Concurrent Processing
- `SemaphoreSlim` for throttling concurrent HTTP requests (default: 5)
- Parallel async operations for faster crawling
- Non-blocking I/O operations throughout

#### Database Efficiency
- **Bulk queries**: Single database call to check multiple domains
- **Indexed fields**: `DomainName` (unique) and `DiscoveredAt` for fast lookups
- **HashSet usage**: O(1) time complexity for duplicate checking
- **Batch inserts**: Adding multiple domains in one transaction

#### Smart Crawling
- Visited URL tracking using `ConcurrentDictionary`
- Limits links per page to prevent exponential growth
- HTTP request timeout to avoid hanging
- Automatic URL normalization

### 2. **Clean Architecture**

#### Separation of Concerns
- **Models**: Data entities (Domain)
- **Data**: Database context and configuration
- **Services**: Business logic (crawler, WHOIS, repository)
- **Configuration**: Centralized settings

#### Best Practices
- XML documentation on all public members
- Async/await pattern throughout
- Proper resource disposal (IDisposable)
- Exception handling with user-friendly messages
- SOLID principles adherence

### 3. **Database Schema**

```sql
CREATE TABLE Domains (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DomainName TEXT NOT NULL UNIQUE,
    SourceUrl TEXT,
    Owner TEXT,
    ExpirationDate DATETIME,
    RegistrationDate DATETIME,
    Registrar TEXT,
    DiscoveredAt DATETIME NOT NULL,
    LastUpdated DATETIME,
    DiscoveryLevel INTEGER NOT NULL
);

CREATE UNIQUE INDEX IX_Domains_DomainName ON Domains (DomainName);
CREATE INDEX IX_Domains_DiscoveredAt ON Domains (DiscoveredAt);
```

### 4. **Algorithms Used**

#### Web Crawling
- **Breadth-First Search (BFS)**: Queue-based traversal of web pages
- **Concurrent processing**: Multiple pages processed in parallel
- **Duplicate detection**: ConcurrentDictionary for O(1) visited URL checks

#### Domain Discovery
- **URL parsing**: Extract domains from absolute and relative URLs
- **Normalization**: Remove 'www.' prefix for consistency
- **Deduplication**: HashSet ensures unique domains

#### Data Persistence
- **Bulk existence check**: WHERE IN clause for batch domain checking
- **Hash-based filtering**: Convert existing domains to HashSet for O(1) lookups
- **Batch insertion**: Entity Framework AddRange for efficient saves

#### WHOIS Parsing
- **Pattern matching**: Multiple date format support
- **Field extraction**: Flexible parsing for various WHOIS formats
- **Fallback parsing**: Attempts multiple parsing strategies

## Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.EntityFrameworkCore.Sqlite | 9.0.10 | SQLite database with EF Core ORM |
| HtmlAgilityPack | 1.12.4 | HTML parsing and link extraction |
| Whois | 3.0.1 | WHOIS protocol client |

## Configuration Constants

Located in `Configuration/AppConfig.cs`:

- `MaxConcurrentRequests` = 5 (HTTP parallelism)
- `RequestTimeoutSeconds` = 10 (HTTP timeout)
- `MaxLinksPerPage` = 10 (Links to follow per page)
- `MaxWhoisQueriesPerRun` = 20 (WHOIS rate limiting)
- `WhoisQueryDelayMs` = 1000 (Delay between WHOIS queries)
- `WhoisDataExpirationDays` = 30 (WHOIS cache validity)

## Usage Examples

### Basic Usage
```bash
# Mine a website with depth 1
dotnet run https://example.com 1

# Deep crawl (level 2)
dotnet run https://news.ycombinator.com 2

# Just the starting page (level 0)
dotnet run https://github.com 0
```

### Interactive Mode
```bash
dotnet run
# Then follow the prompts
```

## Performance Characteristics

### Time Complexity
- Domain lookup: O(n) bulk query + O(m) HashSet creation where n = total domains, m = batch size
- Duplicate check: O(1) using HashSet
- URL visited check: O(1) using ConcurrentDictionary

### Space Complexity
- O(v) for visited URLs where v = unique URLs crawled
- O(d) for discovered domains where d = unique domains found

### Expected Performance
- **Level 0**: Seconds (1 page)
- **Level 1**: 10-30 seconds (1-10 pages)
- **Level 2**: 1-5 minutes (10-100 pages)
- **Level 3+**: Several minutes to hours (100+ pages)

*Note: Actual time depends on website response times and WHOIS queries*

## Database Management

### View Database
You can use any SQLite viewer:
```bash
# Using SQLite CLI
sqlite3 siteminer.db "SELECT * FROM Domains;"

# Using DB Browser for SQLite (GUI)
# Open siteminer.db file
```

### Reset Database
```bash
# Delete the database file
rm siteminer.db  # Unix/Mac
del siteminer.db  # Windows
```

## Error Handling

- HTTP errors: Logged and skipped (non-fatal)
- WHOIS errors: Domain saved without WHOIS info
- Database errors: Propagated to user
- Invalid URLs: Validated before processing

## Future Enhancements

1. **Robots.txt respect**: Check and honor robots.txt rules
2. **Retry logic**: Exponential backoff for failed requests
3. **Distributed crawling**: Support for multiple workers
4. **Advanced filtering**: Filter by TLD, domain age, etc.
5. **Export functionality**: Export to CSV, JSON
6. **Scheduling**: Periodic re-crawling of domains
7. **Proxy support**: Rotate proxies to avoid blocking
8. **Dashboard**: Web UI for viewing results

## License & Legal

- This is a demonstration project for educational purposes
- Always respect website terms of service
- Be mindful of server load and rate limiting
- WHOIS data usage subject to registry policies
