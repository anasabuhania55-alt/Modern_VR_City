using UnityEngine;

namespace ModernVRCity
{
    /// <summary>
    /// A point of interest in the city tour (each building, the market and the park).
    /// Walking within <see cref="visitRadius"/> of it marks it as visited.
    /// </summary>
    public class CityLandmark : MonoBehaviour
    {
        public string displayName = "Landmark";
        [TextArea(2, 5)] public string description;
        public float visitRadius = 7f;

        [System.NonSerialized] public bool visited;
    }
}
