using OutwardGameSettings.Utility.Logging;
using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Scaling
{
    public static class EnemyScaleService
    {
        public static void Apply(Character character, Vector3 targetScale)
        {
            if (character == null)
                return;

            float uniformScale = targetScale.x;
            if (uniformScale <= 0f)
                return;

            // Ensure root scale is applied (SideLoader also applies it, but this keeps restore/reapply consistent).
            character.transform.localScale = targetScale;

            CharacterController controller = character.CharacterController;
            if (controller == null)
                return;

            EnemyScaleBaseline baseline = character.gameObject.GetComponent<EnemyScaleBaseline>();
            if (baseline == null)
                baseline = character.gameObject.AddComponent<EnemyScaleBaseline>();

            if (!baseline.Captured)
            {
                baseline.Captured = true;
                baseline.Height = controller.height;
                baseline.Radius = controller.radius;
                baseline.Center = controller.center;
                baseline.StepOffset = controller.stepOffset;
                baseline.RootScale = targetScale;
            }

            // Scale movement capsule proportionally so movement collision matches the scaled model/hitboxes.
            controller.height = Mathf.Max(0.1f, baseline.Height * uniformScale);
            controller.radius = Mathf.Max(0.05f, baseline.Radius * uniformScale);
            controller.center = baseline.Center * uniformScale;
            controller.stepOffset = Mathf.Max(0.01f, baseline.StepOffset * uniformScale);

#if DEBUG
            OutwardGameSettings.Log.LogMessage($"EnemyScaleService@Apply char='{character.Name}' uid='{character.UID}' scale={uniformScale:0.###} ccHeight={controller.height:0.###} ccRadius={controller.radius:0.###} ccCenter={controller.center} step={controller.stepOffset:0.###}");
#endif
        }
    }
}
