using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ModernVRCity.EditorTools
{
    /// <summary>
    /// Generates the whole Modern VR City scene from code (menu: Modern VR City > Build City Scene).
    /// Everything (textures, materials, meshes, scene) is written to Assets/ModernVRCity.
    /// </summary>
    public static partial class CityBuilder
    {
        public const string RootDir = "Assets/ModernVRCity";
        const string GenDir = RootDir + "/Generated";
        const string TexDir = GenDir + "/Textures";
        const string MatDir = GenDir + "/Materials";
        const string MeshAssetPath = GenDir + "/CityMeshes.asset";
        public const string ScenePath = RootDir + "/Scenes/ModernVRCity.unity";
        const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        static Dictionary<string, Material> mats;
        static Dictionary<string, Mesh> meshes;
        static Mesh meshContainer;
        static TMP_FontAsset font;
        static System.Random rng;
        static Transform staticRoot;
        static Transform dynamicRoot;
        static List<CityLandmark> landmarks;

        // ------------------------------------------------------------------ entry points

        [MenuItem("Modern VR City/Build City Scene", priority = 0)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureTMPEssentials();
            Build();
            EditorSceneManager.OpenScene(ScenePath);
        }

        /// <summary>Batch mode: -executeMethod ModernVRCity.EditorTools.CityBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            try
            {
                EnsureTMPEssentials();
                Build();
                CityCapture.CaptureAll();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Batch mode: -executeMethod ModernVRCity.EditorTools.CityBuilder.ImportTMPFromCommandLine</summary>
        public static void ImportTMPFromCommandLine()
        {
            EnsureTMPEssentials();
        }

        public static void EnsureTMPEssentials()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath) != null) return;
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui/package.json");
            string package = info != null
                ? Path.Combine(info.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage")
                : Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            Debug.Log("[ModernVRCity] Importing TMP Essential Resources from " + package);
            AssetDatabase.ImportPackage(package, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void Build()
        {
            mats = new Dictionary<string, Material>();
            meshes = new Dictionary<string, Mesh>();
            rng = new System.Random(20261212);
            landmarks = new List<CityLandmark>();
            reserved = new List<Vector3>();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrepareFolders();

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (font == null) Debug.LogWarning("[ModernVRCity] TMP font not found - signs will use TMP defaults.");

            CreateTextures();
            CreateMaterials();

            staticRoot = new GameObject("City_Static").transform;
            dynamicRoot = new GameObject("City_Dynamic").transform;

            BuildEnvironment();
            BuildGround();
            BuildRoads();
            BuildSidewalks();
            BuildBuildings();     // buildings, park and market reserve their entrances first...
            BuildCourtyards();
            BuildPark();
            BuildMarket();
            BuildStreetFurniture(); // ...so street trees and lamps never block them
            BuildParkedCars();
            BuildTraffic();
            BuildPerimeter();
            var player = BuildPlayer();
            BuildTourManager(player);

            MarkStatic(staticRoot);

            AssetDatabase.SaveAssets();
            EnsureFolder(RootDir + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int renderers = staticRoot.GetComponentsInChildren<MeshRenderer>(true).Length +
                            dynamicRoot.GetComponentsInChildren<MeshRenderer>(true).Length;
            Debug.Log($"[ModernVRCity] City built -> {ScenePath} ({renderers} mesh renderers, {landmarks.Count} landmarks)");
        }

        // ------------------------------------------------------------------ folders

        static void PrepareFolders()
        {
            if (AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.DeleteAsset(GenDir);
            EnsureFolder(TexDir);
            EnsureFolder(MatDir);
            meshContainer = new Mesh { name = "CityMeshes" };
            AssetDatabase.CreateAsset(meshContainer, MeshAssetPath);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------------ textures

        static Texture2D tAsphalt, tPavers, tGrass, tConcrete, tGravel, tWood, tGlass, tResidential, tCrosswalk, tSoft;

        static void CreateTextures()
        {
            tAsphalt = SaveTex("Asphalt", Gen(256, (u, v, x, y) =>
            {
                float g = 0.15f + Fbm(u, v, 8, 4, 1) * 0.10f;
                float s = Hash(x, y, 7);
                if (s > 0.97f) g += 0.12f * (s - 0.97f) / 0.03f;
                if (s < 0.02f) g -= 0.04f;
                return new Color(g, g, g * 1.03f, 1f);
            }));

            tGrass = SaveTex("Grass", Gen(256, (u, v, x, y) =>
            {
                float n = Fbm(u, v, 8, 4, 2);
                float m = Fbm(u, v, 4, 3, 3);
                Color c = Color.Lerp(new Color(0.16f, 0.33f, 0.10f), new Color(0.34f, 0.53f, 0.18f), n);
                c = Color.Lerp(c, new Color(0.42f, 0.46f, 0.20f), m * 0.35f);
                c *= 0.9f + Hash(x, y, 9) * 0.2f;
                c.a = 1f;
                return c;
            }));

            // 256 px = 2 m: running-bond pavers 0.5 m x 0.25 m
            tPavers = SaveTex("Pavers", Gen(256, (u, v, x, y) =>
            {
                int row = y / 32;
                int offset = (row % 2) * 32;
                int px = (x + offset) % 256;
                int brick = px / 64;
                int lx = px % 64, ly = y % 32;
                if (lx < 2 || ly < 2) return new Color(0.42f, 0.41f, 0.39f, 1f);
                float g = 0.70f + (Hash(brick, row, 5) - 0.5f) * 0.10f + (Fbm(u, v, 16, 3, 6) - 0.5f) * 0.06f;
                return new Color(g, g * 0.98f, g * 0.94f, 1f);
            }));

            tConcrete = SaveTex("Concrete", Gen(256, (u, v, x, y) =>
            {
                float g = 0.80f + (Fbm(u, v, 8, 4, 4) - 0.5f) * 0.14f + (Hash(x, y, 8) - 0.5f) * 0.04f;
                return new Color(g, g, g, 1f);
            }));

            tGravel = SaveTex("Gravel", Gen(128, (u, v, x, y) =>
            {
                float g = 0.42f + (Hash(x, y, 6) - 0.5f) * 0.25f + (Fbm(u, v, 8, 3, 7) - 0.5f) * 0.10f;
                return new Color(g, g, g * 0.97f, 1f);
            }));

            tWood = SaveTex("Wood", Gen(256, (u, v, x, y) =>
            {
                int plank = y / 32;
                if (y % 32 < 2) return new Color(0.22f, 0.14f, 0.08f, 1f);
                float grain = ValueNoise(u * 4f, v * 64f, 4, 64, 20 + plank);
                float tone = 0.85f + (Hash(plank, 0, 21) - 0.5f) * 0.2f;
                Color c = new Color(0.56f, 0.38f, 0.22f) * (tone * (0.82f + grain * 0.3f));
                c.a = 1f;
                return c;
            }));

            // Curtain-wall module: 256 px = 3 m wide x 3.6 m tall (one floor, two window bays)
            tGlass = SaveTex("GlassFacade", Gen(256, (u, v, x, y) =>
            {
                Color frame = new Color(0.84f, 0.86f, 0.88f, 1f);
                bool mullion = x < 3 || x > 252 || (x >= 127 && x <= 129);
                bool transom = (y >= 54 && y <= 57) || y < 2 || y > 253;
                if (mullion || transom) return frame;
                if (y < 54)
                {
                    float s = 0.40f + Fbm(u, v, 8, 2, 12) * 0.05f;
                    return new Color(s, s * 1.04f, s * 1.1f, 1f);
                }
                float g = Mathf.Lerp(0.52f, 0.86f, (v - 0.22f) / 0.78f);
                float streak = Mathf.Repeat(u * 1.0f + v * 0.6f, 1f);
                if (streak < 0.07f) g += 0.07f;
                return new Color(g * 0.94f, g * 0.98f, g, 1f);
            }));

            // Residential module: 256 px = 3 m wide x 3.2 m tall, one punched window
            tResidential = SaveTex("ResidentialFacade", Gen(256, (u, v, x, y) =>
            {
                bool inFrame = x >= 46 && x <= 210 && y >= 80 && y <= 232;
                bool inGlass = x >= 51 && x <= 205 && y >= 85 && y <= 227;
                bool sill = x >= 40 && x <= 216 && y >= 72 && y < 80;
                if (inGlass)
                {
                    if (x >= 127 && x <= 129) return new Color(0.28f, 0.29f, 0.31f, 1f);
                    float g = Mathf.Lerp(0.20f, 0.42f, (y - 85f) / 142f);
                    return new Color(g * 0.85f, g * 0.95f, g * 1.1f, 1f);
                }
                if (inFrame) return new Color(0.27f, 0.28f, 0.30f, 1f);
                if (sill) return new Color(0.74f, 0.74f, 0.73f, 1f);
                float w = 0.92f + (Fbm(u, v, 8, 3, 13) - 0.5f) * 0.06f;
                return new Color(w, w * 0.98f, w * 0.94f, 1f);
            }));

            // Zebra crossing: one stripe + one gap per metre (alpha clipped)
            tCrosswalk = SaveTex("Crosswalk", Gen(64, (u, v, x, y) =>
                x < 32 ? new Color(0.95f, 0.95f, 0.95f, 1f) : new Color(0.95f, 0.95f, 0.95f, 0f)), alpha: true);

            tSoft = SaveTex("SoftParticle", Gen(64, (u, v, x, y) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                float a = Mathf.Clamp01(1f - d);
                return new Color(1f, 1f, 1f, a * a);
            }), alpha: true, repeat: false);
        }

        delegate Color PixelFunc(float u, float v, int x, int y);

        static Texture2D Gen(int size, PixelFunc f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = f((x + 0.5f) / size, (y + 0.5f) / size, x, y);
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D SaveTex(string name, Texture2D tex, bool alpha = false, bool repeat = true)
        {
            string path = $"{TexDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = alpha;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        static int Mod(int a, int m)
        {
            int r = a % m;
            return r < 0 ? r + m : r;
        }

        /// <summary>Tileable value noise (period in cells on each axis).</summary>
        static float ValueNoise(float x, float y, int periodX, int periodY, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            int xa = Mod(x0, periodX), xb = Mod(x0 + 1, periodX);
            int ya = Mod(y0, periodY), yb = Mod(y0 + 1, periodY);
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float u, float v, int baseFreq, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int f = baseFreq;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(u * f, v * f, f, f, seed + i * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                f *= 2;
            }
            return sum / norm;
        }

        // ------------------------------------------------------------------ materials

        static Material mAsphalt, mPavers, mGrass, mConcrete, mConcreteWarm, mCurb, mWhiteConcrete, mMarkWhite, mMarkYellow, mCrosswalk;
        static Material mGlassBlue, mGlassTeal, mGlassSilver, mGlassGreen, mGlassBronze, mGlassDeepBlue, mGlassLobby, mGlassDark, mGlassRail;
        static Material mResidential, mCorten, mMetalLight, mMetalDark, mGravel, mWood, mSoil, mBark, mHedge, mWater, mStone;
        static Material mLampLight, mLed, mRubber, mHeadlight, mTaillight, mCarGlass, mBoardPanel, mShopWall, mShopGlass, mSolar, mHud, mParticle;
        static Material[] mFoliage, mPaint, mFruit;

        static readonly Vector2 UV1 = new Vector2(1f, 1f);

        static void CreateMaterials()
        {
            mAsphalt = Mat("Asphalt", new Color(0.9f, 0.9f, 0.9f), 0.12f, 0f, tAsphalt);
            mPavers = Mat("Pavers", Color.white, 0.2f, 0f, tPavers);
            mGrass = Mat("Grass", Color.white, 0.05f, 0f, tGrass);
            mConcrete = Mat("Concrete", new Color(0.86f, 0.86f, 0.84f), 0.25f, 0f, tConcrete);
            mConcreteWarm = Mat("ConcreteWarm", new Color(0.86f, 0.81f, 0.74f), 0.25f, 0f, tConcrete);
            mCurb = Mat("Curb", new Color(0.72f, 0.72f, 0.72f), 0.2f, 0f, tConcrete);
            mWhiteConcrete = Mat("WhiteConcrete", new Color(0.95f, 0.95f, 0.94f), 0.35f, 0f, tConcrete);
            mMarkWhite = Mat("MarkingWhite", new Color(0.93f, 0.93f, 0.93f), 0.3f);
            mMarkYellow = Mat("MarkingYellow", new Color(0.95f, 0.74f, 0.12f), 0.3f);
            mCrosswalk = Mat("Crosswalk", Color.white, 0.3f, 0f, tCrosswalk, alphaClip: true);

            mGlassBlue = Mat("GlassBlue", new Color(0.55f, 0.72f, 0.95f), 0.92f, 0.55f, tGlass);
            mGlassTeal = Mat("GlassTeal", new Color(0.50f, 0.82f, 0.82f), 0.9f, 0.5f, tGlass);
            mGlassSilver = Mat("GlassSilver", new Color(0.82f, 0.85f, 0.9f), 0.92f, 0.6f, tGlass);
            mGlassGreen = Mat("GlassGreen", new Color(0.62f, 0.84f, 0.68f), 0.9f, 0.5f, tGlass);
            mGlassBronze = Mat("GlassBronze", new Color(0.9f, 0.74f, 0.55f), 0.9f, 0.55f, tGlass);
            mGlassDeepBlue = Mat("GlassDeepBlue", new Color(0.35f, 0.48f, 0.75f), 0.92f, 0.6f, tGlass);
            mGlassLobby = Mat("GlassLobby", new Color(0.42f, 0.47f, 0.52f), 0.92f, 0.4f, tGlass);
            mGlassDark = Mat("GlassDark", new Color(0.12f, 0.14f, 0.17f), 0.95f, 0.3f);
            mGlassRail = Mat("GlassRailing", new Color(0.75f, 0.88f, 0.92f, 0.35f), 0.95f, 0.1f, transparent: true);

            mResidential = Mat("ResidentialFacade", Color.white, 0.3f, 0f, tResidential);
            mCorten = Mat("Corten", new Color(0.62f, 0.37f, 0.23f), 0.3f, 0.1f, tConcrete);
            mMetalLight = Mat("MetalLight", new Color(0.8f, 0.82f, 0.84f), 0.65f, 0.8f);
            mMetalDark = Mat("MetalDark", new Color(0.17f, 0.18f, 0.19f), 0.5f, 0.6f);
            mGravel = Mat("RoofGravel", Color.white, 0.1f, 0f, tGravel);
            mWood = Mat("Wood", Color.white, 0.3f, 0f, tWood);
            mSoil = Mat("Soil", new Color(0.24f, 0.17f, 0.11f), 0.05f);
            mBark = Mat("Bark", new Color(0.33f, 0.24f, 0.17f), 0.1f);
            mHedge = Mat("Hedge", new Color(0.19f, 0.40f, 0.17f), 0.1f);
            mWater = Mat("Water", new Color(0.22f, 0.47f, 0.62f), 0.96f, 0.1f);
            mStone = Mat("StoneWhite", new Color(0.9f, 0.89f, 0.86f), 0.4f, 0f, tConcrete);

            mLampLight = Mat("LampLight", new Color(1f, 0.95f, 0.85f), 0.5f, 0f, null, new Color(1.6f, 1.4f, 1.0f));
            mLed = Mat("LedCyan", new Color(0.3f, 0.9f, 1f), 0.5f, 0f, null, new Color(0.4f, 1.6f, 2.0f));
            mRubber = Mat("Rubber", new Color(0.06f, 0.06f, 0.06f), 0.3f);
            mHeadlight = Mat("Headlight", Color.white, 0.9f, 0f, null, new Color(1.5f, 1.5f, 1.4f));
            mTaillight = Mat("Taillight", new Color(0.8f, 0.05f, 0.05f), 0.9f, 0f, null, new Color(1.4f, 0.05f, 0.05f));
            mCarGlass = Mat("CarGlass", new Color(0.07f, 0.09f, 0.12f), 0.95f, 0.3f);
            mBoardPanel = Mat("BoardPanel", new Color(0.07f, 0.10f, 0.17f), 0.7f, 0.2f);
            mShopWall = Mat("ShopWall", new Color(0.95f, 0.93f, 0.89f), 0.25f, 0f, tConcrete);
            mShopGlass = Mat("ShopGlass", new Color(0.30f, 0.26f, 0.20f), 0.95f, 0.2f, null, new Color(0.30f, 0.22f, 0.12f));
            mSolar = Mat("SolarPanel", new Color(0.08f, 0.12f, 0.25f), 0.9f, 0.5f);
            mHud = Mat("HudPanel", new Color(0.03f, 0.06f, 0.11f), 0f, 0f, null, null, false, false, unlit: true);

            mParticle = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "FountainSpray" };
            mParticle.SetTexture("_BaseMap", tSoft);
            mParticle.SetColor("_BaseColor", new Color(0.85f, 0.93f, 1f, 0.75f));
            MakeTransparent(mParticle);
            AssetDatabase.CreateAsset(mParticle, $"{MatDir}/FountainSpray.mat");

            mFoliage = new[]
            {
                Mat("Foliage1", new Color(0.22f, 0.48f, 0.19f), 0.1f),
                Mat("Foliage2", new Color(0.31f, 0.57f, 0.21f), 0.1f),
                Mat("Foliage3", new Color(0.17f, 0.40f, 0.24f), 0.1f),
            };
            Color[] paints =
            {
                new Color(0.92f, 0.92f, 0.92f), new Color(0.07f, 0.07f, 0.08f), new Color(0.62f, 0.64f, 0.67f),
                new Color(0.70f, 0.07f, 0.07f), new Color(0.10f, 0.22f, 0.55f), new Color(0.25f, 0.27f, 0.30f),
                new Color(0.08f, 0.45f, 0.45f), new Color(0.88f, 0.55f, 0.10f),
            };
            mPaint = new Material[paints.Length];
            for (int i = 0; i < paints.Length; i++) mPaint[i] = Mat("CarPaint" + i, paints[i], 0.82f, 0.4f);
            mFruit = new[]
            {
                Mat("FruitRed", new Color(0.8f, 0.1f, 0.08f), 0.6f),
                Mat("FruitOrange", new Color(0.95f, 0.5f, 0.08f), 0.5f),
                Mat("FruitYellow", new Color(0.95f, 0.85f, 0.2f), 0.5f),
                Mat("FruitGreen", new Color(0.4f, 0.7f, 0.15f), 0.5f),
            };
        }

        static Material Mat(string name, Color color, float smoothness = 0.3f, float metallic = 0f, Texture2D tex = null,
            Color? emission = null, bool transparent = false, bool alphaClip = false, bool unlit = false)
        {
            if (mats.TryGetValue(name, out var existing)) return existing;
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (!unlit)
            {
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (transparent) MakeTransparent(m);
            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, $"{MatDir}/{name}.mat");
            mats[name] = m;
            return m;
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        // ------------------------------------------------------------------ meshes

        class MeshBuilder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            public int Vert(Vector3 p, Vector3 n, Vector2 uv)
            {
                V.Add(p); N.Add(n); U.Add(uv);
                return V.Count - 1;
            }

            /// <summary>Adds a triangle and makes sure it faces along <paramref name="outward"/>.</summary>
            public void Tri(int a, int b, int c, Vector3 outward)
            {
                Vector3 cross = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
                if (Vector3.Dot(cross, outward) < 0f) { T.Add(a); T.Add(c); T.Add(b); }
                else { T.Add(a); T.Add(b); T.Add(c); }
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i0 = Vert(a, n, ua), i1 = Vert(b, n, ub), i2 = Vert(c, n, uc), i3 = Vert(d, n, ud);
                Tri(i0, i1, i2, n);
                Tri(i0, i2, i3, n);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(V);
                mesh.SetNormals(N);
                mesh.SetUVs(0, U);
                mesh.SetTriangles(T, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }

        static Mesh StoreMesh(string key, Mesh mesh)
        {
            AssetDatabase.AddObjectToAsset(mesh, meshContainer);
            meshes[key] = mesh;
            return mesh;
        }

        /// <summary>Box with its pivot at the bottom centre and UVs in metres (uvMeters = metres per texture repeat).</summary>
        static Mesh BoxMesh(Vector3 size, Vector2 uvMeters)
        {
            string key = $"Box_{size.x:0.###}x{size.y:0.###}x{size.z:0.###}_uv{uvMeters.x:0.##}x{uvMeters.y:0.##}";
            if (meshes.TryGetValue(key, out var cached)) return cached;

            var mb = new MeshBuilder();
            Vector3 half = size * 0.5f;
            Vector3 lift = new Vector3(0f, half.y, 0f);
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up, Vector3.down };
            foreach (var n in normals)
            {
                bool vertical = Mathf.Abs(n.y) > 0.5f;
                Vector3 up = vertical ? Vector3.forward : Vector3.up;
                Vector3 right = vertical ? (n.y > 0 ? Vector3.right : Vector3.left) : Vector3.Cross(Vector3.up, -n);
                float hn = Mathf.Abs(n.x) * half.x + Mathf.Abs(n.y) * half.y + Mathf.Abs(n.z) * half.z;
                float hr = Mathf.Abs(right.x) * half.x + Mathf.Abs(right.y) * half.y + Mathf.Abs(right.z) * half.z;
                float hu = Mathf.Abs(up.x) * half.x + Mathf.Abs(up.y) * half.y + Mathf.Abs(up.z) * half.z;
                Vector3 c = n * hn + lift;
                float su = uvMeters.x, sv = vertical ? uvMeters.x : uvMeters.y;
                mb.Quad(c - right * hr - up * hu, c - right * hr + up * hu, c + right * hr + up * hu, c + right * hr - up * hu, n,
                    new Vector2(0f, 0f), new Vector2(0f, 2f * hu / sv), new Vector2(2f * hr / su, 2f * hu / sv), new Vector2(2f * hr / su, 0f));
            }
            return StoreMesh(key, mb.ToMesh(key));
        }

        /// <summary>Vertical cylinder, pivot at the bottom centre, UVs in metres.</summary>
        static Mesh CylinderMesh(float radius, float height, int segments, Vector2 uvMeters)
        {
            string key = $"Cyl_{radius:0.##}_{height:0.##}_{segments}_uv{uvMeters.x:0.##}x{uvMeters.y:0.##}";
            if (meshes.TryGetValue(key, out var cached)) return cached;

            var mb = new MeshBuilder();
            float circumference = 2f * Mathf.PI * radius;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 n0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 n1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 nm = (n0 + n1).normalized;
                float u0 = circumference * i / segments / uvMeters.x, u1 = circumference * (i + 1) / segments / uvMeters.x;
                float vt = height / uvMeters.y;
                int b0 = mb.Vert(n0 * radius, n0, new Vector2(u0, 0f));
                int t0 = mb.Vert(n0 * radius + Vector3.up * height, n0, new Vector2(u0, vt));
                int t1 = mb.Vert(n1 * radius + Vector3.up * height, n1, new Vector2(u1, vt));
                int b1 = mb.Vert(n1 * radius, n1, new Vector2(u1, 0f));
                mb.Tri(b0, t0, t1, nm);
                mb.Tri(b0, t1, b1, nm);

                int c = mb.Vert(Vector3.up * height, Vector3.up, new Vector2(0.5f, 0.5f));
                int p0 = mb.Vert(n0 * radius + Vector3.up * height, Vector3.up, new Vector2(n0.x * radius / uvMeters.x, n0.z * radius / uvMeters.x));
                int p1 = mb.Vert(n1 * radius + Vector3.up * height, Vector3.up, new Vector2(n1.x * radius / uvMeters.x, n1.z * radius / uvMeters.x));
                mb.Tri(c, p0, p1, Vector3.up);
            }
            return StoreMesh(key, mb.ToMesh(key));
        }

        /// <summary>Low-poly faceted sphere used for tree crowns, bushes and fruit.</summary>
        static Mesh IcoMesh()
        {
            const string key = "Icosphere_LowPoly";
            if (meshes.TryGetValue(key, out var cached)) return cached;

            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var tris = new List<Vector3[]>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 a = verts[faces[i]], b = verts[faces[i + 1]], c = verts[faces[i + 2]];
                Vector3 ab = ((a + b) * 0.5f).normalized, bc = ((b + c) * 0.5f).normalized, ca = ((c + a) * 0.5f).normalized;
                tris.Add(new[] { a, ab, ca });
                tris.Add(new[] { b, bc, ab });
                tris.Add(new[] { c, ca, bc });
                tris.Add(new[] { ab, bc, ca });
            }

            var mb = new MeshBuilder();
            foreach (var tri in tris)
            {
                Vector3 a = Jitter(tri[0]), b = Jitter(tri[1]), c = Jitter(tri[2]);
                Vector3 centroid = (a + b + c) / 3f;
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, centroid) < 0f) n = -n;
                int i0 = mb.Vert(a, n, new Vector2(a.x, a.z));
                int i1 = mb.Vert(b, n, new Vector2(b.x, b.z));
                int i2 = mb.Vert(c, n, new Vector2(c.x, c.z));
                mb.Tri(i0, i1, i2, centroid);
            }
            return StoreMesh(key, mb.ToMesh(key));
        }

        static Vector3 Jitter(Vector3 p)
        {
            // deterministic per-vertex wobble so crowns look organic but stay watertight
            int hx = Mathf.RoundToInt(p.x * 1000f), hy = Mathf.RoundToInt(p.y * 1000f), hz = Mathf.RoundToInt(p.z * 1000f);
            float r = 0.9f + Hash(hx + hz * 7, hy, 77) * 0.2f;
            return p * r;
        }

        // ------------------------------------------------------------------ scene object helpers

        static GameObject Node(string name, Transform parent, Vector3 localPos, float yRot = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
            return go;
        }

        /// <summary>Box with metric UVs. <paramref name="bottomCenter"/> is the centre of its bottom face.</summary>
        static GameObject Box(string name, Transform parent, Vector3 bottomCenter, Vector3 size, Material mat,
            Vector2? uvMeters = null, float yRot = 0f, bool collider = true, bool shadows = true)
        {
            var go = Node(name, parent, bottomCenter, yRot);
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, uvMeters ?? UV1);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!shadows) mr.shadowCastingMode = ShadowCastingMode.Off;
            if (collider) go.AddComponent<BoxCollider>();
            return go;
        }

        static GameObject MeshObject(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat, Vector3 scale, bool shadows = true)
        {
            var go = Node(name, parent, localPos);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!shadows) mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static GameObject Ico(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool shadows = true)
        {
            var go = MeshObject(name, parent, localPos, IcoMesh(), mat, scale, shadows);
            go.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            return go;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat,
            bool collider = false, Quaternion? rotation = null, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!shadows) mr.shadowCastingMode = ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static TextMeshPro Text(string name, Transform parent, Vector3 localPos, Quaternion localRot, string text,
            Vector2 rect, float maxSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.05f;
            tmp.fontSizeMax = maxSize;
            tmp.rectTransform.sizeDelta = rect;
            tmp.ForceMeshUpdate();
            return tmp;
        }

        static void MarkStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<TMP_Text>() != null || t.GetComponent<ParticleSystem>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        static float Rand(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
