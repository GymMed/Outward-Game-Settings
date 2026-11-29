using System.Collections;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Future fixer: refreshes equipment visuals after spawn/restore settle.
    /// Not attached/wired by runtime yet.
    /// </summary>
    public class EnemyEquipmentVisualGuard : MonoBehaviour
    {
        [SerializeField] private float timeoutSeconds = 10f;
        [SerializeField] private float retryIntervalSeconds = 0.5f;

        private Coroutine _routine;
        private Character _character;

        private void Awake()
        {
            _character = GetComponent<Character>();
        }

        private void OnEnable()
        {
            if (_routine != null)
                StopCoroutine(_routine);
            _routine = StartCoroutine(RefreshRoutine());
        }

        private void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        private IEnumerator RefreshRoutine()
        {
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < timeoutSeconds)
            {
                if (_character == null)
                    yield break;

                if (!_character.IsDead && _character.gameObject.activeInHierarchy && _character.Initialized && _character.Animator != null && _character.Animator.isInitialized)
                {
                    TryRefresh();
                }

                yield return new WaitForSeconds(retryIntervalSeconds);
            }

            _routine = null;
        }

        private void TryRefresh()
        {
            try { _character.WeaponChanged(); } catch { /* ignore */ }
            try { _character.LeftHandChanged(); } catch { /* ignore */ }
        }
    }
}
