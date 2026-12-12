using System.IO;
using UnityEditor;
using UnityEngine;

namespace ModernVRCity.EditorTools
{
    /// <summary>Renders preview screenshots of the city into the project's Screenshots folder.</summary>
    public static class CityCapture
    {
        struct Shot
        {
            public string name;
            public Vector3 position;
            public Vector3 target;
            public float fov;
            public Shot(string name, Vector3 position, Vector3 target, float fov)
            {
                this.name = name;
                this.position = position;
                this.target = target;
                this.fov = fov;
            }
        }

        static readonly Shot[] Shots =
        {
            new Shot("01_overview", new Vector3(-125f, 85f, -145f), new Vector3(0f, 5f, 0f), 50f),
            new Shot("02_start_view", new Vector3(0f, 1.85f, 11f), new Vector3(0f, 1.7f, -30f), 80f),
            new Shot("03_main_street", new Vector3(-74f, 1.8f, -2.5f), new Vector3(10f, 6f, 1f), 75f),
            new Shot("04_city_market", new Vector3(0f, 1.8f, -11.5f), new Vector3(0f, 2.2f, -40f), 80f),
            new Shot("05_central_park", new Vector3(13f, 2.4f, 44f), new Vector3(0f, 1f, 28f), 75f),
            new Shot("06_towers_north", new Vector3(-56f, 1.95f, 6.8f), new Vector3(-62f, 30f, 32f), 85f),
            new Shot("10_market_shops", new Vector3(-2f, 1.8f, -24f), new Vector3(-12f, 3f, -42f), 75f),
            new Shot("07_aerial_east", new Vector3(140f, 70f, 95f), new Vector3(20f, 0f, 0f), 50f),
            new Shot("08_ring_road", new Vector3(91f, 1.8f, -42f), new Vector3(84f, 2f, 40f), 75f),
            new Shot("09_info_board", new Vector3(-61f, 1.75f, 5.6f), new Vector3(-61f, 1.5f, 9f), 70f),
        };

        [MenuItem("Modern VR City/Capture Screenshots", priority = 20)]
        public static void CaptureAll()
        {
            string outDir = Path.GetFullPath("Screenshots");
            Directory.CreateDirectory(outDir);
            bool asyncBefore = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;

            const int width = 1920, height = 1080;
            var go = new GameObject("__CaptureCamera");
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);

            try
            {
                foreach (var shot in Shots)
                {
                    go.transform.position = shot.position;
                    go.transform.LookAt(shot.target);
                    cam.fieldOfView = shot.fov;
                    cam.Render();
                    cam.Render(); // second pass after any lazily created resources
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(outDir, shot.name + ".png"), tex.EncodeToPNG());
                }
                Debug.Log("[ModernVRCity] Screenshots written to " + outDir);
            }
            finally
            {
                RenderTexture.active = null;
                cam.targetTexture = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(tex);
                rt.Release();
                Object.DestroyImmediate(rt);
                ShaderUtil.allowAsyncCompilation = asyncBefore;
            }
        }
    }
}
