using System.Collections.Generic;
using UnityEngine;

namespace RXJH
{
    public enum WeaponGlowShape
    {
        [InspectorName("星芒（一圈放射光）")]
        Star = 0,
        [InspectorName("一束光（旋转）")]
        Beam = 1
    }

    /// <summary>
    /// 武器发光。
    ///   Star：一圈独立的放射光条，每一条自己呼吸（错开相位），不是整团一起闪
    ///   Beam：一条光从武器中心射出去，绕刀身轴转
    ///
    /// 贴图全部运行时生成，不需要指定材质。挂在武器上，Play 即可。
    /// </summary>
    [DefaultExecutionOrder(210)]
    [DisallowMultipleComponent]
    public class FX_WeaponSunburst : MonoBehaviour
    {
        private class GlowRay
        {
            public Transform root;
            public Transform quad;
            public Material material;
            public Vector3 baseDir;
            public float phase;
            public float pulseScale;
            public float lastT;
            public float driftAngle;
            public float driftSpeed;
            public float lengthFactor;
            public float frameTimer;
            public float frameSpeed;
            public int frameOffset;
            public float baseLength;
            public float baseWidth;
        }

        [Header("1. 武器")]
        [Tooltip("要发光的武器。留空则取自身/子物体")]
        public Transform weapon;

        [Header("2. 形态")]
        public WeaponGlowShape shape = WeaponGlowShape.Star;

        [Header("3. 星芒 · 放射光条 / 火焰")]
        [Tooltip("勾上 = 火焰（有火苗形状、颜色渐变、闪烁）；关掉 = 原来的光芒")]
        public bool flameStyle = true;

        [Tooltip("火焰色调：白色 = 默认橙火；蓝色 = 蓝火；红色 = 血红火")]
        public Color fireTint = Color.white;
        [Range(0.02f, 1f)]
        [Tooltip("光条/火苗起点离中心的距离 = 刀身长度 × 这个值")]
        public float centerRadius = 0.12f;

        [Range(0.02f, 1f)]
        [Tooltip("每条光/火苗的长度 = 刀身长度 × 这个值")]
        public float rayLength = 0.16f;

        [Range(0.002f, 0.15f)]
        [Tooltip("光条/火苗粗细 = 刀身长度 × 这个值")]
        public float rayWidth = 0.05f;

        [Range(4, 60)]
        [Tooltip("最少出现几束光（每次 Play 在最小~最大之间随机）")]
        public int raysMin = 20;

        [Range(4, 60)]
        [Tooltip("最多出现几束光")]
        public int raysMax = 30;

        [Range(0f, 1f)]
        [Tooltip("0 = 全部横着排成一圈；1 = 球面均匀分布（上下左右都有光）")]
        public float verticalSpread = 1f;

        [Range(0f, 60f)]
        [Tooltip("每条光自己绕刀轴漂移的速度（度/秒），方向随机。0 = 不换位置")]
        public float driftSpeed = 8f;

        [Range(0f, 1f)]
        [Tooltip("每条光呼吸节奏的随机差异：0 = 节奏一致，1 = 差异很大")]
        public float pulseVariance = 0.5f;

        [Range(0f, 0.85f)]
        [Tooltip("一个周期里完全熄灭的时间占比，越大越常见不到光")]
        public float darkRatio = 0.55f;

        [Range(0.3f, 1f)]
        [Tooltip("每轮随机长度下限（相对 Ray Length）")]
        public float lengthRandomMin = 0.55f;

        [Range(1f, 2.5f)]
        [Tooltip("每轮随机长度上限（相对 Ray Length）")]
        public float lengthRandomMax = 1.45f;

        [Header("4. 一束光")]
        [Range(0.3f, 3f)]
        [Tooltip("光束长度 = 刀身长度 × 这个值")]
        public float beamLengthScale = 1.2f;

        [Range(0.01f, 0.4f)]
        [Tooltip("光束宽度 = 刀身长度 × 这个值")]
        public float beamWidthScale = 0.06f;

        [Tooltip("光束用两片 90° 交叉")]
        public bool beamCrossQuads = true;

        [Range(0f, 3f)]
        [Tooltip("根部光团大小，0.1 以下几乎没有")]
        public float beamBaseGlow = 0.4f;

        [Header("5. 呼吸（每条光独立）")]
        public bool pulse = true;

