using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Marks a character that already has an OGS animation fix scheduled or applied.
    /// Kept separate from the attacher so it survives after the one-shot component is destroyed.
    /// </summary>
    internal sealed class EnemyAnimationFixMarker : MonoBehaviour
    {
    }
}
