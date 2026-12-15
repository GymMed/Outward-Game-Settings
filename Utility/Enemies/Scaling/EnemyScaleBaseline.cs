using UnityEngine;

namespace OutwardGameSettings.Utility.Enemies.Scaling
{
    public sealed class EnemyScaleBaseline : MonoBehaviour
    {
        public bool Captured;
        public float Height;
        public float Radius;
        public Vector3 Center;
        public float StepOffset;
        public Vector3 RootScale = Vector3.one;
    }
}
