using OutwardGameSettings.Utility.Logging;
using SideLoader;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OutwardGameSettings.Utility.Enemies.Defense.Stats
{
    /// <summary>
    /// Wraps natural-immunity tags (Bleeding, Poison, Burning). Tags are validated through
    /// <see cref="CustomItems.GetTag(string,bool)"/>; unknown tags are logged by SideLoader itself
    /// (logging=true) and still kept so nothing is silently dropped. Order is not significant.
    /// </summary>
    public sealed class StatusImmunity
    {
        /// <summary>
        /// Empty profile. Returns a fresh instance so callers can freely mutate a default profile
        /// without polluting every other enemy (the old shared static instance was mutable).
        /// </summary>
        public static StatusImmunity None => new StatusImmunity();

        // Public list field so XmlSerializer persists immunity tags with the spawn record.
        public List<string> Tags = new List<string>();

        public int Count => Tags.Count;

        /// <summary>Adds a tag, validating it via SideLoader. Unknown tags are logged, not rejected.</summary>
        public void Add(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return;

            var normalized = tag.Trim();
            if (Contains(normalized))
                return;

            try
            {
                // logging:true makes SideLoader log unknown/invalid tags on its own.
                CustomItems.GetTag(normalized, logging: true);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, $"StatusImmunity tag validation failed for '{normalized}'");
            }

            Tags.Add(normalized);
        }

        public bool Contains(string tag)
            => !string.IsNullOrWhiteSpace(tag)
                && Tags.Any(existing => string.Equals(existing, tag.Trim(), StringComparison.OrdinalIgnoreCase));

        public List<string> ToList()
            => new List<string>(Tags);

        public StatusImmunity Clone()
        {
            var clone = new StatusImmunity();
            clone.Tags.AddRange(Tags);
            return clone;
        }

        public static StatusImmunity From(params string[] tags)
        {
            var result = new StatusImmunity();
            if (tags != null)
            {
                foreach (string tag in tags)
                    result.Add(tag);
            }
            return result;
        }
    }
}
