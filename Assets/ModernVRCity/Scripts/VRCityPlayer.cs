using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ModernVRCity
{
    /// <summary>
    /// First-person locomotion for Meta Quest 3 (Meta XR SDK / OVRInput):
    ///   Left thumbstick  = walk (relative to where you look), hold left trigger = run
    ///   Right thumbstick = snap turn (left / right)
    /// When no headset is active (editor without Link) it falls back to keyboard + mouse:
    ///   WASD / arrows = walk, Shift = run, Q / E = snap turn, hold right mouse = look around.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class VRCityPlayer : MonoBehaviour
    {
        [Header("Rig references (OVRCameraRig)")]
        public Transform head;           // OVRCameraRig/TrackingSpace/CenterEyeAnchor
        public Transform trackingSpace;  // OVRCameraRig/TrackingSpace

        [Header("Movement")]
        public float walkSpeed = 2.2f;
        public float runSpeed = 5f;
        public float gravity = -9.81f;
        [Range(0f, 0.5f)] public float stickDeadZone = 0.15f;

        [Header("Snap turn")]
        public float snapAngle = 45f;
        public float snapThreshold = 0.7f;
        public float snapReleaseThreshold = 0.3f;

        [Header("Desktop fallback (no headset)")]
        public float desktopEyeHeight = 1.7f;
        public float mouseSensitivity = 0.15f;

        CharacterController controller;
        float verticalVelocity;
        bool snapArmed = true;
        bool desktopMode;
        bool modeInitialized;
        float desktopPitch;

        public Transform Head => head != null ? head : transform;
        public bool DesktopMode => desktopMode;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            UpdateMode();
            FitCapsuleToHead();

            Vector2 move = Vector2.zero;
            bool run = false;
            float turnAxis = 0f;
            float snapDirection = 0f;

            if (!desktopMode)
            {
                move = OVRInput.Get(OVRInput.RawAxis2D.LThumbstick);
                run = OVRInput.Get(OVRInput.RawAxis1D.LIndexTrigger) > 0.5f ||
                      OVRInput.Get(OVRInput.RawButton.LThumbstick);
                turnAxis = OVRInput.Get(OVRInput.RawAxis2D.RThumbstick).x;
            }
            else
            {
                ReadDesktopInput(ref move, ref run, ref snapDirection);
            }

            // Snap turn (comfortable in VR, no smooth rotation sickness)
            if (snapArmed && Mathf.Abs(turnAxis) > snapThreshold)
            {
                snapDirection = Mathf.Sign(turnAxis);
                snapArmed = false;
            }
            else if (Mathf.Abs(turnAxis) < snapReleaseThreshold)
            {
                snapArmed = true;
            }
            if (snapDirection != 0f) Turn(snapDirection * snapAngle);

            // Walk relative to the head's yaw
            if (move.magnitude < stickDeadZone) move = Vector2.zero;
            Vector3 forward = Head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = transform.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            Vector3 velocity = forward * move.y + right * move.x;
            if (velocity.sqrMagnitude > 1f) velocity.Normalize();
            velocity *= run ? runSpeed : walkSpeed;

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -1f;
            else verticalVelocity += gravity * Time.deltaTime;
            velocity.y = verticalVelocity;

            controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>Moves the player instantly (used by "return to park" and fall protection).</summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        void UpdateMode()
        {
            bool xrActive = UnityEngine.XR.XRSettings.isDeviceActive;
            if (modeInitialized && xrActive == !desktopMode) return;

            modeInitialized = true;
            desktopMode = !xrActive;
            desktopPitch = 0f;
            if (trackingSpace != null)
            {
                // With a headset the floor-level tracking origin gives the real eye height.
                trackingSpace.localPosition = desktopMode ? new Vector3(0f, desktopEyeHeight, 0f) : Vector3.zero;
                trackingSpace.localRotation = Quaternion.identity;
            }
        }

        /// <summary>Keeps the collision capsule under the player's real head position (room-scale friendly).</summary>
        void FitCapsuleToHead()
        {
            Vector3 local = transform.InverseTransformPoint(Head.position);
            float height = Mathf.Clamp(local.y, 1.0f, 2.1f);
            controller.height = height;
            controller.center = new Vector3(local.x, height * 0.5f + controller.skinWidth, local.z);
        }

        void Turn(float angle)
        {
            controller.enabled = false;
            transform.RotateAround(Head.position, Vector3.up, angle);
            controller.enabled = true;
        }

        void ReadDesktopInput(ref Vector2 move, ref bool run, ref float snapDirection)
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
                run = keyboard.leftShiftKey.isPressed;
                if (keyboard.qKey.wasPressedThisFrame) snapDirection = -1f;
                if (keyboard.eKey.wasPressedThisFrame) snapDirection = 1f;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(0f, delta.x, 0f, Space.World);
                desktopPitch = Mathf.Clamp(desktopPitch - delta.y, -80f, 80f);
                if (trackingSpace != null) trackingSpace.localRotation = Quaternion.Euler(desktopPitch, 0f, 0f);
            }
#endif
        }
    }
}
