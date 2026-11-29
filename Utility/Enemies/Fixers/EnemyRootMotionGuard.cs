using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Fixers
{
    /// <summary>
    /// Future fixer: suppresses Animator root motion for a short window after spawn/enable.
    /// Not attached/wired by runtime yet.
    /// </summary>
    public class EnemyRootMotionGuard : MonoBehaviour
    {
        [SerializeField] private float suppressSeconds = 5f;
        [SerializeField] private bool persistent;

        private float _suppressUntilRealtime;
        private Character _character;
        private Animator _animator;

        private void Awake()
        {
            _character = GetComponent<Character>();
            _animator = _character != null ? _character.Animator : GetComponent<Animator>();
            Arm();
        }

        private void OnEnable()
        {
            Arm();
            ApplySuppression();
        }

        private void LateUpdate()
        {
            ApplySuppression();
        }

        public void Configure(float seconds, bool persistentMode)
        {
            suppressSeconds = Mathf.Max(0f, seconds);
            persistent = persistentMode;
            Arm();
        }

        private void Arm()
        {
            _suppressUntilRealtime = Time.realtimeSinceStartup + Mathf.Max(0f, suppressSeconds);
        }

        private void ApplySuppression()
        {
            if (_animator == null)
                _animator = _character != null ? _character.Animator : GetComponent<Animator>();

            if (_animator == null)
                return;

            if (!persistent && Time.realtimeSinceStartup > _suppressUntilRealtime)
                return;

            if (_animator.applyRootMotion)
                _animator.applyRootMotion = false;
        }
    }
}
