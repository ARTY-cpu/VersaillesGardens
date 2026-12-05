using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// Top-down orthographic camera that follows the visitor and renders into the minimap texture.
    /// Fog and shadows are switched off only while this camera renders.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 120f;
        bool fog; float shadowDistance;

        void LateUpdate()
        {
            if (!target) return;
            transform.position = new Vector3(target.position.x, target.position.y + height, target.position.z);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f); // north-up map: +Z (towards the Grand Canal, west) is up
        }

        void OnPreRender()
        {
            fog = RenderSettings.fog; RenderSettings.fog = false;
            shadowDistance = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0;
        }

        void OnPostRender()
        {
            RenderSettings.fog = fog;
            QualitySettings.shadowDistance = shadowDistance;
        }
    }
}
