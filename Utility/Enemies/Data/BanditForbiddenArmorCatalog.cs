using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Data
{
    /// <summary>
    /// Bandit-only forbidden armor IDs. Separate from <see cref="Enums.TroglodyteArmorCatalog"/>
    /// because these are invalid/empty visual items, not troglodyte cosmetics.
    /// </summary>
    public static class BanditForbiddenArmorCatalog
    {
        /// <summary>Empty helmet visual placeholder; must never be assigned to bandits.</summary>
        public const int EmptyHelmetId = 3200001; // 3200001_EmptyHelm_e_v

        private static readonly HashSet<int> _forbiddenArmorIds = new HashSet<int>
        {
            EmptyHelmetId
        };

        public static IReadOnlyCollection<int> ForbiddenArmorIds => _forbiddenArmorIds;

        public static bool IsForbidden(int itemId) => _forbiddenArmorIds.Contains(itemId);
    }
}
