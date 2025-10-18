using System;
using System.ComponentModel.DataAnnotations;

namespace SiteMiner.Models
{
    /// <summary>
    /// Represents a domain entity with WHOIS information
    /// </summary>
    public class Domain
    {
        /// <summary>
        /// Primary key
        /// </summary>
        [Key]
        public int Id { get; set; }

        /// <summary>
        /// Domain name (e.g., example.com)
        /// </summary>
        [Required]
        [MaxLength(255)]
        public string DomainName { get; set; } = string.Empty;

        /// <summary>
        /// Full URL where this domain was discovered
        /// </summary>
        [MaxLength(2048)]
        public string? SourceUrl { get; set; }

        /// <summary>
        /// Domain owner/registrant name
        /// </summary>
        [MaxLength(500)]
        public string? Owner { get; set; }

        /// <summary>
        /// Domain expiration date
        /// </summary>
        public DateTime? ExpirationDate { get; set; }

        /// <summary>
        /// Domain registration date
        /// </summary>
        public DateTime? RegistrationDate { get; set; }

        /// <summary>
        /// Registrar name
        /// </summary>
        [MaxLength(500)]
        public string? Registrar { get; set; }

        /// <summary>
        /// When this domain was first discovered by our crawler
        /// </summary>
        public DateTime DiscoveredAt { get; set; }

        /// <summary>
        /// When the WHOIS information was last updated
        /// </summary>
        public DateTime? LastUpdated { get; set; }

        /// <summary>
        /// Mining level at which this domain was discovered
        /// </summary>
        public int DiscoveryLevel { get; set; }
    }
}
