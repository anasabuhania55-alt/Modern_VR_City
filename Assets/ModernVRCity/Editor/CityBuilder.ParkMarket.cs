using UnityEngine;

namespace ModernVRCity.EditorTools
{
    public static partial class CityBuilder
    {
        // ------------------------------------------------------------------ Central Park (north-centre block, player start)

        static void BuildPark()
        {
            var park = Node("CentralPark", staticRoot, new Vector3(0f, SlabTop, 0f)).transform;

            // Four lawns around a cross of paved paths, framed by hedges
            ParkLawn(park, -18f, -5f, 31f, 46f);
            ParkLawn(park, 5f, 18f, 31f, 46f);
            ParkLawn(park, -18f, -5f, 10f, 25f);
            ParkLawn(park, 5f, 18f, 10f, 25f);

            Hedge(park, -19f, -5f, 46.2f, 47f);
            Hedge(park, 5f, 19f, 46.2f, 47f);
            Hedge(park, -19f, -5f, 9f, 9.8f);
            Hedge(park, 5f, 19f, 9f, 9.8f);
            Hedge(park, -19f, -18.2f, 9.8f, 25f);
            Hedge(park, -19f, -18.2f, 31f, 46.2f);
            Hedge(park, 18.2f, 19f, 9.8f, 25f);
            Hedge(park, 18.2f, 19f, 31f, 46.2f);

            // Fountain in the middle
            var fountain = Node("Fountain", park, new Vector3(0f, 0f, 28f)).transform;
            var basin = Prim(PrimitiveType.Cylinder, "Basin", fountain, new Vector3(0f, 0.3f, 0f), new Vector3(7f, 0.3f, 7f), mStone);
            var basinCollider = basin.AddComponent<MeshCollider>();
            basinCollider.convex = true;
            Prim(PrimitiveType.Cylinder, "Water", fountain, new Vector3(0f, 0.58f, 0f), new Vector3(6.4f, 0.03f, 6.4f), mWater, shadows: false);
            Prim(PrimitiveType.Cylinder, "Pedestal", fountain, new Vector3(0f, 1.1f, 0f), new Vector3(0.8f, 0.8f, 0.8f), mStone);
            Prim(PrimitiveType.Cylinder, "Bowl", fountain, new Vector3(0f, 1.95f, 0f), new Vector3(2.4f, 0.1f, 2.4f), mStone);
            Prim(PrimitiveType.Cylinder, "BowlWater", fountain, new Vector3(0f, 2.04f, 0f), new Vector3(2.2f, 0.02f, 2.2f), mWater, shadows: false);
            FountainSpray(fountain, new Vector3(0f, 2.06f, 0f));

            // Benches facing the fountain along the east-west path
            MakeBench(park, new Vector3(-11f, 0f, 25.7f), 180f);
            MakeBench(park, new Vector3(11f, 0f, 25.7f), 180f);
            MakeBench(park, new Vector3(-11f, 0f, 30.3f), 0f);
            MakeBench(park, new Vector3(11f, 0f, 30.3f), 0f);
            MakeBench(park, new Vector3(-4.3f, 0f, 38f), 90f);
            MakeBench(park, new Vector3(4.3f, 0f, 38f), -90f);

            foreach (var p in new[] { new Vector3(-4.5f, 0f, 24.3f), new Vector3(4.5f, 0f, 24.3f), new Vector3(-4.5f, 0f, 31.7f), new Vector3(4.5f, 0f, 31.7f) })
                MakeLamp(park, p, Vector3.forward);

            InfoBoard(park, new Vector3(0f, 0f, 33.2f), 0f, "Central Park",
                "Green space with lawns, trees and a fountain\nThe tour starts here");
            reserved.Add(new Vector3(0f, 0f, 7f)); // keep the park gate on Main Street clear
        }

