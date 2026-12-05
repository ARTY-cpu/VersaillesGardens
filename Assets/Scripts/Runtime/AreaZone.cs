using UnityEngine;

namespace Versailles
{
    /// <summary>A named area of the garden. The UI shows the area the visitor is standing in.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class AreaZone : MonoBehaviour
    {
        public string areaName = "Area";
        [TextArea] public string description = "";
        public int priority = 0;

        BoxCollider box;
        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }

        public bool Contains(Vector3 worldPos)
        {
            if (!box) box = GetComponent<BoxCollider>();
            Vector3 local = transform.InverseTransformPoint(worldPos) - box.center;
            Vector3 h = box.size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }
    }
}
