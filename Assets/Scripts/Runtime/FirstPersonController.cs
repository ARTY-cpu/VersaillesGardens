using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// Continuous first-person walking (the chosen locomotion technique).
    /// WASD / ZQSD / arrow keys to walk, mouse to look, Shift to walk faster.
    /// Movement is smoothed (acceleration) and there is no head-bob, to keep it comfortable.
    /// Stairs are handled by invisible ramp colliders, so the camera glides instead of bumping.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        public Transform cameraPivot;

        [Header("Movement")]
        public float walkSpeed = 4.5f;
        public float fastSpeed = 9f;
        public float acceleration = 12f;
        public float gravity = 20f;

        [Header("Look")]
        public float mouseSensitivity = 2.2f;
        public float minPitch = -80f, maxPitch = 80f;

        public bool InputEnabled { get; set; }
        public bool IsFast { get; private set; }
        public float CurrentSpeed => new Vector3(velocity.x, 0, velocity.z).magnitude;

        CharacterController controller;
        Vector3 velocity;
        float yaw, pitch;
        Vector3 spawnPosition; float spawnYaw;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            spawnPosition = transform.position; spawnYaw = yaw;
            if (cameraPivot) pitch = cameraPivot.localEulerAngles.x;
        }

        public void SetSensitivity(float s) => mouseSensitivity = Mathf.Clamp(s, 0.2f, 10f);

        void Update()
        {
            Vector2 move = Vector2.zero;
            if (InputEnabled)
            {
                // Accept both QWERTY (WASD) and AZERTY (ZQSD) layouts, plus arrows.
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) move.y += 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1;
                if (move.sqrMagnitude > 1) move.Normalize();

                float mx = Input.GetAxisRaw("Mouse X");
                float my = Input.GetAxisRaw("Mouse Y");
                yaw += mx * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - my * mouseSensitivity, minPitch, maxPitch);

                if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) SetSensitivity(mouseSensitivity * 1.2f);
                if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) SetSensitivity(mouseSensitivity / 1.2f);
            }

            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0, 0);

            IsFast = InputEnabled && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            float speed = IsFast ? fastSpeed : walkSpeed;
            Vector3 wish = (transform.forward * move.y + transform.right * move.x) * speed;

            Vector3 horizontal = new Vector3(velocity.x, 0, velocity.z);
            horizontal = Vector3.MoveTowards(horizontal, wish, acceleration * speed * Time.deltaTime / Mathf.Max(walkSpeed, 0.01f));

            if (controller.isGrounded && velocity.y < 0) velocity.y = -2f; // keep snapped to ground / ramps
            else velocity.y -= gravity * Time.deltaTime;

            velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
            controller.Move(velocity * Time.deltaTime);

            // Safety net: if something goes wrong and the visitor falls out of the world, bring them back.
            if (transform.position.y < -40f) Teleport(spawnPosition, spawnYaw);
        }

        public void Teleport(Vector3 position, float newYaw)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            yaw = newYaw;
            pitch = 0;
            velocity = Vector3.zero;
        }
    }
}
