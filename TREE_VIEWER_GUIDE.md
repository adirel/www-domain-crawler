# Domain Tree Viewer - User Guide

## Overview
The Domain Tree Viewer provides a beautiful, interactive visualization of discovered domains organized in a hierarchical tree structure based on their discovery relationships.

## Features

### 🌲 Visual Tree Display
- **ASCII tree graphics** using Spectre.Console
- **Color-coded information** for easy reading
- **Icons** showing WHOIS status (✓ = has info, ○ = no info)
- **Hierarchical structure** showing discovery levels

### 📊 Domain Information Display
For each domain in the tree, you can see:
- **Domain name** with status icon
- **Owner information** (if available)
- **Expiration date** with color-coded warnings:
  - 🔴 Red: Expires in < 30 days
  - 🟡 Yellow: Expires in 30-90 days
  - 🟢 Green: Expires in > 90 days
- **Registrar** information

### 📈 Tree Statistics
- Total domains in tree
- Domains with WHOIS information
- Domains without WHOIS information
- Maximum depth level reached

## Usage Methods

### 1. Interactive Menu Mode (Recommended)

Start the application without arguments:
```bash
dotnet run
```

Then select "🌲 View domain tree" from the menu.

### 2. Direct Command

View the tree viewer directly:
```bash
dotnet run --tree
```

### 3. After Mining Session

After completing a mining session in interactive mode, you'll return to the main menu where you can select "View domain tree".

## How It Works

### Tree Structure

The tree organizes domains based on their **source URL** relationship:

```
Root Domain (the site you mined)
└── Level 1 (domains found on root domain)
    ├── Domain A ✓
    ├── Domain B ○
    └── Domain C ✓
        └── Level 2 (domains found on Domain C's links)
            ├── Domain D ✓
            └── Domain E ○
```

### Domain Selection

1. The application shows you a list of **top-level domains** (root domains that were mined)
2. You select which root domain's tree you want to view
3. The tree displays all domains discovered from that root domain's source URL

### Example Output

```
┌─Root Domain Information───────────┐
│ Domain Tree for: example.com      │
│ Source URL: https://example.com   │
│ Discovery Level: 0                │
│ Discovered: 2025-10-19 10:30:45   │
└───────────────────────────────────┘

example.com ✓
└── Level 1 (25 domains)
    ├── github.com ✓ | Owner: GitHub, Inc. | Expires: 2026-10-09 (355 days) | Registrar: MarkMonitor, Inc.
    ├── stackoverflow.com ✓ | Owner: Stack Exchange, Inc. | Expires: 2026-05-12 (205 days)
    ├── reddit.com ✓ | Owner: Reddit, Inc. | Expires: 2025-12-01 (43 days)
    └── wikipedia.org ✓ | Owner: Wikimedia Foundation | Registrar: MarkMonitor, Inc.

┌─Tree Statistics───────────┐
│ Total Domains: 26         │
│ With WHOIS Info: 24       │
│ Without WHOIS Info: 2     │
│ Max Depth Level: 1        │
└───────────────────────────┘
```

## Understanding the Display

### Icons
- **✓** (green checkmark) = Domain has WHOIS information
- **○** (gray circle) = Domain has no WHOIS information

### Colors
- **Cyan** = Domain names
- **Green** = Owner information, success messages
- **Yellow** = Level labels, warnings
- **Blue** = Registrar information
- **Red** = Urgent expiration warnings
- **Grey** = Metadata, less important information

### Tree Limitations
- Maximum **50 domains per level** shown (to maintain readability)
- If more than 50 domains exist at a level, a "... and X more domains" message appears

## Tips

### 1. Best for Hierarchical Mining
The tree view works best when you've mined to depth level 1 or 2:
```bash
dotnet run https://example.com 2
```

### 2. Multiple Mining Sessions
If you've mined multiple different root domains, you'll be able to select which one to view:
- example.com tree
- github.com tree
- reddit.com tree
- etc.

### 3. Filtering Views
Currently, the tree shows all domains from a selected root. Future versions may include:
- Filter by TLD (.com, .org, etc.)
- Filter by WHOIS status
- Search for specific domains

