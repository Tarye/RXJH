using System.Collections.Generic;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 武器"一束光"：从武器中间射出去的一条光，绕刀身轴慢慢转，像探照灯扫过。
    ///
    /// 不是一圈常亮的光环，也不是满屏星芒，就是一束。
    /// 光束由两片 90° 交叉的光片组成，所以转到侧面也不会变成一条线消失。
    ///
    /// 贴图运行时生成，不需要指定材质。用法：挂在武器上，Play。
    /// </summary>
    [DefaultExecutionOrder(210)]
    [DisallowMultipleComponent]
    public class FX_WeaponBeamSweep : MonoBehaviour
    {
        [Header("1. 武器")]
        [Tooltip("要加光束的武器。留空则取自身/子物体")]
        public Transform weapon;

        [Header("2. 光束")]
        [Range(0.3f, 3f)]
        [Tooltip("光束长度 = 刀身长度 × 这个值")]
        public float lengthScale = 1.2f;

        [Range(0.01f, 0.4f)]
        [Tooltip("光束宽度 = 刀身长度 × 这个值")]
        public float widthScale = 0.06f;

        [Range(-360f, 360f)]
        [Tooltip("每秒绕刀轴转多少度，负值反向。20~45 比较像在扫")]
        public float rotateSpeed = 35f;

        [Range(1, 4)]
        [Tooltip("几束光，1 就是一束，2 是对向两束")]
        public int beamCount = 1;

        [Tooltip("两片 90° 交叉，保证侧着看也是一条光而不是一条线")]
        public bool crossQuads = true;

        [Header("3. 外观")]
        [Tooltip("光束颜色，值可以超过 1")]
        public Color beamColor = new Color(0.4f, 1.3f, 2.5f, 1f);

        [Range(0f, 4f)]
        [Tooltip("亮度，交叉两片会叠加，别超过 1.5")]
        public float beamIntensity = 1f;

        [Range(0.1f, 3f)]
        [Tooltip("根部光晕的大小，0.1 = 几乎没有，1 = 很大一团")]
        public float baseGlow = 0.6f;

        [Header("4. 点光源（可选）")]
        public bool addLight = false;

        [Range(0f, 5f)]
        public float lightIntensity = 0.8f;

        private Transform _root;
        private readonly List<GameObject> _created = new List<GameObject>();
        private Material _beamMat;
        private Material _glowMat;
        private Texture2D _beamTex;
        private Texture2D _glowTex;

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
            SafeDestroy(_beamMat);
            SafeDestroy(_glowMat);
            SafeDestroy(_beamTex);
            SafeDestroy(_glowTex);
        }

        [ContextMenu("重建光束")]
        public void Build()
        {
            Clear();

            var root = Root;
            var rend = FindRenderer(root);
            if (rend == null)
            {
                Debug.LogWarning("[FX_WeaponBeamSweep] 没找到武器网格");
                return;
            }

            Bounds b = rend.localBounds;
            Vector3 size = b.size;
            int axis = 0;
            if (size.y > size[axis]) axis = 1;
            if (size.z > size[axis]) axis = 2;

            Vector3 worldSize = Vector3.Scale(size, rend.transform.lossyScale);
            float bladeLength = worldSize[axis];

            Vector3 axisDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            Vector3 worldAxis = rend.transform.TransformDirection(axisDir).normalized;
            Vector3 centerWorld = rend.transform.TransformPoint(b.center);

            float length = Mathf.Max(0.05f, bladeLength * lengthScale);
            float width = Mathf.Max(0.005f, bladeLength * widthScale);

            _beamTex = BuildBeamTexture(256, 32);
            _glowTex = BuildGlowTexture(128);
            _beamMat = BuildMaterial(_beamTex, beamColor, beamIntensity);
            _glowMat = BuildMaterial(_glowTex, beamColor, beamIntensity * 0.9f);

            _root = new GameObject("_BeamSweep").transform;
            _root.SetParent(root, true);
            _root.position = centerWorld;
            _root.rotation = Quaternion.FromToRotation(Vector3.forward, worldAxis);
            _created.Add(_root.gameObject);

            for (int i = 0; i < Mathf.Max(1, beamCount); i++)
            {
                var arm = new GameObject("_Beam_" + (i + 1)).transform;
                arm.SetParent(_root, false);
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 360f / Mathf.Max(1, beamCount));

                AddBeamQuad(arm, length, width, 0f);
                if (crossQuads) AddBeamQuad(arm, length, width, 90f);
            }

            if (baseGlow > 0.01f)
            {
                var glow = new GameObject("_BeamBase");
                glow.transform.SetParent(_root, false);
                glow.transform.localScale = Vector3.one * (bladeLength * baseGlow);

                var mf = glow.AddComponent<MeshFilter>();
                mf.sharedMesh = BuildQuadMesh();

                var mr = glow.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _glowMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                _created.Add(glow);
            }

            if (addLight) BuildLight(rend, bladeLength);
        }

        private void Update()
        {
            if (_root == null) return;
            _root.Rotate(0f, 0f, rotateSpeed * Time.deltaTime, Space.Self);
        }

        private void AddBeamQuad(Transform parent, float length, float width, float roll)
        {
            var go = new GameObject("_BeamQuad_" + roll);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(roll, 0f, 0f);
            go.transform.localScale = new Vector3(length, width, 1f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildBeamMesh();

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _beamMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Mesh BuildBeamMesh()
        {
            var mesh = new Mesh();
            mesh.name = "FX_BeamQuad";
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(0f, -0.5f, 0f),
                new Vector3(1f, -0.5f, 0f),
                new Vector3(1f, 0.5f, 0f),
                new Vector3(0f, 0.5f, 0f)
            });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh();
            mesh.name = "FX_BeamGlowQuad";
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            });
            mesh.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private Texture2D BuildBeamTexture(int sizeX, int sizeY)
        {
            var tex = new Texture2D(sizeX, sizeY, TextureFormat.RGBA32, false);
            tex.name = "FX_BeamTex";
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
                    float along = Mathf.Pow(Mathf.Clamp01(1f - u), 1.35f);
                    float head = Mathf.Clamp01(u / 0.06f);

                    float a = Mathf.Clamp01(along * head * across);
                    byte b = (byte)(a * 255f);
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
            tex.name = "FX_BeamGlow";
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
                    byte b = (byte)(Mathf.Clamp01(a) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, b);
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
            mat.name = "MAT_FX_Beam_Runtime";
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1f));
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

        private void BuildLight(Renderer rend, float bladeLength)
        {
            var go = new GameObject("_BeamLight");
            go.transform.SetParent(rend.transform, false);
            _created.Add(go);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = beamColor;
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
            _root = null;

            SafeDestroy(_beamMat); _beamMat = null;
            SafeDestroy(_glowMat); _glowMat = null;
            SafeDestroy(_beamTex); _beamTex = null;
            SafeDestroy(_glowTex); _glowTex = null;
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
