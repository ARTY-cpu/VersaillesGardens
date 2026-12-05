using UnityEngine;

namespace Versailles
{
    /// <summary>Rotates and bobs an object (used for the floating markers above valves).</summary>
    public class Spinner : MonoBehaviour
    {
        public float degreesPerSecond = 90f;
        public float bobAmplitude = 0.15f;
        public float bobSpeed = 2f;
        Vector3 basePos;
        void Start() => basePos = transform.localPosition;
        void Update()
        {
            transform.Rotate(0, degreesPerSecond * Time.deltaTime, 0, Space.World);
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        }
    }
}
