using UnityEngine;

namespace ModernVRCity
{
    /// <summary>
    /// Drives a car around a closed loop of points (the ring road). The car slows down and
    /// stops for the car in front of it and for the player, then pulls away again.
    /// </summary>
    public class CarDriver : MonoBehaviour
    {
        public Vector3[] path;
        public float cruiseSpeed = 8f;
        public float acceleration = 3f;
        public float braking = 9f;
        public float detectDistance = 9f;
        public Transform[] wheels;
        public float wheelRadius = 0.35f;
        [SerializeField] float startDistance;

        int segment;
        float segmentPosition;
        float speed;

        static readonly RaycastHit[] Hits = new RaycastHit[16];

        public void SetStartDistance(float distance)
        {
            startDistance = distance;
            PlaceAtStart();
        }

        void Start()
        {
            PlaceAtStart();
            speed = cruiseSpeed * 0.5f;
        }

        void PlaceAtStart()
        {
            if (path == null || path.Length < 2) return;
            segment = 0;
            segmentPosition = 0f;
            Advance(Mathf.Repeat(startDistance, TotalLength()));
            Vector3 position = PointAt(segment, segmentPosition);
            Vector3 look = Ahead(3f) - position;
            look.y = 0f;
            transform.position = position;
            if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(look);
        }

        void Update()
        {
            if (path == null || path.Length < 2) return;
            float dt = Time.deltaTime;

            float target = ObstacleAhead() ? 0f : cruiseSpeed;
            speed = Mathf.MoveTowards(speed, target, (target < speed ? braking : acceleration) * dt);
            Advance(speed * dt);

            Vector3 position = PointAt(segment, segmentPosition);
            Vector3 look = Ahead(3f) - position;
            look.y = 0f;
            transform.position = position;
            if (look.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-8f * dt));

            if (wheels != null)
            {
                float degrees = speed * dt / Mathf.Max(0.05f, wheelRadius) * Mathf.Rad2Deg;
                foreach (var wheel in wheels)
                    if (wheel != null) wheel.Rotate(degrees, 0f, 0f, Space.Self);
            }
        }

        bool ObstacleAhead()
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            int count = Physics.SphereCastNonAlloc(origin, 0.8f, transform.forward, Hits,
                detectDistance + 2.4f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var col = Hits[i].collider;
                if (col == null || col.transform.IsChildOf(transform)) continue;
                if (col is CharacterController) return true;               // the player
                if (col.GetComponentInParent<CarDriver>() != null) return true;  // another moving car
            }
            return false;
        }

        float SegmentLength(int i) => Vector3.Distance(path[i], path[(i + 1) % path.Length]);

        float TotalLength()
        {
            float total = 0f;
            for (int i = 0; i < path.Length; i++) total += SegmentLength(i);
            return Mathf.Max(total, 0.01f);
        }

        Vector3 PointAt(int i, float distance)
        {
            float length = SegmentLength(i);
            if (length < 1e-4f) return path[i];
            return Vector3.Lerp(path[i], path[(i + 1) % path.Length], distance / length);
        }

        void Advance(float distance)
        {
            int guard = 0;
            while (distance > 0f && guard++ < 1000)
            {
                float remaining = SegmentLength(segment) - segmentPosition;
                if (distance < remaining)
                {
                    segmentPosition += distance;
                    return;
                }
                distance -= remaining;
                segment = (segment + 1) % path.Length;
                segmentPosition = 0f;
            }
        }

        Vector3 Ahead(float distance)
        {
            int s = segment;
            float p = segmentPosition;
            int guard = 0;
            while (guard++ < 1000)
            {
                float remaining = SegmentLength(s) - p;
                if (distance < remaining) return PointAt(s, p + distance);
                distance -= remaining;
                s = (s + 1) % path.Length;
                p = 0f;
            }
            return path[s];
        }
    }
}