        [Range(0.5f, 20f)]
        [Tooltip("一条光从灭到亮再灭的完整周期，越大越慢")]
        public float pulseDuration = 9f;

        [Range(0.5f, 1.5f)]
        [Tooltip("周期开始时的大小")]
        public float pulseMinScale = 0.85f;

        [Range(1f, 2f)]
        [Tooltip("周期结束时的大小，越大推得越远")]
        public float pulseMaxScale = 1.2f;

        [Header("6. 通用")]
        [Range(-360f, 360f)]
        [Tooltip("整体绕刀轴每秒转多少度，0 = 不转")]
        public float rotateSpeed = 0f;

        [Tooltip("手动指定光色。勾了下面的匹配武器颜色时只作兜底")]
        public Color rayColor = new Color(0.4f, 1.25f, 2.4f, 1f);

        [Tooltip("勾上：自动取武器材质的颜色（含贴图颜色），让光贴合武器")]
        public bool matchWeaponColor = true;

        [Range(0f, 2f)]
        [Tooltip("匹配后把颜色饱和度放大多少，0 = 灰白，1 = 原色，2 = 更艳")]
        public float colorSaturation = 1.2f;

        [Range(0f, 3f)]
        [Tooltip("亮度")]
        public float rayIntensity = 0.9f;

        [Header("7. 散射火花")]
        public bool sparks = false;

        [Range(0f, 100f)]
        public float sparkRate = 6f;

        public Color sparkColor = new Color(0.5f, 1.2f, 2.2f, 1f);

        [Header("8. 轮廓光（默认关，效果一般）")]
        public bool glowShell = false;

        [Range(1f, 1.15f)]
        public float glowScale = 1.05f;

        [Range(0f, 3f)]
        public float glowIntensity = 0.8f;

        [Header("9. 点光源（可选）")]
        public bool addLight = false;

        [Range(0f, 5f)]
        public float lightIntensity = 1f;

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<GlowRay> _rays = new List<GlowRay>();
        private readonly List<Material> _shellMats = new List<Material>();
        private readonly List<Material> _rayMats = new List<Material>();
        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();

        private Camera _cam;
        private Transform _burstRoot;
        private GameObject _sparksGo;
        private GameObject _lightGo;
        private Material _burstMat;
        private Material _sparkMat;
        private Texture2D _rayTex;
        private Texture2D _sparkTex;
        private Color _burstColor = Color.white;
        private Color _weaponColor = Color.white;

        private Transform Root
        {
            get { return weapon != null ? weapon : transform; }
        }

        private void Start()
        {
            Build();
        }

        private void OnDestroy()
        {
            SafeDestroy(_burstMat);
            SafeDestroy(_sparkMat);
            SafeDestroy(_rayTex);
            SafeDestroy(_sparkTex);
            for (int i = 0; i < _rayMats.Count; i++) SafeDestroy(_rayMats[i]);
            _rayMats.Clear();
            for (int i = 0; i < _shellMats.Count; i++) SafeDestroy(_shellMats[i]);
            _shellMats.Clear();
        }

        [ContextMenu("重建发光")]
        public void Build()
        {
            Clear();

            var root = Root;
            var rend = FindRenderer(root);
            if (rend == null)
            {
                Debug.LogWarning("[FX_WeaponSunburst] 没找到武器网格，发光没有生成");
                return;
            }

            Bounds b = rend.localBounds;
            Vector3 size = b.size;
            int axis = 0;
            if (size.y > size[axis]) axis = 1;
            if (size.z > size[axis]) axis = 2;

            Vector3 worldSize = Vector3.Scale(size, rend.transform.lossyScale);
            float bladeLength = worldSize[axis];

            _weaponColor = matchWeaponColor ? DetectWeaponColor(rend) : rayColor;

            Vector3 axisDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            Vector3 worldAxis = rend.transform.TransformDirection(axisDir).normalized;
            Vector3 centerWorld = rend.transform.TransformPoint(b.center);

            _burstRoot = new GameObject("_GlowRoot").transform;
            _burstRoot.SetParent(root, true);
            _burstRoot.position = centerWorld;
            _burstRoot.rotation = Quaternion.FromToRotation(Vector3.forward, worldAxis);
            _created.Add(_burstRoot.gameObject);

            if (shape == WeaponGlowShape.Star) BuildStar(root, bladeLength);
            else BuildBeam(root, bladeLength);

            if (sparks) BuildSparks(rend, centerWorld, bladeLength);
            if (glowShell) BuildGlowShell(rend);
            if (addLight) BuildLight(rend, bladeLength);
        }

