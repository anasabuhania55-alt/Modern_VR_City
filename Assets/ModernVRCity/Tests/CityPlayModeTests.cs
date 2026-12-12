using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ModernVRCity.Tests
{
    /// <summary>
    /// Play-mode checks of the city game logic (run from Window > General > Test Runner > PlayMode,
    /// or in batch mode with -runTests -testPlatform PlayMode).
    /// </summary>
    public class CityPlayModeTests
    {
        readonly List<string> errors = new List<string>();

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"{type}: {condition}");
        }

        [UnitySetUp]
        public IEnumerator LoadCity()
        {
            LogAssert.ignoreFailingMessages = true; // Meta/OpenXR log errors when no headset is connected
            errors.Clear();
            Application.logMessageReceived += OnLog;
            SceneManager.LoadScene("ModernVRCity");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Application.logMessageReceived -= OnLog;
            foreach (var e in errors) Debug.Log("[CityTest] logged " + e);
            yield return null;
        }

        void AssertNoGameErrors()
        {
            var ours = errors.FindAll(e =>
                !(e.Contains("OVR") || e.Contains("Oculus") || e.Contains("OpenXR") || e.Contains("XR") || e.Contains("Meta")));
            Assert.IsEmpty(ours, "Unexpected errors:\n" + string.Join("\n", ours));
        }

        [UnityTest]
        public IEnumerator PlayerStandsOnGroundAndTrafficDrives()
        {
            var player = Object.FindAnyObjectByType<VRCityPlayer>();
            Assert.IsNotNull(player, "Player missing");
            var cars = Object.FindObjectsByType<CarDriver>(FindObjectsSortMode.None);
            Assert.AreEqual(10, cars.Length, "expected 10 moving cars");
            var start = new Vector3[cars.Length];
            for (int i = 0; i < cars.Length; i++) start[i] = cars[i].transform.position;

            yield return new WaitForSeconds(3f);

            Assert.That(player.transform.position.y, Is.InRange(0.1f, 0.4f), "player should stand on the park path");
            int moved = 0;
            for (int i = 0; i < cars.Length; i++)
            {
                if (Vector3.Distance(start[i], cars[i].transform.position) > 5f) moved++;
                Assert.Less(Mathf.Abs(cars[i].transform.position.y), 0.05f, "cars stay on the road surface");
            }
            Assert.GreaterOrEqual(moved, 8, "cars should be driving around the ring road");
            AssertNoGameErrors();
        }

        [UnityTest]
        public IEnumerator CarBrakesForPlayerAndDrivesOn()
        {
            yield return new WaitForSeconds(0.5f);
            var player = Object.FindAnyObjectByType<VRCityPlayer>();
            var cars = Object.FindObjectsByType<CarDriver>(FindObjectsSortMode.None);

            CarDriver car = null;
            Vector3 blockPoint = Vector3.zero;
            for (int attempt = 0; attempt < 20 && car == null; attempt++)
            {
                foreach (var c in cars)
                {
                    if (StraightAhead(c, 9f, out blockPoint)) { car = c; break; }
                }
                if (car == null) yield return new WaitForSeconds(0.5f);
            }
            Assert.IsNotNull(car, "no car on a straight section found");

            player.TeleportTo(blockPoint + Vector3.up * 0.05f, Quaternion.identity);
            yield return new WaitForSeconds(2.5f);
            Vector3 a = car.transform.position;
            yield return new WaitForSeconds(1f);
            Vector3 b = car.transform.position;
            float gap = Vector3.Distance(new Vector3(b.x, 0f, b.z), new Vector3(player.transform.position.x, 0f, player.transform.position.z));
            Assert.Less(Vector3.Distance(a, b), 0.2f, "car should be waiting in front of the player");
            Assert.Greater(gap, 2.5f, "car should stop before reaching the player");

            player.TeleportTo(new Vector3(0f, 0.2f, 11f), Quaternion.Euler(0f, 180f, 0f));
            yield return new WaitForSeconds(2f);
            Assert.Greater(Vector3.Distance(b, car.transform.position), 2f, "car should drive on once the road is clear");
            AssertNoGameErrors();
        }

        [UnityTest]
        public IEnumerator VisitingLandmarkAdvancesTour()
        {
            yield return new WaitForSeconds(0.5f);
            var tour = Object.FindAnyObjectByType<CityTourManager>();
            var player = Object.FindAnyObjectByType<VRCityPlayer>();
            Assert.IsNotNull(tour);
            Assert.AreEqual(10, tour.landmarks.Length, "8 buildings + market + park");

            var target = tour.landmarks[0];
            Assert.IsFalse(target.visited);
            // boards face -forward (towards the street): stand 2.5 m in front of it
            Vector3 p = target.transform.position - target.transform.forward * 2.5f + Vector3.up * 0.05f;
            player.TeleportTo(p, Quaternion.LookRotation(target.transform.forward));
            yield return new WaitForSeconds(0.8f);

            Assert.IsTrue(target.visited, "landmark should be marked visited");
            Assert.IsTrue(tour.toastRoot.gameObject.activeSelf, "tour message should be showing");
            StringAssert.Contains(target.displayName, tour.toastText.text);
            StringAssert.Contains("1 / 10", tour.toastText.text);
            AssertNoGameErrors();
        }

        [UnityTest]
        public IEnumerator BuildingsBlockThePlayer()
        {
            yield return new WaitForSeconds(0.3f);
            var player = Object.FindAnyObjectByType<VRCityPlayer>();
            var cc = player.GetComponent<CharacterController>();
            // Sidewalk in front of Azure Tower (front face at z = 11, away from its info board), walking north into it
            player.TeleportTo(new Vector3(-70f, 0.2f, 7f), Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                cc.Move(Vector3.forward * 3f * Time.deltaTime);
                yield return null;
            }
            Vector3 head = player.Head.position;
            Assert.Less(head.z, 11f, "player must not walk into the building");
            Assert.Greater(head.z, 9.5f, "player should reach the facade");
            AssertNoGameErrors();
        }

        /// <summary>Finds the point <paramref name="distance"/> metres ahead along the car's path and checks the path is straight.</summary>
        static bool StraightAhead(CarDriver car, float distance, out Vector3 point)
        {
            point = Vector3.zero;
            var path = car.path;
            Vector3 pos = car.transform.position;
            Vector3 fwd = car.transform.forward;
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < path.Length; i++)
            {
                float d = (path[i] - pos).sqrMagnitude;
                if (d < best && Vector3.Dot(path[i] - pos, fwd) > 0f) { best = d; nearest = i; }
            }
            // the car is on the segment that ends at the nearest point ahead of it
            Vector3 a = path[(nearest - 1 + path.Length) % path.Length], b = path[nearest];
            Vector3 dir = (b - a).normalized;
            if (Vector3.Angle(dir, fwd) > 3f) return false;
            float remaining = Vector3.Distance(pos, b);
            if (remaining < distance + 6f) return false;
            point = pos + dir * distance;
            point.y = 0f;
            return true;
        }
    }
}
