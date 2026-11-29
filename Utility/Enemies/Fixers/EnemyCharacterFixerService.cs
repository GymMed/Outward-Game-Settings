using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Architecture for future managed-enemy fixers. Intentionally NOT wired into runtime yet.
    /// Inspired by OutwardCharacterDialogues CharacterFixerHelper, but local and dependency-free.
    /// </summary>
    public static class EnemyCharacterFixerService
    {
        public static void AttachManagedFixers(Character character, bool isRestoreSpawn)
        {
            if (character == null)
                return;

            // Not attached by default. When wiring is approved, these can be enabled selectively.
            TryAdd<EnemyRootMotionGuard>(character.gameObject);
            TryAdd<EnemyEquipmentVisualGuard>(character.gameObject);
            TryAdd<EnemyRestoreAnimGuard>(character.gameObject);

            if (isRestoreSpawn)
            {
                // Restore-specific guards can be configured here.
            }
        }

        private static T TryAdd<T>(GameObject go) where T : Component
        {
            if (go == null)
                return null;

            T existing = go.GetComponent<T>();
            if (existing != null)
                return existing;

            return go.AddComponent<T>();
        }
    }
}