        static void ParkLawn(Transform parent, float x0, float x1, float z0, float z1)
        {
            float w = x1 - x0, d = z1 - z0;
            var lawn = Node("Lawn", parent, new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f)).transform;
            Box("Border", lawn, Vector3.zero, new Vector3(w, 0.18f, d), mConcrete);
            Box("Grass", lawn, new Vector3(0f, 0.05f, 0f), new Vector3(w - 0.4f, 0.15f, d - 0.4f), mGrass, new Vector2(4f, 4f), collider: false, shadows: false);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = new Vector3(Rand(-w * 0.32f, w * 0.32f), 0.2f, Rand(-d * 0.32f, d * 0.32f));
                MakeTree(lawn, p, Rand(1.0f, 1.35f), false);
            }
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = new Vector3(Rand(-w * 0.42f, w * 0.42f), 0.4f, Rand(-d * 0.42f, d * 0.42f));
                Ico("Bush", lawn, p, new Vector3(0.8f, 0.6f, 0.8f) * Rand(0.8f, 1.3f), mFoliage[rng.Next(mFoliage.Length)]);
            }
        }

        static void Hedge(Transform parent, float x0, float x1, float z0, float z1)
        {
            Box("Hedge", parent, new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.9f, z1 - z0), mHedge, new Vector2(2f, 2f));
        }

        static void FountainSpray(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("Spray");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.3f;
            main.startSpeed = 4.2f;
            main.startSize = 0.12f;
            main.gravityModifier = 1f;
            main.maxParticles = 300;
            main.startColor = new Color(0.85f, 0.93f, 1f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 70f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.05f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mParticle;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ City Market (south-centre block)

        static void BuildMarket()
        {
            var market = Node("CityMarket", staticRoot, new Vector3(0f, SlabTop, 0f)).transform;

            // U-shaped row of shops around a plaza that opens onto Main Street
            (string name, Color color)[] south =
            {
                ("CAFÉ", new Color(0.42f, 0.26f, 0.16f)), ("BAKERY", new Color(0.86f, 0.55f, 0.22f)),
                ("BOOKS", new Color(0.18f, 0.33f, 0.60f)), ("FASHION", new Color(0.68f, 0.18f, 0.40f)),
            };
            for (int i = 0; i < south.Length; i++)
                Shop(market, new Vector3(-14.25f + i * 9.5f, 0f, -39f), 180f, 9.5f, 8f, 5f, south[i].name, south[i].color, i);

            Shop(market, new Vector3(-11f, 0f, -34.5f), -90f, 9f, 8f, 5f, "PHARMACY", new Color(0.14f, 0.58f, 0.34f), 4);
            Shop(market, new Vector3(-11f, 0f, -25.5f), -90f, 9f, 8f, 5f, "GROCERY", new Color(0.40f, 0.58f, 0.14f), 5);
            Shop(market, new Vector3(11f, 0f, -34.5f), 90f, 9f, 8f, 5f, "ELECTRONICS", new Color(0.12f, 0.46f, 0.72f), 6);
            Shop(market, new Vector3(11f, 0f, -25.5f), 90f, 9f, 8f, 5f, "FLOWERS", new Color(0.86f, 0.36f, 0.48f), 7);

            // Entrance arch facing Main Street
            Box("ArchPillarW", market, new Vector3(-12f, 0f, -9.8f), new Vector3(0.8f, 6.5f, 0.8f), mMetalDark);
            Box("ArchPillarE", market, new Vector3(12f, 0f, -9.8f), new Vector3(0.8f, 6.5f, 0.8f), mMetalDark);
            Box("ArchBeam", market, new Vector3(0f, 6.5f, -9.8f), new Vector3(25f, 1.2f, 0.8f), mMetalDark);
            Box("ArchLed", market, new Vector3(0f, 6.45f, -9.8f), new Vector3(24f, 0.06f, 0.82f), mLed, collider: false, shadows: false);
            Text("ArchSign", market, new Vector3(0f, 7.1f, -9.38f), Quaternion.Euler(0f, 180f, 0f), "CITY MARKET",
                new Vector2(20f, 0.95f), 12f, Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            Text("ArchSignBack", market, new Vector3(0f, 7.1f, -10.22f), Quaternion.identity, "THANK YOU FOR VISITING",
                new Vector2(20f, 0.7f), 10f, new Color(0.85f, 0.95f, 1f), TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            reserved.Add(new Vector3(-12f, 0f, -7f));
            reserved.Add(new Vector3(12f, 0f, -7f));
            reserved.Add(new Vector3(0f, 0f, -7f));

            // Market stalls in the plaza
            Color[] canopies = { new Color(0.85f, 0.25f, 0.2f), new Color(0.15f, 0.5f, 0.75f), new Color(0.95f, 0.7f, 0.15f), new Color(0.25f, 0.6f, 0.3f) };
            Vector3[] stalls = { new Vector3(-5f, 0f, -17f), new Vector3(5f, 0f, -17f), new Vector3(-5f, 0f, -27f), new Vector3(5f, 0f, -27f) };
            for (int i = 0; i < stalls.Length; i++) Stall(market, stalls[i], i % 2 == 0 ? 90f : -90f, canopies[i], i);

            // Greenery and seating
            foreach (var p in new[] { new Vector3(-15f, 0f, -15f), new Vector3(15f, 0f, -15f), new Vector3(-8f, 0f, -35f), new Vector3(8f, 0f, -35f) })
            {
                MakeTree(market, p, Rand(1.0f, 1.2f), true);
            }
            MakePlanter(market, new Vector3(-15f, 0f, -19.5f), Vector3.forward);
            MakePlanter(market, new Vector3(15f, 0f, -19.5f), Vector3.forward);
            MakeBench(market, new Vector3(0f, 0f, -22f), 0f);
            MakeBench(market, new Vector3(0f, 0f, -33f), 180f);
            MakeBench(market, new Vector3(-15f, 0f, -12.5f), 180f);
            MakeBench(market, new Vector3(15f, 0f, -12.5f), 180f);
            foreach (var p in new[] { new Vector3(-9.8f, 0f, -21f), new Vector3(9.8f, 0f, -21f), new Vector3(-9.8f, 0f, -12f), new Vector3(9.8f, 0f, -12f) })
                MakeLamp(market, p, Vector3.forward);

            InfoBoard(market, new Vector3(-6f, 0f, -7.6f), 180f, "City Market",
                "Small shopping market with 8 storefronts\nCafé, bakery, books, fashion, pharmacy and more");
        }

        static void Shop(Transform parent, Vector3 frontCenter, float yRot, float w, float d, float h, string name, Color accentColor, int index)
        {
            var accent = Mat("ShopAccent" + index, accentColor, 0.45f, 0.05f);
            var s = Node("Shop_" + name, parent, frontCenter, yRot).transform;
            Box("Shell", s, new Vector3(0f, 0f, d * 0.5f), new Vector3(w, h, d), mShopWall, new Vector2(3f, 3f));
            Box("RoofEdge", s, new Vector3(0f, h, d * 0.5f), new Vector3(w + 0.3f, 0.35f, d + 0.3f), mWhiteConcrete, new Vector2(3f, 3f), collider: false);
            Box("PilasterL", s, new Vector3(-w * 0.5f + 0.2f, 0f, -0.12f), new Vector3(0.4f, h, 0.24f), mMetalDark, collider: false);
            Box("PilasterR", s, new Vector3(w * 0.5f - 0.2f, 0f, -0.12f), new Vector3(0.4f, h, 0.24f), mMetalDark, collider: false);
            Box("DisplayWindow", s, new Vector3(-0.75f, 0.3f, -0.06f), new Vector3(w - 3.6f, 2.9f, 0.12f), mShopGlass, collider: false);
            Box("Door", s, new Vector3(w * 0.5f - 1.6f, 0f, -0.08f), new Vector3(1.5f, 2.7f, 0.16f), mGlassDark, collider: false);
            Box("Fascia", s, new Vector3(0f, 3.6f, -0.1f), new Vector3(w - 0.8f, 1.0f, 0.2f), accent, collider: false); // front face at z = -0.2
            Text("Sign", s, new Vector3(0f, 4.1f, -0.22f), Quaternion.identity, name, new Vector2(w - 1.6f, 0.75f), 8f,
                Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            var hinge = Node("Awning", s, new Vector3(0f, 3.4f, -0.2f)).transform;
            hinge.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            Box("AwningCloth", hinge, new Vector3(0f, 0f, -0.8f), new Vector3(w - 1.0f, 0.06f, 1.6f), accent, collider: false);
        }

        static void Stall(Transform parent, Vector3 pos, float yRot, Color canopyColor, int index)
        {
            var canopy = Mat("StallCanopy" + index, canopyColor, 0.3f);
            var stall = Node("MarketStall", parent, pos, yRot).transform;
            Box("Table", stall, Vector3.zero, new Vector3(2.6f, 0.9f, 1.2f), mWood);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box("Pole", stall, new Vector3(sx * 1.35f, 0f, sz * 0.75f), new Vector3(0.06f, 2.35f, 0.06f), mMetalDark, collider: false);
            Box("Canopy", stall, new Vector3(0f, 2.35f, 0f), new Vector3(3.0f, 0.08f, 1.9f), canopy, collider: false);
            for (int c = -1; c <= 1; c++)
            {
                var crate = Box("Crate", stall, new Vector3(c * 0.8f, 0.9f, 0f), new Vector3(0.65f, 0.22f, 0.45f), mWood, collider: false).transform;
                var fruit = mFruit[rng.Next(mFruit.Length)];
                for (int f = 0; f < 3; f++)
                    Ico("Fruit", stall, new Vector3(c * 0.8f + (f - 1) * 0.18f, 1.2f, Rand(-0.1f, 0.1f)), Vector3.one * 0.1f, fruit, shadows: false);
                crate.name = "Crate";
            }
        }
    }
}
