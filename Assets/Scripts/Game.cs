using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Desert Free Drive v0.1.0 - step 1: a clean simple car built from
// scratch on an infinite desert road. Everything procedural and tidy:
// one unified surface function drives both rendering and physics, merged
// chunk meshes (no GPU instancing), guarded start, Arabic menu.
namespace DesertDrive
{
    // Arabic presentation-form shaper for legacy uGUI Text.
    public static class Ar
    {
        static readonly Dictionary<char, int[]> Forms = new Dictionary<char, int[]>
        {
            {'\u0627', new[]{0xFE8D,0xFE8E}}, {'\u0628', new[]{0xFE8F,0xFE90,0xFE91,0xFE92}},
            {'\u062A', new[]{0xFE95,0xFE96,0xFE97,0xFE98}}, {'\u062B', new[]{0xFE99,0xFE9A,0xFE9B,0xFE9C}},
            {'\u062C', new[]{0xFE9D,0xFE9E,0xFE9F,0xFEA0}}, {'\u062D', new[]{0xFEA1,0xFEA2,0xFEA3,0xFEA4}},
            {'\u062E', new[]{0xFEA5,0xFEA6,0xFEA7,0xFEA8}}, {'\u062F', new[]{0xFEA9,0xFEAA}},
            {'\u0630', new[]{0xFEAB,0xFEAC}}, {'\u0631', new[]{0xFEAD,0xFEAE}},
            {'\u0632', new[]{0xFEAF,0xFEB0}}, {'\u0633', new[]{0xFEB1,0xFEB2,0xFEB3,0xFEB4}},
            {'\u0634', new[]{0xFEB5,0xFEB6,0xFEB7,0xFEB8}}, {'\u0635', new[]{0xFEB9,0xFEBA,0xFEBB,0xFEBC}},
            {'\u0636', new[]{0xFEBD,0xFEBE,0xFEBF,0xFEC0}}, {'\u0637', new[]{0xFEC1,0xFEC2,0xFEC3,0xFEC4}},
            {'\u0638', new[]{0xFEC5,0xFEC6,0xFEC7,0xFEC8}}, {'\u0639', new[]{0xFEC9,0xFECA,0xFECB,0xFECC}},
            {'\u063A', new[]{0xFECD,0xFECE,0xFECF,0xFED0}}, {'\u0641', new[]{0xFED1,0xFED2,0xFED3,0xFED4}},
            {'\u0642', new[]{0xFED5,0xFED6,0xFED7,0xFED8}}, {'\u0643', new[]{0xFED9,0xFEDA,0xFEDB,0xFEDC}},
            {'\u0644', new[]{0xFEDD,0xFEDE,0xFEDF,0xFEE0}}, {'\u0645', new[]{0xFEE1,0xFEE2,0xFEE3,0xFEE4}},
            {'\u0646', new[]{0xFEE5,0xFEE6,0xFEE7,0xFEE8}}, {'\u0647', new[]{0xFEE9,0xFEEA,0xFEEB,0xFEEC}},
            {'\u0648', new[]{0xFEED,0xFEEE}}, {'\u064A', new[]{0xFEF1,0xFEF2,0xFEF3,0xFEF4}},
            {'\u0629', new[]{0xFE93,0xFE94}}, {'\u0649', new[]{0xFEEF,0xFEF0}},
            {'\u0624', new[]{0xFE85,0xFE86}}, {'\u0626', new[]{0xFE89,0xFE8A,0xFE8B,0xFE8C}},
            {'\u0625', new[]{0xFE87,0xFE88}}, {'\u0623', new[]{0xFE83,0xFE84}},
            {'\u0622', new[]{0xFE81,0xFE82}}, {'\u0621', new[]{0xFE80,0xFE80}}
        };

