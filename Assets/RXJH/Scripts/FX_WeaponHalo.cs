using System.Collections.Generic;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 武器"常驻光环"：武器自发光 + 一圈绕着刀身慢慢转的光。
    ///
    /// 三层：
    ///   1) _Halo      环形光带，套在刀身在某个高度上，绕刀轴慢转
    ///   2) _GlowShell 复制一份武器网格、稍微放大、加法混合，做出自发光轮廓
    ///   3) _HaloLight 点光源，让武器周围的环境也亮一点
    ///
    /// 用法：挂在武器上（Weapon 留空），或挂在独立特效根节点上把 Weapon 拖成武器。
    /// 不做挥砍拖尾；挥砍拖尾用 FX_WeaponArc。
    /// </summary>
    [DefaultExecutionOrder(210)]
    [DisallowMultipleComponent]
    public class FX_WeaponHalo : MonoBehaviour
    {
        [Header("1. 武器")]
        [Tooltip("要加光环的武器。留空则取自身/子物体")]
        public Transform weapon;

        [Header("2. 一圈光")]
        [Tooltip("光环材质，建议 MAT_FX_Halo（RXJH/FX/Particle + 加法混合）")]
        public Material haloMaterial;

        [Range(0, 3)]
        [Tooltip("几圈光，2 = 一高一低两圈；0 = 只要武器自发光，不要光圈")]
        public int ringCount = 2;

        [Range(0.05f, 1f)]
        [Tooltip("光环半径 = 刀身长度 × 这个值")]
        public float radiusScale = 0.22f;

        [Range(0.005f, 0.5f)]
        [Tooltip("光环的粗细（米）")]
        public float thickness = 0.04f;

        [Range(0f, 1f)]
        [Tooltip("光环套在刀身的哪个位置：0 = 刀根，1 = 刀尖")]
        public float positionAlongBlade = 0.72f;

        [Range(0f, 180f)]
        [Tooltip("每秒转多少度，建议 10~25，转太快像电风扇")]
        public float rotateSpeed = 15f;

        [Tooltip("光环颜色（可以超过 1，值越大越亮）")]
        public Color haloColor = new Color(0.35f, 1.3f, 2.4f, 1f);

        [Header("3. 武器自发光")]
        [Tooltip("复制武器网格做一层发光壳，这是武器本身在发光的关键")]
        public bool glowShell = true;

        [Range(1f, 1.15f)]
        [Tooltip("发光壳比武器大多少，1.02~1.04 就有轮廓光了")]
        public float glowScale = 1.03f;

        [Range(0f, 3f)]
        [Tooltip("发光壳亮度")]
        public float glowIntensity = 0.9f;

        [Tooltip("发光壳颜色，一般跟光环同色")]
        public Color glowColor = new Color(0.6f, 1.2f, 2f, 1f);

        [Header("4. 点光源（可选）")]
        [Tooltip("在武器上加一个点光源，让周围地面/角色也带颜色")]
        public bool addLight = true;

        [Range(0f, 5f)]
        public float lightIntensity = 1.2f;

        [Range(0.1f, 8f)]
        public float lightRange = 2f;

        private readonly List<Transform> _rings = new List<Transform>();
        private Material _haloMat;
        private Material _shellMat;
        private Mesh _ringMesh;
        private GameObject _shell;
        private GameObject _lightGo;
        private float _scroll;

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
            SafeDestroy(_haloMat);
            SafeDestroy(_shellMat);
            SafeDestroy(_ringMesh);
        }

        [ContextMenu("重建光环")]
        public void Build()
        {
            Clear();

            var root = Root;
            var rend = FindRenderer(root);
            if (rend == null)
            {
                Debug.LogWarning("[FX_WeaponHalo] 没找到武器网格，光环没有生成。请把 Weapon 指定为武器物体");
                return;
            }

            Bounds b = rend.localBounds;
            Vector3 size = b.size;

            int axis = 0;
            if (size.y > size[axis]) axis = 1;
            if (size.z > size[axis]) axis = 2;

            Vector3 axisDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            float bladeLength = size[axis];
            float radius = Mathf.Max(0.05f, bladeLength * radiusScale);

            _ringMesh = BuildRingMesh(radius, thickness, 96);
            _haloMat = BuildHaloMaterial();

            for (int i = 0; i < ringCount; i++)
            {
                float pos = Mathf.Clamp01(positionAlongBlade - i * 0.22f);
                Vector3 localPoint = b.center + axisDir * (b.extents[axis] * (pos * 2f - 1f));
                Vector3 worldPoint = rend.transform.TransformPoint(localPoint);
                Vector3 worldAxis = rend.transform.TransformDirection(axisDir).normalized;

                var go = new GameObject("_Halo_" + (i + 1));
                go.transform.SetParent(root, true);
                go.transform.position = worldPoint;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.forward, worldAxis);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _ringMesh;

                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _haloMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                _rings.Add(go.transform);
            }

            if (glowShell) BuildGlowShell(rend);
            if (addLight) BuildLight(rend, radius);
        }

        private void Update()
        {
            if (_rings.Count == 0) return;

            float dt = Time.deltaTime;

            for (int i = 0; i < _rings.Count; i++)
            {
                float dir = (i % 2 == 0) ? 1f : -1f;
                _rings[i].Rotate(0f, 0f, rotateSpeed * dir * dt, Space.Self);
            }

            if (_haloMat != null && _haloMat.HasProperty("_ScrollX"))
            {
                _scroll += dt * 0.05f;
                _haloMat.SetFloat("_ScrollX", _scroll);
            }
        }

        private Mesh BuildRingMesh(float radius, float thickness, int segments)
        {
            int rows = 3;
            int count = (segments + 1) * rows;
            var verts = new Vector3[count];
            var colors = new Color[count];
            var uvs = new Vector2[count];
            float inner = Mathf.Max(0.01f, radius - thickness * 0.5f);
            float mid = radius;
            float outer = radius + thickness * 0.5f;
            float[] radii = { inner, mid, outer };
            float[] alphas = { 0f, 1f, 0f };

            for (int s = 0; s <= segments; s++)
            {
                float t = (float)s / segments;
                float a = t * Mathf.PI * 2f;
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);

                for (int r = 0; r < rows; r++)
                {
                    int idx = s * rows + r;
                    verts[idx] = new Vector3(cos * radii[r], sin * radii[r], 0f);
                    colors[idx] = new Color(1f, 1f, 1f, alphas[r]);
                    uvs[idx] = new Vector2(t, r / (rows - 1f));
                }
            }

            var tris = new List<int>();
            for (int s = 0; s < segments; s++)
            {
                for (int r = 0; r < rows - 1; r++)
                {
                    int a0 = s * rows + r;
                    int a1 = a0 + 1;
                    int b0 = (s + 1) * rows + r;
                    int b1 = b0 + 1;

                    tris.Add(a0); tris.Add(a1); tris.Add(b1);
                    tris.Add(a0); tris.Add(b1); tris.Add(b0);
                }
            }

            var mesh = new Mesh();
            mesh.name = "FX_WeaponHaloRing";
            mesh.SetVertices(new List<Vector3>(verts));
            mesh.SetColors(new List<Color>(colors));
            mesh.SetUVs(0, new List<Vector2>(uvs));
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private Material BuildHaloMaterial()
        {
            var mat = haloMaterial != null ? new Material(haloMaterial) : null;
            if (mat == null)
            {
                var shader = Shader.Find("RXJH/FX/Particle");
                if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");
                if (shader == null) return null;
                mat = new Material(shader);
            }

            if (mat.HasProperty("_Color")) mat.SetColor("_Color", haloColor);
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            mat.renderQueue = 3000;
            return mat;
        }

        private void BuildGlowShell(Renderer rend)
        {
            var mr = rend as MeshRenderer;
            var srcFilter = mr != null ? mr.GetComponent<MeshFilter>() : null;
            if (mr == null || srcFilter == null || srcFilter.sharedMesh == null)
            {
                Debug.LogWarning("[FX_WeaponHalo] 武器不是普通网格，跳过自发光壳（光环照样有）");
                return;
            }

            if (_haloMat == null) return;

            var shellMat = new Material(_haloMat);
            shellMat.name = "MAT_FX_WeaponGlowShell_Runtime";

            Texture tex = null;
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].HasProperty("_MainTex"))
                {
                    tex = mats[i].GetTexture("_MainTex");
                    break;
                }
            }

            if (tex != null && shellMat.HasProperty("_MainTex")) shellMat.SetTexture("_MainTex", tex);
            if (shellMat.HasProperty("_Color"))
                shellMat.SetColor("_Color", new Color(glowColor.r * glowIntensity, glowColor.g * glowIntensity, glowColor.b * glowIntensity, 1f));
            if (shellMat.HasProperty("_Intensity")) shellMat.SetFloat("_Intensity", 1f);
            if (shellMat.HasProperty("_SrcBlend")) shellMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (shellMat.HasProperty("_DstBlend")) shellMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (shellMat.HasProperty("_Cull")) shellMat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
            if (shellMat.HasProperty("_ScrollX")) shellMat.SetFloat("_ScrollX", 0f);
            if (shellMat.HasProperty("_ScrollY")) shellMat.SetFloat("_ScrollY", 0f);
            shellMat.renderQueue = 3100;
            _shellMat = shellMat;

            _shell = new GameObject("_GlowShell");
            _shell.transform.SetParent(mr.transform, false);
            _shell.transform.localPosition = Vector3.zero;
            _shell.transform.localRotation = Quaternion.identity;
            _shell.transform.localScale = Vector3.one * glowScale;

            var mf = _shell.AddComponent<MeshFilter>();
            mf.sharedMesh = srcFilter.sharedMesh;

            var smr = _shell.AddComponent<MeshRenderer>();
            smr.sharedMaterial = shellMat;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            smr.receiveShadows = false;
        }

        private void BuildLight(Renderer rend, float radius)
        {
            _lightGo = new GameObject("_HaloLight");
            _lightGo.transform.SetParent(rend.transform, false);
            _lightGo.transform.localPosition = Vector3.zero;

            var light = _lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = glowColor;
            light.intensity = lightIntensity;
            light.range = Mathf.Max(0.5f, radius * 6f);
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

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void Clear()
        {
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                if (_rings[i] == null) continue;
                if (Application.isPlaying) Destroy(_rings[i].gameObject);
                else DestroyImmediate(_rings[i].gameObject);
            }
            _rings.Clear();

            if (_shell != null)
            {
                if (Application.isPlaying) Destroy(_shell);
                else DestroyImmediate(_shell);
                _shell = null;
            }

            if (_lightGo != null)
            {
                if (Application.isPlaying) Destroy(_lightGo);
                else DestroyImmediate(_lightGo);
                _lightGo = null;
            }

            SafeDestroy(_haloMat); _haloMat = null;
            SafeDestroy(_shellMat); _shellMat = null;
            SafeDestroy(_ringMesh); _ringMesh = null;
        }
    }
}