        private void Update()
        {
            if (_burstRoot == null) return;

            float dt = Time.deltaTime;

            if (Mathf.Abs(rotateSpeed) > 0.01f)
                _burstRoot.Rotate(0f, rotateSpeed * dt, 0f, Space.Self);

            if (shape == WeaponGlowShape.Star)
            {
                UpdateStarRays(dt);
                return;
            }

            if (_burstMat == null) return;

            if (!pulse)
            {
                ResetPulse();
                return;
            }

            UpdateRootPulse();
        }

        private void BuildStar(Transform root, float bladeLength)
        {
            if (flameStyle)
            {
                _rayTex = BuildFlameAtlas(128, 128, 4, 2);
                _burstMat = BuildMaterial(_rayTex, fireTint, rayIntensity);
                _burstColor = Tint(fireTint, rayIntensity);
            }
            else
            {
                _rayTex = BuildRayTexture(256, 32);
                _burstMat = BuildMaterial(_rayTex, _weaponColor, rayIntensity);
                _burstColor = Tint(_weaponColor, rayIntensity);
            }

            float rootScale = Mathf.Max(0.0001f, Mathf.Abs(root.lossyScale.x));
            float inner = Mathf.Max(0.01f, bladeLength * centerRadius) / rootScale;
            float length = Mathf.Max(0.02f, bladeLength * rayLength) / rootScale;
            float width = Mathf.Max(0.004f, bladeLength * rayWidth) / rootScale;

            int count = Random.Range(Mathf.Max(4, raysMin), Mathf.Max(4, raysMax) + 1);
            var quadMesh = BuildRayQuadMesh();

            Debug.Log("[FX_WeaponSunburst] 形态=" + (flameStyle ? "火焰" : "光芒") + "，火苗/光条数量=" + count);

            for (int i = 0; i < count; i++)
            {
                Vector3 dir = ApplyVerticalSpread(Random.onUnitSphere);

                var rayGo = new GameObject("_Ray_" + i);
                rayGo.transform.SetParent(_burstRoot, false);
                rayGo.transform.localPosition = Vector3.zero;
                rayGo.transform.localRotation = Quaternion.FromToRotation(Vector3.right, dir);

                var quadGo = new GameObject("_RayQuad");
                quadGo.transform.SetParent(rayGo.transform, false);
                quadGo.transform.localPosition = new Vector3(inner, 0f, 0f);
                quadGo.transform.localRotation = Quaternion.identity;
                quadGo.transform.localScale = new Vector3(length, width, 1f);

                var mf = quadGo.AddComponent<MeshFilter>();
                mf.sharedMesh = quadMesh;

                var rayMat = new Material(_burstMat);
                rayMat.name = "MAT_FX_Ray_" + i;
                rayMat.SetColor("_Color", _burstColor);
                if (flameStyle)
                {
                    rayMat.mainTextureScale = new Vector2(0.25f, 0.5f);
                    if (rayMat.HasProperty("_ScrollX")) rayMat.SetFloat("_ScrollX", 0f);
                    if (rayMat.HasProperty("_ScrollY")) rayMat.SetFloat("_ScrollY", 0f);
                }
                _rayMats.Add(rayMat);

                var mr = quadGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = rayMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                _rays.Add(new GlowRay
                {
                    root = rayGo.transform,
                    quad = quadGo.transform,
                    material = rayMat,
                    baseDir = dir,
                    phase = Random.Range(0f, 1f),
                    pulseScale = 1f + Random.Range(-pulseVariance, pulseVariance),
                    lastT = 1f,
                    driftAngle = 0f,
                    driftSpeed = Random.Range(-1f, 1f) * driftSpeed,
                    lengthFactor = Random.Range(lengthRandomMin, lengthRandomMax),
                    frameTimer = Random.Range(0f, 10f),
                    frameSpeed = Random.Range(9f, 15f),
                    frameOffset = Random.Range(0, 8),
                    baseLength = length,
                    baseWidth = width
                });

                _created.Add(rayGo);
            }
        }

