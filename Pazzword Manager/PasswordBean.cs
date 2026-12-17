using CsvHelper;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Pazzword_Manager
{
    [CsvRecord]
    public partial class PasswordBean
    {
        private static readonly HashSet<string> MultiTenantHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "github.io", "gitlab.io", "blogspot.com", "wordpress.com", "wixsite.com",
            "squarespace.com", "myshopify.com", "herokuapp.com", "netlify.app", "vercel.app",
            "pages.dev", "azurewebsites.net", "appspot.com", "web.app", "firebaseapp.com",
            "cloudfront.net", "sharepoint.com", "force.com", "salesforce.com", "slack.com",
            "zendesk.com", "atlassian.net", "okta.com", "auth0.com", "shopify.com"
        };

        private static readonly HashSet<string> CountrySecondLevelDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "co", "com", "net", "org", "gov", "edu", "ac", "mil",
            "ne", "or", "go", "gr", "gob", "gouv",
            "gc", "ab", "bc", "mb", "nb", "nf", "nl", "ns", "nt", "nu", "on", "pe", "qc", "sk", "yk",
            "asn", "id", "ltd", "plc", "me", "nhs", "sch", "nic", "res", "firm", "gen", "ind", "nom", "rec", "store", "web", "info", "pro", "int"
        };

        // default constructor required for DataGrid to be able to use this object in an observable collection
        public PasswordBean()
        {
            dirty = false;
            rowid = -1;
            datum = DateTime.Now;
        }

        public int rowid { get; set; }

        [CsvIgnore]
        public bool dirty { get; set; }

        public string name { set; get; }
        public string uri { set; get; }
        public string username { set; get; }
        public string password { set; get; }

        public string group { set; get; }
        public string notes { set; get; }
        public DateTime datum { set; get; }
        public string dats { set; get; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm tt");

        internal void TouchDate()
        {
            datum = DateTime.Now;
            dats = datum.ToString("yyyy-MM-dd HH:mm tt");
        }

        internal void NormalizeImportedMetadata()
        {
            // Never carry a foreign database's rowid into the local database
            rowid = -1;
            dirty = false;

            if (datum == default(DateTime))
            {
                if (!string.IsNullOrWhiteSpace(dats)
                    && (DateTime.TryParseExact(dats.Trim(), "yyyy-MM-dd HH:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed)
                        || DateTime.TryParse(dats.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                        || DateTime.TryParse(dats.Trim(), out parsed)))
                {
                    datum = parsed;
                }
                else
                {
                    datum = DateTime.Now;
                }
            }

            dats = datum.ToString("yyyy-MM-dd HH:mm tt");
        }

        internal bool IsBlank()
        {
            return string.IsNullOrWhiteSpace(name)
                && string.IsNullOrWhiteSpace(uri)
                && string.IsNullOrWhiteSpace(username)
                && string.IsNullOrWhiteSpace(password)
                && string.IsNullOrWhiteSpace(group)
                && string.IsNullOrWhiteSpace(notes);
        }

        internal PasswordBean Clone()
        {
            return new PasswordBean
            {
                rowid = this.rowid,
                dirty = this.dirty,
                name = this.name,
                uri = this.uri,
                username = this.username,
                password = this.password,
                group = this.group,
                notes = this.notes,
                datum = this.datum,
                dats = this.dats
            };
        }

        internal void CopyEditableFieldsFrom(PasswordBean source)
        {
            if (source == null)
                return;

            name = source.name;
            uri = source.uri;
            username = source.username;
            password = source.password;
            group = source.group;
            notes = source.notes;
            datum = source.datum;
            dats = source.dats;
        }

        internal bool SameTime(PasswordBean b)
        {
            return b != null && b.datum.Ticks == this.datum.Ticks;
        }

        internal static string ExtractWebsiteKey(string uri)
        {
            if (string.IsNullOrWhiteSpace(uri))
                return string.Empty;

            string trimmed = uri.Trim();

            // Preserve Windows drive or UNC paths as-is (lowercased)
            if (trimmed.Contains('\\') || (trimmed.Length >= 2 && char.IsLetter(trimmed[0]) && trimmed[1] == ':'))
                return trimmed.TrimEnd('\\').ToLowerInvariant();

            string candidate = trimmed;
            if (!candidate.Contains("://"))
            {
                if (candidate.Contains(' '))
                    return trimmed.ToLowerInvariant();
                candidate = "https://" + candidate;
            }

            if (!Uri.TryCreate(candidate, UriKind.Absolute, out Uri parsed) || string.IsNullOrEmpty(parsed.Host))
                return trimmed.TrimEnd('/').ToLowerInvariant();

            string host = parsed.Host.TrimEnd('.').ToLowerInvariant();
            string portSuffix = (!parsed.IsDefaultPort && parsed.Port > 0) ? ":" + parsed.Port : string.Empty;

            if (parsed.HostNameType == UriHostNameType.IPv4
                || parsed.HostNameType == UriHostNameType.IPv6
                || host == "localhost")
            {
                return host + portSuffix;
            }

            if (host.StartsWith("www.", StringComparison.Ordinal) && host.IndexOf('.', 4) >= 0)
                host = host.Substring(4);

            string[] parts = host.Split('.');
            if (parts.Length >= 3)
            {
                string lastTwo = parts[parts.Length - 2] + "." + parts[parts.Length - 1];
                if (MultiTenantHosts.Contains(lastTwo))
                {
                    host = parts[parts.Length - 3] + "." + lastTwo;
                }
                else if (parts[parts.Length - 1].Length == 2 && CountrySecondLevelDomains.Contains(parts[parts.Length - 2]))
                {
                    host = parts[parts.Length - 3] + "." + lastTwo;
                }
                else
                {
                    host = lastTwo;
                }
            }

            return host + portSuffix;
        }

        private static string GetPrimaryDomainLabel(string siteKey)
        {
            if (string.IsNullOrEmpty(siteKey))
                return string.Empty;

            int colon = siteKey.IndexOf(':');
            string host = colon >= 0 ? siteKey.Substring(0, colon) : siteKey;
            int dot = host.IndexOf('.');
            return dot > 0 ? host.Substring(0, dot) : host;
        }

        private static string NormalizeAlphaNumeric(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (char.IsLetterOrDigit(c))
                    sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        internal string GetDuplicateMatchReason(PasswordBean other)
        {
            if (other == null || ReferenceEquals(this, other))
                return null;

            string userA = (this.username ?? string.Empty).Trim();
            string userB = (other.username ?? string.Empty).Trim();

            // Different non-empty usernames represent separate accounts on the same site (e.g. multiple Gmail or World of Tanks accounts)
            if (userA.Length > 0 && userB.Length > 0
                && !string.Equals(userA, userB, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string userSuffix = (userA.Length > 0 && userB.Length > 0)
                ? $" and username ({userA})"
                : string.Empty;

            string siteA = ExtractWebsiteKey(this.uri);
            string siteB = ExtractWebsiteKey(other.uri);

            if (!string.IsNullOrEmpty(siteA) && !string.IsNullOrEmpty(siteB)
                && string.Equals(siteA, siteB, StringComparison.OrdinalIgnoreCase))
            {
                return $"Same website ({siteA}){userSuffix}";
            }

            string nameA = (this.name ?? string.Empty).Trim();
            string nameB = (other.name ?? string.Empty).Trim();

            if (!string.IsNullOrEmpty(nameA) && !string.IsNullOrEmpty(nameB)
                && string.Equals(nameA, nameB, StringComparison.OrdinalIgnoreCase))
            {
                return $"Same name ({nameA}){userSuffix}";
            }

            // If one record is missing a URL, check if its name directly matches the other record's domain label (e.g. "LifeLabs" vs "lifelabs.com")
            if (string.IsNullOrEmpty(siteA) && !string.IsNullOrEmpty(siteB) && !string.IsNullOrEmpty(nameA))
            {
                string normName = NormalizeAlphaNumeric(nameA);
                string domainLabel = NormalizeAlphaNumeric(GetPrimaryDomainLabel(siteB));
                if (normName.Length >= 4 && string.Equals(normName, domainLabel, StringComparison.Ordinal))
                    return $"Same website ({siteB}){userSuffix}";
            }
            else if (string.IsNullOrEmpty(siteB) && !string.IsNullOrEmpty(siteA) && !string.IsNullOrEmpty(nameB))
            {
                string normName = NormalizeAlphaNumeric(nameB);
                string domainLabel = NormalizeAlphaNumeric(GetPrimaryDomainLabel(siteA));
                if (normName.Length >= 4 && string.Equals(normName, domainLabel, StringComparison.Ordinal))
                    return $"Same website ({siteA}){userSuffix}";
            }

            // If both lack website and name, fall back to matching non-empty username
            if (string.IsNullOrEmpty(siteA) && string.IsNullOrEmpty(siteB)
                && string.IsNullOrEmpty(nameA) && string.IsNullOrEmpty(nameB))
            {
                if (userA.Length > 0 && userB.Length > 0)
                    return $"Same username ({userA})";
            }

            return null;
        }

        internal bool SimilarData(PasswordBean current)
        {
            return GetDuplicateMatchReason(current) != null;
        }

        internal bool SameUsername(PasswordBean other)
        {
            if (other == null)
                return false;
            string a = (this.username ?? string.Empty).Trim();
            string b = (other.username ?? string.Empty).Trim();
            return a.Length > 0 && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        // Exact data match (excludes date/rowid)
        internal bool SameData(PasswordBean current)
        {
            if (current == null)
                return false;

            return same(current.name, this.name)
                && same(current.uri, this.uri)
                && same(current.username, this.username)
                && sameExact(current.password, this.password)
                && same(current.group, this.group)
                && same(current.notes, this.notes);
        }

        // Blank and null are treated as identical; line endings normalized for CSV round-trips
        private static bool same(string current, string other)
        {
            string a = (current ?? string.Empty).Replace("\r\n", "\n").Trim();
            string b = (other ?? string.Empty).Replace("\r\n", "\n").Trim();
            return string.Equals(a, b, StringComparison.Ordinal);
        }

        private static bool sameExact(string current, string other)
        {
            string a = current ?? string.Empty;
            string b = other ?? string.Empty;
            return string.Equals(a, b, StringComparison.Ordinal);
        }
    }
}

