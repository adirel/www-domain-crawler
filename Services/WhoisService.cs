using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Whois;

namespace SiteMiner.Services
{
    /// <summary>
    /// Service for retrieving WHOIS information for domains
    /// </summary>
    public class WhoisService
    {
        private readonly WhoisLookup _whoisLookup;

        public WhoisService()
        {
            _whoisLookup = new WhoisLookup();
        }

        /// <summary>
        /// Retrieves WHOIS information for a domain
        /// </summary>
        /// <param name="domain">Domain name (e.g., example.com)</param>
        /// <returns>WHOIS information</returns>
        public async Task<WhoisInfo> GetWhoisInfoAsync(string domain)
        {
            var whoisInfo = new WhoisInfo { Domain = domain };

            try
            {
                // Query WHOIS using the Whois library
                var response = await Task.Run(() => _whoisLookup.Lookup(domain));
                
                if (response == null || string.IsNullOrEmpty(response.Content))
                {
                    Console.WriteLine($"No WHOIS data found for {domain}");
                    return whoisInfo;
                }

                whoisInfo.RawResponse = response.Content;

                // Parse the response
                ParseWhoisResponse(response.Content, whoisInfo);

                Console.WriteLine($"Retrieved WHOIS info for {domain}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving WHOIS for {domain}: {ex.Message}");
            }

            return whoisInfo;
        }

        /// <summary>
        /// Parses WHOIS response text and extracts relevant information
        /// </summary>
        private void ParseWhoisResponse(string response, WhoisInfo whoisInfo)
        {
            if (string.IsNullOrWhiteSpace(response))
                return;

            var lines = response.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var trimmedLine = line.Trim();

                // Parse registrant/owner
                if (TryParseField(trimmedLine, new[] { "Registrant Name:", "Registrant:", "Registrant Organization:" }, out var owner))
                {
                    whoisInfo.Owner = owner;
                }

                // Parse registrar
                if (TryParseField(trimmedLine, new[] { "Registrar:", "Sponsoring Registrar:" }, out var registrar))
                {
                    whoisInfo.Registrar = registrar;
                }

                // Parse expiration date
                if (TryParseField(trimmedLine, new[] { "Expiry Date:", "Expiration Date:", "Registry Expiry Date:", "Expiration Time:" }, out var expiryStr))
                {
                    whoisInfo.ExpirationDate = ParseDate(expiryStr);
                }

                // Parse creation/registration date
                if (TryParseField(trimmedLine, new[] { "Creation Date:", "Created Date:", "Created:", "Registration Time:" }, out var createdStr))
                {
                    whoisInfo.RegistrationDate = ParseDate(createdStr);
                }
            }
        }

        /// <summary>
        /// Attempts to parse a field from a WHOIS line
        /// </summary>
        private bool TryParseField(string line, string[] fieldNames, out string value)
        {
            value = string.Empty;

            foreach (var fieldName in fieldNames)
            {
                if (line.StartsWith(fieldName, StringComparison.OrdinalIgnoreCase))
                {
                    value = line.Substring(fieldName.Length).Trim();
                    return !string.IsNullOrWhiteSpace(value);
                }
            }

            return false;
        }

        /// <summary>
        /// Parses a date string from various WHOIS formats
        /// </summary>
        private DateTime? ParseDate(string dateStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                return null;

            // Common WHOIS date formats
            var formats = new[]
            {
                "yyyy-MM-ddTHH:mm:ssZ",
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-dd",
                "dd-MMM-yyyy",
                "dd/MM/yyyy",
                "MM/dd/yyyy",
                "yyyy.MM.dd",
                "yyyyMMdd"
            };

            foreach (var format in formats)
            {
                if (DateTime.TryParseExact(dateStr, format, CultureInfo.InvariantCulture, 
                    DateTimeStyles.None, out var date))
                {
                    return date;
                }
            }

            // Try general parsing as fallback
            if (DateTime.TryParse(dateStr, out var parsedDate))
            {
                return parsedDate;
            }

            return null;
        }
    }

    /// <summary>
    /// Represents WHOIS information for a domain
    /// </summary>
    public class WhoisInfo
    {
        public string Domain { get; set; } = string.Empty;
        public string? Owner { get; set; }
        public string? Registrar { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public DateTime? RegistrationDate { get; set; }
        public string? RawResponse { get; set; }
    }
}
