using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ModernVRCity
{
    /// <summary>
    /// The "game" layer of the city: a self-guided tour. The player gets a message panel that
    /// floats in front of them, every landmark they reach is counted, and finishing all of
    /// them completes the tour.
    ///   B button (or Tab)  = show tour progress
    ///   Y button (or R)    = return to the park (start point)
    /// </summary>
    public class CityTourManager : MonoBehaviour
    {
        public VRCityPlayer player;
        public CityLandmark[] landmarks;
        public Transform toastRoot;
        public TMP_Text toastText;
        public float followDistance = 1.6f;
        public float heightOffset = -0.15f;
        public float messageDuration = 5f;

        int visitedCount;
        float hideTime;
        float nextCheck;
        bool completed;
        Vector3 spawnPosition;
        Quaternion spawnRotation;

        int Total => landmarks != null ? landmarks.Length : 0;

        void Start()
        {
            if (player != null)
            {
                spawnPosition = player.transform.position;
                spawnRotation = player.transform.rotation;
            }

            Show("<b>Welcome to Modern VR City</b>\n" +
                 $"Explore the district and find all {Total} landmarks.\n" +
                 "<size=80%>Left stick: walk (hold trigger to run)   Right stick: turn\n" +
                 "B: tour progress   Y: back to the park</size>", 12f);
            SnapToastInFront();
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.2f;
                CheckVisits();
            }

            if (ProgressPressed()) Show(ProgressText(), messageDuration);
            if (ReturnPressed()) ReturnToStart();
            if (player != null && player.transform.position.y < -10f) ReturnToStart();

            if (toastRoot != null)
            {
                bool visible = Time.time < hideTime;
                if (toastRoot.gameObject.activeSelf != visible) toastRoot.gameObject.SetActive(visible);
            }
        }

        void LateUpdate()
        {
            Transform head = HeadTransform();
            if (head == null || toastRoot == null || !toastRoot.gameObject.activeSelf) return;

            Vector3 target = TargetPosition(head);
            toastRoot.position = Vector3.Lerp(toastRoot.position, target, 1f - Mathf.Exp(-5f * Time.deltaTime));
            FaceHead(head);
        }

        public void Show(string message, float duration)
        {
            if (toastText != null) toastText.text = message;
            hideTime = Time.time + duration;
            if (toastRoot != null && !toastRoot.gameObject.activeSelf)
            {
                toastRoot.gameObject.SetActive(true);
                SnapToastInFront();
            }
        }

        void CheckVisits()
        {
            if (landmarks == null) return;
            Transform head = HeadTransform();
            if (head == null) return;

            Vector3 headPos = head.position;
            foreach (var landmark in landmarks)
            {
                if (landmark == null || landmark.visited) continue;
                Vector3 delta = landmark.transform.position - headPos;
                delta.y = 0f;
                if (delta.sqrMagnitude > landmark.visitRadius * landmark.visitRadius) continue;

                landmark.visited = true;
                visitedCount++;
                if (visitedCount >= Total && !completed)
                {
                    completed = true;
                    Show($"<b>{landmark.displayName}</b>\n<color=#7CFFB2>Tour complete! You visited all {Total} landmarks.</color>\n" +
                         "<size=80%>Keep exploring the city as long as you like.</size>", 10f);
                }
                else
                {
                    Show($"<b>{landmark.displayName}</b>\n<size=80%>{landmark.description}</size>\n" +
                         $"<color=#7FD8FF>Landmark {visitedCount} / {Total}</color>", messageDuration);
                }
            }
        }

        string ProgressText()
        {
            if (completed) return $"<b>Tour complete</b>\nAll {Total} landmarks visited.";
            string next = "";
            Transform head = HeadTransform();
            float best = float.MaxValue;
            if (landmarks != null && head != null)
            {
                foreach (var landmark in landmarks)
                {
                    if (landmark == null || landmark.visited) continue;
                    float d = Vector3.Distance(landmark.transform.position, head.position);
                    if (d < best)
                    {
                        best = d;
                        next = landmark.displayName;
                    }
                }
            }
            string hint = string.IsNullOrEmpty(next) ? "" : $"\n<size=80%>Nearest unvisited: {next} ({best:0} m)</size>";
            return $"<b>City Tour</b>\nVisited {visitedCount} of {Total} landmarks.{hint}";
        }

        void ReturnToStart()
        {
            if (player == null) return;
            player.TeleportTo(spawnPosition, spawnRotation);
            Show("Back at Central Park.", 2.5f);
            SnapToastInFront();
        }

        Transform HeadTransform()
        {
            if (player != null) return player.Head;
            return Camera.main != null ? Camera.main.transform : null;
        }

        Vector3 TargetPosition(Transform head)
        {
            Vector3 forward = head.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();
            return head.position + forward * followDistance + Vector3.up * heightOffset;
        }

        void SnapToastInFront()
        {
            Transform head = HeadTransform();
            if (head == null || toastRoot == null) return;
            toastRoot.position = TargetPosition(head);
            FaceHead(head);
        }

        void FaceHead(Transform head)
        {
            Vector3 away = toastRoot.position - head.position;
            away.y = 0f;
            if (away.sqrMagnitude > 1e-4f) toastRoot.rotation = Quaternion.LookRotation(away);
        }

        static bool ProgressPressed()
        {
            bool pressed = OVRInput.GetDown(OVRInput.RawButton.B);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) pressed = true;
#endif
            return pressed;
        }

        static bool ReturnPressed()
        {
            bool pressed = OVRInput.GetDown(OVRInput.RawButton.Y);
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) pressed = true;
#endif
            return pressed;
        }
    }
}
