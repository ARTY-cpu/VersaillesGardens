using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// Lightweight Built-in RP post-processing (ACES Filmic tonemapping, subtle warm bloom,
    /// color grading, and gentle vignette). WebGL-safe, zero external package dependencies.
    /// Press P during play to toggle on/off for comparison.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class LowPolyPostFX : MonoBehaviour
    {
        public Shader shader;
        public bool effectEnabled = true;

        [Range(0.7f, 1.6f)] public float exposure = 1.06f;
        [Range(0.5f, 2.0f)] public float bloomThreshold = 0.88f;
        [Range(0.0f, 0.8f)] public float bloomIntensity = 0.24f;
        [Range(0.7f, 1.4f)] public float saturation = 1.09f;
        [Range(0.8f, 1.3f)] public float contrast = 1.05f;
        [Range(0.0f, 0.5f)] public float vignette = 0.16f;
        [Range(-0.5f, 1.0f)] public float warmth = 0.30f;

        Material mat;

        void OnEnable()
        {
            if (!shader) shader = Shader.Find("Hidden/Versailles/PostFX");
        }

        void Update()
        {
            if (Application.isPlaying && Input.GetKeyDown(KeyCode.P))
                effectEnabled = !effectEnabled;
        }

        void OnDisable()
        {
            if (mat)
            {
                if (Application.isPlaying) Destroy(mat);
                else DestroyImmediate(mat);
                mat = null;
            }
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!effectEnabled)
            {
                Graphics.Blit(src, dst);
                return;
            }
            if (!shader) shader = Shader.Find("Hidden/Versailles/PostFX");
            if (!shader || !shader.isSupported)
            {
                Graphics.Blit(src, dst);
                return;
            }
            if (!mat) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

            mat.SetFloat("_Exposure", exposure);
            mat.SetFloat("_BloomThreshold", bloomThreshold);
            mat.SetFloat("_BloomIntensity", bloomIntensity);
            mat.SetFloat("_Saturation", saturation);
            mat.SetFloat("_Contrast", contrast);
            mat.SetFloat("_Vignette", vignette);
            mat.SetFloat("_Warmth", warmth);

            Graphics.Blit(src, dst, mat);
        }
    }
}