        private void BuildBeam(Transform root, float bladeLength)
        {
            float length = Mathf.Max(0.05f, bladeLength * beamLengthScale);
            float width = Mathf.Max(0.005f, bladeLength * beamWidthScale);

            _rayTex = BuildRayTexture(256, 32);
            _burstMat = BuildMaterial(_rayTex, _weaponColor, rayIntensity);
            _burstColor = Tint(_weaponColor, rayIntensity);

            float rootScale = Mathf.Max(0.0001f, Mathf.Abs(root.lossyScale.x));
            var arm = new GameObject("_BeamArm").transform;
            arm.SetParent(_burstRoot, false);
            arm.localPosition = Vector3.zero;
            arm.localRotation = Quaternion.identity;
            arm.localScale = Vector3.one;

            AddBeamQuad(arm, length / rootScale, width / rootScale, 0f);
            if (beamCrossQuads) AddBeamQuad(arm, length / rootScale, width / rootScale, 90f);

            if (beamBaseGlow > 0.01f && _burstMat != null)
            {
                float g = Mathf.Max(0.05f, bladeLength * beamBaseGlow) / rootScale;
                var glowMat = BuildMaterial(BuildGlowTexture(128), _weaponColor, rayIntensity * 0.9f);
                AddQuad(_burstRoot, "_BeamBase_A", Quaternion.identity, g, glowMat);
                AddQuad(_burstRoot, "_BeamBase_B", Quaternion.Euler(90f, 0f, 0f), g, glowMat);
            }
        }

        private void UpdateStarRays(float dt)
        {
            if (_cam == null) _cam = Camera.main;

            for (int i = 0; i < _rays.Count; i++)
            {
                var ray = _rays[i];
                if (ray.root == null || ray.quad == null) continue;

                ray.driftAngle += ray.driftSpeed * dt;

                float sway = flameStyle ? Mathf.Sin(Time.time * 2.2f + ray.phase * 20f) * 7f : 0f;
                Vector3 dir = Quaternion.AngleAxis(ray.driftAngle + sway, Vector3.forward) * ray.baseDir;
                ray.root.localRotation = Quaternion.FromToRotation(Vector3.right, dir);

                float s = 1f;
                float a = 1f;
                float lengthFactor = ray.lengthFactor;

                if (pulse)
                {
                    float d = Mathf.Max(0.3f, pulseDuration * ray.pulseScale);
                    float t = Mathf.Repeat(Time.time / d + ray.phase, 1f);

                    if (t < ray.lastT)
                        ray.lengthFactor = Random.Range(lengthRandomMin, lengthRandomMax);
                    ray.lastT = t;
                    lengthFactor = ray.lengthFactor;

                    float on = Mathf.Clamp01(1f - darkRatio);

                    if (t < darkRatio)
                    {
                        a = 0f;
                        s = pulseMinScale;
                    }
                    else
                    {
                        float u = Mathf.Clamp01((t - darkRatio) / Mathf.Max(0.0001f, on));
                        float ease = u * u * (3f - 2f * u);
                        s = Mathf.Lerp(pulseMinScale, pulseMaxScale, ease);
                        a = Mathf.Sin(u * Mathf.PI);
                    }
                }

                if (flameStyle)
                {
                    float n = Mathf.PerlinNoise(Time.time * 2.3f + ray.phase * 13f, ray.phase * 31f);
                    a *= 0.6f + 0.5f * n;
                    s *= 1f + 0.14f * (n - 0.5f);

                    if (ray.material != null)
                    {
                        ray.frameTimer += dt * ray.frameSpeed;
                        int frame = (ray.frameOffset + Mathf.FloorToInt(ray.frameTimer)) % 8;
                        ray.material.mainTextureOffset = new Vector2((frame % 4) * 0.25f, (frame / 4) * 0.5f);
                    }
                }

                ray.quad.localScale = new Vector3(ray.baseLength * s * lengthFactor, ray.baseWidth, 1f);

                if (ray.material != null)
                {
                    var c = _burstColor;
                    c.a = Mathf.Clamp01(a);
                    ray.material.SetColor("_Color", c);
                }

                if (_cam != null)
                {
                    Vector3 worldDir = ray.root.rotation * Vector3.right;
                    Vector3 start = ray.quad.position;
                    Vector3 toCam = _cam.transform.position - start;
                    Vector3 n = Vector3.ProjectOnPlane(toCam, worldDir);

                    if (n.sqrMagnitude < 0.0001f) n = Vector3.Cross(_cam.transform.up, worldDir);
                    if (n.sqrMagnitude < 0.0001f) n = Vector3.up;

                    n.Normalize();
                    Vector3 up = Vector3.Cross(n, worldDir);
                    if (up.sqrMagnitude < 0.0001f) up = Vector3.up;

                    ray.quad.rotation = Quaternion.LookRotation(n, up.normalized);
                }
            }
        }