        static bool JoinsAfter(char c)
        {
            int[] f;
            return Forms.TryGetValue(c, out f) && f.Length == 4;
        }

        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var chars = new List<char>();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                int[] f;
                if (!Forms.TryGetValue(c, out f)) { chars.Add(c); continue; }
                bool prevJoins = i > 0 && JoinsAfter(s[i - 1]);
                bool nextIsArabic = i + 1 < s.Length && Forms.ContainsKey(s[i + 1]);
                int idx;
                if (f.Length == 2) idx = prevJoins ? 1 : 0;
                else if (prevJoins && nextIsArabic) idx = 3;
                else if (prevJoins) idx = 1;
                else if (nextIsArabic) idx = 2;
                else idx = 0;
                chars.Add((char)f[idx]);
            }
            chars.Reverse();
            return new string(chars.ToArray());
        }
    }

    // Small merged-mesh builder: vertex colours + UVs, flat or smooth.
    public class MB
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<int> T = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-9f) n = Vector3.up; else n.Normalize();
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            N.Add(n); N.Add(n); N.Add(n);
            C.Add(col); C.Add(col); C.Add(col);
            U.Add(Vector2.zero); U.Add(Vector2.right); U.Add(Vector2.up);
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            Tri(a, b, c, col); Tri(a, c, d, col);
        }

        // Quad with explicit UVs (for textured ribbons).
        public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-9f) n = Vector3.up; else n.Normalize();
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            for (int k = 0; k < 4; k++) { N.Add(n); C.Add(col); }
            U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
            T.Add(i); T.Add(i + 2); T.Add(i + 3);
        }

        public void Box(Vector3 center, Vector3 size, Color col)
        {
            Box(center, size, col, Quaternion.identity);
        }

        public void Box(Vector3 center, Vector3 size, Color col, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            Vector3[] p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3 local = new Vector3(
                    (i & 1) == 0 ? -h.x : h.x,
                    (i & 2) == 0 ? -h.y : h.y,
                    (i & 4) == 0 ? -h.z : h.z);
                p[i] = center + rot * local;
            }
            Quad(p[0], p[2], p[3], p[1], col); // back
            Quad(p[5], p[7], p[6], p[4], col); // front
            Quad(p[4], p[6], p[2], p[0], col); // left
            Quad(p[1], p[3], p[7], p[5], col); // right
            Quad(p[2], p[6], p[7], p[3], col); // top
            Quad(p[4], p[0], p[1], p[5], col); // bottom
        }

        // Vertical tapered cylinder (cactus trunks, poles, wheel tyres
        // rotated by caller through matrix-free axis choice).
        public void Cylinder(Vector3 baseCenter, float radiusBottom, float radiusTop,
            float height, int sides, Color col)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 b0 = baseCenter + new Vector3(Mathf.Cos(a0) * radiusBottom, 0, Mathf.Sin(a0) * radiusBottom);
                Vector3 b1 = baseCenter + new Vector3(Mathf.Cos(a1) * radiusBottom, 0, Mathf.Sin(a1) * radiusBottom);
                Vector3 t0 = baseCenter + new Vector3(Mathf.Cos(a0) * radiusTop, height, Mathf.Sin(a0) * radiusTop);
                Vector3 t1 = baseCenter + new Vector3(Mathf.Cos(a1) * radiusTop, height, Mathf.Sin(a1) * radiusTop);
                Quad(b0, t0, t1, b1, col);
            }
            Vector3 top = baseCenter + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Tri(top,
                    baseCenter + new Vector3(Mathf.Cos(a1) * radiusTop, height, Mathf.Sin(a1) * radiusTop),
                    baseCenter + new Vector3(Mathf.Cos(a0) * radiusTop, height, Mathf.Sin(a0) * radiusTop), col);
            }
        }

        public void Sphere(Vector3 center, float radius, Color col, int lon, int lat, float squashY)
        {
            for (int j = 0; j < lat; j++)
            {
                float p0 = Mathf.PI * j / lat;
                float p1 = Mathf.PI * (j + 1) / lat;
                for (int i = 0; i < lon; i++)
                {
                    float a0 = i * Mathf.PI * 2f / lon;
                    float a1 = (i + 1) * Mathf.PI * 2f / lon;
                    Vector3 v00 = center + new Vector3(Mathf.Sin(p0) * Mathf.Cos(a0) * radius, Mathf.Cos(p0) * radius * squashY, Mathf.Sin(p0) * Mathf.Sin(a0) * radius);
                    Vector3 v10 = center + new Vector3(Mathf.Sin(p0) * Mathf.Cos(a1) * radius, Mathf.Cos(p0) * radius * squashY, Mathf.Sin(p0) * Mathf.Sin(a1) * radius);
                    Vector3 v01 = center + new Vector3(Mathf.Sin(p1) * Mathf.Cos(a0) * radius, Mathf.Cos(p1) * radius * squashY, Mathf.Sin(p1) * Mathf.Sin(a0) * radius);
                    Vector3 v11 = center + new Vector3(Mathf.Sin(p1) * Mathf.Cos(a1) * radius, Mathf.Cos(p1) * radius * squashY, Mathf.Sin(p1) * Mathf.Sin(a1) * radius);
                    Quad(v00, v01, v11, v10, col);
                }
            }
        }

        public Mesh Build()
        {
            var mesh = new Mesh();
            mesh.indexFormat = V.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetColors(C);
            mesh.SetUVs(0, U);
            mesh.SetTriangles(T, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public class Game : MonoBehaviour
    {
        // ---------- road definition (single source of truth) ----------
        const float RoadHalf = 4.2f;       // asphalt half width
        const float Shoulder = 1.1f;       // gravel shoulder each side
        const float ChunkLen = 24f;
        const int ChunkCount = 26;         // ~624 m of world, recycled

        static float RoadX(float z)
        {
            return 16f * Mathf.Sin(z * 0.0075f) + 8f * Mathf.Sin(z * 0.019f + 1.7f);
        }
        static float RoadY(float z)
        {
            return 2.6f * Mathf.Sin(z * 0.010f + 0.4f) + 1.2f * Mathf.Sin(z * 0.023f);
        }
        static float RoadDX(float z)
        {
            return 16f * 0.0075f * Mathf.Cos(z * 0.0075f) + 8f * 0.019f * Mathf.Cos(z * 0.019f + 1.7f);
        }

        // Sand height away from the road; blends to road height near it so
        // the visible ground and the physics surface are the same function.
        static float GroundY(float x, float z)
        {
            float lat = x - RoadX(z);
            float road = RoadY(z);
            float away = Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01((Mathf.Abs(lat) - (RoadHalf + Shoulder)) / 26f));
            float dunes = 2.2f * Mathf.Sin(x * 0.045f + z * 0.031f)
                        + 1.4f * Mathf.Sin(x * 0.11f - z * 0.07f + 2.0f)
                        + 0.5f * Mathf.Sin(x * 0.31f + z * 0.23f);
            return road + dunes * away - 0.12f * away;
        }

        // Exact surface the car rides on.
        static float SurfaceY(float x, float z)
        {
            float lat = Mathf.Abs(x - RoadX(z));
            if (lat <= RoadHalf) return RoadY(z) + 0.06f * (1f - (lat / RoadHalf) * (lat / RoadHalf));
            if (lat <= RoadHalf + Shoulder)
            {
                float t = (lat - RoadHalf) / Shoulder;
                return Mathf.Lerp(RoadY(z), GroundY(x, z), t * t);
            }
            return GroundY(x, z);
        }

        static bool OnRoad(float x, float z)
        {
            return Mathf.Abs(x - RoadX(z)) <= RoadHalf + 0.3f;
        }

        // ---------- state ----------
        Camera cam;
        Light sun;
        Transform carRoot, carBody;
        Transform[] wheels = new Transform[4];
        Transform[] wheelPivots = new Transform[4];
        Material paintMat, glassMat, trimMat, tyreMat, rimMat;
        Material headLampMat, tailLampMat, indLMat, indRMat;
        Material vcMat, asphaltMat, sandMat, rockMat, unlitMat, dustMat;
        Light headL, headR;
        ParticleSystem dust;
        AudioSource engineSrc, windSrc;
        Font arFont, latFont;

        Vector3 carPos;
        float heading;            // radians, 0 = +Z
        Vector3 velocity;
        float steer;              // -1..1 smoothed
        float wheelSpin;
        int gear = 1;
        float rpm01;
        bool playing, paused, loaded;
        int camMode;              // 0 chase, 1 close
        bool frontCamHeld;
        bool lightsOn, indLeft, indRight, hazard;
        float blinkT;
        int colorIndex;
        float distanceDriven;
        float menuAngle;
        float fpsAvg = 60f, resScale = 1f, qualityT;

        // input (multi-touch by finger id)
        readonly Dictionary<int, string> fingerBtn = new Dictionary<int, string>();
        readonly HashSet<string> held = new HashSet<string>();

        // chunks
        class Chunk
        {
            public int index;
            public GameObject go;
            public MeshFilter roadF, sandF, vcF;
            public readonly List<Vector4> solidList = new List<Vector4>();
        }
        readonly List<Chunk> chunks = new List<Chunk>();
        Transform mesaRoot, cloudRoot, skyDome;

        // UI
        Canvas canvas;
        GameObject loadingPanel, menuPanel, hudPanel, pausePanel;
        Image loadBar;
        Text loadText, speedText, gearText, distText;
        RectTransform needle;
        readonly Dictionary<string, RectTransform> btnRects = new Dictionary<string, RectTransform>();
        readonly Dictionary<string, Image> btnImgs = new Dictionary<string, Image>();

        static readonly Color[] PaintColors =
        {
            new Color(0.85f, 0.16f, 0.14f), new Color(0.95f, 0.95f, 0.96f),
            new Color(0.10f, 0.32f, 0.85f), new Color(0.08f, 0.08f, 0.10f),
            new Color(0.62f, 0.64f, 0.67f), new Color(0.10f, 0.55f, 0.30f),
            new Color(0.95f, 0.48f, 0.08f), new Color(0.98f, 0.80f, 0.10f)
        };

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            colorIndex = Mathf.Clamp(PlayerPrefs.GetInt("paint", 0), 0, PaintColors.Length - 1);
            BuildCameraAndLight();
            BuildUI();
            StartCoroutine(LoadWorld());
        }

        IEnumerator LoadWorld()
        {
            SetLoad(0.08f, Ar.Shape("جارٍ تحميل الصحراء"));
            yield return null;
            Safe(BuildMaterials);
            SetLoad(0.22f, Ar.Shape("جارٍ بناء الطريق"));
            yield return null;
            Safe(BuildSky);
            for (int i = 0; i < ChunkCount; i++)
            {
                Safe(() => CreateChunk(i - 4));
                if (i % 6 == 5)
                {
                    SetLoad(0.22f + 0.5f * i / ChunkCount, Ar.Shape("جارٍ بناء الطريق"));
                    yield return null;
                }
            }
            SetLoad(0.78f, Ar.Shape("جارٍ بناء السيارة"));
            yield return null;
            Safe(BuildCar);
            Safe(BuildAudio);
            ResetCar();
            SetLoad(1f, Ar.Shape("جاهز"));
            yield return new WaitForSeconds(0.25f);
            loaded = true;
            loadingPanel.SetActive(false);
            menuPanel.SetActive(true);
            hudPanel.SetActive(false);
        }

        void Safe(Action a)
        {
            try { a(); } catch (Exception e) { Debug.LogException(e); }
        }

        void SetLoad(float t, string label)
        {
            if (loadBar != null) loadBar.fillAmount = t;
            if (loadText != null) loadText.text = label + "  " + Mathf.RoundToInt(t * 100f) + "%";
        }

        // ---------- materials / sky ----------
        Material MatFromShader(string shaderName, Texture tex, Color tint, float gloss)
        {
            Shader sh = Resources.Load<Shader>(shaderName);
            Material m;
            if (sh != null && sh.isSupported) m = new Material(sh);
            else
            {
                var std = Resources.Load<Material>("StandardMat");
                m = std != null ? new Material(std) : new Material(Shader.Find("Standard"));
            }
            if (tex != null) m.mainTexture = tex;
            if (m.HasProperty("_Color")) m.color = tint;
            if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", gloss);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            return m;
        }

        Material StandardClone(Color col, float metallic, float smoothness, Color emission)
        {
            var std = Resources.Load<Material>("StandardMat");
            Material m = std != null ? new Material(std) : new Material(Shader.Find("Standard"));
            m.color = col;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return m;
        }

        void BuildMaterials()
        {
            vcMat = MatFromShader("VertexColor", null, Color.white, 0.18f);
            asphaltMat = MatFromShader("VertexColor", Resources.Load<Texture2D>("tex_asphalt"), Color.white, 0.10f);
            sandMat = MatFromShader("VertexColor", Resources.Load<Texture2D>("tex_sand"), Color.white, 0.02f);
            rockMat = MatFromShader("VertexColor", Resources.Load<Texture2D>("tex_rock"), Color.white, 0.05f);
            unlitMat = MatFromShader("UnlitVertex", null, Color.white, 0f);
            dustMat = MatFromShader("Dust", null, new Color(0.92f, 0.80f, 0.60f, 0.55f), 0f);
            paintMat = StandardClone(PaintColors[colorIndex], 0.25f, 0.85f, Color.black);
            glassMat = StandardClone(new Color(0.10f, 0.16f, 0.22f), 0.6f, 0.95f, Color.black);
            trimMat = StandardClone(new Color(0.12f, 0.12f, 0.13f), 0.1f, 0.4f, Color.black);
            tyreMat = StandardClone(new Color(0.07f, 0.07f, 0.08f), 0f, 0.25f, Color.black);
            rimMat = StandardClone(new Color(0.82f, 0.84f, 0.87f), 0.85f, 0.8f, Color.black);
            headLampMat = StandardClone(new Color(0.95f, 0.97f, 1f), 0.2f, 0.9f, new Color(0.35f, 0.38f, 0.42f));
            tailLampMat = StandardClone(new Color(0.55f, 0.05f, 0.06f), 0.2f, 0.8f, new Color(0.45f, 0.03f, 0.03f));
            indLMat = StandardClone(new Color(0.85f, 0.45f, 0.05f), 0.1f, 0.7f, Color.black);
            indRMat = StandardClone(new Color(0.85f, 0.45f, 0.05f), 0.1f, 0.7f, Color.black);
            arFont = Resources.Load<Font>("arabic");
            latFont = Resources.Load<Font>("latin");
            if (arFont == null) arFont = latFont;
            if (latFont == null) latFont = arFont;
        }

        void BuildCameraAndLight()
        {
            var camGo = new GameObject("Camera");
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 2600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.68f, 0.92f);
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            QualitySettings.shadowDistance = 160f;
            sunGo.transform.rotation = Quaternion.Euler(52f, -38f, 0f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.80f, 0.74f);
            RenderSettings.fogStartDistance = 260f;
            RenderSettings.fogEndDistance = 1500f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.64f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.44f, 0.30f);
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        }

        void BuildSky()
        {
            // Gradient sky dome (unlit, follows the car).
            var mb = new MB();
            int rings = 14, segs = 28;
            Color horizon = new Color(0.86f, 0.88f, 0.90f);
            Color zenith = new Color(0.22f, 0.48f, 0.88f);
            for (int j = 0; j < rings; j++)
            {
                float p0 = Mathf.PI * 0.5f * j / rings;
                float p1 = Mathf.PI * 0.5f * (j + 1) / rings;
                Color c0 = Color.Lerp(horizon, zenith, Mathf.Pow(Mathf.Sin(p0), 0.7f));
                Color c1 = Color.Lerp(horizon, zenith, Mathf.Pow(Mathf.Sin(p1), 0.7f));
                for (int i = 0; i < segs; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segs;
                    float a1 = (i + 1) * Mathf.PI * 2f / segs;
                    Vector3 v00 = new Vector3(Mathf.Cos(p0) * Mathf.Cos(a0), Mathf.Sin(p0), Mathf.Cos(p0) * Mathf.Sin(a0)) * 1800f;
                    Vector3 v10 = new Vector3(Mathf.Cos(p0) * Mathf.Cos(a1), Mathf.Sin(p0), Mathf.Cos(p0) * Mathf.Sin(a1)) * 1800f;
                    Vector3 v01 = new Vector3(Mathf.Cos(p1) * Mathf.Cos(a0), Mathf.Sin(p1), Mathf.Cos(p1) * Mathf.Sin(a0)) * 1800f;
                    Vector3 v11 = new Vector3(Mathf.Cos(p1) * Mathf.Cos(a1), Mathf.Sin(p1), Mathf.Cos(p1) * Mathf.Sin(a1)) * 1800f;
                    // per-vertex colours need two tris with mixed colours
                    int idx = mb.V.Count;
                    mb.V.Add(v00); mb.V.Add(v10); mb.V.Add(v11); mb.V.Add(v01);
                    for (int k = 0; k < 4; k++) { mb.N.Add(Vector3.up); mb.U.Add(Vector2.zero); }
                    mb.C.Add(c0); mb.C.Add(c0); mb.C.Add(c1); mb.C.Add(c1);
                    mb.T.Add(idx); mb.T.Add(idx + 2); mb.T.Add(idx + 1);
                    mb.T.Add(idx); mb.T.Add(idx + 3); mb.T.Add(idx + 2);
                }
            }
            var skyGo = new GameObject("Sky");
            skyDome = skyGo.transform;
            var sf = skyGo.AddComponent<MeshFilter>();
            sf.sharedMesh = mb.Build();
            var sr = skyGo.AddComponent<MeshRenderer>();
            sr.sharedMaterial = unlitMat;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;

            // Clouds: soft white merged puffs, far and high.
            var cmb = new MB();
            var rng = new System.Random(42);
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 700f + (float)rng.NextDouble() * 700f;
                Vector3 c = new Vector3(Mathf.Cos(a) * r, 210f + (float)rng.NextDouble() * 130f, Mathf.Sin(a) * r);
                int puffs = 4 + rng.Next(4);
                for (int p = 0; p < puffs; p++)
                {
                    Vector3 pc = c + new Vector3((float)(rng.NextDouble() - 0.5) * 150f,
                        (float)(rng.NextDouble() - 0.5) * 16f, (float)(rng.NextDouble() - 0.5) * 60f);
                    cmb.Sphere(pc, 34f + (float)rng.NextDouble() * 38f,
                        new Color(1f, 1f, 1f), 10, 6, 0.38f);
                }
            }
            var cloudGo = new GameObject("Clouds");
            cloudRoot = cloudGo.transform;
            cloudGo.AddComponent<MeshFilter>().sharedMesh = cmb.Build();
            var cr = cloudGo.AddComponent<MeshRenderer>();
            cr.sharedMaterial = unlitMat;
            cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cr.receiveShadows = false;

            // Distant mesas ring with gaps (no closed wall / bubble).
            var mmb = new MB();
            var mrng = new System.Random(99);
            for (int i = 0; i < 15; i++)
            {
                if (i % 4 == 3) continue;
                float a = i * Mathf.PI * 2f / 15f + (float)mrng.NextDouble() * 0.18f;
                float r = 950f + (float)mrng.NextDouble() * 450f;
                Vector3 c = new Vector3(Mathf.Cos(a) * r, -30f, Mathf.Sin(a) * r);
                float w = 260f + (float)mrng.NextDouble() * 320f;
                float h = 90f + (float)mrng.NextDouble() * 130f;
                Color rock = new Color(0.66f, 0.44f, 0.30f);
                Color rockTop = new Color(0.76f, 0.54f, 0.38f);
                int sides = 9;
                for (int s = 0; s < sides; s++)
                {
                    float a0 = s * Mathf.PI * 2f / sides;
                    float a1 = (s + 1) * Mathf.PI * 2f / sides;
                    float r0 = w * (0.85f + 0.3f * Mathf.Sin(s * 2.7f + i));
                    float r1 = w * (0.85f + 0.3f * Mathf.Sin((s + 1) * 2.7f + i));
                    Vector3 b0 = c + new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0 * 0.7f);
                    Vector3 b1 = c + new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1 * 0.7f);
                    Vector3 t0 = c + new Vector3(Mathf.Cos(a0) * r0 * 0.62f, h, Mathf.Sin(a0) * r0 * 0.44f);
                    Vector3 t1 = c + new Vector3(Mathf.Cos(a1) * r1 * 0.62f, h, Mathf.Sin(a1) * r1 * 0.44f);
                    mmb.Quad(b0, t0, t1, b1, rock);
                    mmb.Tri(c + Vector3.up * h, t1, t0, rockTop);
                }
            }
            var mesaGo = new GameObject("Mesas");
            mesaRoot = mesaGo.transform;
            mesaGo.AddComponent<MeshFilter>().sharedMesh = mmb.Build();
            var mr = mesaGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ---------- infinite road chunks ----------
        void CreateChunk(int index)
        {
            var go = new GameObject("Chunk" + index);
            var chunk = new Chunk { index = index, go = go };
            chunk.roadF = MakePart(go, "Road", asphaltMat, true);
            chunk.sandF = MakePart(go, "Sand", sandMat, false);
            chunk.vcF = MakePart(go, "Scenery", vcMat, true);
            chunks.Add(chunk);
            BuildChunk(chunk);
        }

        MeshFilter MakePart(GameObject parent, string name, Material mat, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var f = go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            return f;
        }

        static System.Random ChunkRng(int index)
        {
            return new System.Random(index * 7919 + 12345);
        }

        void BuildChunk(Chunk chunk)
        {
            float z0 = chunk.index * ChunkLen;
            float z1 = z0 + ChunkLen;
            int steps = 12;
            // --- asphalt ribbon + shoulders (textured, vertex-tinted) ---
            var road = new MB();
            Color asphaltTint = Color.white;
            Color shoulderTint = new Color(0.92f, 0.82f, 0.66f);
            for (int i = 0; i < steps; i++)
            {
                float za = z0 + ChunkLen * i / steps;
                float zb = z0 + ChunkLen * (i + 1) / steps;
                RibbonQuad(road, za, zb, -RoadHalf - Shoulder, -RoadHalf, shoulderTint, 0.35f);
                RibbonQuad(road, za, zb, RoadHalf, RoadHalf + Shoulder, shoulderTint, 0.35f);
                RibbonQuad(road, za, zb, -RoadHalf, RoadHalf, asphaltTint, 1f);
            }
            ReplaceMesh(chunk.roadF, road.Build());

            // --- sand ground (same GroundY as physics) ---
            var sand = new MB();
            float[] lats = { -150f, -90f, -55f, -32f, -18f, -10f, -(RoadHalf + Shoulder),
                             RoadHalf + Shoulder, 10f, 18f, 32f, 55f, 90f, 150f };
            int gSteps = 8;
            for (int i = 0; i < gSteps; i++)
            {
                float za = z0 + ChunkLen * i / gSteps;
                float zb = z0 + ChunkLen * (i + 1) / gSteps;
                for (int j = 0; j < lats.Length - 1; j++)
                {
                    if (lats[j] < 0 && lats[j + 1] > 0) continue; // under road
                    Vector3 a = GroundPoint(lats[j], za);
                    Vector3 b = GroundPoint(lats[j + 1], za);
                    Vector3 c = GroundPoint(lats[j + 1], zb);
                    Vector3 d = GroundPoint(lats[j], zb);
                    float shade = 0.94f + 0.06f * Mathf.Sin(za * 0.11f + lats[j] * 0.21f);
                    Color tint = new Color(shade, shade * 0.99f, shade * 0.97f);
                    sand.QuadUV(a, d, c, b,
                        new Vector2(lats[j] * 0.14f, za * 0.14f),
                        new Vector2(lats[j] * 0.14f, zb * 0.14f),
                        new Vector2(lats[j + 1] * 0.14f, zb * 0.14f),
                        new Vector2(lats[j + 1] * 0.14f, za * 0.14f), tint);
                }
            }
            ReplaceMesh(chunk.sandF, sand.Build());

            // --- markings + scenery (vertex colours, merged) ---
            var vc = new MB();
            chunk.solidList.Clear();
            Color lineWhite = new Color(0.96f, 0.96f, 0.94f);
            Color lineYellow = new Color(0.98f, 0.80f, 0.18f);
            for (int i = 0; i < steps; i++)
            {
                float za = z0 + ChunkLen * i / steps;
                float zb = z0 + ChunkLen * (i + 1) / steps;
                RibbonQuad(vc, za, zb, -RoadHalf + 0.18f, -RoadHalf + 0.42f, lineWhite, 0f, 0.035f);
                RibbonQuad(vc, za, zb, RoadHalf - 0.42f, RoadHalf - 0.18f, lineWhite, 0f, 0.035f);
                // centre dashes: 3 m on, 3 m off, aligned to world z
                float mid = (za + zb) * 0.5f;
                if (Mathf.FloorToInt(mid / 3f) % 2 == 0)
                    RibbonQuad(vc, za, zb, -0.14f, 0.14f, lineYellow, 0f, 0.035f);
            }
            var rng = ChunkRng(chunk.index);
            // cacti, rocks, shrubs - organised: clear of the road, spaced
            int cacti = 3 + rng.Next(4);
            for (int i = 0; i < cacti; i++)
            {
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (8.5f + (float)rng.NextDouble() * 30f);
                float z = z0 + (float)rng.NextDouble() * ChunkLen;
                AddSaguaro(vc, GroundPoint(lat, z), 0.8f + (float)rng.NextDouble() * 0.7f, rng);
                chunk.solidList.Add(new Vector4(RoadX(z) + lat, z, 0.55f, 0f));
            }
            int rocks = 2 + rng.Next(4);
            for (int i = 0; i < rocks; i++)
            {
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (7.5f + (float)rng.NextDouble() * 42f);
                float z = z0 + (float)rng.NextDouble() * ChunkLen;
                float s = 0.5f + (float)rng.NextDouble() * 1.5f;
                AddRock(vc, GroundPoint(lat, z), s, rng);
                chunk.solidList.Add(new Vector4(RoadX(z) + lat, z, s * 0.85f, 0f));
            }
            int shrubs = 5 + rng.Next(6);
            for (int i = 0; i < shrubs; i++)
            {
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float lat = side * (6.8f + (float)rng.NextDouble() * 26f);
                float z = z0 + (float)rng.NextDouble() * ChunkLen;
                AddShrub(vc, GroundPoint(lat, z), 0.6f + (float)rng.NextDouble() * 0.8f, rng);
            }
            // power poles on the right, every other chunk, wires as thin boxes
            if (((chunk.index % 2) + 2) % 2 == 0)
            {
                float z = z0 + ChunkLen * 0.5f;
                float lat = RoadHalf + Shoulder + 3.2f;
                Vector3 baseP = GroundPoint(lat, z);
                AddPole(vc, baseP);
                chunk.solidList.Add(new Vector4(baseP.x, z, 0.4f, 0f));
                float zNext = z + ChunkLen * 2f;
                Vector3 nextBase = GroundPoint(lat, zNext);
                for (int w = -1; w <= 1; w += 2)
                {
                    Vector3 a = baseP + new Vector3(w * 1.15f, 7.6f, 0f);
                    Vector3 b = nextBase + new Vector3(w * 1.15f, 7.6f, 0f);
                    Vector3 midP = (a + b) * 0.5f + Vector3.down * 0.9f;
                    WireBox(vc, a, midP);
                    WireBox(vc, midP, b);
                }
            }
            ReplaceMesh(chunk.vcF, vc.Build());
        }

        void ReplaceMesh(MeshFilter f, Mesh mesh)
        {
            Mesh old = f.sharedMesh;
            f.sharedMesh = mesh;
            if (old != null) Destroy(old);
        }

        Vector3 GroundPoint(float lat, float z)
        {
            float x = RoadX(z) + lat;
            return new Vector3(x, GroundY(x, z) - 0.03f, z);
        }

        // Ribbon quad between two lateral offsets, following the road.
        void RibbonQuad(MB mb, float za, float zb, float latA, float latB, Color col, float uvScale)
        {
            RibbonQuad(mb, za, zb, latA, latB, col, uvScale, 0.02f);
        }

        void RibbonQuad(MB mb, float za, float zb, float latA, float latB, Color col, float uvScale, float lift)
        {
            Vector3 a = RoadPoint(latA, za, lift);
            Vector3 b = RoadPoint(latB, za, lift);
            Vector3 c = RoadPoint(latB, zb, lift);
            Vector3 d = RoadPoint(latA, zb, lift);
            if (uvScale > 0f)
                mb.QuadUV(a, d, c, b,
                    new Vector2(latA * uvScale, za * uvScale),
                    new Vector2(latA * uvScale, zb * uvScale),
                    new Vector2(latB * uvScale, zb * uvScale),
                    new Vector2(latB * uvScale, za * uvScale), col);
            else
                mb.Quad(a, d, c, b, col);
        }

        Vector3 RoadPoint(float lat, float z, float lift)
        {
            float x = RoadX(z) + lat;
            return new Vector3(x, SurfaceY(x, z) + lift, z);
        }

        void AddSaguaro(MB mb, Vector3 baseP, float scale, System.Random rng)
        {
            Color green = new Color(0.24f, 0.52f, 0.30f);
            Color greenDark = new Color(0.19f, 0.44f, 0.26f);
            float h = 3.4f * scale;
            mb.Cylinder(baseP + Vector3.down * 0.15f, 0.30f * scale, 0.24f * scale, h, 9, green);
            mb.Sphere(baseP + Vector3.up * h, 0.24f * scale, green, 9, 5, 0.8f);
            int arms = 1 + rng.Next(2);
            for (int i = 0; i < arms; i++)
            {
                float side = i == 0 ? 1f : -1f;
                float ay = h * (0.45f + 0.18f * i);
                Vector3 elbow = baseP + new Vector3(side * 0.62f * scale, ay, 0f);
                mb.Cylinder(baseP + new Vector3(side * 0.18f * scale, ay - 0.16f * scale, 0f),
                    0.16f * scale, 0.16f * scale, 0.32f * scale, 7, greenDark);
                // horizontal connector approximated by a rotated box
                mb.Box(baseP + new Vector3(side * 0.42f * scale, ay, 0f),
                    new Vector3(0.55f * scale, 0.30f * scale, 0.30f * scale), greenDark);
                mb.Cylinder(elbow + Vector3.down * 0.1f, 0.17f * scale, 0.14f * scale, 1.15f * scale, 7, green);
                mb.Sphere(elbow + Vector3.up * 1.15f * scale, 0.14f * scale, green, 7, 4, 0.8f);
            }
        }

        void AddRock(MB mb, Vector3 baseP, float s, System.Random rng)
        {
            Color rock = new Color(0.58f, 0.47f, 0.38f);
            Color rockLight = new Color(0.68f, 0.56f, 0.45f);
            int sides = 7;
            Vector3 center = baseP + Vector3.up * s * 0.32f;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides + (float)rng.NextDouble() * 0.4f;
                float r = s * (0.75f + (float)rng.NextDouble() * 0.45f);
                ring[i] = center + new Vector3(Mathf.Cos(a) * r, -s * 0.30f, Mathf.Sin(a) * r);
            }
            Vector3 top = center + Vector3.up * s * 0.62f;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = ring[i];
                Vector3 b = ring[(i + 1) % sides];
                mb.Tri(a, top, b, i % 2 == 0 ? rock : rockLight);
                mb.Tri(b, center + Vector3.down * s * 0.45f, a, rock);
            }
        }

        void AddShrub(MB mb, Vector3 baseP, float s, System.Random rng)
        {
            Color dry = new Color(0.48f, 0.50f, 0.30f);
            Color dryDark = new Color(0.40f, 0.43f, 0.26f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + (float)rng.NextDouble();
                Vector3 c = baseP + new Vector3(Mathf.Cos(a) * 0.32f * s, 0.30f * s, Mathf.Sin(a) * 0.32f * s);
                mb.Sphere(c, 0.38f * s, i % 2 == 0 ? dry : dryDark, 7, 5, 0.72f);
            }
        }

        void AddPole(MB mb, Vector3 baseP)
        {
            Color wood = new Color(0.36f, 0.27f, 0.19f);
            mb.Cylinder(baseP + Vector3.down * 0.3f, 0.16f, 0.12f, 8.1f, 7, wood);
            mb.Box(baseP + Vector3.up * 7.55f, new Vector3(2.7f, 0.16f, 0.16f), wood);
            mb.Box(baseP + Vector3.up * 6.95f, new Vector3(2.1f, 0.14f, 0.14f), wood);
        }

        void WireBox(MB mb, Vector3 a, Vector3 b)
        {
            Vector3 midP = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            Quaternion rot = Quaternion.FromToRotation(Vector3.forward, dir.normalized);
            mb.Box(midP, new Vector3(0.035f, 0.035f, len), new Color(0.10f, 0.10f, 0.11f), rot);
        }

        void RecycleChunks()
        {
            float carZ = carPos.z;
            foreach (Chunk chunk in chunks)
            {
                float chunkEnd = (chunk.index + 1) * ChunkLen;
                float chunkStart = chunk.index * ChunkLen;
                if (chunkEnd < carZ - ChunkLen * 5f)
                {
                    int maxIndex = int.MinValue;
                    foreach (Chunk c in chunks) maxIndex = Mathf.Max(maxIndex, c.index);
                    chunk.index = maxIndex + 1;
                    BuildChunk(chunk);
                }
                else if (chunkStart > carZ + ChunkLen * (ChunkCount - 4))
                {
                    int minIndex = int.MaxValue;
                    foreach (Chunk c in chunks) minIndex = Mathf.Min(minIndex, c.index);
                    chunk.index = minIndex - 1;
                    BuildChunk(chunk);
                }
            }
        }

        // ---------- the car (built from scratch, clean and simple) ----------
        GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            return go;
        }

        // Lofted body shell through cross-sections (z, halfWidth, bottomY, topY).
        Mesh LoftMesh(float[][] sections, Color col)
        {
            var mb = new MB();
            int n = sections.Length;
            // profile offsets around one section: (xFactor, yT) pairs, loop order
            float[,] prof = { { -1f, 0.06f }, { -1f, 0.55f }, { -0.94f, 0.88f }, { -0.55f, 1f },
                              { 0.55f, 1f }, { 0.94f, 0.88f }, { 1f, 0.55f }, { 1f, 0.06f },
                              { 0.7f, 0f }, { -0.7f, 0f } };
            int pn = prof.GetLength(0);
            var rings = new Vector3[n][];
            for (int i = 0; i < n; i++)
            {
                rings[i] = new Vector3[pn];
                float z = sections[i][0], w = sections[i][1];
                float yb = sections[i][2], yt = sections[i][3];
                for (int j = 0; j < pn; j++)
                    rings[i][j] = new Vector3(prof[j, 0] * w, Mathf.Lerp(yb, yt, prof[j, 1]), z);
            }
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < pn; j++)
                {
                    int j1 = (j + 1) % pn;
                    mb.Quad(rings[i][j], rings[i][j1], rings[i + 1][j1], rings[i + 1][j], col);
                }
            // end caps as fans
            for (int j = 1; j < pn - 1; j++)
            {
                mb.Tri(rings[0][0], rings[0][j + 1], rings[0][j], col);
                mb.Tri(rings[n - 1][0], rings[n - 1][j], rings[n - 1][j + 1], col);
            }
            Mesh mesh = mb.Build();
            mesh.RecalculateNormals();
            return mesh;
        }

        Mesh WheelMesh(bool rim)
        {
            var mb = new MB();
            int sides = 20;
            float radius = rim ? 0.205f : 0.34f;
            float width = rim ? 0.245f : 0.24f;
            Color col = Color.white;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p00 = new Vector3(-width / 2f, Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius);
                Vector3 p10 = new Vector3(-width / 2f, Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);
                Vector3 p01 = new Vector3(width / 2f, Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius);
                Vector3 p11 = new Vector3(width / 2f, Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);
                mb.Quad(p00, p10, p11, p01, col);
                if (!rim)
                {
                    // sidewalls down to rim radius
                    float r2 = 0.205f;
                    Vector3 q00 = new Vector3(-width / 2f, Mathf.Cos(a0) * r2, Mathf.Sin(a0) * r2);
                    Vector3 q10 = new Vector3(-width / 2f, Mathf.Cos(a1) * r2, Mathf.Sin(a1) * r2);
                    Vector3 q01 = new Vector3(width / 2f, Mathf.Cos(a0) * r2, Mathf.Sin(a0) * r2);
                    Vector3 q11 = new Vector3(width / 2f, Mathf.Cos(a1) * r2, Mathf.Sin(a1) * r2);
                    mb.Quad(q00, p00, p10, q10, col);
                    mb.Quad(p01, q01, q11, p11, col);
                }
                else
                {
                    mb.Tri(new Vector3(-width / 2f, 0, 0), p10, p00, col);
                    mb.Tri(new Vector3(width / 2f, 0, 0), p01, p11, col);
                }
            }
            if (rim)
            {
                for (int s = 0; s < 5; s++)
                {
                    float a = s * Mathf.PI * 2f / 5f;
                    Quaternion rot = Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f);
                    Vector3 c = rot * new Vector3(0f, 0.105f, 0f);
                    mb.Box(c, new Vector3(width + 0.012f, 0.19f, 0.075f), col, rot);
                }
                mb.Box(Vector3.zero, new Vector3(width + 0.02f, 0.11f, 0.11f), col);
            }
            Mesh mesh = mb.Build();
            mesh.RecalculateNormals();
            return mesh;
        }

        void BuildCar()
        {
            carRoot = new GameObject("Car").transform;
            carBody = new GameObject("Body").transform;
            carBody.SetParent(carRoot, false);

            // main shell: nose low, cabin shoulder, short tail
            float[][] body =
            {
                new[]{ 2.18f, 0.72f, 0.30f, 0.62f },
                new[]{ 1.95f, 0.86f, 0.22f, 0.72f },
                new[]{ 1.30f, 0.90f, 0.20f, 0.80f },
                new[]{ 0.45f, 0.90f, 0.20f, 0.84f },
                new[]{ -0.55f, 0.90f, 0.20f, 0.86f },
                new[]{ -1.45f, 0.89f, 0.20f, 0.88f },
                new[]{ -2.05f, 0.85f, 0.24f, 0.86f },
                new[]{ -2.18f, 0.76f, 0.34f, 0.80f }
            };
            MeshObject("Shell", carBody, LoftMesh(body, Color.white), paintMat, Vector3.zero);

            // glass cabin
            float[][] cabin =
            {
                new[]{ 0.95f, 0.70f, 0.80f, 0.98f },
                new[]{ 0.35f, 0.76f, 0.80f, 1.30f },
                new[]{ -0.55f, 0.76f, 0.80f, 1.34f },
                new[]{ -1.25f, 0.70f, 0.82f, 1.02f }
            };
            MeshObject("Cabin", carBody, LoftMesh(cabin, Color.white), glassMat, Vector3.zero);
            // painted roof panel
            var roofMb = new MB();
            roofMb.Box(new Vector3(0f, 1.345f, -0.10f), new Vector3(1.06f, 0.05f, 1.05f), Color.white);
            MeshObject("Roof", carBody, roofMb.Build(), paintMat, Vector3.zero);

            // trim: bumpers, grille, side skirts, mirrors, spoiler lip, plate
            var trim = new MB();
            Color tc = Color.white;
            trim.Box(new Vector3(0f, 0.34f, 2.16f), new Vector3(1.52f, 0.30f, 0.14f), tc);
            trim.Box(new Vector3(0f, 0.38f, -2.16f), new Vector3(1.54f, 0.32f, 0.14f), tc);
            trim.Box(new Vector3(0f, 0.58f, 2.20f), new Vector3(0.86f, 0.16f, 0.06f), tc);
            trim.Box(new Vector3(-0.88f, 0.26f, 0f), new Vector3(0.08f, 0.20f, 2.5f), tc);
            trim.Box(new Vector3(0.88f, 0.26f, 0f), new Vector3(0.08f, 0.20f, 2.5f), tc);
            trim.Box(new Vector3(-0.98f, 1.02f, 0.62f), new Vector3(0.22f, 0.13f, 0.10f), tc);
            trim.Box(new Vector3(0.98f, 1.02f, 0.62f), new Vector3(0.22f, 0.13f, 0.10f), tc);
            trim.Box(new Vector3(0f, 0.92f, -2.14f), new Vector3(1.30f, 0.06f, 0.22f), tc);
            MeshObject("Trim", carBody, trim.Build(), trimMat, Vector3.zero);

            var plateMb = new MB();
            plateMb.Box(new Vector3(0f, 0.52f, -2.245f), new Vector3(0.52f, 0.15f, 0.03f), Color.white);
            plateMb.Box(new Vector3(0f, 0.40f, 2.245f), new Vector3(0.52f, 0.15f, 0.03f), Color.white);
            MeshObject("Plates", carBody, plateMb.Build(),
                StandardClone(new Color(0.93f, 0.93f, 0.90f), 0.1f, 0.5f, Color.black), Vector3.zero);

            // lamps inside their clusters
            var headMb = new MB();
            headMb.Box(new Vector3(-0.56f, 0.64f, 2.17f), new Vector3(0.44f, 0.15f, 0.08f), Color.white);
            headMb.Box(new Vector3(0.56f, 0.64f, 2.17f), new Vector3(0.44f, 0.15f, 0.08f), Color.white);
            MeshObject("HeadLamps", carBody, headMb.Build(), headLampMat, Vector3.zero);
            var tailMb = new MB();
            tailMb.Box(new Vector3(-0.56f, 0.70f, -2.19f), new Vector3(0.46f, 0.14f, 0.07f), Color.white);
            tailMb.Box(new Vector3(0.56f, 0.70f, -2.19f), new Vector3(0.46f, 0.14f, 0.07f), Color.white);
            MeshObject("TailLamps", carBody, tailMb.Build(), tailLampMat, Vector3.zero);
            var indLMb = new MB();
            indLMb.Box(new Vector3(-0.83f, 0.64f, 2.13f), new Vector3(0.12f, 0.14f, 0.10f), Color.white);
            indLMb.Box(new Vector3(-0.83f, 0.70f, -2.16f), new Vector3(0.12f, 0.13f, 0.10f), Color.white);
            MeshObject("IndL", carBody, indLMb.Build(), indLMat, Vector3.zero);
            var indRMb = new MB();
            indRMb.Box(new Vector3(0.83f, 0.64f, 2.13f), new Vector3(0.12f, 0.14f, 0.10f), Color.white);
            indRMb.Box(new Vector3(0.83f, 0.70f, -2.16f), new Vector3(0.12f, 0.13f, 0.10f), Color.white);
            MeshObject("IndR", carBody, indRMb.Build(), indRMat, Vector3.zero);

            // exhausts
            var exhMb = new MB();
            exhMb.Box(new Vector3(-0.52f, 0.26f, -2.24f), new Vector3(0.13f, 0.09f, 0.16f), Color.white);
            exhMb.Box(new Vector3(0.52f, 0.26f, -2.24f), new Vector3(0.13f, 0.09f, 0.16f), Color.white);
            MeshObject("Exhausts", carBody, exhMb.Build(), rimMat, Vector3.zero);

            // dark wheel-arch liners behind each wheel
            var archMb = new MB();
            Vector3[] wheelPos =
            {
                new Vector3(-0.80f, 0.34f, 1.38f), new Vector3(0.80f, 0.34f, 1.38f),
                new Vector3(-0.80f, 0.34f, -1.38f), new Vector3(0.80f, 0.34f, -1.38f)
            };
            foreach (Vector3 wp in wheelPos)
            {
                float side = Mathf.Sign(wp.x);
                int seg = 14;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / seg;
                    float a1 = (i + 1) * Mathf.PI * 2f / seg;
                    Vector3 c = new Vector3(wp.x - side * 0.10f, wp.y, wp.z);
                    Vector3 p0 = c + new Vector3(0f, Mathf.Cos(a0) * 0.42f, Mathf.Sin(a0) * 0.42f);
                    Vector3 p1 = c + new Vector3(0f, Mathf.Cos(a1) * 0.42f, Mathf.Sin(a1) * 0.42f);
                    archMb.Tri(c, p0, p1, new Color(0.05f, 0.05f, 0.06f));
                }
            }
            MeshObject("Arches", carBody, archMb.Build(), vcMat, Vector3.zero);

            // wheels on steering pivots (front pair steers)
            Mesh tyreMesh = WheelMesh(false);
            Mesh rimMesh = WheelMesh(true);
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("Pivot" + i);
                pivot.transform.SetParent(carBody, false);
                pivot.transform.localPosition = wheelPos[i];
                var spin = new GameObject("Wheel" + i);
                spin.transform.SetParent(pivot.transform, false);
                MeshObject("Tyre", spin.transform, tyreMesh, tyreMat, Vector3.zero);
                MeshObject("Rim", spin.transform, rimMesh, rimMat, Vector3.zero);
                wheelPivots[i] = pivot.transform;
                wheels[i] = spin.transform;
            }

            // headlight beams: forward only, from the lamps
            headL = MakeBeam(new Vector3(-0.56f, 0.64f, 2.30f));
            headR = MakeBeam(new Vector3(0.56f, 0.64f, 2.30f));

            // soft contact shadow under the car
            var shMb = new MB();
            shMb.Quad(new Vector3(-1.05f, 0f, -2.35f), new Vector3(1.05f, 0f, -2.35f),
                      new Vector3(1.05f, 0f, 2.35f), new Vector3(-1.05f, 0f, 2.35f),
                      new Color(0f, 0f, 0f, 0.42f));
            var shadowGo = MeshObject("ContactShadow", carRoot, shMb.Build(), dustMat,
                new Vector3(0f, 0.03f, 0f));
            var sr = shadowGo.GetComponent<MeshRenderer>();
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;

            // sand dust when off-road
            var dustGo = new GameObject("Dust");
            dustGo.transform.SetParent(carRoot, false);
            dustGo.transform.localPosition = new Vector3(0f, 0.25f, -2.0f);
            dust = dustGo.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.startLifetime = 0.9f;
            main.startSpeed = 2.2f;
            main.startSize = 0.85f;
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = dust.emission;
            emission.rateOverTime = 0f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.5f, 0.3f, 0.6f);
            var pr = dustGo.GetComponent<ParticleSystemRenderer>();
            pr.material = dustMat;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Light MakeBeam(Vector3 localPos)
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(carBody, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 34f;
            light.range = 55f;
            light.intensity = 0f;
            light.color = new Color(1f, 0.96f, 0.86f);
            light.shadows = LightShadows.None;
            return light;
        }

        void ResetCar()
        {
            float z = 0f;
            carPos = new Vector3(RoadX(z) + 2.0f, 0f, z);
            carPos.y = SurfaceY(carPos.x, carPos.z);
            heading = Mathf.Atan2(RoadDX(z), 1f);
            velocity = Vector3.zero;
            steer = 0f;
            gear = 1;
            distanceDriven = 0f;
            ApplyCarTransform(0f, 0f);
        }

        // ---------- audio (generated, disclosed in README) ----------
        AudioClip EngineClip()
        {
            int rate = 22050, len = rate;
            var data = new float[len];
            var rng = new System.Random(5);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                phase += 55f / rate;
                float p = phase % 1f;
                float saw = p * 2f - 1f;
                float sub = Mathf.Sin(p * Mathf.PI * 2f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.12f;
                data[i] = (saw * 0.35f + sub * 0.45f + noise) * 0.6f;
            }
            var clip = AudioClip.Create("engine", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip WindClip()
        {
            int rate = 22050, len = rate * 2;
            var data = new float[len];
            var rng = new System.Random(9);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.04f;
                data[i] = lp * 1.4f;
            }
            var clip = AudioClip.Create("wind", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void BuildAudio()
        {
            engineSrc = gameObject.AddComponent<AudioSource>();
            engineSrc.clip = EngineClip();
            engineSrc.loop = true;
            engineSrc.volume = 0f;
            engineSrc.Play();
            windSrc = gameObject.AddComponent<AudioSource>();
            windSrc.clip = WindClip();
            windSrc.loop = true;
            windSrc.volume = 0f;
            windSrc.Play();
        }

        // ---------- driving ----------
        float SpeedKmh { get { return velocity.magnitude * 3.6f; } }

        void FixedUpdate()
        {
            if (!loaded || !playing || paused) return;
            float dt = Time.fixedDeltaTime;
            bool gas = held.Contains("gas");
            bool brake = held.Contains("brake");
            bool hand = held.Contains("hand");
            float steerTarget = (held.Contains("left") ? -1f : 0f) + (held.Contains("right") ? 1f : 0f);
            steer = Mathf.MoveTowards(steer, steerTarget, dt * 3.2f);

            Vector3 forward = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            float vf = Vector3.Dot(velocity, forward);
            float vr = Vector3.Dot(velocity, right);
            bool onRoad = OnRoad(carPos.x, carPos.z);

            // gears + rpm from forward speed
            float[] gearTop = { 0f, 14f, 24f, 36f, 50f, 68f }; // m/s
            if (vf < -0.5f) gear = -1;
            else
            {
                gear = 1;
                for (int g = 1; g <= 5; g++) if (vf > gearTop[g - 1]) gear = g;
            }
            float gearLow = gear <= 1 ? 0f : gearTop[gear - 1];
            float gearHigh = gear < 1 ? 12f : gearTop[gear];
            rpm01 = Mathf.Clamp01(0.18f + 0.82f * Mathf.InverseLerp(gearLow, gearHigh, Mathf.Abs(vf)));

            float engineForce = gas ? (gear < 0 ? -9f : 13.5f * (1f - rpm01 * 0.45f)) : 0f;
            if (!onRoad) engineForce *= 0.55f;
            vf += engineForce * dt;
            if (brake)
            {
                if (vf > 0.6f) vf -= 16f * dt;
                else vf -= 7f * dt; // reverse
            }
            // drag + rolling resistance (sand much heavier)
            float drag = onRoad ? 0.0035f : 0.012f;
            vf -= vf * Mathf.Abs(vf) * drag * dt * 10f * 0.1f;
            vf = Mathf.MoveTowards(vf, 0f, (onRoad ? 0.35f : 2.6f) * dt * (gas ? 0.25f : 1f));
            if (hand) vf = Mathf.MoveTowards(vf, 0f, 6f * dt);
            vf = Mathf.Clamp(vf, -12f, 68f);

            // steering: yaw rate limited by grip, less lock at speed
            float speedFactor = Mathf.Clamp01(Mathf.Abs(vf) / 9f);
            float maxYaw = Mathf.Lerp(1.15f, 0.42f, Mathf.Clamp01(Mathf.Abs(vf) / 55f));
            float yaw = steer * maxYaw * speedFactor * Mathf.Sign(vf == 0f ? 1f : vf);
            if (hand) yaw *= 1.5f;
            heading += yaw * dt;

            // lateral grip kills sideways velocity (drift with handbrake)
            float grip = hand ? 2.2f : (onRoad ? 9f : 5f);
            vr *= Mathf.Exp(-grip * dt);

            Vector3 newForward = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            Vector3 newRight = new Vector3(newForward.z, 0f, -newForward.x);
            velocity = newForward * vf + newRight * vr;
            carPos += velocity * dt;
            distanceDriven += Mathf.Abs(vf) * dt;
            carPos.y = SurfaceY(carPos.x, carPos.z);

            Collide();
            wheelSpin += vf / 0.34f * dt;
            RecycleChunks();
        }

        void Collide()
        {
            foreach (Chunk chunk in chunks)
            {
                if (Mathf.Abs((chunk.index + 0.5f) * ChunkLen - carPos.z) > ChunkLen * 1.6f) continue;
                foreach (Vector4 s in chunk.solidList)
                {
                    float dx = carPos.x - s.x;
                    float dz = carPos.z - s.y;
                    float minDist = s.z + 0.95f;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < minDist * minDist && d2 > 0.0001f)
                    {
                        float d = Mathf.Sqrt(d2);
                        Vector3 push = new Vector3(dx / d, 0f, dz / d);
                        carPos += push * (minDist - d);
                        float into = Vector3.Dot(velocity, push);
                        if (into < 0f)
                        {
                            velocity -= push * into * 1.35f;
                            if (into < -3f && Application.isMobilePlatform) Handheld.Vibrate();
                        }
                    }
                }
            }
        }

        void ApplyCarTransform(float pitch, float roll)
        {
            if (carRoot == null) return;
            carRoot.position = carPos;
            carRoot.rotation = Quaternion.Euler(0f, heading * Mathf.Rad2Deg, 0f);
            carBody.localRotation = Quaternion.Euler(pitch, 0f, roll);
            float steerAngle = steer * 30f;
            for (int i = 0; i < 4; i++)
            {
                if (wheelPivots[i] != null)
                    wheelPivots[i].localRotation = Quaternion.Euler(0f, i < 2 ? steerAngle : 0f, 0f);
                if (wheels[i] != null)
                    wheels[i].localRotation = Quaternion.Euler(wheelSpin * Mathf.Rad2Deg, 0f, 0f);
            }
        }

        float smoothPitch, smoothRoll;
        Vector3 camPosSmooth;
        bool camInit;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f) fpsAvg = Mathf.Lerp(fpsAvg, 1f / dt, 0.05f);
            AdaptQuality(dt);
            if (!loaded) return;
            HandleTouch();
            HandleKeys();

            // body pitch/roll from the four wheel contact heights
            Vector3 fwd = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            Vector3 rgt = new Vector3(fwd.z, 0f, -fwd.x);
            float hFL = SurfaceY(carPos.x + (fwd * 1.38f - rgt * 0.8f).x, carPos.z + (fwd * 1.38f - rgt * 0.8f).z);
            float hFR = SurfaceY(carPos.x + (fwd * 1.38f + rgt * 0.8f).x, carPos.z + (fwd * 1.38f + rgt * 0.8f).z);
            float hRL = SurfaceY(carPos.x + (-fwd * 1.38f - rgt * 0.8f).x, carPos.z + (-fwd * 1.38f - rgt * 0.8f).z);
            float hRR = SurfaceY(carPos.x + (-fwd * 1.38f + rgt * 0.8f).x, carPos.z + (-fwd * 1.38f + rgt * 0.8f).z);
            float pitch = -Mathf.Atan2((hFL + hFR) * 0.5f - (hRL + hRR) * 0.5f, 2.76f) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2((hFR + hRR) * 0.5f - (hFL + hRL) * 0.5f, 1.6f) * Mathf.Rad2Deg;
            float lean = -steer * Mathf.Clamp01(SpeedKmh / 90f) * 2.2f;
            smoothPitch = Mathf.Lerp(smoothPitch, pitch, 1f - Mathf.Exp(-10f * dt));
            smoothRoll = Mathf.Lerp(smoothRoll, roll + lean, 1f - Mathf.Exp(-10f * dt));
            if (playing && !paused) carPos.y = SurfaceY(carPos.x, carPos.z);
            ApplyCarTransform(smoothPitch, smoothRoll);

            // lamps
            blinkT += dt;
            bool blinkOn = (blinkT % 0.9f) < 0.5f;
            SetEmission(indLMat, (indLeft || hazard) && blinkOn
                ? new Color(1.6f, 0.75f, 0.08f) : Color.black);
            SetEmission(indRMat, (indRight || hazard) && blinkOn
                ? new Color(1.6f, 0.75f, 0.08f) : Color.black);
            bool braking = held.Contains("brake") && playing;
            SetEmission(tailLampMat, braking
                ? new Color(2.2f, 0.08f, 0.08f)
                : new Color(0.45f, 0.03f, 0.03f));
            SetEmission(headLampMat, lightsOn
                ? new Color(2.0f, 1.9f, 1.6f) : new Color(0.35f, 0.38f, 0.42f));
            if (headL != null) headL.intensity = lightsOn ? 2.6f : 0f;
            if (headR != null) headR.intensity = lightsOn ? 2.6f : 0f;

            // dust off-road
            if (dust != null)
            {
                var emission = dust.emission;
                bool dusty = playing && !OnRoad(carPos.x, carPos.z) && SpeedKmh > 18f;
                emission.rateOverTime = dusty ? 90f : 0f;
            }

            // audio
            if (engineSrc != null)
            {
                float targetVol = playing && !paused ? 0.34f : 0f;
                engineSrc.volume = Mathf.Lerp(engineSrc.volume, targetVol, dt * 4f);
                engineSrc.pitch = 0.75f + rpm01 * 1.5f;
            }
            if (windSrc != null)
                windSrc.volume = playing && !paused
                    ? Mathf.Clamp01(SpeedKmh / 220f) * 0.30f : 0f;

            // sky / mesas / clouds follow the car (open horizon, no bubble)
            Vector3 anchor = new Vector3(carPos.x, 0f, carPos.z);
            if (skyDome != null) skyDome.position = anchor;
            if (mesaRoot != null) mesaRoot.position = anchor;
            if (cloudRoot != null)
            {
                cloudRoot.position = anchor;
                cloudRoot.Rotate(0f, dt * 0.35f, 0f);
            }

            UpdateCamera(dt);
            UpdateHUD();
        }

        void SetEmission(Material m, Color c)
        {
            if (m == null) return;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
        }

        void UpdateCamera(float dt)
        {
            if (cam == null || carRoot == null) return;
            Vector3 target;
            Vector3 look;
            if (!playing)
            {
                menuAngle += dt * 14f;
                float a = menuAngle * Mathf.Deg2Rad;
                target = carPos + new Vector3(Mathf.Sin(a) * 7.4f, 2.3f, Mathf.Cos(a) * 7.4f);
                look = carPos + Vector3.up * 0.75f;
                cam.transform.position = target;
                cam.transform.LookAt(look);
                camInit = false;
                return;
            }
            Vector3 fwd = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            if (frontCamHeld)
            {
                target = carPos + fwd * 8.6f + Vector3.up * 1.7f;
                look = carPos + Vector3.up * 0.8f;
            }
            else if (camMode == 1)
            {
                target = carPos - fwd * 5.6f + Vector3.up * 2.0f;
                look = carPos + fwd * 7f + Vector3.up * 1.0f;
            }
            else
            {
                target = carPos - fwd * 8.4f + Vector3.up * 3.1f;
                look = carPos + fwd * 9f + Vector3.up * 1.1f;
            }
            target.y = Mathf.Max(target.y, SurfaceY(target.x, target.z) + 0.7f);
            if (!camInit) { camPosSmooth = target; camInit = true; }
            float k = 1f - Mathf.Exp(-(frontCamHeld ? 14f : 6.5f) * dt);
            camPosSmooth = Vector3.Lerp(camPosSmooth, target, k);
            cam.transform.position = camPosSmooth;
            cam.transform.LookAt(look);
            float targetFov = 68f + Mathf.Clamp01(SpeedKmh / 220f) * 7f;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, dt * 3f);
        }

        void AdaptQuality(float dt)
        {
            qualityT += dt;
            if (qualityT < 1.2f) return;
            qualityT = 0f;
            if (fpsAvg < 42f && resScale > 0.62f) resScale -= 0.12f;
            else if (fpsAvg > 56f && resScale < 1f) resScale += 0.08f;
            else return;
            int w = Mathf.RoundToInt(Screen.currentResolution.width * resScale);
            int h = Mathf.RoundToInt(Screen.currentResolution.height * resScale);
            Screen.SetResolution(Mathf.Max(640, w), Mathf.Max(360, h), true);
            QualitySettings.shadowDistance = resScale < 0.8f ? 95f : 160f;
        }

        // ---------- UI ----------
        Texture2D IconTexture(string kind, Color bg)
        {
            int s = 192;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - s / 2f, dy = y - s / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;
                    if (d < s * 0.48f) c = bg;
                    if (d > s * 0.44f && d < s * 0.48f) c = new Color(1f, 1f, 1f, 0.35f);
                    px[y * s + x] = c;
                }
            tex.SetPixels(px);
            Color ink = Color.white;
            switch (kind)
            {
                case "left": FillTri(tex, 62, 96, 128, 52, 128, 140, ink); break;
                case "right": FillTri(tex, 130, 96, 64, 52, 64, 140, ink); break;
                case "gas": FillTri(tex, 96, 138, 54, 62, 138, 62, ink); break;
                case "brake": FillTri(tex, 96, 54, 54, 130, 138, 130, ink); break;
                case "hand":
                    FillCircle(tex, 96, 96, 40, ink);
                    FillCircle(tex, 96, 96, 27, bg);
                    FillRect(tex, 90, 78, 102, 116, ink);
                    FillCircle(tex, 96, 66, 7, ink);
                    break;
                case "indL":
                    FillRect(tex, 78, 84, 140, 108, new Color(1f, 0.72f, 0.15f));
                    FillTri(tex, 44, 96, 86, 58, 86, 134, new Color(1f, 0.72f, 0.15f));
                    break;
                case "indR":
                    FillRect(tex, 52, 84, 114, 108, new Color(1f, 0.72f, 0.15f));
                    FillTri(tex, 148, 96, 106, 58, 106, 134, new Color(1f, 0.72f, 0.15f));
                    break;
                case "hazard":
                    FillTri(tex, 96, 142, 46, 56, 146, 56, new Color(1f, 0.72f, 0.15f));
                    FillTri(tex, 96, 122, 66, 70, 126, 70, bg);
                    FillRect(tex, 91, 80, 101, 104, new Color(1f, 0.72f, 0.15f));
                    break;
                case "light":
                    FillCircle(tex, 88, 96, 30, new Color(1f, 0.92f, 0.55f));
                    for (int i = -2; i <= 2; i++)
                        FillRect(tex, 128, 92 + i * 22, 152, 100 + i * 22, new Color(1f, 0.92f, 0.55f));
                    break;
                case "camera":
                    FillRect(tex, 44, 64, 148, 128, ink);
                    FillRect(tex, 76, 128, 116, 144, ink);
                    FillCircle(tex, 96, 96, 24, bg);
                    FillCircle(tex, 96, 96, 13, ink);
                    break;
                case "pause":
                    FillRect(tex, 66, 58, 86, 134, ink);
                    FillRect(tex, 106, 58, 126, 134, ink);
                    break;
                case "front":
                    FillRect(tex, 48, 66, 144, 104, ink);
                    FillRect(tex, 66, 104, 126, 128, ink);
                    FillCircle(tex, 66, 60, 15, ink);
                    FillCircle(tex, 126, 60, 15, ink);
                    FillCircle(tex, 66, 60, 7, bg);
                    FillCircle(tex, 126, 60, 7, bg);
                    break;
            }
            tex.Apply();
            return tex;
        }

        void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(tex.height, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(tex.width, x1); x++)
                    tex.SetPixel(x, y, c);
        }

        void FillCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (x >= 0 && y >= 0 && x < tex.width && y < tex.height &&
                        (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r)
                        tex.SetPixel(x, y, c);
        }

        void FillTri(Texture2D tex, float ax, float ay, float bx, float by, float cx, float cy, Color c)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy))));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy))));
            float denom = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
            if (Mathf.Abs(denom) < 0.001f) return;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float w0 = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / denom;
                    float w1 = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / denom;
                    float w2 = 1f - w0 - w1;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f) tex.SetPixel(x, y, c);
                }
        }

        Texture2D RoundRectTexture(int w, int h, int radius, Color fill)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Max(radius - x, x - (w - 1 - radius));
                    int dy = Mathf.Max(radius - y, y - (h - 1 - radius));
                    bool inside = dx <= 0 || dy <= 0 || dx * dx + dy * dy <= radius * radius;
                    tex.SetPixel(x, y, inside ? fill : Color.clear);
                }
            tex.Apply();
            return tex;
        }

        Sprite Spr(Texture2D tex)
        {
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        Image AddImage(Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("img");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        Text AddText(Transform parent, string text, Font font, int size, Color col,
            Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align)
        {
            var go = new GameObject("txt");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor; rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            return t;
        }

        // reference-space (1920x1080, origin bottom-left) tap targets
        readonly Dictionary<string, Rect> tapRects = new Dictionary<string, Rect>();

        void BuildUI()
        {
            var canvasGo = new GameObject("Canvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            BuildLoadingUI();
            BuildMenuUI();
            BuildHudUI();
            BuildPauseUI();
        }

        void BuildLoadingUI()
        {
            loadingPanel = new GameObject("Loading");
            loadingPanel.transform.SetParent(canvas.transform, false);
            var rt = loadingPanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var bgTex = Resources.Load<Texture2D>("loading_desert");
            var bg = AddImage(loadingPanel.transform,
                bgTex != null ? Spr(bgTex) : Spr(RoundRectTexture(8, 8, 2, new Color(0.85f, 0.68f, 0.42f))),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
            bg.type = Image.Type.Simple;
            AddText(loadingPanel.transform, Ar.Shape("قيادة الصحراء"), arFont, 92, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1200f, 140f), TextAnchor.MiddleCenter);
            var barBg = AddImage(loadingPanel.transform,
                Spr(RoundRectTexture(720, 34, 16, new Color(0f, 0f, 0f, 0.45f))),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -400f), new Vector2(720f, 34f));
            barBg.type = Image.Type.Simple;
            loadBar = AddImage(loadingPanel.transform,
                Spr(RoundRectTexture(712, 26, 13, new Color(0.98f, 0.62f, 0.16f))),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -400f), new Vector2(712f, 26f));
            loadBar.type = Image.Type.Filled;
            loadBar.fillMethod = Image.FillMethod.Horizontal;
            loadBar.fillOrigin = 0;
            loadBar.fillAmount = 0f;
            loadText = AddText(loadingPanel.transform, "", arFont, 40, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -460f), new Vector2(1000f, 70f), TextAnchor.MiddleCenter);
        }

        void BuildMenuUI()
        {
            menuPanel = new GameObject("Menu");
            menuPanel.transform.SetParent(canvas.transform, false);
            var rt = menuPanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            // one tidy card on the right (RTL), car showcase visible left
            AddImage(menuPanel.transform,
                Spr(RoundRectTexture(560, 860, 42, new Color(0.07f, 0.09f, 0.12f, 0.82f))),
                new Vector2(1f, 0.5f), new Vector2(-330f, 0f), new Vector2(560f, 860f));
            AddText(menuPanel.transform, Ar.Shape("قيادة الصحراء"), arFont, 84, Color.white,
                new Vector2(1f, 0.5f), new Vector2(-330f, 320f), new Vector2(540f, 120f), TextAnchor.MiddleCenter);
            AddText(menuPanel.transform, "DESERT FREE DRIVE", latFont, 34,
                new Color(0.98f, 0.72f, 0.30f),
                new Vector2(1f, 0.5f), new Vector2(-330f, 248f), new Vector2(540f, 60f), TextAnchor.MiddleCenter);
            AddText(menuPanel.transform, Ar.Shape("طريق صحراوي لا نهائي"), arFont, 40,
                new Color(0.88f, 0.90f, 0.92f),
                new Vector2(1f, 0.5f), new Vector2(-330f, 180f), new Vector2(540f, 70f), TextAnchor.MiddleCenter);
            AddText(menuPanel.transform, Ar.Shape("اختر لون السيارة"), arFont, 42, Color.white,
                new Vector2(1f, 0.5f), new Vector2(-330f, 78f), new Vector2(540f, 70f), TextAnchor.MiddleCenter);
            for (int i = 0; i < PaintColors.Length; i++)
            {
                float x = -330f + (i - 3.5f) * 64f;
                var sw = AddImage(menuPanel.transform,
                    Spr(IconTexture("none", PaintColors[i])),
                    new Vector2(1f, 0.5f), new Vector2(x, 0f), new Vector2(56f, 56f));
                sw.color = Color.white;
                // reference rect: anchor right-centre -> ref coords
                tapRects["color" + i] = new Rect(1920f + x - 30f, 540f - 30f, 60f, 60f);
            }
            var play = AddImage(menuPanel.transform,
                Spr(RoundRectTexture(440, 120, 36, new Color(0.16f, 0.72f, 0.34f))),
                new Vector2(1f, 0.5f), new Vector2(-330f, -150f), new Vector2(440f, 120f));
            play.type = Image.Type.Simple;
            AddText(menuPanel.transform, Ar.Shape("العب"), arFont, 62, Color.white,
                new Vector2(1f, 0.5f), new Vector2(-330f, -150f), new Vector2(440f, 120f), TextAnchor.MiddleCenter);
            tapRects["play"] = new Rect(1920f - 330f - 220f, 540f - 150f - 60f, 440f, 120f);
            AddText(menuPanel.transform, Ar.Shape("الخطوة الأولى"), arFont, 34,
                new Color(0.75f, 0.78f, 0.82f),
                new Vector2(1f, 0.5f), new Vector2(-330f, -300f), new Vector2(540f, 60f), TextAnchor.MiddleCenter);
            menuPanel.SetActive(false);
        }

        void AddButton(string id, string icon, Color bg, Vector2 anchor, Vector2 pos, float size)
        {
            var img = AddImage(hudPanel.transform, Spr(IconTexture(icon, bg)),
                anchor, pos, new Vector2(size, size));
            btnImgs[id] = img;
            btnRects[id] = img.GetComponent<RectTransform>();
            float cx = anchor.x * 1920f + pos.x;
            float cy = anchor.y * 1080f + pos.y;
            tapRects[id] = new Rect(cx - size / 2f, cy - size / 2f, size, size);
        }

        void BuildHudUI()
        {
            hudPanel = new GameObject("HUD");
            hudPanel.transform.SetParent(canvas.transform, false);
            var rt = hudPanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Color glass = new Color(0.08f, 0.11f, 0.16f, 0.62f);
            AddButton("left", "left", glass, new Vector2(0f, 0f), new Vector2(150f, 150f), 210f);
            AddButton("right", "right", glass, new Vector2(0f, 0f), new Vector2(390f, 150f), 210f);
            AddButton("gas", "gas", new Color(0.10f, 0.55f, 0.24f, 0.78f), new Vector2(1f, 0f), new Vector2(-150f, 170f), 240f);
            AddButton("brake", "brake", new Color(0.72f, 0.16f, 0.14f, 0.78f), new Vector2(1f, 0f), new Vector2(-410f, 140f), 210f);
            AddButton("hand", "hand", glass, new Vector2(1f, 0f), new Vector2(-620f, 110f), 150f);
            AddButton("indL", "indL", glass, new Vector2(0f, 1f), new Vector2(110f, -110f), 150f);
            AddButton("indR", "indR", glass, new Vector2(0f, 1f), new Vector2(280f, -110f), 150f);
            AddButton("hazard", "hazard", new Color(0.55f, 0.36f, 0.08f, 0.75f), new Vector2(0f, 1f), new Vector2(450f, -110f), 150f);
            AddButton("light", "light", glass, new Vector2(1f, 1f), new Vector2(-450f, -110f), 150f);
            AddButton("camera", "camera", glass, new Vector2(1f, 1f), new Vector2(-280f, -110f), 150f);
            AddButton("pause", "pause", glass, new Vector2(1f, 1f), new Vector2(-110f, -110f), 150f);
            AddButton("front", "front", glass, new Vector2(1f, 1f), new Vector2(-110f, -290f), 150f);

            distText = AddText(hudPanel.transform, "", latFont, 44, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(700f, 70f), TextAnchor.MiddleCenter);

            // speedometer: dial + needle + digital readout, bottom centre
            var dial = AddImage(hudPanel.transform, Spr(DialTexture()),
                new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(300f, 300f));
            dial.type = Image.Type.Simple;
            var needleImg = AddImage(hudPanel.transform,
                Spr(RoundRectTexture(14, 118, 6, new Color(0.95f, 0.25f, 0.18f))),
                new Vector2(0.5f, 0f), new Vector2(0f, 165f), new Vector2(14f, 118f));
            needle = needleImg.GetComponent<RectTransform>();
            needle.pivot = new Vector2(0.5f, 0.08f);
            speedText = AddText(hudPanel.transform, "0", latFont, 64, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(260f, 80f), TextAnchor.MiddleCenter);
            gearText = AddText(hudPanel.transform, "1", latFont, 44,
                new Color(0.55f, 0.95f, 0.65f),
                new Vector2(0.5f, 0f), new Vector2(0f, 245f), new Vector2(160f, 60f), TextAnchor.MiddleCenter);
            AddText(hudPanel.transform, "km/h", latFont, 30, new Color(0.85f, 0.88f, 0.90f),
                new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(200f, 44f), TextAnchor.MiddleCenter);
            hudPanel.SetActive(false);
        }

        Texture2D DialTexture()
        {
            int s = 384;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - s / 2f, dy = y - s / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;
                    if (d < s * 0.49f) c = new Color(0.06f, 0.08f, 0.11f, 0.88f);
                    if (d > s * 0.455f && d < s * 0.49f) c = new Color(0.20f, 0.75f, 0.42f, 0.95f);
                    tex.SetPixel(x, y, c);
                }
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f;
                float ang = Mathf.Lerp(225f, -45f, t) * Mathf.Deg2Rad;
                bool major = i % 4 == 0;
                float r0 = s * (major ? 0.36f : 0.40f);
                float r1 = s * 0.445f;
                Color tick = t > 0.82f ? new Color(0.95f, 0.30f, 0.22f) : Color.white;
                for (float r = r0; r < r1; r += 2f)
                {
                    int x = Mathf.RoundToInt(s / 2f + Mathf.Cos(ang) * r);
                    int y = Mathf.RoundToInt(s / 2f + Mathf.Sin(ang) * r);
                    FillCircle(tex, x, y, major ? 4 : 2, tick);
                }
            }
            tex.Apply();
            return tex;
        }

        void BuildPauseUI()
        {
            pausePanel = new GameObject("Pause");
            pausePanel.transform.SetParent(canvas.transform, false);
            var rt = pausePanel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            AddImage(pausePanel.transform,
                Spr(RoundRectTexture(640, 620, 42, new Color(0.07f, 0.09f, 0.12f, 0.90f))),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 620f));
            AddText(pausePanel.transform, Ar.Shape("إيقاف مؤقت"), arFont, 64, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 225f), new Vector2(600f, 100f), TextAnchor.MiddleCenter);
            string[] ids = { "resume", "restart", "tomenu" };
            string[] labels = { "متابعة", "إعادة البدء", "القائمة" };
            for (int i = 0; i < 3; i++)
            {
                float y = 95f - i * 150f;
                AddImage(pausePanel.transform,
                    Spr(RoundRectTexture(480, 112, 32,
                        i == 0 ? new Color(0.16f, 0.72f, 0.34f) : new Color(0.20f, 0.24f, 0.30f))),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(480f, 112f));
                AddText(pausePanel.transform, Ar.Shape(labels[i]), arFont, 52, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(480f, 112f), TextAnchor.MiddleCenter);
                tapRects[ids[i]] = new Rect(960f - 240f, 540f + y - 56f, 480f, 112f);
            }
            pausePanel.SetActive(false);
        }

        int lastSpeedShown = -1;
        void UpdateHUD()
        {
            if (!playing || hudPanel == null || !hudPanel.activeSelf) return;
            int kmh = Mathf.RoundToInt(SpeedKmh);
            if (kmh != lastSpeedShown)
            {
                lastSpeedShown = kmh;
                if (speedText != null) speedText.text = kmh.ToString();
                if (needle != null)
                    needle.localRotation = Quaternion.Euler(0f, 0f,
                        Mathf.Lerp(135f, -135f, Mathf.Clamp01(kmh / 240f)));
            }
            if (gearText != null)
                gearText.text = gear < 0 ? "R" : gear.ToString();
            if (distText != null)
                distText.text = (distanceDriven / 1000f).ToString("0.00") + " km";
            foreach (var kv in btnImgs)
            {
                bool active = held.Contains(kv.Key)
                    || (kv.Key == "light" && lightsOn)
                    || (kv.Key == "indL" && (indLeft || hazard))
                    || (kv.Key == "indR" && (indRight || hazard));
                kv.Value.color = active ? new Color(1.25f, 1.25f, 1.25f) : Color.white;
            }
        }

        // ---------- input & flow ----------
        Vector2 ToRef(Vector2 screenPos)
        {
            return new Vector2(
                screenPos.x / Mathf.Max(1f, Screen.width) * 1920f,
                screenPos.y / Mathf.Max(1f, Screen.height) * 1080f);
        }

        string HitButton(Vector2 refPos)
        {
            foreach (var kv in tapRects)
            {
                if (!playing && kv.Key != "play" && !kv.Key.StartsWith("color")) continue;
                if (paused && kv.Key != "resume" && kv.Key != "restart" && kv.Key != "tomenu") continue;
                if (playing && !paused && (kv.Key == "play" || kv.Key.StartsWith("color")
                    || kv.Key == "resume" || kv.Key == "restart" || kv.Key == "tomenu")) continue;
                if (kv.Value.Contains(refPos)) return kv.Key;
            }
            return null;
        }

        void PressButton(string id)
        {
            if (id == null) return;
            switch (id)
            {
                case "play":
                    playing = true; paused = false;
                    menuPanel.SetActive(false);
                    hudPanel.SetActive(true);
                    camInit = false;
                    break;
                case "pause":
                    paused = true;
                    pausePanel.SetActive(true);
                    break;
                case "resume":
                    paused = false;
                    pausePanel.SetActive(false);
                    break;
                case "restart":
                    paused = false;
                    pausePanel.SetActive(false);
                    ResetCar();
                    camInit = false;
                    break;
                case "tomenu":
                    paused = false; playing = false;
                    pausePanel.SetActive(false);
                    hudPanel.SetActive(false);
                    menuPanel.SetActive(true);
                    ResetCar();
                    break;
                case "camera":
                    camMode = (camMode + 1) % 2;
                    break;
                case "light":
                    lightsOn = !lightsOn;
                    break;
                case "indL":
                    indLeft = !indLeft;
                    if (indLeft) { indRight = false; hazard = false; }
                    blinkT = 0f;
                    break;
                case "indR":
                    indRight = !indRight;
                    if (indRight) { indLeft = false; hazard = false; }
                    blinkT = 0f;
                    break;
                case "hazard":
                    hazard = !hazard;
                    if (hazard) { indLeft = false; indRight = false; }
                    blinkT = 0f;
                    break;
                default:
                    if (id.StartsWith("color"))
                    {
                        int idx = int.Parse(id.Substring(5));
                        colorIndex = idx;
                        PlayerPrefs.SetInt("paint", idx);
                        PlayerPrefs.Save();
                        if (paintMat != null) paintMat.color = PaintColors[idx];
                    }
                    break;
            }
        }

        static readonly HashSet<string> HoldButtons = new HashSet<string>
            { "left", "right", "gas", "brake", "hand", "front" };

        void HandleTouch()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    string id = HitButton(ToRef(t.position));
                    if (id != null)
                    {
                        fingerBtn[t.fingerId] = id;
                        if (HoldButtons.Contains(id)) held.Add(id);
                        else PressButton(id);
                    }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    string id;
                    if (fingerBtn.TryGetValue(t.fingerId, out id))
                    {
                        held.Remove(id);
                        fingerBtn.Remove(t.fingerId);
                    }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    // finger sliding onto a hold button picks it up
                    if (!fingerBtn.ContainsKey(t.fingerId))
                    {
                        string id = HitButton(ToRef(t.position));
                        if (id != null && HoldButtons.Contains(id))
                        {
                            fingerBtn[t.fingerId] = id;
                            held.Add(id);
                        }
                    }
                }
            }
            frontCamHeld = held.Contains("front");
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetMouseButtonDown(0))
            {
                string id = HitButton(ToRef(Input.mousePosition));
                if (id != null)
                {
                    if (HoldButtons.Contains(id)) held.Add(id);
                    else PressButton(id);
                }
            }
            if (Input.GetMouseButtonUp(0))
                foreach (string id in HoldButtons) held.Remove(id);
#endif
        }

        void HandleKeys()
        {
            // Touch is the primary input; mouse hold works in the editor.
        }

        void SetHeld(string id, bool on)
        {
            if (on) held.Add(id);
            else if (!fingerBtn.ContainsValue(id)) held.Remove(id);
        }
    }
}
