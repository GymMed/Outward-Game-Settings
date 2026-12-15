using System;
using System.Collections;
using UnityEngine;

namespace OutwardGameSettings.Utility.Helpers.Config
{
    public sealed class ConfigApplyDebouncer
    {
        private readonly MonoBehaviour _runner;
        private readonly float _delaySeconds;
        private readonly Action _applyAction;
        private Coroutine _pending;

        public ConfigApplyDebouncer(MonoBehaviour runner, Action applyAction, float delaySeconds = 0.25f)
        {
            _runner = runner;
            _applyAction = applyAction;
            _delaySeconds = Mathf.Max(0.05f, delaySeconds);
        }

        public void Request()
        {
            if (_runner == null || _applyAction == null)
                return;

            try
            {
                if (_pending != null)
                    _runner.StopCoroutine(_pending);
            }
            catch
            {
                // runner may be shutting down
            }

            _pending = _runner.StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(_delaySeconds);
            _pending = null;

            try
            {
                _applyAction();
            }
            catch (Exception ex)
            {
                OutwardGameSettings.LogMessage($"ConfigApplyDebouncer@Run failed: {ex.Message}");
#if DEBUG
                OutwardGameSettings.LogMessage(ex.ToString());
#endif
            }
        }
    }
}
