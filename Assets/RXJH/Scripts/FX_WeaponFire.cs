using System.Collections.Generic;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 武器火焰：真正的粒子发射。
    /// 火焰从武器表面持续喷出来，往上飘、抖动、由亮黄变橙再变暗红消失。
    /// 可选再加一层烟雾（alpha 混合、更慢更大）做出"smoke"那种持续冒出的感觉。
    ///
    /// 贴图运行时生成，不需要任何外部图片或材质。挂在武器上，Play 即可。
    /// </summary>
    [DefaultExecutionOrder(210)]
    [DisallowMultipleComponent]
    public class FX_WeaponFire : MonoBehaviour
    {
        [Header("1. 武器 / 位置")]
        [Tooltip("要着火的武器。留空则取自身/子物体")]
        public Transform weapon;

        [Tooltip("火焰喷出的锚点。指定后火焰从这一点喷，不再沿整把刀。可以挂一个空物体当 socket")]
        public Transform anchor;

        [Tooltip("anchor 为空时：火焰沿刀身的位置，0 = 刀根，1 = 刀尖")]
        [Range(0f, 1f)]
        public float bladePosition = 0.5f;

        [Tooltip("额外偏移（武器本地空间，单位米）")]
        public Vector3 offset = Vector3.zero;

        [Tooltip("勾上：只在一个点喷火（用上面的位置参数），而不是沿整把刀")]
        public bool pointMode = false;

        [Range(0.01f, 1f)]
        [Tooltip("单点喷火时，喷口半径")]
        public float pointRadius = 0.12f;

        [Header("2. 火势")]
        [Range(0f, 600f)]
        [Tooltip("每秒喷出多少颗火焰粒子")]
        public float rate = 70f;

        [Range(0.05f, 4f)]
        public float lifetimeMin = 0.35f;

        [Range(0.05f, 4f)]
        public float lifetimeMax = 0.85f;

        [Range(0f, 5f)]
        [Tooltip("粒子初速度范围")]
        public float speedMin = 0.15f;

        [Range(0f, 5f)]
        public float speedMax = 0.7f;

        [Range(0.005f, 1f)]
        public float sizeMin = 0.04f;

        [Range(0.005f, 2f)]
        public float sizeMax = 0.14f;

        [Range(-3f, 3f)]
        [Tooltip("整体向上飘的速度")]
        public float upward = 0.55f;

        [Range(0f, 3f)]
        [Tooltip("乱流强度，越大火越抖")]
        public float turbulence = 0.7f;

        [Header("3. 颜色")]
        public Color hotColor = new Color(1f, 0.95f, 0.72f);
        public Color midColor = new Color(1f, 0.45f, 0.08f);
        public Color coolColor = new Color(0.45f, 0.05f, 0.01f);

        [Tooltip("整体色调，白色 = 正常橙火，青蓝 = 鬼火")]
        public Color fireTint = Color.white;

        [Range(0f, 4f)]
        public float intensity = 1.2f;

        [Header("4. 烟雾（可选）")]
        [Tooltip("勾上会多一层慢速上升的烟，做出持续冒烟的观感")]
        public bool addSmoke = false;

        [Range(0f, 300f)]
        public float smokeRate = 22f;

        public Color smokeColor = new Color(0.22f, 0.2f, 0.18f, 0.5f);

        [Range(0.2f, 5f)]
        public float smokeSize = 0.9f;

        [Header("5. 点光源（可选）")]
        public bool addLight = false;

        [Range(0f, 6f)]
        public float lightIntensity = 1.5f;

        private readonly List<Material> _mats = new List<Material>();
        private readonly List<Texture2D> _texs = new List<Texture2D>();
        private readonly List<GameObject> _gos = new List<GameObject>();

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
            for (int i = 0; i < _mats.Count; i++) SafeDestroy(_mats[i]);
            for (int i = 0; i < _texs.Count; i++) SafeDestroy(_texs[i]);
            _mats.Clear();
            _texs.Clear();
        }

        [ContextMenu("重建火焰")]
        public void Build()
        {
            Clear();

            var root = Root;
            var rend = FindRenderer(root);
            if (rend == null)
            {
                Debug.LogWarning("[FX_WeaponFire] 没找到武器网格，火焰没有生成");
                return;
            }

            Vector3 centerWorld = ResolveCenter(rend);

            var flameTex = BuildFlameParticleTexture(128);
            _texs.Add(flameTex);

            var flameMat = BuildMaterial(flameTex, fireTint, intensity, false);
            _mats.Add(flameMat);

            var fire = CreateFire(root, rend, flameMat, centerWorld);
            _gos.Add(fire);

            if (addSmoke)
            {
                var smokeTex = BuildSmokeParticleTexture(128);
                _texs.Add(smokeTex);

                var smokeMat = BuildMaterial(smokeTex, Color.white, 1f, true);
                _mats.Add(smokeMat);

                var smoke = CreateSmoke(root, rend, smokeMat, centerWorld);
                _gos.Add(smoke);
            }

            if (addLight)
            {
                var lightGo = new GameObject("_FireLight");
                lightGo.transform.SetParent(rend.transform, false);
                _gos.Add(lightGo);

                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = fireTint * midColor;
                light.intensity = lightIntensity;
                light.range = 3f;
                light.shadows = LightShadows.None;
            }

            Debug.Log("[FX_WeaponFire] 火焰已生成，速率=" + rate + "/秒" + (addSmoke ? "，带烟雾" : ""));
        }

        private GameObject CreateFire(Transform root, Renderer rend, Material mat, Vector3 centerWorld)
        {
            var go = new GameObject("_Fire");
            go.transform.SetParent(root, true);
            go.transform.position = centerWorld;

            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Color.white;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.02f;
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            ApplyShape(ps.shape, rend);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            velocity.y = new ParticleSystem.MinMaxCurve(upward * 0.6f, upward * 1.4f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

            var noise = ps.noise;
            noise.enabled = turbulence > 0.01f;
            noise.strength = turbulence;
            noise.frequency = 0.8f;
            noise.scrollSpeed = 0.6f;
            noise.damping = true;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(hotColor, 0f),
                    new GradientColorKey(midColor, 0.45f),
                    new GradientColorKey(coolColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.12f),
                    new GradientAlphaKey(0.9f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(0.25f, 1f),
                new Keyframe(1f, 0.15f));
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;

            ps.Play();
            return go;
        }

        private GameObject CreateSmoke(Transform root, Renderer rend, Material mat, Vector3 centerWorld)
        {
            var go = new GameObject("_FireSmoke");
            go.transform.SetParent(root, true);
            go.transform.position = centerWorld;

            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(smokeSize * 0.6f, smokeSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = smokeColor;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;

            var emission = ps.emission;
            emission.rateOverTime = smokeRate;

            ApplyShape(ps.shape, rend);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.4f;
            noise.scrollSpeed = 0.3f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(smokeColor, 0f), new GradientColorKey(smokeColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.6f)));

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = mat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;

            ps.Play();
            return go;
        }

        private void ApplyShape(ParticleSystem.ShapeModule shape, Renderer rend)
        {
            if (pointMode || anchor != null)
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = Mathf.Max(0.01f, pointRadius);
                return;
            }

            var mr = rend as MeshRenderer;
            if (mr != null)
            {
                shape.shapeType = ParticleSystemShapeType.MeshRenderer;
                shape.meshRenderer = mr;
                shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
                shape.normalOffset = 0.02f;
            }
            else
            {
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.2f;
            }
        }

        private Material BuildMaterial(Texture2D tex, Color tint, float intensityValue, bool alphaBlend)
        {
            var shader = Shader.Find("RXJH/FX/Particle");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null) return null;

            var mat = new Material(shader);
            mat.name = "MAT_FX_WeaponFire_Runtime";
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", new Color(tint.r * intensityValue, tint.g * intensityValue, tint.b * intensityValue, 1f));
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1.5f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetFloat("_SrcBlend", (float)(alphaBlend ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
            if (mat.HasProperty("_DstBlend"))
                mat.SetFloat("_DstBlend", (float)(alphaBlend ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            if (mat.HasProperty("_ScrollX")) mat.SetFloat("_ScrollX", 0f);
            if (mat.HasProperty("_ScrollY")) mat.SetFloat("_ScrollY", 0f);
            mat.renderQueue = alphaBlend ? 3001 : 3000;
            return mat;
        }

        private static Texture2D BuildFlameParticleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "FX_FireParticle";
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
                    float n = Mathf.PerlinNoise(nx * 3f + 10f, ny * 3f + 10f);

                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f);
                    a *= 0.6f + 0.8f * n;

                    byte b = (byte)(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, b);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSmokeParticleTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "FX_SmokeParticle";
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
                    float n = Mathf.PerlinNoise(nx * 2.2f + 5f, ny * 2.2f + 5f);
                    float n2 = Mathf.PerlinNoise(nx * 5f + 1f, ny * 5f + 9f);

                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f);
                    a *= 0.45f + 0.9f * n * (0.6f + 0.6f * n2);

                    byte b = (byte)(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, b);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private Vector3 ResolveCenter(Renderer rend)
        {
            if (anchor != null) return anchor.position + Root.TransformVector(offset);

            Bounds b = rend.localBounds;
            Vector3 size = b.size;

            int axis = 0;
            if (size.y > size[axis]) axis = 1;
            if (size.z > size[axis]) axis = 2;

            Vector3 axisDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            Vector3 local = b.center + axisDir * (b.extents[axis] * (bladePosition * 2f - 1f));
            Vector3 world = rend.transform.TransformPoint(local);

            return world + Root.TransformVector(offset);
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
            for (int i = 0; i < _gos.Count; i++)
            {
                if (_gos[i] != null) SafeDestroy(_gos[i]);
            }
            _gos.Clear();

            for (int i = 0; i < _mats.Count; i++) SafeDestroy(_mats[i]);
            for (int i = 0; i < _texs.Count; i++) SafeDestroy(_texs[i]);
            _mats.Clear();
            _texs.Clear();
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
