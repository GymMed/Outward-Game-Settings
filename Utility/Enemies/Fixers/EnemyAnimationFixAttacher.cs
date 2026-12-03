using System;
using System.Collections;
using UnityEngine;
using OutwardGameSettings.Utility.Logging;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// One-shot lifecycle host for the OGS animation/equipment-visual fallback.
    /// Runs only when OCD/SEP is absent. Applies once when ready, then a single delayed settle pass.
    /// Avoids polling maintenance loops that cause load lag and can amplify unsafe refresh behavior.
    /// </summary>
    internal sealed class EnemyAnimationFixAttacher : MonoBehaviour
    {
        private const int MaxFrames = 120;
        private const float SettleDelaySeconds = 0.75f;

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

                if (CanApplyNow())
                    break;

                yield return null;
            }

            if (IsUsable() && CanApplyNow())
            {
                EnemyAnimationFixHelper.ApplyCore(_character, _context);
            }

            yield return new WaitForSeconds(SettleDelaySeconds);

            if (IsUsable())
            {
                try
                {
                    EnemyEquipmentVisualRefresher.Refresh(_character);
                }
                catch (Exception ex)
                {
                    LogService.LogException(ex, "EnemyAnimationFixAttacher@ApplyWhenReady settle");
                }
            }

            ReleaseMarker();
        }

        private bool IsUsable()
        {
            return _character != null && !_character.IsDead && _character.gameObject != null && _character.gameObject.activeInHierarchy;
        }

        private bool CanApplyNow()
        {
            if (!IsUsable())
                return false;

            try
            {
                return _character.Initialized && _character.Animator != null && _character.Animator.isInitialized;
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "animation readiness probe failed");
                return false;
            }
        }

        private void ReleaseMarker()
        {
            try
            {
                EnemyAnimationFixMarker marker = _character != null ? _character.GetComponent<EnemyAnimationFixMarker>() : GetComponent<EnemyAnimationFixMarker>();
                if (marker != null)
                    Destroy(marker);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "animation marker cleanup failed");
            }

            try
            {
                Destroy(this);
            }
            catch (Exception ex)
            {
                LogService.LogException(ex, "animation attacher cleanup failed");
            }
        }
    }
}
