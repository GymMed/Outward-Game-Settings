using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Marks a character whose saved skills have already been claimed by the deferred
    /// restore-skill coroutine. The marker persists after the coroutine ends so a second
    /// apply pass cannot wire duplicate AI skill conditions.
    /// </summary>
    internal sealed class EnemySkillRestoreMarker : MonoBehaviour
    {
    }
}
