using UnityEngine;
using UGraphics = UnityEngine.Graphics;

namespace OutwardGameSettings.Utility.Graphics.Fog
{
    /// <summary>
    /// Lightweight full-screen mist blur (shader-free). Downsamples and bilinearly upscales the image.
    /// Used for dense Foggy Spirits whiteout to soften distant silhouettes.
    /// </summary>
    public sealed class MistBlurEffect : MonoBehaviour
    {
        public bool Enabled;
        [Range(0f, 1f)]
        public float Intensity;
        [Range(1, 12)]
        public int MaxDownsample = 6;
        [Range(1, 3)]
        public int Passes = 2;

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!Enabled || Intensity <= 0.001f)
            {
                UGraphics.Blit(src, dst);
                return;
            }

            float t = Mathf.Clamp01(Intensity);
            int maxDown = Mathf.Clamp(MaxDownsample, 1, 12);
            int down = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1f, maxDown, t)), 1, 12);
            int passes = Mathf.Clamp(Passes, 1, 3);

            RenderTexture current = src;
            RenderTexture rt1 = null;
            RenderTexture rt2 = null;

            try
            {
                int w1 = Mathf.Max(1, src.width / down);
                int h1 = Mathf.Max(1, src.height / down);
                rt1 = RenderTexture.GetTemporary(w1, h1, 0, src.format);
                rt1.filterMode = FilterMode.Bilinear;
                rt1.wrapMode = TextureWrapMode.Clamp;
                UGraphics.Blit(src, rt1);
                current = rt1;

                if (passes >= 2)
                {
                    int down2 = Mathf.Max(1, Mathf.RoundToInt(down * 0.6f));
                    int w2 = Mathf.Max(1, src.width / down2);
                    int h2 = Mathf.Max(1, src.height / down2);
                    rt2 = RenderTexture.GetTemporary(w2, h2, 0, src.format);
                    rt2.filterMode = FilterMode.Bilinear;
                    rt2.wrapMode = TextureWrapMode.Clamp;
                    UGraphics.Blit(rt1, rt2);
                    current = rt2;
                }

                UGraphics.Blit(current, dst);
            }
            catch
            {
                UGraphics.Blit(src, dst);
            }
            finally
            {
                if (rt1 != null)
                    RenderTexture.ReleaseTemporary(rt1);
                if (rt2 != null)
                    RenderTexture.ReleaseTemporary(rt2);
            }
        }
    }
}
