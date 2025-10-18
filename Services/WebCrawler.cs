using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using HtmlAgilityPack;
using SiteMiner.Models;

namespace SiteMiner.Services
{
    /// <summary>
    /// Service for crawling websites and extracting domain links
    /// Uses concurrent processing for better performance
    /// </summary>
    public class WebCrawler : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly ConcurrentDictionary<string, bool> _visitedUrls;
        private readonly SemaphoreSlim _semaphore;
        private const int MaxConcurrentRequests = 5;
        private const int RequestTimeoutSeconds = 10;

        public WebCrawler()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds)
            };
            
            // Set a user agent to avoid being blocked
            _httpClient.DefaultRequestHeaders.Add("User-Agent", 
                "Mozilla/5.0 (compatible; SiteMiner/1.0;)");
            
            _visitedUrls = new ConcurrentDictionary<string, bool>();
            _semaphore = new SemaphoreSlim(MaxConcurrentRequests);
        }

        /// <summary>
        /// Crawls a website to the specified depth level
        /// </summary>
        /// <param name="startUrl">Starting URL</param>
        /// <param name="maxLevel">Maximum depth level to crawl</param>
        /// <returns>Set of discovered domains</returns>
        public async Task<HashSet<string>> CrawlAsync(string startUrl, int maxLevel)
        {
            if (maxLevel < 0)
            {
                throw new ArgumentException("Max level must be non-negative", nameof(maxLevel));
            }

            var allDomains = new ConcurrentBag<string>();
            var queue = new Queue<(string Url, int Level)>();
            
            // Normalize and validate start URL
            if (!Uri.TryCreate(startUrl, UriKind.Absolute, out var startUri))
            {
                throw new ArgumentException("Invalid start URL", nameof(startUrl));
            }

            queue.Enqueue((startUrl, 0));
            _visitedUrls.TryAdd(startUrl, true);

            Console.WriteLine($"Starting crawl from: {startUrl}");
            Console.WriteLine($"Max depth level: {maxLevel}");

            while (queue.Count > 0)
            {
                var currentBatch = new List<(string Url, int Level)>();
                
                // Process URLs in batches for better performance
                while (queue.Count > 0 && currentBatch.Count < MaxConcurrentRequests)
                {
                    currentBatch.Add(queue.Dequeue());
                }

                var tasks = currentBatch.Select(async item =>
                {
                    var (url, level) = item;
                    
                    if (level > maxLevel)
                        return new List<string>();

                    await _semaphore.WaitAsync();
                    try
                    {
                        Console.WriteLine($"[Level {level}] Crawling: {url}");
                        
                        var links = await ExtractLinksAsync(url);
                        var domains = ExtractDomains(links);
                        
                        foreach (var domain in domains)
                        {
                            allDomains.Add(domain);
                        }

                        // Add new URLs to queue if we haven't reached max level
                        if (level < maxLevel)
                        {
                            foreach (var link in links.Take(10)) // Limit links per page
                            {
                                if (_visitedUrls.TryAdd(link, true))
                                {
                                    queue.Enqueue((link, level + 1));
                                }
                            }
                        }

                        return domains.ToList();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error crawling {url}: {ex.Message}");
                        return new List<string>();
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                });

                await Task.WhenAll(tasks);
            }

            return allDomains.ToHashSet();
        }

        /// <summary>
        /// Extracts all links from a webpage
        /// </summary>
        private async Task<List<string>> ExtractLinksAsync(string url)
        {
            var links = new List<string>();

            try
            {
                var html = await _httpClient.GetStringAsync(url);
                var htmlDoc = new HtmlDocument();
                htmlDoc.LoadHtml(html);

                var linkNodes = htmlDoc.DocumentNode.SelectNodes("//a[@href]");
                if (linkNodes == null)
                    return links;

                var baseUri = new Uri(url);

                foreach (var linkNode in linkNodes)
                {
                    var href = linkNode.GetAttributeValue("href", string.Empty);
                    
                    if (string.IsNullOrWhiteSpace(href))
                        continue;

                    // Convert relative URLs to absolute
                    if (Uri.TryCreate(baseUri, href, out var absoluteUri))
                    {
                        // Only include HTTP/HTTPS links
                        if (absoluteUri.Scheme == Uri.UriSchemeHttp || 
                            absoluteUri.Scheme == Uri.UriSchemeHttps)
                        {
                            links.Add(absoluteUri.ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error extracting links from {url}: {ex.Message}");
            }

            return links;
        }

        /// <summary>
        /// Extracts unique domain names from a list of URLs
        /// </summary>
        private HashSet<string> ExtractDomains(List<string> urls)
        {
            var domains = new HashSet<string>();

            foreach (var url in urls)
            {
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                {
                    var domain = uri.Host.ToLowerInvariant();
                    
                    // Remove 'www.' prefix for consistency
                    if (domain.StartsWith("www."))
                    {
                        domain = domain.Substring(4);
                    }

                    domains.Add(domain);
                }
            }

            return domains;
        }

        /// <summary>
        /// Disposes resources
        /// </summary>
        public void Dispose()
        {
            _httpClient?.Dispose();
            _semaphore?.Dispose();
        }
    }
}