### 4. Export Options
While the current version displays in the console, you can:
- Take screenshots of the tree
- Redirect output to a file (though formatting may be lost)
- Use the database directly for programmatic access

## Navigation

### In Interactive Mode
- Use **arrow keys** to navigate menus
- Press **Enter** to select
- Press **any key** to continue after viewing a tree

### Keyboard Shortcuts
- When selecting a domain: Use **arrow keys** or type to search
- In the main menu: Type the number or use arrows

## Troubleshooting

### "No domains found in the database"
**Solution**: Mine some websites first using the "Start new mining session" option.

### "No child domains found for this root domain"
**Reason**: The selected domain was mined at level 0, or all discovered domains were the same as the root.
**Solution**: Mine the domain again with a higher level (1 or 2).

### Tree looks garbled
**Reason**: Console window is too narrow or doesn't support Unicode.
**Solution**: 
- Widen your console window
- Use a modern terminal (Windows Terminal, iTerm2, etc.)
- Ensure UTF-8 encoding is enabled

### Domain information truncated
**Reason**: Very long owner names or registrar names are truncated to maintain tree readability.
**Solution**: Use "View database statistics" or query the SQLite database directly for full information.

## Advanced Usage

### Viewing Multiple Trees
You can view multiple trees in one session:
1. Select "View domain tree"
2. Choose a domain
3. View the tree
4. Return to main menu
5. Select "View domain tree" again
6. Choose a different domain

### Comparing Trees
To compare trees from different mining sessions:
1. Note the statistics from one tree
2. Return to menu
3. View another tree
4. Compare the statistics and structure

### Database Queries
For programmatic access to tree data:

```sql
-- Get all domains from a specific source
SELECT * FROM Domains 
WHERE SourceUrl = 'https://example.com'
ORDER BY DiscoveryLevel, DomainName;

-- Count domains by level for a source
SELECT DiscoveryLevel, COUNT(*) as Count
FROM Domains
WHERE SourceUrl = 'https://example.com'
GROUP BY DiscoveryLevel;
```

## Performance Notes

- Tree generation is **fast** for up to 1000 domains
- For very large trees (10,000+ domains), there may be a slight delay
- The display is **limited to 50 domains per level** for readability
- Tree statistics are calculated efficiently using database queries

## Future Enhancements

Planned features for future versions:
- **Export to HTML** with interactive collapsible nodes
- **Export to JSON** for integration with other tools
- **Search functionality** within the tree
- **Filter options** (by TLD, expiration date, etc.)
- **Comparison mode** to compare two trees side-by-side
- **Graph visualization** showing domain relationships
- **Zoom levels** to show more or fewer domains

## Related Commands

```bash
# Mine and then view tree
dotnet run https://example.com 2
# After mining completes, choose "View domain tree" from menu

# View tree of existing data
dotnet run --tree

# View statistics
dotnet run
# Then select "View database statistics"

# Export data for custom visualization
sqlite3 siteminer.db ".mode json" "SELECT * FROM Domains"
```

## Examples

### Example 1: News Site Mining
```bash
dotnet run https://news.ycombinator.com 1
# Then select "View domain tree" to see all domains linked from HN
```

### Example 2: Corporate Site Analysis
```bash
dotnet run https://company.com 2
# View tree to see:
# - Partner domains
# - Social media domains
# - CDN domains
# - Analytics domains
```

### Example 3: Research & Analysis
```bash
# Mine multiple related sites
dotnet run https://university.edu 1
dotnet run https://research-lab.org 1

# View trees for both to compare
# Look for common domains, partners, etc.
```

## Accessibility

- Uses **Unicode box-drawing characters** for tree lines
- **Color-blind friendly** - information not conveyed by color alone
- **Text-based** - works with screen readers
- **Keyboard-only navigation** - no mouse required

## Summary

The Domain Tree Viewer transforms raw domain discovery data into a beautiful, hierarchical visualization that makes it easy to:
- Understand domain relationships
- Identify important domains quickly
- Track WHOIS information visually
- Analyze the structure of web crawling results

Perfect for security researchers, system administrators, and anyone analyzing web domain relationships!
