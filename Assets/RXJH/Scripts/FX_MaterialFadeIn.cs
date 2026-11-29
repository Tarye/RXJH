using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 冰面"冻结 → 融化一点 → 再冻结"的循环。
    ///
    /// 两个关键设计：
    /// 1) Min Freeze：输出永远不会低于这个值，所以不会"突然消失"
    /// 2) 曲线首尾值相同：循环时不会跳变
    ///
    /// 用法：挂在 MeshEffect 上（和 WFX_MeshMaterialEffect 同一个物体），Play 即可。
    /// </summary>
    [DefaultExecutionOrder(300)]
    public class FX_MaterialFadeIn : MonoBehaviour
    {
        [Tooltip("要控制的渲染器（通常是武器）。留空会自动查找")]
        public Renderer target;

        [Tooltip("材质名包含这个关键字就认为是特效材质")]
        public string materialNameFilter = "IceSphere";

        [Header("冰的厚度 _Height")]
        public string floatProperty = "_Height";
        public float heightMin = 0f;
        public float heightMax = 0.15f;

        [Header("透明度 _Color.a")]
        public string colorProperty = "_Color";
        public float alphaMin = 0.5f;
        public float alphaMax = 1f;

        [Header("冻结程度")]
        [Tooltip("最低保留多少冻结效果，0 = 会完全消失，0.5 = 始终保留一半")]
        [Range(0f, 0.95f)]
        public float minFreeze = 0.55f;

        [Tooltip("X=时间进度 0~1，Y=冻结程度 0~1（首尾同值可无缝循环）")]
        public AnimationCurve freezeCurve = DefaultCurve();

        [Tooltip("一轮多少秒，越大越慢")]
        public float duration = 12f;
        public bool loop = true;
        public bool playOnEnable = true;

        private Material _mat;
        private float _time;
        private int _floatId;
        private int _colorId;

        private static AnimationCurve DefaultCurve()
        {
            var c = new AnimationCurve();
            c.AddKey(new Keyframe(0f, 0f));      // 起点：由 minFreeze 决定实际值
            c.AddKey(new Keyframe(0.28f, 1f));   // 冻满
            c.AddKey(new Keyframe(0.50f, 0.10f));// 融化（不会低于 minFreeze）
            c.AddKey(new Keyframe(0.78f, 1f));   // 再冻满
            c.AddKey(new Keyframe(1f, 0f));      // 回到起点，无缝循环
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        private void Start()
        {
            _floatId = Shader.PropertyToID(floatProperty);
            _colorId = Shader.PropertyToID(colorProperty);
            BindMaterial();
            Apply(0f);
        }

        [ContextMenu("重新查找材质")]
        public void BindMaterial()
        {
            _mat = null;

            if (target == null) target = FindTargetRenderer();
            if (target == null)
            {
                Debug.LogWarning("[FX] 没找到武器渲染器，请手动指定 Target");
                return;
            }

            var mats = target.materials;   // 实例，安全
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (mats[i].name.IndexOf(materialNameFilter, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _mat = mats[i];
                    break;
                }
            }

            if (_mat == null && mats.Length > 0) _mat = mats[mats.Length - 1];
            if (_mat == null) Debug.LogWarning("[FX] 渲染器上没有可用材质");
        }

        private Renderer FindTargetRenderer()
        {
            var r = GetComponentInChildren<Renderer>();
            if (r != null) return r;

            var p = transform.parent;
            while (p != null)
            {
                r = p.GetComponentInChildren<Renderer>();
                if (r != null) return r;
                p = p.parent;
            }
            return null;
        }

        private void OnEnable()
        {
            if (playOnEnable) _time = 0f;
        }

        private void Update()
        {
            if (_mat == null) return;

            _time += Time.deltaTime / Mathf.Max(0.01f, duration);
            float p = Mathf.Clamp01(_time);
            Apply(freezeCurve.Evaluate(p));

            if (p >= 1f)
            {
                if (loop) _time = 0f;
                else enabled = false;
            }
        }

        private void Apply(float curveValue)
        {
            if (_mat == null) return;

            // 关键：把 0~1 的曲线值映射到 [minFreeze, 1]，保证永远不会低于最低冻结
            float k = Mathf.Lerp(minFreeze, 1f, Mathf.Clamp01(curveValue));

            if (_mat.HasProperty(_floatId))
                _mat.SetFloat(_floatId, Mathf.Lerp(heightMin, heightMax, k));

            if (_mat.HasProperty(_colorId))
            {
                Color c = _mat.GetColor(_colorId);
                c.a = Mathf.Lerp(alphaMin, alphaMax, k);
                _mat.SetColor(_colorId, c);
            }
        }
    }
}
