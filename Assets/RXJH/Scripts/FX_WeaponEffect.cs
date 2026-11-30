using System.Collections.Generic;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 把任意特效预制体挂到武器上，让它在武器全身闪烁。
    ///  1) 运行时实例化特效，挂到武器骨骼下跟随
    ///  2) 把所有粒子系统的 Shape 指向武器网格 → 粒子从整把刀表面发射
    ///  3) 用噪声控制发射率 + 材质透明度，做出忽明忽暗的闪烁
    ///
    /// 用法：挂在武器上（Weapon 留空），或者挂在独立物体上把 Weapon 指过去；
    ///       把特效预制体拖进 Effect Prefab，Play。
    /// </summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public class FX_WeaponEffect : MonoBehaviour
    {
        [Header("1. 目标武器")]
        [Tooltip("要挂特效的武器。留空则取自身")]
        public Transform weapon;

        [Header("2. 特效")]
        [Tooltip("要挂上去的特效预制体，比如 50+ Weapon Effects FX 里的 40.prefab")]
        public GameObject effectPrefab;

        [Tooltip("实例化后把特效移到武器包围盒中心")]
        public bool centerOnWeapon = true;

        [Header("3. 形状贴合")]
        [Tooltip("Box 形状自动撑满武器包围盒。40 号这种就是 Box，勾这个最贴合")]
        public bool fitBoxToWeapon = true;

        [Range(0.5f, 2f)]
        [Tooltip("包围盒倍数，1.05 = 稍微超出武器一点")]
        public float fitScale = 1.05f;

        [Range(0f, 1f)]
        [Tooltip("贴合范围起点：0 = 刀柄那端，1 = 刀尖那端")]
        public float fitStart = 0f;

        [Range(0f, 1f)]
        [Tooltip("贴合范围终点：0.5~1 就是只要上半部分")]
        public float fitEnd = 1f;

        [Tooltip("范围方向反了（结果跑到下半部分）时勾上")]
        public bool flipRange = false;

        [Tooltip("另一种全身覆盖方式：把 Shape 指向武器网格表面")]
        public bool bindShapeToMesh = false;

        [Header("3.5 覆盖参数")]
        [Range(0.1f, 10f)]
        [Tooltip("发射率倍率，觉得粒子太少就加大")]
        public float rateMultiplier = 1f;

        [Range(0.1f, 3f)]
        [Tooltip("粒子大小倍率")]
        public float sizeMultiplier = 1f;

        [Header("4. 全身闪烁")]
        public bool flicker = true;

        [Range(0.2f, 20f)]
        [Tooltip("闪烁频率，越大闪得越快")]
        public float flickerSpeed = 5f;

        [Range(0f, 1f)]
        public float flickerMin = 0.25f;

        [Range(0f, 3f)]
        public float flickerMax = 1f;

        [Range(0f, 3f)]
        [Tooltip("整体亮度倍率")]
        public float intensity = 1f;

        private readonly List<ParticleSystem> _systems = new List<ParticleSystem>();
        private readonly List<Material> _mats = new List<Material>();
        private readonly List<Color> _matColors = new List<Color>();
        private readonly List<Color> _matTints = new List<Color>();
        private GameObject _instance;

        private void Start()
        {
            var w = weapon != null ? weapon : transform;
            var rend = FindRenderer(w);

            if (rend == null)
            {
                Debug.LogWarning("[FX_WeaponEffect] 没找到武器网格");
                return;
            }

            var root = w;

            if (effectPrefab != null)
            {
                _instance = Instantiate(effectPrefab, w);
                _instance.name = effectPrefab.name + "_OnWeapon";

                if (centerOnWeapon) _instance.transform.position = rend.bounds.center;
                else _instance.transform.localPosition = Vector3.zero;

                _instance.transform.localRotation = Quaternion.identity;
                root = _instance.transform;
            }

            _systems.AddRange(root.GetComponentsInChildren<ParticleSystem>(true));

            if (fitBoxToWeapon) FitBoxes(rend, _systems);
            else if (bindShapeToMesh) BindShapes(rend, _systems);

            for (int i = 0; i < _systems.Count; i++)
            {
                var main = _systems[i].main;
                main.startSizeMultiplier = sizeMultiplier;

                var renderer = _systems[i].GetComponent<ParticleSystemRenderer>();
                if (renderer != null)
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            CollectMaterials(root);

            Debug.Log("[FX_WeaponEffect] 特效已挂到 " + w.name + "，粒子系统 " + _systems.Count + " 个");
        }

        private void Update()
        {
            if (!flicker) return;
            if (_systems.Count == 0 && _mats.Count == 0) return;

            float n = Mathf.PerlinNoise(Time.time * flickerSpeed * 0.37f, 0.37f);
            float k = Mathf.Lerp(flickerMin, flickerMax, n);

            for (int i = 0; i < _systems.Count; i++)
            {
                var ps = _systems[i];
                if (ps == null) continue;

                var emission = ps.emission;
                emission.rateOverTimeMultiplier = Mathf.Max(0f, k * rateMultiplier);
            }

            for (int i = 0; i < _mats.Count; i++)
            {
                var mat = _mats[i];
                if (mat == null) continue;

                if (mat.HasProperty("_Color"))
                {
                    Color c = _matColors[i];
                    float a = c.a * k;
                    mat.SetColor("_Color", new Color(c.r * intensity, c.g * intensity, c.b * intensity, Mathf.Clamp01(a)));
                }

                if (mat.HasProperty("_TintColor"))
                {
                    Color t = _matTints[i];
                    mat.SetColor("_TintColor", new Color(t.r * intensity, t.g * intensity, t.b * intensity, Mathf.Clamp01(t.a * k)));
                }
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _mats.Count; i++)
            {
                if (_mats[i] != null) Destroy(_mats[i]);
            }
            _mats.Clear();
        }

        private void FitBoxes(Renderer rend, List<ParticleSystem> systems)
        {
            Bounds b = rend.bounds;
            Vector3 worldSize = b.size;
            if (worldSize.sqrMagnitude < 0.000001f) return;

            int axis = 0;
            if (worldSize.y > worldSize[axis]) axis = 1;
            if (worldSize.z > worldSize[axis]) axis = 2;

            float t0 = Mathf.Clamp01(Mathf.Min(fitStart, fitEnd));
            float t1 = Mathf.Clamp01(Mathf.Max(fitStart, fitEnd));

            if (flipRange)
            {
                float n0 = 1f - t1;
                float n1 = 1f - t0;
                t0 = n0;
                t1 = n1;
            }

            float span = Mathf.Max(0.02f, t1 - t0);
            float mid = (t0 + t1) * 0.5f;
            bool rangeActive = t0 > 0.001f || t1 < 0.999f;

            Vector3 axisDir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            Vector3 worldAxis = rend.transform.TransformDirection(axisDir).normalized;

            Vector3 worldCenter = b.center + axisDir * (b.extents[axis] * (mid * 2f - 1f));
            Vector3 worldCenterPoint = rend.transform.TransformPoint(worldCenter);

            for (int i = 0; i < systems.Count; i++)
            {
                var ps = systems[i];
                var shape = ps.shape;

                bool isBox = shape.shapeType == ParticleSystemShapeType.Box ||
                             shape.shapeType == ParticleSystemShapeType.BoxShell ||
                             shape.shapeType == ParticleSystemShapeType.BoxEdge;

                if (!isBox)
                {
                    if (!rangeActive) continue;
                    shape.shapeType = ParticleSystemShapeType.Box;
                }

                Transform t = ps.transform;
                Vector3 axisLocal = t.InverseTransformDirection(worldAxis).normalized;
                Vector3 sizeLocal = t.InverseTransformVector(worldSize);
                sizeLocal = new Vector3(Mathf.Abs(sizeLocal.x), Mathf.Abs(sizeLocal.y), Mathf.Abs(sizeLocal.z));

                float len = sizeLocal[axis];
                float w1 = sizeLocal[(axis + 1) % 3];
                float w2 = sizeLocal[(axis + 2) % 3];

                shape.enabled = true;
                shape.position = t.InverseTransformPoint(worldCenterPoint);
                shape.rotation = Quaternion.FromToRotation(Vector3.forward, axisLocal).eulerAngles;
                shape.scale = new Vector3(w1 * fitScale, w2 * fitScale, len * span * fitScale);
            }
        }

        private static void BindShapes(Renderer rend, List<ParticleSystem> systems)
        {
            var mr = rend as MeshRenderer;
            var sr = rend as SkinnedMeshRenderer;

            if (mr == null) mr = rend.GetComponent<MeshRenderer>();

            for (int i = 0; i < systems.Count; i++)
            {
                var shape = systems[i].shape;
                shape.enabled = true;

                if (mr != null)
                {
                    shape.shapeType = ParticleSystemShapeType.MeshRenderer;
                    shape.meshRenderer = mr;
                }
                else if (sr != null)
                {
                    shape.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
                    shape.skinnedMeshRenderer = sr;
                }
            }
        }

        private void CollectMaterials(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].materials;

                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null) continue;

                    _mats.Add(mat);
                    _matColors.Add(mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                    _matTints.Add(mat.HasProperty("_TintColor") ? mat.GetColor("_TintColor") : Color.white);
                }
            }
        }

        private static Renderer FindRenderer(Transform target)
        {
            var skin = target.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null) return skin;

            var mesh = target.GetComponentInChildren<MeshRenderer>();
            if (mesh != null) return mesh;

            return target.GetComponentInChildren<Renderer>();
        }
    }
}
