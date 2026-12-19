using DeepCast.Art;
using DeepCast.Core;
using UnityEngine;

namespace DeepCast.UI
{
    /// <summary>
    /// 도감·지도용 물고기 그림을 한 번에 렌더해 둔 아틀라스 (4×4칸). Ink = 어탁(먹 실루엣), Color = 실사 색.
    /// 화면 밖 먼 곳(y = 3000)에 물고기를 늘어놓고 직교 카메라로 한 번 찍습니다.
    /// </summary>
    public sealed class Icons
    {
        const int Grid = 4, Tile = 256;
        public RenderTexture Ink { get; private set; }
        public RenderTexture Color { get; private set; }
        private readonly Transform _parent;

        public Icons(Transform parent) { _parent = parent; }

        public Rect Uv(int speciesIndex)
        {
            int cx = speciesIndex % Grid, cy = speciesIndex / Grid;
            return new Rect(cx / (float)Grid, 1 - (cy + 1) / (float)Grid, 1f / Grid, 1f / Grid);
        }

        public void EnsureRendered()
        {
            if (Ink != null && Ink.IsCreated() && Color != null && Color.IsCreated()) return;
            Ink = Render(true);
            Color = Render(false);
        }

        private RenderTexture Render(bool ink)
        {
            var rt = new RenderTexture(Grid * Tile, Grid * Tile, 16, RenderTextureFormat.ARGB32) { name = ink ? "FishInk" : "FishColor" };
            rt.Create();
            var root = Meshes.Group("IconStage", _parent);
            root.position = new Vector3(0, 3000, 0);
            var models = new FishModel[Catalog.AllSpecies.Length];
            for (int i = 0; i < Catalog.AllSpecies.Length && i < Grid * Grid; i++)
            {
                var sp = Catalog.AllSpecies[i];
                var m = new FishModel(root, sp.Id);
                // 칸 안에 꽉 차게: 몸길이 1 기준 메시를 칸 크기에 맞춤 (장어는 길쭉하니 조금 작게)
                float size = sp.Shape == BodyShape.Eel ? 0.95f : 0.86f;
                m.Show(sp, size, ink);
                m.SetWiggle(0, 0);
                if (ink) m.SetSilhouetteColor(new UnityEngine.Color(0.08f, 0.07f, 0.07f));
                int cx = i % Grid, cy = i / Grid;
                m.Root.localPosition = new Vector3(cx + 0.5f - Grid * 0.5f, Grid * 0.5f - cy - 0.5f, 0);
                m.Root.localRotation = Quaternion.identity;
                models[i] = m;
            }
            var camGo = new GameObject("IconCam");
            camGo.transform.SetParent(root, false);
            camGo.transform.localPosition = new Vector3(0, 0, -10);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Grid * 0.5f;
            cam.aspect = 1;
            cam.nearClipPlane = 1;
            cam.farClipPlane = 20;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new UnityEngine.Color(0, 0, 0, 0);
            cam.targetTexture = rt;
            cam.enabled = false;
            cam.Render();
            cam.targetTexture = null;
            Object.Destroy(root.gameObject);
            return rt;
        }
    }

    /// <summary>낚시터 지도용 한반도 남쪽 윤곽 (대략적인 해안선 다각형을 래스터).</summary>
    public static class MapArt
    {
        // (경도, 위도) — 대략적인 남한 해안선. 게임 지도 장식용이라 정밀하지 않습니다.
        static readonly Vector2[] Coast =
        {
            new Vector2(126.1f, 37.75f), new Vector2(126.7f, 37.95f), new Vector2(127.1f, 38.3f), new Vector2(128.0f, 38.3f), new Vector2(128.35f, 38.6f),
            new Vector2(128.6f, 38.2f), new Vector2(128.95f, 37.7f), new Vector2(129.35f, 37.05f), new Vector2(129.45f, 36.4f), new Vector2(129.55f, 36.0f),
            new Vector2(129.35f, 35.5f), new Vector2(129.05f, 35.1f), new Vector2(128.6f, 35.0f), new Vector2(128.1f, 34.85f), new Vector2(127.7f, 34.7f),
            new Vector2(127.3f, 34.55f), new Vector2(126.9f, 34.45f), new Vector2(126.5f, 34.3f), new Vector2(126.3f, 34.6f), new Vector2(126.45f, 35.0f),
            new Vector2(126.55f, 35.5f), new Vector2(126.7f, 35.95f), new Vector2(126.5f, 36.3f), new Vector2(126.15f, 36.7f), new Vector2(126.6f, 37.0f),
            new Vector2(126.75f, 37.45f),
        };

        public const float LonMin = 124.8f, LonMax = 130.0f, LatMax = 38.8f, LatMin = 33.0f;
        public static float Aspect => (LonMax - LonMin) * Mathf.Cos(36 * Mathf.Deg2Rad) / (LatMax - LatMin);

        private static Texture2D _tex;

        public static Texture2D Texture
        {
            get
            {
                if (_tex != null) return _tex;
                const int h = 512;
                int w = Mathf.RoundToInt(h * Aspect);
                _tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[w * h];
                var land = new Color32(40, 88, 78, 255);
                var edge = new Color32(120, 200, 170, 255);
                var inside = new bool[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float lon = Mathf.Lerp(LonMin, LonMax, (x + 0.5f) / w);
                    float lat = Mathf.Lerp(LatMin, LatMax, (y + 0.5f) / h);
                    bool inLand = Inside(lon, lat);
                    float jx = (lon - 126.55f) / 0.36f, jy = (lat - 33.38f) / 0.17f;
                    if (jx * jx + jy * jy < 1) inLand = true; // 제주
                    inside[y * w + x] = inLand;
                }
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (!inside[i]) { px[i] = new Color32(0, 0, 0, 0); continue; }
                    bool border = x == 0 || y == 0 || x == w - 1 || y == h - 1 || !inside[i - 1] || !inside[i + 1] || !inside[i - w] || !inside[i + w];
                    px[i] = border ? edge : land;
                }
                _tex.SetPixels32(px);
                _tex.Apply();
                return _tex;
            }
        }

        static bool Inside(float x, float y)
        {
            bool c = false;
            for (int i = 0, j = Coast.Length - 1; i < Coast.Length; j = i++)
            {
                var a = Coast[i]; var b = Coast[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) c = !c;
            }
            return c;
        }

        private static Texture2D _arc;

        /// <summary>어탐 반응 모양 (∩ 아치)</summary>
        public static Texture2D Arc
        {
            get
            {
                if (_arc != null) return _arc;
                const int w = 64, h = 32;
                _arc = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2 - 1, dy = (y + 0.5f) / h; // dy 0 아래 ~ 1 위
                    float r = Mathf.Sqrt(dx * dx + dy * dy * 1.0f);
                    float a = Mathf.Clamp01(1 - Mathf.Abs(r - 0.78f) / 0.2f) * Mathf.Clamp01(dy * 4);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                _arc.SetPixels32(px);
                _arc.Apply();
                return _arc;
            }
        }
    }
}
