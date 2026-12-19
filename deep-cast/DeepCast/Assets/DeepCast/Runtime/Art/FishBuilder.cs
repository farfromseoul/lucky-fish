using System.Collections.Generic;
using DeepCast.Core;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>어종별 외형 (몸 비율·지느러미·색·무늬). 실사 비율을 따르되 코드로 만든 임시 모델입니다.</summary>
    public struct FishLook
    {
        public float Height, Width, Peak;    // 몸길이 대비 최대 높이·두께, 가장 높은 지점(0 꼬리 ~ 1 머리)
        public float HeadBlunt;               // 머리 뭉툭함 0..1
        public float Stalk;                   // 꼬리자루 굵기 비율
        public int Tail;                      // 0 갈라진 꼬리, 1 반듯, 2 둥근, 3 장어형(이어진 지느러미)
        public float DorsalFrom, DorsalTo, DorsalH; // 등지느러미
        public float AnalFrom, AnalTo, AnalH;
        public bool Barbels;                  // 수염 (잉어·메기)
        public float BarbelLen;
        public Color Back, Belly, Accent, Fin;
        public Vector4 Pattern;               // 띠 개수, 띠 강도, 반점 강도, 반점 크기
        public float Sheen;
        public float EyeSize;

        public static FishLook For(Species sp)
        {
            var l = Base(sp.Shape);
            switch (sp.Id)
            {
                case "carp": Col(ref l, "#5A4B22", "#E0C98A", "#3A2E12", "#7A5A2A", 0.7f); l.Pattern = new Vector4(0, 0, 0.12f, 18); break;
                case "crucian": Col(ref l, "#45422A", "#CDBB86", "#2A281A", "#5A5236", 0.6f); break;
                case "skygazer": Col(ref l, "#6B6C66", "#ECECE6", "#2C2D2A", "#9A9890", 0.75f); l.Pattern = new Vector4(0, 0, 0.3f, 11); break;
                case "redfin": Col(ref l, "#556A72", "#F3F4F6", "#2E3A40", "#C8B9A8", 0.95f); break;
                case "bass": Col(ref l, "#41522A", "#E3E2C0", "#1A2410", "#5B6A3A", 0.45f); l.Pattern = new Vector4(0, 0, 0.5f, 6); break;
                case "bluegill": Col(ref l, "#33505C", "#DDB070", "#1E2E36", "#3E5560", 0.5f); l.Pattern = new Vector4(7, 0.35f, 0, 8); break;
                case "catfish": Col(ref l, "#2E2B22", "#BFB8A6", "#15140F", "#3A3628", 0.3f); l.Pattern = new Vector4(0, 0, 0.45f, 7); break;
                case "mandarin": Col(ref l, "#8C7340", "#E8DBB2", "#1E180C", "#7A6236", 0.4f); l.Pattern = new Vector4(0, 0, 0.85f, 9); break;
                case "kkeuri": Col(ref l, "#3E5866", "#EEEEF3", "#4A5A9A", "#9AA0B0", 0.85f); l.Pattern = new Vector4(9, 0.25f, 0, 8); break;
                case "eel": Col(ref l, "#262E26", "#C4B880", "#111611", "#2E362E", 0.85f); break;
                case "kkeokji": Col(ref l, "#4D4630", "#C2B48C", "#18140C", "#4A4230", 0.35f); l.Pattern = new Vector4(7, 0.5f, 0.2f, 10); break;
                case "rockfish": Col(ref l, "#38332C", "#9C958C", "#14120F", "#3A342C", 0.3f); l.Pattern = new Vector4(0, 0, 0.5f, 8); break;
                case "flounder": Col(ref l, "#544833", "#6A5C42", "#221C12", "#5C503A", 0.25f); l.Pattern = new Vector4(0, 0, 0.6f, 7); break;
                case "greenling": Col(ref l, "#5A4834", "#B4A080", "#241A10", "#5A4630", 0.35f); l.Pattern = new Vector4(0, 0, 0.55f, 9); break;
                case "goby": Col(ref l, "#736B52", "#CEC8B4", "#2E2A1E", "#6E6650", 0.3f); l.Pattern = new Vector4(0, 0, 0.5f, 12); break;
                case "seabass": Col(ref l, "#58666C", "#F2F2F4", "#1A1E20", "#8A9296", 0.95f); l.Pattern = new Vector4(0, 0, 0.22f, 14); break;
            }
            return l;
        }

        static void Col(ref FishLook l, string back, string belly, string accent, string fin, float sheen)
        {
            l.Back = Mats.Hex(back); l.Belly = Mats.Hex(belly); l.Accent = Mats.Hex(accent); l.Fin = Mats.Hex(fin); l.Sheen = sheen;
        }

        static FishLook Base(BodyShape s)
        {
            var l = new FishLook { Height = 0.26f, Width = 0.14f, Peak = 0.58f, HeadBlunt = 0.4f, Stalk = 0.32f, Tail = 0, DorsalFrom = 0.38f, DorsalTo = 0.6f, DorsalH = 0.1f,
                AnalFrom = 0.18f, AnalTo = 0.3f, AnalH = 0.06f, EyeSize = 0.035f };
            switch (s)
            {
                case BodyShape.Carp: l.Height = 0.29f; l.Width = 0.17f; l.DorsalFrom = 0.3f; l.DorsalTo = 0.62f; l.DorsalH = 0.09f; l.Barbels = true; l.BarbelLen = 0.04f; break;
                case BodyShape.Crucian: l.Height = 0.37f; l.Width = 0.16f; l.DorsalFrom = 0.3f; l.DorsalTo = 0.62f; l.DorsalH = 0.08f; l.EyeSize = 0.045f; break;
                case BodyShape.Torpedo: l.Height = 0.21f; l.Width = 0.11f; l.Peak = 0.62f; l.HeadBlunt = 0.15f; l.Stalk = 0.26f; l.DorsalFrom = 0.42f; l.DorsalTo = 0.55f; l.DorsalH = 0.09f; l.EyeSize = 0.04f; break;
                case BodyShape.Perch: l.Height = 0.27f; l.Width = 0.14f; l.HeadBlunt = 0.25f; l.Tail = 2; l.DorsalFrom = 0.22f; l.DorsalTo = 0.72f; l.DorsalH = 0.11f; l.Stalk = 0.36f; break;
                case BodyShape.Bass: l.Height = 0.27f; l.Width = 0.15f; l.HeadBlunt = 0.3f; l.Tail = 1; l.DorsalFrom = 0.25f; l.DorsalTo = 0.68f; l.DorsalH = 0.1f; break;
                case BodyShape.Sunfish: l.Height = 0.5f; l.Width = 0.13f; l.Peak = 0.55f; l.HeadBlunt = 0.5f; l.Tail = 1; l.DorsalFrom = 0.22f; l.DorsalTo = 0.68f; l.DorsalH = 0.09f; l.AnalFrom = 0.18f; l.AnalTo = 0.4f; l.EyeSize = 0.05f; break;
                case BodyShape.Catfish: l.Height = 0.16f; l.Width = 0.2f; l.Peak = 0.8f; l.HeadBlunt = 0.85f; l.Tail = 2; l.Stalk = 0.5f; l.DorsalFrom = 0.66f; l.DorsalTo = 0.72f; l.DorsalH = 0.04f;
                    l.AnalFrom = 0.06f; l.AnalTo = 0.6f; l.AnalH = 0.05f; l.Barbels = true; l.BarbelLen = 0.22f; l.EyeSize = 0.018f; break;
                case BodyShape.Eel: l.Height = 0.065f; l.Width = 0.06f; l.Peak = 0.7f; l.HeadBlunt = 0.5f; l.Tail = 3; l.Stalk = 0.6f; l.DorsalFrom = 0.0f; l.DorsalTo = 0.6f; l.DorsalH = 0.03f;
                    l.AnalFrom = 0.0f; l.AnalTo = 0.5f; l.AnalH = 0.025f; l.EyeSize = 0.012f; break;
                case BodyShape.Flatfish: l.Height = 0.46f; l.Width = 0.06f; l.Peak = 0.55f; l.HeadBlunt = 0.45f; l.Tail = 2; l.Stalk = 0.3f; l.DorsalFrom = 0.08f; l.DorsalTo = 0.9f; l.DorsalH = 0.06f;
                    l.AnalFrom = 0.08f; l.AnalTo = 0.7f; l.AnalH = 0.05f; break;
                case BodyShape.Rockfish: l.Height = 0.31f; l.Width = 0.17f; l.Peak = 0.65f; l.HeadBlunt = 0.45f; l.Tail = 2; l.DorsalFrom = 0.2f; l.DorsalTo = 0.72f; l.DorsalH = 0.1f; l.EyeSize = 0.05f; break;
                case BodyShape.Goby: l.Height = 0.17f; l.Width = 0.15f; l.Peak = 0.75f; l.HeadBlunt = 0.6f; l.Tail = 2; l.Stalk = 0.45f; l.DorsalFrom = 0.3f; l.DorsalTo = 0.65f; l.DorsalH = 0.07f; l.EyeSize = 0.04f; break;
                case BodyShape.Bream: l.Height = 0.42f; l.Width = 0.14f; l.DorsalFrom = 0.25f; l.DorsalTo = 0.7f; break;
                case BodyShape.Smelt: l.Height = 0.15f; l.Width = 0.08f; l.HeadBlunt = 0.1f; l.Stalk = 0.3f; break;
            }
            return l;
        }
    }

    /// <summary>
    /// 몸통 = 타원 단면을 꼬리→머리로 이은 회전체, 지느러미 = 얇은 판. 길이 1(x: -0.5 꼬리 ~ +0.5 머리) 기준.
    /// uv.x = 꼬리(0)→머리(1), uv.y = 배(-1)→등(+1). 정점 색 a = 0이면 지느러미(셰이더가 색을 비치게).
    /// </summary>
    public static class FishBuilder
    {
        const int Rings = 28, Around = 18;
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh Build(Species sp)
        {
            if (Cache.TryGetValue(sp.Id, out var m)) return m;
            m = Build(FishLook.For(sp), sp.Id);
            Cache[sp.Id] = m;
            return m;
        }

        static float Profile(FishLook l, float u)
        {
            // u: 0 꼬리 ~ 1 머리. 꼬리자루에서 가늘고, Peak에서 최대, 머리끝은 뭉툭함에 따라 둥글게.
            if (u < l.Peak)
            {
                float t = u / l.Peak;
                float s = Mathf.Sin(t * Mathf.PI * 0.5f);
                return Mathf.Lerp(l.Stalk, 1f, s * s * (3 - 2 * s) * 0.5f + s * 0.5f);
            }
            float k = (u - l.Peak) / (1 - l.Peak);
            float round = Mathf.Sqrt(Mathf.Max(0, 1 - k * k));
            float pointy = 1 - k;
            return Mathf.Max(0.02f, Mathf.Lerp(pointy * (1 - 0.3f * k), round, l.HeadBlunt));
        }

        public static Mesh Build(FishLook l, string name)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var tri = new List<int>();
            float tailU = 0.06f; // 몸통이 시작하는 곳 (그 뒤는 꼬리지느러미)

            for (int r = 0; r <= Rings; r++)
            {
                float u = Mathf.Lerp(tailU, 1f, (float)r / Rings);
                float p = Profile(l, u);
                float h = l.Height * 0.5f * p, w = l.Width * 0.5f * p;
                if (r == Rings) { h *= 0.05f; w *= 0.05f; }
                float x = u - 0.5f;
                for (int a = 0; a <= Around; a++)
                {
                    float ang = a * Mathf.PI * 2 / Around;
                    float sy = Mathf.Sin(ang), cz = Mathf.Cos(ang);
                    // 배는 조금 더 불룩, 등은 조금 더 좁게
                    float yy = sy * h * (sy < 0 ? 1.05f : 0.95f);
                    v.Add(new Vector3(x, yy, cz * w));
                    n.Add(new Vector3(0, sy / Mathf.Max(0.01f, h), cz / Mathf.Max(0.01f, w)).normalized);
                    uv.Add(new Vector2(u, sy));
                    col.Add(Color.white);
                }
            }
            for (int r = 0; r < Rings; r++)
            for (int a = 0; a < Around; a++)
            {
                int i0 = r * (Around + 1) + a, i1 = i0 + 1, i2 = i0 + Around + 1, i3 = i2 + 1;
                tri.Add(i0); tri.Add(i2); tri.Add(i1);
                tri.Add(i1); tri.Add(i2); tri.Add(i3);
            }

            Color fin = new Color(l.Fin.r, l.Fin.g, l.Fin.b, 0);
            float stalkH = l.Height * 0.5f * Profile(l, tailU);

            // 꼬리지느러미
            float tx = tailU - 0.5f;
            float span = l.Tail == 3 ? l.Height * 0.6f : l.Height * 0.75f;
            float len = l.Tail == 3 ? 0.05f : 0.13f;
            var tailPts = new List<Vector2>();
            int tailSteps = 10;
            for (int i = 0; i <= tailSteps; i++)
            {
                float t = (float)i / tailSteps * 2 - 1; // -1 아래 ~ +1 위
                float edge;
                switch (l.Tail)
                {
                    case 0: edge = len * (0.55f + 0.45f * Mathf.Abs(t)); break;   // 갈라짐
                    case 1: edge = len * 0.85f; break;                             // 반듯
                    case 2: edge = len * (1 - 0.35f * t * t); break;               // 둥금
                    default: edge = len * (1 - t * t); break;
                }
                tailPts.Add(new Vector2(tx - edge, t * span * 0.5f));
            }
            AddFan(v, n, uv, col, tri, new Vector3(tx + 0.01f, 0, 0), stalkH, tailPts, fin);

            // 등·뒷지느러미
            AddFinStrip(l, v, n, uv, col, tri, l.DorsalFrom, l.DorsalTo, l.DorsalH, +1, fin);
            if (l.AnalTo > l.AnalFrom) AddFinStrip(l, v, n, uv, col, tri, l.AnalFrom, l.AnalTo, l.AnalH, -1, fin);
            // 가슴지느러미 (양쪽)
            for (int side = -1; side <= 1; side += 2)
            {
                float u = Mathf.Min(0.82f, l.Peak + 0.1f);
                float x0 = u - 0.5f, y0 = -l.Height * 0.12f, z0 = side * l.Width * 0.5f * Profile(l, u) * 0.9f;
                int b = v.Count;
                v.Add(new Vector3(x0, y0, z0));
                v.Add(new Vector3(x0 - 0.1f, y0 - 0.03f, z0 + side * 0.05f));
                v.Add(new Vector3(x0 - 0.07f, y0 - 0.07f, z0 + side * 0.02f));
                for (int i = 0; i < 3; i++) { n.Add(new Vector3(0, 0, side)); uv.Add(new Vector2(u, -0.2f)); col.Add(fin); }
                tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
            }
            // 수염
            if (l.Barbels)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int b = v.Count;
                    float bx = 0.48f, by = -l.Height * 0.08f, bz = side * l.Width * 0.12f;
                    v.Add(new Vector3(bx, by + 0.006f, bz));
                    v.Add(new Vector3(bx, by - 0.006f, bz));
                    v.Add(new Vector3(bx - l.BarbelLen * 0.4f, by - l.BarbelLen * 0.5f, bz + side * l.BarbelLen * 0.5f));
                    for (int i = 0; i < 3; i++) { n.Add(Vector3.up); uv.Add(new Vector2(1, 0)); col.Add(new Color(l.Fin.r * 0.6f, l.Fin.g * 0.6f, l.Fin.b * 0.6f, 0)); }
                    tri.Add(b); tri.Add(b + 1); tri.Add(b + 2);
                }
            }

            var m = new Mesh { name = "Fish_" + name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        static void AddFan(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Color> col, List<int> tri, Vector3 root, float rootH, List<Vector2> edge, Color c)
        {
            int b = v.Count;
            v.Add(root + Vector3.up * rootH * 0.6f); v.Add(root + Vector3.down * rootH * 0.6f);
            for (int i = 0; i < 2; i++) { n.Add(Vector3.forward); uv.Add(new Vector2(0, 0)); col.Add(c); }
            foreach (var e in edge) { v.Add(new Vector3(e.x, e.y, 0)); n.Add(Vector3.forward); uv.Add(new Vector2(0, e.y)); col.Add(c); }
            int mid = edge.Count / 2;
            for (int i = 0; i < edge.Count - 1; i++)
            {
                int root2 = i < mid ? b + 1 : b; // 아래 절반은 아래 뿌리, 위 절반은 위 뿌리에서 부채꼴
                tri.Add(root2); tri.Add(b + 2 + i); tri.Add(b + 3 + i);
            }
            tri.Add(b); tri.Add(b + 1); tri.Add(b + 2 + mid);
        }

        static void AddFinStrip(FishLook l, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Color> col, List<int> tri, float from, float to, float height, int sign, Color c)
        {
            int steps = 8;
            int b = v.Count;
            for (int i = 0; i <= steps; i++)
            {
                float u = Mathf.Lerp(from, to, (float)i / steps);
                float bodyH = l.Height * 0.5f * Profile(l, u) * 0.92f;
                float t = (float)i / steps;
                float fh = height * (l.Tail == 3 ? 1 : Mathf.Sin(Mathf.Lerp(0.15f, 1f, t) * Mathf.PI * 0.9f + 0.2f));
                v.Add(new Vector3(u - 0.5f, sign * bodyH, 0));
                v.Add(new Vector3(u - 0.5f - fh * 0.35f, sign * (bodyH + fh), 0));
                for (int k = 0; k < 2; k++) { n.Add(Vector3.forward); uv.Add(new Vector2(u, sign)); col.Add(c); }
                if (i > 0)
                {
                    int k0 = b + (i - 1) * 2;
                    tri.Add(k0); tri.Add(k0 + 1); tri.Add(k0 + 2);
                    tri.Add(k0 + 1); tri.Add(k0 + 3); tri.Add(k0 + 2);
                }
            }
        }
    }

    /// <summary>물고기 한 마리 (몸통 + 눈). 공개·실루엣·어탁 모두 이걸 씁니다.</summary>
    public sealed class FishModel
    {
        public readonly Transform Root;
        private readonly MeshRenderer _body;
        private readonly Material _mat;
        private readonly Transform _eyeL, _eyeR;
        private readonly Material _eyeMat, _eyeSil;
        private Species _species;

        public FishModel(Transform parent, string name)
        {
            Root = Meshes.Group(name, parent);
            _mat = Mats.Fish();
            _body = Meshes.Spawn("Body", Root, null, _mat);
            _eyeMat = Mats.Prop(new Color(0.03f, 0.03f, 0.03f), 1, new Color(0.25f, 0.2f, 0.05f), 0.8f, 0);
            _eyeSil = Mats.Prop(new Color(0.02f, 0.02f, 0.03f), 0, default, 0, 0);
            var sphere = Meshes.PrimitiveMesh(PrimitiveType.Sphere);
            _eyeL = Meshes.Spawn("EyeL", Root, sphere, _eyeMat).transform;
            _eyeR = Meshes.Spawn("EyeR", Root, sphere, _eyeMat).transform;
            Root.gameObject.SetActive(false);
        }

        public Species Species => _species;

        public void Show(Species sp, float lengthM, bool silhouette)
        {
            _species = sp;
            var look = FishLook.For(sp);
            _body.GetComponent<MeshFilter>().sharedMesh = FishBuilder.Build(sp);
            _mat.SetColor("_Back", look.Back);
            _mat.SetColor("_Belly", look.Belly);
            _mat.SetColor("_Accent", look.Accent);
            _mat.SetVector("_Pattern", look.Pattern);
            _mat.SetFloat("_Sheen", look.Sheen);
            SetSilhouette(silhouette ? 1 : 0);
            float eye = look.EyeSize;
            float ex = 0.5f - Mathf.Max(0.06f, 0.1f * (look.HeadBlunt + 0.4f)) * (sp.Shape == BodyShape.Eel ? 0.4f : 1f);
            float ey = look.Height * 0.12f;
            float ez = look.Width * 0.5f * 0.75f;
            _eyeL.localPosition = new Vector3(ex, ey, ez);
            _eyeR.localPosition = new Vector3(ex, ey, -ez);
            _eyeL.localScale = _eyeR.localScale = Vector3.one * eye;
            Root.localScale = Vector3.one * lengthM;
            Root.gameObject.SetActive(true);
        }

        public void SetSilhouette(float s)
        {
            _mat.SetFloat("_Silhouette", s);
            _eyeL.GetComponent<MeshRenderer>().sharedMaterial = _eyeR.GetComponent<MeshRenderer>().sharedMaterial = s > 0.5f ? _eyeSil : _eyeMat;
        }

        public void SetSilhouetteColor(Color c) => _mat.SetColor("_SilColor", c);

        /// <summary>헤엄 흔들림 (진폭은 몸길이 비율, 속도 rad/s)</summary>
        public void SetWiggle(float amp, float speed, float phase = 0) => _mat.SetVector("_Wiggle", new Vector4(amp, speed, phase, 0));

        public void Hide() => Root.gameObject.SetActive(false);
    }
}
