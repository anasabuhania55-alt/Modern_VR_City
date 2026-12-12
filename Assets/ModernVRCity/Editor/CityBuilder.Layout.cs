using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ModernVRCity.EditorTools
{
    public static partial class CityBuilder
    {
        // City grid (metres). Ring road + Main Street (z = 0) + two inner avenues (x = +-28).
        static readonly float[] RoadX = { -84f, -28f, 28f, 84f };
        static readonly float[] RoadZ = { -56f, 0f, 56f };
        const float RoadHalf = 5f;        // 10 m wide roads, one lane each way
        const float SlabTop = 0.15f;      // raised sidewalks / blocks
        const float CrossOffset = 7.5f;   // zebra crossings sit 7.5 m from the intersection centre
        static readonly Vector3 SpawnPoint = new Vector3(0f, SlabTop + 0.05f, 11f);

        static List<Vector3> reserved;    // spots kept free of street furniture (entrances, boards, arch)

        // ------------------------------------------------------------------ sky, light, reflections

        static void BuildEnvironment()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.lightmapBakeType = LightmapBakeType.Realtime;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "CitySky" };
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            sky.SetColor("_SkyTint", new Color(0.48f, 0.58f, 0.75f));
            sky.SetColor("_GroundColor", new Color(0.62f, 0.68f, 0.74f)); // close to the fog colour, so the horizon blends
            sky.SetFloat("_Exposure", 1.25f);
            AssetDatabase.CreateAsset(sky, $"{MatDir}/CitySky.mat");

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.54f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.29f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.80f, 0.88f);
            RenderSettings.fogStartDistance = 140f;
            RenderSettings.fogEndDistance = 480f;

            // Simple sky cubemap so glass and car paint reflect something without a lighting bake.
            var cube = new Cubemap(64, TextureFormat.RGBA32, true);
            FillFace(cube, CubemapFace.PositiveY, new Color(0.50f, 0.66f, 0.92f));
            FillFace(cube, CubemapFace.NegativeY, new Color(0.30f, 0.31f, 0.30f));
            FillFace(cube, CubemapFace.PositiveX, new Color(0.72f, 0.80f, 0.90f));
            FillFace(cube, CubemapFace.NegativeX, new Color(0.70f, 0.78f, 0.88f));
            FillFace(cube, CubemapFace.PositiveZ, new Color(0.74f, 0.81f, 0.90f));
            FillFace(cube, CubemapFace.NegativeZ, new Color(0.69f, 0.77f, 0.87f));
            cube.Apply(true, false);
            AssetDatabase.CreateAsset(cube, $"{GenDir}/SkyReflection.cubemap");
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = 1f;

            var lighting = new LightingSettings { name = "CityLighting", bakedGI = false, realtimeGI = false };
            AssetDatabase.CreateAsset(lighting, $"{GenDir}/CityLighting.lighting");
            Lightmapping.lightingSettings = lighting;
        }

        static void FillFace(Cubemap cube, CubemapFace face, Color color)
        {
            var px = new Color[cube.width * cube.width];
            for (int i = 0; i < px.Length; i++) px[i] = color;
            cube.SetPixels(px, face);
        }

        // ------------------------------------------------------------------ ground, roads, markings

        static void BuildGround()
        {
            // Large enough that the edge is never visible before the camera's far plane (fog hides the distance)
            Box("Ground", staticRoot, new Vector3(0f, -0.3f, 0f), new Vector3(2400f, 0.28f, 2400f), mGrass, new Vector2(6f, 6f), shadows: false);
        }

        static void BuildRoads()
        {
            var roads = Node("Roads", staticRoot, Vector3.zero).transform;
            float xMin = RoadX[0] - RoadHalf, xMax = RoadX[RoadX.Length - 1] + RoadHalf;

            // East-west roads run the full width (they own the intersections)
            foreach (float z in RoadZ)
            {
                string label = z == 0f ? "MainStreet" : (z > 0 ? "NorthRing" : "SouthRing");
                Box("Road_" + label, roads, new Vector3(0f, -0.25f, z), new Vector3(xMax - xMin, 0.25f, RoadHalf * 2f), mAsphalt, new Vector2(5f, 5f), shadows: false);
            }
            // North-south roads fill the gaps between them
            foreach (float x in RoadX)
            {
                for (int j = 0; j < RoadZ.Length - 1; j++)
                {
                    float z0 = RoadZ[j] + RoadHalf, z1 = RoadZ[j + 1] - RoadHalf;
                    Box($"Road_NS_{x}_{j}", roads, new Vector3(x, -0.25f, (z0 + z1) * 0.5f), new Vector3(RoadHalf * 2f, 0.25f, z1 - z0), mAsphalt, new Vector2(5f, 5f), shadows: false);
                }
            }

            var marks = Node("Markings", roads, Vector3.zero).transform;
            foreach (float z in RoadZ)
            {
                for (int i = 0; i < RoadX.Length - 1; i++)
                {
                    float a = RoadX[i] + 10.5f, b = RoadX[i + 1] - 10.5f;
                    if (z == 0f && i == 1)
                    {
                        LineEW(marks, z, a, -4f);   // gap for the mid-block crossing park <-> market
                        LineEW(marks, z, 4f, b);
                    }
                    else LineEW(marks, z, a, b);
                }
            }
            foreach (float x in RoadX)
                for (int j = 0; j < RoadZ.Length - 1; j++)
                    LineNS(marks, x, RoadZ[j] + 10.5f, RoadZ[j + 1] - 10.5f);

            // Zebra crossings on every approach of every intersection + one mid-block on Main Street
            var cross = Node("Crosswalks", roads, Vector3.zero).transform;
            for (int i = 0; i < RoadX.Length; i++)
            {
                for (int j = 0; j < RoadZ.Length; j++)
                {
                    float X = RoadX[i], Z = RoadZ[j];
                    if (i > 0) Crosswalk(cross, new Vector3(X - CrossOffset, 0f, Z), 90f);
                    if (i < RoadX.Length - 1) Crosswalk(cross, new Vector3(X + CrossOffset, 0f, Z), 90f);
                    if (j > 0) Crosswalk(cross, new Vector3(X, 0f, Z - CrossOffset), 0f);
                    if (j < RoadZ.Length - 1) Crosswalk(cross, new Vector3(X, 0f, Z + CrossOffset), 0f);
                }
            }
            Crosswalk(cross, new Vector3(0f, 0f, 0f), 90f);
        }

        static void LineEW(Transform parent, float z, float x0, float x1)
        {
            float len = x1 - x0, mid = (x0 + x1) * 0.5f;
            if (len <= 0.5f) return;
            Box("CenterL", parent, new Vector3(mid, 0f, z - 0.12f), new Vector3(len, 0.012f, 0.1f), mMarkYellow, collider: false, shadows: false);
            Box("CenterR", parent, new Vector3(mid, 0f, z + 0.12f), new Vector3(len, 0.012f, 0.1f), mMarkYellow, collider: false, shadows: false);
            Box("EdgeS", parent, new Vector3(mid, 0f, z - 4.5f), new Vector3(len, 0.012f, 0.12f), mMarkWhite, collider: false, shadows: false);
            Box("EdgeN", parent, new Vector3(mid, 0f, z + 4.5f), new Vector3(len, 0.012f, 0.12f), mMarkWhite, collider: false, shadows: false);
        }

        static void LineNS(Transform parent, float x, float z0, float z1)
        {
            float len = z1 - z0, mid = (z0 + z1) * 0.5f;
            if (len <= 0.5f) return;
            Box("CenterL", parent, new Vector3(x - 0.12f, 0f, mid), new Vector3(0.1f, 0.012f, len), mMarkYellow, collider: false, shadows: false);
            Box("CenterR", parent, new Vector3(x + 0.12f, 0f, mid), new Vector3(0.1f, 0.012f, len), mMarkYellow, collider: false, shadows: false);
            Box("EdgeW", parent, new Vector3(x - 4.5f, 0f, mid), new Vector3(0.12f, 0.012f, len), mMarkWhite, collider: false, shadows: false);
            Box("EdgeE", parent, new Vector3(x + 4.5f, 0f, mid), new Vector3(0.12f, 0.012f, len), mMarkWhite, collider: false, shadows: false);
        }

        static void Crosswalk(Transform parent, Vector3 center, float yRot)
        {
            Box("Crosswalk", parent, center, new Vector3(RoadHalf * 2f, 0.012f, 3f), mCrosswalk, new Vector2(1f, 1f), yRot, collider: false, shadows: false);
        }

        // ------------------------------------------------------------------ sidewalks and curbs

        static void BuildSidewalks()
        {
            var walks = Node("Sidewalks", staticRoot, Vector3.zero).transform;
            for (int i = 0; i < RoadX.Length - 1; i++)
            {
                for (int j = 0; j < RoadZ.Length - 1; j++)
                {
                    float x0 = RoadX[i] + RoadHalf, x1 = RoadX[i + 1] - RoadHalf;
                    float z0 = RoadZ[j] + RoadHalf, z1 = RoadZ[j + 1] - RoadHalf;
                    Slab(walks, $"Block_{i}_{j}", x0, x1, z0, z1, true, true, true, true);
                }
            }
            float outerX = RoadX[RoadX.Length - 1] + RoadHalf, outerZ = RoadZ[RoadZ.Length - 1] + RoadHalf;
            const float band = 4f;
            Slab(walks, "OuterNorth", -outerX - band, outerX + band, outerZ, outerZ + band, false, true, false, false, curbFrom: -outerX, curbTo: outerX);
            Slab(walks, "OuterSouth", -outerX - band, outerX + band, -outerZ - band, -outerZ, true, false, false, false, curbFrom: -outerX, curbTo: outerX);
            Slab(walks, "OuterWest", -outerX - band, -outerX, -outerZ, outerZ, false, false, true, false);
            Slab(walks, "OuterEast", outerX, outerX + band, -outerZ, outerZ, false, false, false, true);
        }

        /// <summary>Raised paved slab (top at SlabTop) with curbs on the requested road-facing edges.</summary>
        static void Slab(Transform parent, string name, float x0, float x1, float z0, float z1,
            bool curbNorth, bool curbSouth, bool curbEast, bool curbWest, float curbFrom = float.NaN, float curbTo = float.NaN)
        {
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            var slab = Box(name, parent, new Vector3(cx, -0.25f, cz), new Vector3(w, 0.4f, d), mPavers, new Vector2(2f, 2f));
            var t = slab.transform;
            float ex0 = float.IsNaN(curbFrom) ? x0 : curbFrom, ex1 = float.IsNaN(curbTo) ? x1 : curbTo;
            float ew = ex1 - ex0, ecx = (ex0 + ex1) * 0.5f - cx;
            // curbs are children of the slab: local coordinates relative to (cx, -0.25, cz)
            if (curbNorth) Box("Curb", t, new Vector3(ecx, 0f, d * 0.5f - 0.14f), new Vector3(ew + 0.02f, 0.42f, 0.3f), mCurb, new Vector2(1f, 1f), shadows: false);
            if (curbSouth) Box("Curb", t, new Vector3(ecx, 0f, -d * 0.5f + 0.14f), new Vector3(ew + 0.02f, 0.42f, 0.3f), mCurb, new Vector2(1f, 1f), shadows: false);
            if (curbEast) Box("Curb", t, new Vector3(w * 0.5f - 0.14f, 0f, 0f), new Vector3(0.3f, 0.42f, d - 0.6f), mCurb, new Vector2(1f, 1f), shadows: false);
            if (curbWest) Box("Curb", t, new Vector3(-w * 0.5f + 0.14f, 0f, 0f), new Vector3(0.3f, 0.42f, d - 0.6f), mCurb, new Vector2(1f, 1f), shadows: false);
        }

        // ------------------------------------------------------------------ street trees, lamps, planters

        static void BuildStreetFurniture()
        {
            var furn = Node("StreetFurniture", staticRoot, Vector3.zero).transform;
            const float inset = 1.3f;
            for (int i = 0; i < RoadX.Length - 1; i++)
            {
                for (int j = 0; j < RoadZ.Length - 1; j++)
                {
                    float x0 = RoadX[i] + RoadHalf, x1 = RoadX[i + 1] - RoadHalf;
                    float z0 = RoadZ[j] + RoadHalf, z1 = RoadZ[j + 1] - RoadHalf;
                    StreetSideX(furn, x0, x1, z1 - inset, Vector3.forward);
                    StreetSideX(furn, x0, x1, z0 + inset, Vector3.back);
                    StreetSideZ(furn, z0, z1, x1 - inset, Vector3.right);
                    StreetSideZ(furn, z0, z1, x0 + inset, Vector3.left);
                }
            }
            float outerX = RoadX[RoadX.Length - 1] + RoadHalf, outerZ = RoadZ[RoadZ.Length - 1] + RoadHalf;
            StreetSideX(furn, -outerX, outerX, outerZ + inset, Vector3.back);
            StreetSideX(furn, -outerX, outerX, -outerZ - inset, Vector3.forward);
            StreetSideZ(furn, -outerZ, outerZ, -outerX - inset, Vector3.right);
            StreetSideZ(furn, -outerZ, outerZ, outerX + inset, Vector3.left);
        }

        static void StreetSideX(Transform parent, float x0, float x1, float z, Vector3 toRoad)
        {
            int k = 0;
            for (float x = x0 + 6f; x <= x1 - 6f; x += 12f, k++)
            {
                if (NearIntersectionX(x) || IsReserved(new Vector3(x, 0f, z))) continue;
                Furniture(parent, new Vector3(x, SlabTop, z), toRoad, k);
            }
        }

        static void StreetSideZ(Transform parent, float z0, float z1, float x, Vector3 toRoad)
        {
            int k = 0;
            for (float z = z0 + 6f; z <= z1 - 6f; z += 12f, k++)
            {
                if (NearIntersectionZ(z) || IsReserved(new Vector3(x, 0f, z))) continue;
                Furniture(parent, new Vector3(x, SlabTop, z), toRoad, k);
            }
        }

        static bool NearIntersectionX(float x)
        {
            foreach (float X in RoadX) if (Mathf.Abs(x - X) < 10f) return true;
            return Mathf.Abs(x) < 3.5f; // mid-block crossing on Main Street
        }

        static bool NearIntersectionZ(float z)
        {
            foreach (float Z in RoadZ) if (Mathf.Abs(z - Z) < 10f) return true;
            return false;
        }

        static bool IsReserved(Vector3 p)
        {
            foreach (var r in reserved)
            {
                float dx = r.x - p.x, dz = r.z - p.z;
                if (dx * dx + dz * dz < 3.5f * 3.5f) return true;
            }
            return false;
        }

        static void Furniture(Transform parent, Vector3 pos, Vector3 toRoad, int index)
        {
            switch (index % 3)
            {
                case 0: MakeTree(parent, pos, Rand(0.9f, 1.15f), true); break;
                case 1: MakeLamp(parent, pos + toRoad * 0.4f, toRoad); break;
                default: MakePlanter(parent, pos, toRoad); break;
            }
        }

        static void MakeTree(Transform parent, Vector3 pos, float scale, bool grate)
        {
            var tree = Node("Tree", parent, pos, Rand(0f, 360f)).transform;
            if (grate) Box("Grate", tree, Vector3.zero, new Vector3(1.4f, 0.03f, 1.4f), mMetalDark, collider: false, shadows: false);
            float h = 3f * scale;
            Prim(PrimitiveType.Cylinder, "Trunk", tree, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.24f * scale, h * 0.5f, 0.24f * scale), mBark);
            var leaves = mFoliage[rng.Next(mFoliage.Length)];
            Ico("Crown", tree, new Vector3(0f, h + 0.9f * scale, 0f), new Vector3(2.0f, 1.8f, 2.0f) * scale, leaves);
            Ico("Crown2", tree, new Vector3(0.7f * scale, h + 0.2f * scale, 0.3f * scale), Vector3.one * 1.3f * scale, leaves);
            var cap = tree.gameObject.AddComponent<CapsuleCollider>();
            cap.radius = 0.3f;
            cap.height = h;
            cap.center = new Vector3(0f, h * 0.5f, 0f);
        }

        static void MakeLamp(Transform parent, Vector3 pos, Vector3 toRoad)
        {
            float yRot = Quaternion.LookRotation(toRoad).eulerAngles.y;
            var lamp = Node("StreetLamp", parent, pos, yRot).transform;
            Prim(PrimitiveType.Cylinder, "Pole", lamp, new Vector3(0f, 3.5f, 0f), new Vector3(0.14f, 3.5f, 0.14f), mMetalDark, collider: true);
            Box("Arm", lamp, new Vector3(0f, 6.85f, 0.7f), new Vector3(0.08f, 0.08f, 1.4f), mMetalDark, collider: false);
            Box("Head", lamp, new Vector3(0f, 6.72f, 1.3f), new Vector3(0.35f, 0.12f, 0.6f), mLampLight, collider: false, shadows: false);
        }

        static void MakePlanter(Transform parent, Vector3 pos, Vector3 toRoad)
        {
            float yRot = Quaternion.LookRotation(toRoad).eulerAngles.y; // long side parallel to the curb
            var planter = Node("Planter", parent, pos, yRot).transform;
            Box("Box", planter, Vector3.zero, new Vector3(1.8f, 0.55f, 0.9f), mConcrete);
            Box("Soil", planter, new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 0.08f, 0.7f), mSoil, collider: false, shadows: false);
            var green = mFoliage[rng.Next(mFoliage.Length)];
            for (int i = -1; i <= 1; i++)
                Ico("Shrub", planter, new Vector3(i * 0.5f, 0.75f, 0f), Vector3.one * Rand(0.32f, 0.42f), green);
        }

        static void MakeBench(Transform parent, Vector3 pos, float yRot)
        {
            // sitter faces local -z
            var bench = Node("Bench", parent, pos, yRot).transform;
            Box("Seat", bench, new Vector3(0f, 0.42f, 0f), new Vector3(1.8f, 0.07f, 0.48f), mWood);
            Box("Back", bench, new Vector3(0f, 0.55f, 0.24f), new Vector3(1.8f, 0.42f, 0.06f), mWood, collider: false);
            Box("LegL", bench, new Vector3(-0.78f, 0f, 0f), new Vector3(0.07f, 0.42f, 0.44f), mMetalDark, collider: false);
            Box("LegR", bench, new Vector3(0.78f, 0f, 0f), new Vector3(0.07f, 0.42f, 0.44f), mMetalDark, collider: false);
        }

        // ------------------------------------------------------------------ cars

        static GameObject MakeCar(Transform parent, string name, Vector3 pos, float yRot, int type, Material paint, List<Transform> wheelsOut = null)
        {
            float L = type == 1 ? 4.7f : type == 2 ? 3.9f : 4.5f;
            float W = type == 1 ? 1.95f : 1.8f;
            float bodyH = type == 1 ? 0.85f : 0.65f;
            float cabH = type == 1 ? 0.7f : 0.55f;
            float wr = type == 1 ? 0.4f : 0.34f;
            float bodyBottom = wr * 0.75f;
            float cabLen = type == 2 ? L * 0.55f : L * 0.5f;
            float cabZ = type == 2 ? -0.25f : -0.2f;

            var car = Node(name, parent, pos, yRot);
            var t = car.transform;
            Box("Body", t, new Vector3(0f, bodyBottom, 0f), new Vector3(W, bodyH, L), paint, collider: false);
            Box("Cabin", t, new Vector3(0f, bodyBottom + bodyH, cabZ), new Vector3(W * 0.88f, cabH, cabLen), mCarGlass, collider: false);
            Box("Roof", t, new Vector3(0f, bodyBottom + bodyH + cabH, cabZ), new Vector3(W * 0.9f, 0.06f, cabLen * 0.94f), paint, collider: false);
            Box("HeadlightL", t, new Vector3(-W * 0.5f + 0.32f, bodyBottom + bodyH - 0.26f, L * 0.5f), new Vector3(0.36f, 0.12f, 0.04f), mHeadlight, collider: false, shadows: false);
            Box("HeadlightR", t, new Vector3(W * 0.5f - 0.32f, bodyBottom + bodyH - 0.26f, L * 0.5f), new Vector3(0.36f, 0.12f, 0.04f), mHeadlight, collider: false, shadows: false);
            Box("TaillightL", t, new Vector3(-W * 0.5f + 0.3f, bodyBottom + bodyH - 0.24f, -L * 0.5f - 0.04f), new Vector3(0.34f, 0.12f, 0.04f), mTaillight, collider: false, shadows: false);
            Box("TaillightR", t, new Vector3(W * 0.5f - 0.3f, bodyBottom + bodyH - 0.24f, -L * 0.5f - 0.04f), new Vector3(0.34f, 0.12f, 0.04f), mTaillight, collider: false, shadows: false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    var pivot = Node("Wheel", t, new Vector3(sx * (W * 0.5f - 0.12f), wr, sz * (L * 0.5f - 0.8f))).transform;
                    Prim(PrimitiveType.Cylinder, "Tire", pivot, Vector3.zero, new Vector3(wr * 2f, 0.13f, wr * 2f), mRubber, false, Quaternion.Euler(0f, 0f, 90f));
                    wheelsOut?.Add(pivot);
                }
            }
            var col = car.AddComponent<BoxCollider>();
            float h = bodyBottom + bodyH + cabH + 0.06f;
            col.center = new Vector3(0f, h * 0.5f, 0f);
            col.size = new Vector3(W, h, L);
            return car;
        }

        static void BuildParkedCars()
        {
            var parked = Node("ParkedCars", staticRoot, Vector3.zero).transform;
            const float bay = 6.5f, offset = 3.6f;

            // Main Street (z = 0): parking on both curbs
            float[][] mainRuns = { new[] { -72f, -39f }, new[] { -18f, -5f }, new[] { 5f, 18f }, new[] { 39f, 72f } };
            foreach (var run in mainRuns)
            {
                ParkingRun(parked, run[0], run[1], bay, along: Vector3.right, fixedPos: new Vector3(0f, 0f, -offset), yRot: 90f, lineSide: -1f);
                ParkingRun(parked, run[0], run[1], bay, along: Vector3.right, fixedPos: new Vector3(0f, 0f, offset), yRot: -90f, lineSide: 1f);
            }
            // Inner avenues (x = -28, 28): parking on both curbs
            float[][] avenueRuns = { new[] { -45f, -11f }, new[] { 11f, 45f } };
            foreach (float X in new[] { RoadX[1], RoadX[2] })
            {
                foreach (var run in avenueRuns)
                {
                    ParkingRun(parked, run[0], run[1], bay, along: Vector3.forward, fixedPos: new Vector3(X - offset, 0f, 0f), yRot: 180f, lineSide: -1f);
                    ParkingRun(parked, run[0], run[1], bay, along: Vector3.forward, fixedPos: new Vector3(X + offset, 0f, 0f), yRot: 0f, lineSide: 1f);
                }
            }
        }

        static void ParkingRun(Transform parent, float from, float to, float bay, Vector3 along, Vector3 fixedPos, float yRot, float lineSide)
        {
            int count = Mathf.FloorToInt((to - from) / bay);
            Vector3 across = along == Vector3.right ? Vector3.forward : Vector3.right;
            float lineCenter = Vector3.Dot(fixedPos, across) + lineSide * 0.3f;
            for (int i = 0; i <= count; i++)
            {
                float s = from + i * bay;
                Vector3 p = along * s + across * lineCenter;
                Vector3 size = along == Vector3.right ? new Vector3(0.12f, 0.012f, 2.2f) : new Vector3(2.2f, 0.012f, 0.12f);
                Box("BayLine", parent, p, size, mMarkWhite, collider: false, shadows: false);
                if (i == count) break;
                if (rng.NextDouble() > 0.6) continue;
                Vector3 carPos = along * (s + bay * 0.5f + Rand(-0.3f, 0.3f)) + Vector3.Scale(fixedPos, across);
                MakeCar(parent, "ParkedCar", carPos, yRot + Rand(-1.5f, 1.5f), rng.Next(3), mPaint[rng.Next(mPaint.Length)]);
            }
        }

        static void BuildTraffic()
        {
            var traffic = Node("Traffic", dynamicRoot, Vector3.zero).transform;
            // Right-hand traffic: clockwise loop uses the inner lane of the ring, anticlockwise the outer lane.
            var inner = RoundedRect(RoadX[RoadX.Length - 1] - 2.5f, RoadZ[RoadZ.Length - 1] - 2.5f, 6f, 8);
            inner.Reverse();
            var outer = RoundedRect(RoadX[RoadX.Length - 1] + 2.5f, RoadZ[RoadZ.Length - 1] + 2.5f, 10f, 10);
            SpawnLoop(traffic, "Clockwise", inner.ToArray(), 5, 7.5f);
            SpawnLoop(traffic, "Anticlockwise", outer.ToArray(), 5, 8.5f);
        }

        static List<Vector3> RoundedRect(float a, float b, float r, int steps)
        {
            var pts = new List<Vector3>();
            Vector2[] centers = { new Vector2(a - r, b - r), new Vector2(-(a - r), b - r), new Vector2(-(a - r), -(b - r)), new Vector2(a - r, -(b - r)) };
            for (int c = 0; c < 4; c++)
            {
                float start = c * 90f;
                for (int k = 0; k <= steps; k++)
                {
                    float ang = (start + 90f * k / steps) * Mathf.Deg2Rad;
                    pts.Add(new Vector3(centers[c].x + Mathf.Cos(ang) * r, 0f, centers[c].y + Mathf.Sin(ang) * r));
                }
            }
            return pts;
        }

        static void SpawnLoop(Transform parent, string name, Vector3[] path, int cars, float speed)
        {
            float length = 0f;
            for (int i = 0; i < path.Length; i++) length += Vector3.Distance(path[i], path[(i + 1) % path.Length]);
            for (int i = 0; i < cars; i++)
            {
                var wheels = new List<Transform>();
                int type = rng.Next(3);
                var car = MakeCar(parent, $"{name}Car{i + 1}", Vector3.zero, 0f, type, mPaint[rng.Next(mPaint.Length)], wheels);
                var rb = car.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                var driver = car.AddComponent<CarDriver>();
                driver.path = path;
                driver.cruiseSpeed = speed + Rand(-0.8f, 0.8f);
                driver.wheels = wheels.ToArray();
                driver.wheelRadius = type == 1 ? 0.4f : 0.34f;
                driver.SetStartDistance(length * i / cars + Rand(0f, 8f));
            }
        }

        // ------------------------------------------------------------------ outskirts

        static void BuildPerimeter()
        {
            var edge = Node("Outskirts", staticRoot, Vector3.zero).transform;
            float[] rings = { 102f, 112f };
            for (int ring = 0; ring < rings.Length; ring++)
            {
                float ax = rings[ring], az = rings[ring] - 28f;
                float step = 11f, shift = ring * 5.5f;
                for (float x = -ax + shift; x <= ax; x += step)
                {
                    MakeTree(edge, new Vector3(x + Rand(-1.5f, 1.5f), -0.02f, az + Rand(-1.5f, 1.5f)), Rand(1.1f, 1.6f), false);
                    MakeTree(edge, new Vector3(x + Rand(-1.5f, 1.5f), -0.02f, -az + Rand(-1.5f, 1.5f)), Rand(1.1f, 1.6f), false);
                }
                for (float z = -az + step + shift; z < az; z += step)
                {
                    MakeTree(edge, new Vector3(ax + Rand(-1.5f, 1.5f), -0.02f, z + Rand(-1.5f, 1.5f)), Rand(1.1f, 1.6f), false);
                    MakeTree(edge, new Vector3(-ax + Rand(-1.5f, 1.5f), -0.02f, z + Rand(-1.5f, 1.5f)), Rand(1.1f, 1.6f), false);
                }
            }
        }

        // ------------------------------------------------------------------ player rig (Meta XR) and the tour

        static VRCityPlayer BuildPlayer()
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(SpawnPoint, Quaternion.Euler(0f, 180f, 0f));
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.88f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.03f;

            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab");
            if (rigPrefab == null) throw new System.Exception("OVRCameraRig prefab not found - is Meta XR Core SDK installed?");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.transform.SetParent(player.transform, false);

            var manager = rig.GetComponent("OVRManager");
            if (manager != null)
            {
                var so = new SerializedObject(manager);
                var origin = so.FindProperty("_trackingOriginType");
                if (origin != null)
                {
                    origin.intValue = 1; // FloorLevel: real standing height in VR
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Transform trackingSpace = rig.transform.Find("TrackingSpace");
            Transform centerEye = trackingSpace.Find("CenterEyeAnchor");
            var cam = centerEye.GetComponent<Camera>();
            if (cam != null)
            {
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 1000f;
            }

            AddController(trackingSpace.Find("LeftHandAnchor/LeftControllerAnchor"), 1);   // OVRInput.Controller.LTouch
            AddController(trackingSpace.Find("RightHandAnchor/RightControllerAnchor"), 2); // OVRInput.Controller.RTouch

            var vr = player.AddComponent<VRCityPlayer>();
            vr.head = centerEye;
            vr.trackingSpace = trackingSpace;
            return vr;
        }

        static void AddController(Transform anchor, int controller)
        {
            if (anchor == null) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.meta.xr.sdk.core/Prefabs/OVRControllerPrefab.prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(anchor, false);
            var helper = go.GetComponent("OVRControllerHelper");
            if (helper == null) return;
            var so = new SerializedObject(helper);
            var prop = so.FindProperty("m_controller");
            if (prop != null)
            {
                prop.intValue = controller;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void BuildTourManager(VRCityPlayer player)
        {
            var go = new GameObject("CityTour");
            var tour = go.AddComponent<CityTourManager>();
            tour.player = player;
            tour.landmarks = landmarks.ToArray();

            var toast = Node("TourMessage", go.transform, SpawnPoint + new Vector3(0f, 1.55f, -1.6f)).transform;
            toast.rotation = Quaternion.Euler(0f, 180f, 0f);
            var bg = Prim(PrimitiveType.Quad, "Background", toast, new Vector3(0f, 0f, 0.01f), new Vector3(1.45f, 0.6f, 1f), mHud, shadows: false);
            bg.GetComponent<MeshRenderer>().receiveShadows = false;
            var text = Text("Text", toast, Vector3.zero, Quaternion.identity,
                "<b>Welcome to Modern VR City</b>\nExplore the district and find all landmarks.",
                new Vector2(1.32f, 0.5f), 0.9f, Color.white);
            tour.toastRoot = toast;
            tour.toastText = text;
        }
    }
}