        private Vector3 ApplyVerticalSpread(Vector3 dir)
        {
            dir.Normalize();

            if (verticalSpread >= 0.999f) return dir;

            var flat = new Vector3(dir.x, dir.y, 0f);
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.right;

            return Vector3.Slerp(flat.normalized, dir, verticalSpread).normalized;
        }

        private void UpdateRootPulse()
        {
            float d = Mathf.Max(0.3f, pulseDuration);
            float t = Mathf.Repeat(Time.time / d, 1f);
            float ease = t * t * (3f - 2f * t);

            _burstRoot.localScale = Vector3.one * Mathf.Lerp(pulseMinScale, pulseMaxScale, ease);

            var c = _burstColor;
            c.a = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI));
            if (_burstMat.HasProperty("_Color")) _burstMat.SetColor("_Color", c);
        }

        private void ResetPulse()
        {
            for (int i = 0; i < _rays.Count; i++)
            {
                if (_rays[i].quad != null)
                    _rays[i].quad.localScale = new Vector3(_rays[i].baseLength, _rays[i].baseWidth, 1f);
            }

            _burstRoot.localScale = Vector3.one;

            if (_burstMat.HasProperty("_Color"))
            {
                var c = _burstColor;
                c.a = 1f;
                _burstMat.SetColor("_Color", c);
            }
        }

        private void AddBeamQuad(Transform parent, float length, float width, float roll)
        {
            var go = new GameObject("_BeamQuad_" + roll);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(roll, 0f, 0f);
            go.transform.localScale = new Vector3(length, 1f, width);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildBeamMesh();

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _burstMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void AddQuad(Transform parent, string name, Quaternion localRot, float scale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = localRot;
            go.transform.localScale = new Vector3(scale, scale, scale);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildSquareQuadMesh();

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Mesh BuildRayQuadMesh()
        {
            var mesh = new Mesh();
            mesh.name = "FX_RayQuad";
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(0f, -0.5f, 0f),
                new Vector3(1f, -0.5f, 0f),
                new Vector3(1f, 0.5f, 0f),
                new Vector3(0f, 0.5f, 0f)
            });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildBeamMesh()
        {
            var mesh = new Mesh();
            mesh.name = "FX_BeamQuad";
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(0f, 0f, -0.5f),
                new Vector3(1f, 0f, -0.5f),
                new Vector3(1f, 0f, 0.5f),
                new Vector3(0f, 0f, 0.5f)
            });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildSquareQuadMesh()
        {
            var mesh = new Mesh();
            mesh.name = "FX_GlowQuad";
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private Texture2D BuildFlameAtlas(int frameW, int frameH, int cols, int rows)
        {
            int w = frameW * cols;
            int h = frameH * rows;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "FX_FlameAtlas";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color[w * h];
            int frames = cols * rows;

            for (int f = 0; f < frames; f++)
            {
                int fx = (f % cols) * frameW;
                int fy = (f / cols) * frameH;

                float seed = f * 5.37f;
                float frameBright = 0.5f + 0.5f * Mathf.PerlinNoise(seed * 0.7f, 3.1f);

                for (int y = 0; y < frameH; y++)
                {
                    float v = (y + 0.5f) / frameH;

                    for (int x = 0; x < frameW; x++)
                    {
                        float u = (x + 0.5f) / frameW;

                        float n1 = Mathf.PerlinNoise(u * 4f + seed, v * 3f + seed * 0.6f);
                        float n2 = Mathf.PerlinNoise(u * 9f - seed, v * 7f + 2.3f);

                        float center = 0.5f + (n1 - 0.5f) * 0.34f * Mathf.SmoothStep(0f, 0.8f, u);
                        float halfW = Mathf.Lerp(0.48f, 0.02f, Mathf.Pow(u, 0.5f)) * (0.72f + 0.55f * n2);

                        float d = Mathf.Abs(v - center);
                        float body = 1f - Mathf.Clamp01(d / Mathf.Max(0.001f, halfW));
                        float alpha = Mathf.Pow(body, 0.85f);
                        alpha *= 0.35f + 0.85f * n1;
                        alpha *= 1f - Mathf.SmoothStep(0.62f, 1f, u);
                        alpha *= frameBright;

                        float core = Mathf.Clamp01(1f - d / Mathf.Max(0.001f, halfW * 0.5f));

                        Color hot = Color.Lerp(new Color(1f, 0.97f, 0.82f), new Color(1f, 0.62f, 0.15f), u);
                        Color edge = Color.Lerp(new Color(1f, 0.48f, 0.08f), new Color(0.42f, 0.05f, 0.01f), u);

                        Color c = Color.Lerp(edge, hot, core);
                        c.a = Mathf.Clamp01(alpha);
                        pixels[(fy + y) * w + fx + x] = c;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private Texture2D BuildRayTexture(int sizeX, int sizeY)
        {
            var tex = new Texture2D(sizeX, sizeY, TextureFormat.RGBA32, false);
            tex.name = "FX_RayTex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[sizeX * sizeY];

            for (int y = 0; y < sizeY; y++)
            {
                float v = (y + 0.5f) / sizeY;
                float across = Mathf.Exp(-Mathf.Pow((v - 0.5f) * 2f, 2f) * 4.5f);

                for (int x = 0; x < sizeX; x++)
                {
                    float u = (x + 0.5f) / sizeX;
                    float along = Mathf.Pow(Mathf.Clamp01(1f - u), 1.2f);
                    float head = Mathf.Clamp01(u / 0.08f);
                    byte b = (byte)(Mathf.Clamp01(along * head * across) * 255f);
                    pixels[y * sizeX + x] = new Color32(255, 255, 255, b);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private Texture2D BuildGlowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "FX_GlowCore";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ny = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = r < 1f ? Mathf.Pow(1f - r, 2.4f) : 0f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private Material BuildMaterial(Texture2D tex, Color color, float intensity)
        {
            var shader = Shader.Find("RXJH/FX/Particle");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (shader == null) return null;

            var mat = new Material(shader);
            mat.name = "MAT_FX_Glow_Runtime";
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            var finalColor = new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", finalColor);
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1.4f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            if (mat.HasProperty("_ScrollX")) mat.SetFloat("_ScrollX", 0f);
            if (mat.HasProperty("_ScrollY")) mat.SetFloat("_ScrollY", 0f);
            mat.renderQueue = 3000;
            return mat;
        }

        private void BuildSparks(Renderer rend, Vector3 centerWorld, float bladeLength)
        {
            _sparkTex = BuildGlowTexture(128);
            _sparkMat = BuildMaterial(_sparkTex, sparkColor * _weaponColor, 2f);

            _sparksGo = new GameObject("_Sparks");
            _sparksGo.transform.SetParent(rend.transform, false);
            _sparksGo.transform.position = centerWorld;
            _created.Add(_sparksGo);

            var ps = _sparksGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = sparkColor;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.rateOverTime = sparkRate;

            var shapeModule = ps.shape;
            var srcMesh = rend.GetComponent<MeshFilter>();
            if (srcMesh != null && srcMesh.sharedMesh != null && rend is MeshRenderer)
            {
                shapeModule.shapeType = ParticleSystemShapeType.MeshRenderer;
                shapeModule.meshRenderer = rend as MeshRenderer;
                shapeModule.meshShapeType = ParticleSystemMeshShapeType.Vertex;
            }
            else
            {
                shapeModule.shapeType = ParticleSystemShapeType.Sphere;
                shapeModule.radius = bladeLength * 0.15f;
            }

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.1f)));

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = _sparkMat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;

            ps.Play();
        }

        private void BuildGlowShell(Renderer rend)
        {
            var mr = rend as MeshRenderer;
            var srcFilter = mr != null ? mr.GetComponent<MeshFilter>() : null;
            if (mr == null || srcFilter == null || srcFilter.sharedMesh == null) return;

            float[] layerOffsets = { 1f, 1.6f, 2.3f };
            float[] layerBrightness = { 1f, 0.55f, 0.3f };

            for (int l = 0; l < layerOffsets.Length; l++)
            {
                var mat = BuildMaterial(null, _weaponColor, glowIntensity * layerBrightness[l]);
                if (mat == null) return;

                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
                mat.renderQueue = 3100;
                _shellMats.Add(mat);

                var shell = new GameObject("_GlowShell_" + (l + 1));
                shell.transform.SetParent(mr.transform, false);
                shell.transform.localPosition = Vector3.zero;
                shell.transform.localRotation = Quaternion.identity;
                shell.transform.localScale = Vector3.one * (1f + (glowScale - 1f) * layerOffsets[l]);
                _created.Add(shell);

                var mf = shell.AddComponent<MeshFilter>();
                mf.sharedMesh = srcFilter.sharedMesh;

                var smr = shell.AddComponent<MeshRenderer>();
                smr.sharedMaterial = mat;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;
            }
        }

        private void BuildLight(Renderer rend, float bladeLength)
        {
            _lightGo = new GameObject("_GlowLight");
            _lightGo.transform.SetParent(rend.transform, false);
            _created.Add(_lightGo);

            var light = _lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = _weaponColor;
            light.intensity = lightIntensity;
            light.range = Mathf.Max(0.5f, bladeLength * 1.2f);
            light.shadows = LightShadows.None;
        }

        private static Renderer FindRenderer(Transform target)
        {
            var skin = target.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null) return skin;

            var mesh = target.GetComponentInChildren<MeshRenderer>();
            if (mesh != null) return mesh;

            return target.GetComponentInChildren<Renderer>();
        }

        private void Clear()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) SafeDestroy(_created[i]);
            }
            _created.Clear();
            _rays.Clear();

            _burstRoot = null;
            _sparksGo = null;
            _lightGo = null;

            for (int i = 0; i < _rayMats.Count; i++) SafeDestroy(_rayMats[i]);
            _rayMats.Clear();

            SafeDestroy(_burstMat); _burstMat = null;
            SafeDestroy(_sparkMat); _sparkMat = null;
            SafeDestroy(_rayTex); _rayTex = null;
            SafeDestroy(_sparkTex); _sparkTex = null;

            for (int i = 0; i < _shellMats.Count; i++) SafeDestroy(_shellMats[i]);
            _shellMats.Clear();
        }

        private Color DetectWeaponColor(Renderer rend)
        {
            var mats = rend.sharedMaterials;
            Color tint = Color.white;
            bool hasTint = false;
            Texture tex = null;

            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (mat == null) continue;

                if (!hasTint)
                {
                    if (mat.HasProperty("_Color")) { tint = mat.GetColor("_Color"); hasTint = true; }
                    else if (mat.HasProperty("_BaseColor")) { tint = mat.GetColor("_BaseColor"); hasTint = true; }
                }

                if (tex == null && mat.HasProperty("_MainTex")) tex = mat.GetTexture("_MainTex");
                if (tex == null && mat.HasProperty("_BaseMap")) tex = mat.GetTexture("_BaseMap");
            }

            Color result = tint * SampleTextureColor(tex);
            result.a = 1f;

            if (result.maxColorComponent < 0.02f) result = rayColor;

            float h, s, v;
            Color.RGBToHSV(result, out h, out s, out v);

            return Color.HSVToRGB(h, Mathf.Clamp01(s * colorSaturation), 1f);
        }

        private static Color SampleTextureColor(Texture tex)
        {
            if (tex == null) return Color.white;

            RenderTexture rt = null;
            Texture2D read = null;
            RenderTexture prev = RenderTexture.active;
            Color result = Color.white;

            try
            {
                rt = RenderTexture.GetTemporary(16, 16, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;

                read = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0f, 0f, 16f, 16f), 0, 0);
                read.Apply();

                var px = read.GetPixels32();
                float r = 0f, g = 0f, b = 0f, wsum = 0f;

                for (int i = 0; i < px.Length; i++)
                {
                    float a = px[i].a / 255f;
                    float lum = (px[i].r + px[i].g + px[i].b) / 765f;
                    float w = a * (0.1f + lum);

                    r += px[i].r * w;
                    g += px[i].g * w;
                    b += px[i].b * w;
                    wsum += w;
                }

                if (wsum > 0.0001f)
                    result = new Color(r / wsum / 255f, g / wsum / 255f, b / wsum / 255f, 1f);
            }
            catch
            {
                result = Color.white;
            }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (read != null) UnityEngine.Object.Destroy(read);
            }

            return result;
        }

        private static Color Tint(Color c, float intensity)
        {
            return new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
