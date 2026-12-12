using UnityEngine;

namespace ModernVRCity.EditorTools
{
    public static partial class CityBuilder
    {
        // Every building is modelled in a local frame: front (entrance) face at z = 0 facing -z,
        // the building extends towards +z, x is the width, y = 0 is the sidewalk level.

        static void BuildBuildings()
        {
            var root = Node("Buildings", staticRoot, Vector3.zero).transform;
            const float north = 11f, south = -11f; // fronts 2 m behind the Main Street sidewalks

            // North side of Main Street (entrances face south)
            Place(root, "AzureTower", new Vector3(-66.5f, SlabTop, north), 0f, AzureTower,
                "Azure Tower", "Glass curtain-wall office tower", 81, 22);
            Place(root, "MeridianOffices", new Vector3(-45.5f, SlabTop, north), 0f, MeridianOffices,
                "Meridian Offices", "Office block with horizontal concrete bands", 44, 12);
            Place(root, "CascadeTerraces", new Vector3(45.5f, SlabTop, north), 0f, CascadeTerraces,
                "Cascade Terraces", "Stepped building with green roof terraces", 44, 13);
            Place(root, "HelixResidences", new Vector3(66.5f, SlabTop, north), 0f, HelixResidences,
                "Helix Residences", "Twisting residential tower", 72, 22);

            // South side of Main Street (entrances face north)
            Place(root, "OrbitTower", new Vector3(-66.5f, SlabTop, south), 180f, OrbitTower,
                "Orbit Tower", "Cylindrical mixed-use tower", 68, 18);
            Place(root, "CantileverGallery", new Vector3(-45.5f, SlabTop, south), 180f, CantileverGallery,
                "Cantilever Gallery", "Cultural centre with a cantilevered upper floor", 19, 4);
            Place(root, "LineaApartments", new Vector3(45.5f, SlabTop, south), 180f, LineaApartments,
                "Linea Apartments", "Residential block with glass balconies", 33, 10);
            Place(root, "PrismTechCenter", new Vector3(66.5f, SlabTop, south), 180f, PrismTechCenter,
                "Prism Tech Center", "Technology offices with solar roof and LED edges", 56, 14);
        }

        static void Place(Transform parent, string id, Vector3 pos, float yRot, System.Action<Transform> build,
            string title, string kind, int height, int floors)
        {
            var b = Node(id, parent, pos, yRot).transform;
            build(b);
            InfoBoard(b, new Vector3(5.5f, 0f, -2.5f), 0f, title, $"{kind}\nHeight {height} m  ·  {floors} floors");
        }

