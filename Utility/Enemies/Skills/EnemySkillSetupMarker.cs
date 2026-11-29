using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Skills
{
    /// <summary>
    /// Marker added after enemy skill learn/AI attach/finalize has been scheduled/completed.
    /// Prevents duplicate deferred setup.
    /// </summary>
    public class EnemySkillSetupMarker : MonoBehaviour
    {
    }
}
