using System;
using System.Collections;
using UnityEngine;
using OutwardGameSettings.Utility.Logging;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// One-shot lifecycle host for the OGS animation fallback. Mirrors SEP's component-based
    /// pattern: no work in Awake, bounded frame-based readiness checks, single execution, self-destruct.
    /// </summary>
    internal sealed class EnemyAnimationFixAttacher : MonoBehaviour
    {
        private const int MaxFrames = 120;

        private Character _character;
        private string _context;
        private bool _started;

        public void Initialize(Character character, string context)
        {
            _character = character;
            _context = context;
        }

        private void Start()
        {
            if (_started)
                return;

            _started = true;
            StartCoroutine(ApplyWhenReady());
        }

        private IEnumerator ApplyWhenReady()
        {
            for (int i = 0; i < MaxFrames; i++)
            {
                if (!IsUsable())
                {
                    ReleaseMarker();
                    yield break;
                }

                if (IsReady())
                    break;

                yield return null;
            }

            if (!IsUsable() || !IsReady())
            {
                ReleaseMarker();
                yield break;
            }

            // Let activation and SideLoader fixer coroutines take their frame before we touch animator state.
            yield return null;

            if (!IsUsable() || !IsReady())
            {
                ReleaseMarker();
                yield break;
            }

            if (!EnemyModCompatibility.ShouldApplyOgsAnimationFix(_character))
            {
                ReleaseMarker();
                yield break;
            }

            EnemyAnimationFixHelper.ApplyCore(_character, _context);
            Destroy(this);
        }

        private bool IsUsable()
        {
            return _character != null &&
                   !_character.IsDead &&
                   _character.gameObject.activeInHierarchy;
        }

        private bool IsReady()
        {
            try
            {
                if (!_character.Initialized || _character.Inventory == null)
                    return false;

                Animator animator = _character.Animator;
                if (animator == null || !animator.isInitialized)
                    return false;

                return NetworkLevelLoader.Instance == null || NetworkLevelLoader.Instance.IsOverallLoadingDone;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "IsReady probe failed");
                return false;
            }
        }

        private void ReleaseMarker()
        {
            try
            {
                if (_character != null)
                {
                    EnemyAnimationFixMarker marker = _character.GetComponent<EnemyAnimationFixMarker>();
                    if (marker != null)
                        Destroy(marker);
                }
            }
            catch (Exception ex) { LogService.LogException(ex, "animation attacher"); }

            Destroy(this);
        }
    }
}