        static void InfoBoard(Transform parent, Vector3 localPos, float yRot, string title, string body)
        {
            var board = Node("InfoBoard_" + title.Replace(" ", ""), parent, localPos, yRot).transform;
            Box("PostL", board, new Vector3(-0.85f, 0f, 0.04f), new Vector3(0.08f, 1.0f, 0.08f), mMetalDark);
            Box("PostR", board, new Vector3(0.85f, 0f, 0.04f), new Vector3(0.08f, 1.0f, 0.08f), mMetalDark);
            Box("Panel", board, new Vector3(0f, 0.95f, 0.04f), new Vector3(1.9f, 1.15f, 0.08f), mBoardPanel);
            Box("Accent", board, new Vector3(0f, 2.08f, 0.04f), new Vector3(1.9f, 0.06f, 0.1f), mLed, collider: false, shadows: false);
            Text("Title", board, new Vector3(0f, 1.82f, -0.01f), Quaternion.identity, title,
                new Vector2(1.7f, 0.3f), 3f, Color.white, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
            Text("Body", board, new Vector3(0f, 1.32f, -0.01f), Quaternion.identity, body,
                new Vector2(1.7f, 0.55f), 1.4f, new Color(0.82f, 0.9f, 0.96f));

            var landmark = board.gameObject.AddComponent<CityLandmark>();
            landmark.displayName = title;
            landmark.description = body.Replace("\n", "  ·  ");
            landmarks.Add(landmark);
            reserved.Add(board.position);
        }

        static void Entrance(Transform b, float x, float z, float width, bool canopy = true)
        {
            Box("EntranceDoors", b, new Vector3(x, 0f, z - 0.15f), new Vector3(width * 0.55f, 2.8f, 0.3f), mGlassDark, collider: false);
            Box("DoorFrame", b, new Vector3(x, 2.8f, z - 0.17f), new Vector3(width * 0.55f + 0.2f, 0.15f, 0.34f), mMetalDark, collider: false);
            if (canopy) Box("Canopy", b, new Vector3(x, 3.6f, z - 1.6f), new Vector3(width, 0.25f, 3.2f), mMetalLight, collider: false);
            reserved.Add(b.TransformPoint(new Vector3(x, 0f, z - 3.5f)));
        }

        static readonly Vector2 GlassUV = new Vector2(3f, 3.6f);

        // 1 ---------------------------------------------------------------------------------
        static void AzureTower(Transform b)
        {
            Box("Podium", b, new Vector3(0f, 0f, 8f), new Vector3(17f, 6f, 16f), mGlassLobby, new Vector2(2.5f, 6f));
            Box("PodiumCap", b, new Vector3(0f, 6f, 8f), new Vector3(17.4f, 0.4f, 16.4f), mWhiteConcrete, new Vector2(3f, 3f));
            Box("Tower", b, new Vector3(0f, 6f, 8.5f), new Vector3(14f, 70f, 13f), mGlassBlue, GlassUV);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Box("Fin", b, new Vector3(sx * 7.05f, 6f, 8.5f + sz * 6.55f), new Vector3(0.35f, 72f, 0.35f), mMetalLight, collider: false);
            Box("Crown", b, new Vector3(0f, 76f, 8.5f), new Vector3(10f, 4f, 9f), mMetalLight);
            Box("CrownCap", b, new Vector3(0f, 80f, 8.5f), new Vector3(14.4f, 0.6f, 13.4f), mMetalLight);
            Prim(PrimitiveType.Cylinder, "Spire", b, new Vector3(0f, 86f, 8.5f), new Vector3(0.4f, 6f, 0.4f), mMetalLight);
            Entrance(b, 0f, 0f, 6f);
        }

        // 2 ---------------------------------------------------------------------------------
        static void MeridianOffices(Transform b)
        {
            Box("Core", b, new Vector3(0f, 0f, 8.5f), new Vector3(16f, 43.2f, 17f), mGlassTeal, GlassUV);
            for (int i = 1; i <= 12; i++)
                Box("Band" + i, b, new Vector3(0f, i * 3.6f - 0.5f, 8.5f), new Vector3(16.5f, 0.5f, 17.5f), mWhiteConcrete, new Vector2(3f, 3f), collider: false);
            Box("Roof", b, new Vector3(0f, 43.2f, 8.5f), new Vector3(16.5f, 0.6f, 17.5f), mGravel, new Vector2(3f, 3f));
            Box("RoofUnit", b, new Vector3(2f, 43.8f, 10f), new Vector3(6f, 2.5f, 5f), mMetalLight, collider: false);
            Box("RoofUnit2", b, new Vector3(-4f, 43.8f, 6f), new Vector3(3f, 1.8f, 3f), mMetalLight, collider: false);
            Entrance(b, -3f, 0f, 6f);
        }

        // 3 ---------------------------------------------------------------------------------
        static void HelixResidences(Transform b)
        {
            const int floors = 22;
            const float fh = 3.2f;
            for (int i = 0; i < floors; i++)
            {
                float yaw = i * 3f;
                var mat = i < 2 ? mGlassLobby : mGlassBronze;
                Box("Floor" + i, b, new Vector3(0f, i * fh, 9f), new Vector3(13f, fh - 0.3f, 13f), mat, new Vector2(3f, fh - 0.3f), yaw);
                Box("Slab" + i, b, new Vector3(0f, i * fh + fh - 0.3f, 9f), new Vector3(14.2f, 0.3f, 14.2f), mWhiteConcrete, new Vector2(3f, 3f), yaw, collider: false);
            }
            Box("RoofCap", b, new Vector3(0f, floors * fh, 9f), new Vector3(9f, 2.2f, 9f), mMetalLight, null, floors * 3f);
            Entrance(b, 0f, 2.5f, 5f);
        }

        // 4 ---------------------------------------------------------------------------------
        static void CascadeTerraces(Transform b)
        {
            Box("Level1", b, new Vector3(0f, 0f, 9f), new Vector3(17f, 16f, 18f), mResidential, new Vector2(3f, 3.2f));
            Box("Terrace1", b, new Vector3(0f, 16f, 9f), new Vector3(17.2f, 0.35f, 18.2f), mGrass, new Vector2(4f, 4f));
            Box("Level2", b, new Vector3(0f, 16.35f, 10.5f), new Vector3(13f, 14f, 14f), mGlassGreen, new Vector2(3f, 3.5f));
            Box("Terrace2", b, new Vector3(0f, 30.35f, 10.5f), new Vector3(13.2f, 0.35f, 14.2f), mGrass, new Vector2(4f, 4f));
            Box("Level3", b, new Vector3(0f, 30.7f, 12f), new Vector3(9f, 13f, 10f), mGlassGreen, new Vector2(3f, 3.25f));
            Box("Roof3", b, new Vector3(0f, 43.7f, 12f), new Vector3(9.4f, 0.4f, 10.4f), mWhiteConcrete, new Vector2(3f, 3f));
            Box("Rail1", b, new Vector3(0f, 16.35f, 0.05f), new Vector3(17f, 1.0f, 0.05f), mGlassRail, collider: false, shadows: false);
            Box("Rail2", b, new Vector3(0f, 30.7f, 3.55f), new Vector3(13f, 1.0f, 0.05f), mGlassRail, collider: false, shadows: false);
            for (float x = -7.5f; x <= 7.6f; x += 2.5f)
                Ico("TerraceShrub", b, new Vector3(x, 16.8f, 1.6f), Vector3.one * Rand(0.55f, 0.75f), mFoliage[rng.Next(mFoliage.Length)]);
            for (float x = -5.5f; x <= 5.6f; x += 2.2f)
                Ico("TerraceShrub", b, new Vector3(x, 31.1f, 5.2f), Vector3.one * Rand(0.5f, 0.7f), mFoliage[rng.Next(mFoliage.Length)]);
            Entrance(b, 0f, 0f, 6f);
        }

        // 5 ---------------------------------------------------------------------------------
        static void OrbitTower(Transform b)
        {
            var cylinder = CylinderMesh(8f, 64f, 40, GlassUV);
            var tower = MeshObject("Cylinder", b, new Vector3(0f, 0f, 9f), cylinder, mGlassSilver, Vector3.one);
            tower.AddComponent<MeshCollider>().sharedMesh = cylinder;
            for (int k = 1; k <= 4; k++)
                Prim(PrimitiveType.Cylinder, "Ring" + k, b, new Vector3(0f, k * 14.4f, 9f), new Vector3(17.2f, 0.18f, 17.2f), mWhiteConcrete);
            Prim(PrimitiveType.Cylinder, "RoofDisc", b, new Vector3(0f, 64.2f, 9f), new Vector3(16.6f, 0.2f, 16.6f), mWhiteConcrete);
            Prim(PrimitiveType.Cylinder, "Crown", b, new Vector3(0f, 66f, 9f), new Vector3(9f, 1.6f, 9f), mMetalLight);
            Prim(PrimitiveType.Cylinder, "Antenna", b, new Vector3(0f, 74f, 9f), new Vector3(0.3f, 6.5f, 0.3f), mMetalLight);
            Entrance(b, 0f, 1.2f, 6f);
        }

        // 6 ---------------------------------------------------------------------------------
        static void CantileverGallery(Transform b)
        {
            Box("GroundFloor", b, new Vector3(0f, 0f, 10f), new Vector3(13f, 7f, 16f), mGlassLobby, new Vector2(2.5f, 7f));
            Box("Upper", b, new Vector3(0f, 7f, 8f), new Vector3(17f, 12f, 20f), mCorten, new Vector2(3f, 3f));
            Box("Ribbon", b, new Vector3(0f, 9.5f, -2.1f), new Vector3(15f, 5f, 0.2f), mGlassDark, collider: false);
            for (int i = 0; i < 14; i++)
                Box("Fin", b, new Vector3(-7.8f + i * 1.2f, 7f, -2.35f), new Vector3(0.18f, 12f, 0.5f), mWood, collider: false);
            Box("Roof", b, new Vector3(0f, 19f, 8f), new Vector3(17.3f, 0.4f, 20.3f), mWhiteConcrete, new Vector2(3f, 3f));
            Entrance(b, 0f, 2f, 6f, canopy: false); // the cantilever itself shelters the entrance
            // sculpture on the forecourt
            var art = Node("Sculpture", b, new Vector3(-5.5f, 0f, -2.2f)).transform;
            Box("Plinth", art, Vector3.zero, new Vector3(1.2f, 0.5f, 1.2f), mStone);
            var ring = Prim(PrimitiveType.Cylinder, "Ring", art, new Vector3(0f, 1.6f, 0f), new Vector3(2f, 0.08f, 2f), mCorten, false, Quaternion.Euler(90f, 30f, 0f));
            ring.name = "ArtDisc";
        }

        // 7 ---------------------------------------------------------------------------------
        static void LineaApartments(Transform b)
        {
            Box("Main", b, new Vector3(0f, 0f, 7f), new Vector3(16f, 32f, 14f), mResidential, new Vector2(3f, 3.2f));
            Box("Lobby", b, new Vector3(0f, 0.2f, -0.06f), new Vector3(10f, 2.8f, 0.12f), mGlassLobby, new Vector2(2.5f, 3f), collider: false);
            for (int f = 1; f <= 9; f++)
            {
                float y = f * 3.2f;
                Box("Balcony" + f, b, new Vector3(0f, y - 0.1f, -0.8f), new Vector3(14f, 0.2f, 1.6f), mWhiteConcrete, new Vector2(3f, 3f), collider: false);
                Box("Rail" + f, b, new Vector3(0f, y + 0.1f, -1.58f), new Vector3(14f, 1.0f, 0.04f), mGlassRail, collider: false, shadows: false);
            }
            Box("Roof", b, new Vector3(0f, 32f, 7f), new Vector3(16.4f, 0.5f, 14.4f), mWhiteConcrete, new Vector2(3f, 3f));
            Box("RoofGarden", b, new Vector3(0f, 32.5f, 7f), new Vector3(10f, 0.3f, 8f), mGrass, new Vector2(4f, 4f));
            for (int i = 0; i < 5; i++)
                Ico("RoofShrub", b, new Vector3(-4f + i * 2f, 33.2f, 7f + Rand(-2f, 2f)), Vector3.one * Rand(0.5f, 0.8f), mFoliage[rng.Next(mFoliage.Length)]);
            Entrance(b, 0f, 0f, 5f, canopy: false); // first-floor balcony acts as the canopy
        }

        // 8 ---------------------------------------------------------------------------------
        static void PrismTechCenter(Transform b)
        {
            Box("Tower", b, new Vector3(-3.5f, 0f, 9f), new Vector3(10f, 52f, 16f), mGlassSilver, GlassUV);
            Box("Wing", b, new Vector3(5f, 0f, 9f), new Vector3(7f, 24f, 16f), mGlassDeepBlue, GlassUV);
            Box("LedEdgeA", b, new Vector3(1.5f, 0f, 0.95f), new Vector3(0.15f, 52f, 0.15f), mLed, collider: false, shadows: false);
            Box("LedEdgeB", b, new Vector3(-8.5f, 0f, 0.95f), new Vector3(0.15f, 52f, 0.15f), mLed, collider: false, shadows: false);
            Box("TowerCap", b, new Vector3(-3.5f, 52f, 9f), new Vector3(10.4f, 0.5f, 16.4f), mMetalLight);
            var solar = Node("SolarRoof", b, new Vector3(-3.5f, 54.3f, 9f)).transform;
            solar.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Box("Panels", solar, Vector3.zero, new Vector3(10.2f, 0.25f, 17f), mSolar, collider: false);
            Box("SupportA", b, new Vector3(-7.5f, 52.5f, 16f), new Vector3(0.3f, 3.6f, 0.3f), mMetalDark, collider: false);
            Box("SupportB", b, new Vector3(0.5f, 52.5f, 16f), new Vector3(0.3f, 3.6f, 0.3f), mMetalDark, collider: false);
            Box("WingGarden", b, new Vector3(5f, 24f, 9f), new Vector3(7.2f, 0.3f, 16.2f), mGrass, new Vector2(4f, 4f));
            for (int i = 0; i < 4; i++)
                Ico("WingShrub", b, new Vector3(5f + Rand(-2f, 2f), 24.7f, 3f + i * 4f), Vector3.one * Rand(0.6f, 0.9f), mFoliage[rng.Next(mFoliage.Length)]);
            Entrance(b, -3.5f, 1f, 6f);
        }

        // ------------------------------------------------------------------ courtyards behind the buildings

        static void BuildCourtyards()
        {
            var root = Node("Courtyards", staticRoot, Vector3.zero).transform;
            foreach (float cx in new[] { -56f, 56f })
            {
                foreach (int side in new[] { 1, -1 })
                {
                    var c = Node("Courtyard", root, new Vector3(cx, SlabTop, side * 39.5f)).transform;
                    GrassBed(c, new Vector3(-10f, 0f, 0f), 14f, 7f, 2);
                    GrassBed(c, new Vector3(10f, 0f, 0f), 14f, 7f, 2);
                    MakeBench(c, new Vector3(0f, 0f, 1.6f), 0f);
                    MakeBench(c, new Vector3(0f, 0f, -1.6f), 180f);
                }
            }
        }

        static void GrassBed(Transform parent, Vector3 center, float w, float d, int trees)
        {
            var bed = Node("GrassBed", parent, center).transform;
            Box("Border", bed, Vector3.zero, new Vector3(w, 0.18f, d), mConcrete);
            Box("Lawn", bed, new Vector3(0f, 0.05f, 0f), new Vector3(w - 0.4f, 0.15f, d - 0.4f), mGrass, new Vector2(4f, 4f), collider: false, shadows: false);
            for (int i = 0; i < trees; i++)
            {
                float x = -w * 0.5f + w * (i + 0.5f) / trees + Rand(-1f, 1f);
                MakeTree(bed, new Vector3(x, 0.2f, Rand(-d * 0.2f, d * 0.2f)), Rand(0.95f, 1.25f), false);
            }
            int bushes = Mathf.Max(2, Mathf.RoundToInt(w / 3f));
            for (int i = 0; i < bushes; i++)
            {
                Vector3 p = new Vector3(Rand(-w * 0.42f, w * 0.42f), 0.45f, (i % 2 == 0 ? 1f : -1f) * d * 0.33f);
                Ico("Bush", bed, p, new Vector3(0.7f, 0.55f, 0.7f) * Rand(0.8f, 1.2f), mFoliage[rng.Next(mFoliage.Length)]);
            }
        }
    }
}
