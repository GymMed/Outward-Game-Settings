using OutwardGameSettings.Managers;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Future fixer: reapplies one-shot animation stabilization on enable/reactivation.
    /// Not attached/wired by runtime yet. Intended for render-distance/culling reactivation cases.
    /// </summary>
    public class EnemyRestoreAnimGuard : MonoBehaviour
    {
        [SerializeField] private int retries = 6;
        [SerializeField] private float retryIntervalSeconds = 0.5f;

        private Character _character;
        private int _remainingRetries;
        private float _nextRetryRealtime;

        private void Awake()
        {
            _character = GetComponent<Character>();
            Arm();
        }

        private void OnEnable()
        {
            Arm();
            TryApply();
        }

        private void LateUpdate()
        {
            if (_remainingRetries <= 0)
                return;

            if (Time.realtimeSinceStartup < _nextRetryRealtime)
                return;

            TryApply();
        }

        private void Arm()
        {
            _remainingRetries = Mathf.Max(0, retries);
            _nextRetryRealtime = 0f;
        }

        private void TryApply()
        {
            if (_character == null)
                _character = GetComponent<Character>();

            if (_character == null || _character.IsDead)
            {
                _remainingRetries = 0;
                return;
            }

            EnemySpawnAnimationFixService.Apply(_character, _character.UID, SceneManagerHelper.ActiveSceneName);
            _remainingRetries--;
            _nextRetryRealtime = Time.realtimeSinceStartup + Mathf.Max(0.1f, retryIntervalSeconds);
        }
    }
}
