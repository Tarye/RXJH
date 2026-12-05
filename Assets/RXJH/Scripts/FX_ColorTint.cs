using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 运行时统一改特效颜色：只修改材质实例，不会改动项目里的材质资源。
    /// 支持 HDR 颜色（Inspector 里可以超过 255）和色相循环。
    ///
    /// 用法：挂在特效根节点上，勾 Include Children，调 Tint 即可。
    /// </summary>
    public class FX_ColorTint : MonoBehaviour
    {
        [Header("颜色")]
        [Tooltip("目标颜色，HDR 可以调很亮（例如 2, 1.4, 1.9）")]
        public Color tint = new Color(0.2f, 1.4f, 1.9f, 1f);

        [Tooltip("整体亮度倍率")]
        [Range(0f, 4f)]
        public float brightness = 1f;

        [Header("范围")]
        [Tooltip("勾上则同时作用于所有子物体的渲染器")]
        public bool includeChildren = true;

        [Header("动态")]
        [Tooltip("勾上则颜色随时间循环变化")]
        public bool hueShift = false;

        [Tooltip("色相循环速度（每秒转多少圈）")]
        public float hueSpeed = 0.08f;

        private Renderer[] _renderers;
        private Material[] _materials;
        private Color _applied;

        private void Start()
        {
            Collect();
            Apply(tint);
        }

        private void Update()
        {
            // Play 中手动改颜色时立即生效
            if (tint != _applied && !hueShift)
            {
                Apply(tint);
                return;
            }

            if (!hueShift) return;

            Color.RGBToHSV(tint, out float h, out float s, out float v);
            h = Mathf.Repeat(h + Time.deltaTime * hueSpeed, 1f);
            Color c = Color.HSVToRGB(h, s, v);
            c.a = tint.a;
            Apply(c);
        }

        private void Collect()
        {
            _renderers = includeChildren
                ? GetComponentsInChildren<Renderer>(true)
                : GetComponents<Renderer>();

            var list = new System.Collections.Generic.List<Material>();
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                // .materials 返回实例，不会污染共享材质
                var mats = r.materials;
                if (mats != null) list.AddRange(mats);
            }
            _materials = list.ToArray();
        }

        /// <summary>外部调用：立即设置颜色</summary>
        public void SetColor(Color c)
        {
            tint = c;
            if (_materials == null || _materials.Length == 0) Collect();
            Apply(c);
        }

        private void Apply(Color c)
        {
            if (_materials == null) return;

            _applied = c;
            Color finalColor = new Color(c.r * brightness, c.g * brightness, c.b * brightness, c.a);

            foreach (var m in _materials)
            {
                if (m == null) continue;
                if (m.HasProperty("_Color")) m.SetColor("_Color", finalColor);
                else if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", finalColor);
            }
        }

        [ContextMenu("重新收集渲染器")]
        public void Recollect()
        {
            Collect();
            Apply(tint);
        }
    }
}
