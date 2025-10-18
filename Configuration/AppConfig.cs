using System;

namespace SiteMiner.Configuration
{
    /// <summary>
    /// Configuration settings for the Site Miner application
    /// </summary>
    public static class AppConfig
    {
        /// <summary>
        /// Maximum number of concurrent HTTP requests during crawling
        /// </summary>
        public const int MaxConcurrentRequests = 5;

        /// <summary>
        /// HTTP request timeout in seconds
        /// </summary>
        public const int RequestTimeoutSeconds = 10;

        /// <summary>
        /// Maximum number of links to follow from each page
        /// This prevents exponential growth of URLs to crawl
        /// </summary>
        public const int MaxLinksPerPage = 10;

        /// <summary>
        /// Maximum number of domains to retrieve WHOIS information for in a single run
        /// Set lower to avoid rate limiting from WHOIS servers
        /// </summary>
        public const int MaxWhoisQueriesPerRun = 20;

        /// <summary>
        /// Delay in milliseconds between WHOIS queries
        /// Helps avoid rate limiting
        /// </summary>
        public const int WhoisQueryDelayMs = 1000;

        /// <summary>
        /// Number of days before WHOIS information is considered stale
        /// </summary>
        public const int WhoisDataExpirationDays = 30;

        /// <summary>
        /// User agent string for HTTP requests
        /// </summary>
        public const string UserAgent = "Mozilla/5.0 (compatible; SiteMiner/1.0; +https://example.com/bot)";

        /// <summary>
        /// SQLite database filename
        /// </summary>
        public const string DatabaseFileName = "siteminer.db";
    }
}
