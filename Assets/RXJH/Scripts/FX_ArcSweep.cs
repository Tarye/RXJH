using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 弧线环扫动：直接旋转 Quad 的局部 Z 轴。
    /// 支持两种节奏：Smooth（缓慢摆动）和 Bounce（Q 弹回冲）。
    /// </summary>
    public class FX_ArcSweep : MonoBehaviour
    {
        public enum EaseMode
        {
            Smooth,   // 缓入缓出，像钟摆
            Bounce    // 冲过头再弹回
        }

        [Tooltip("目标渲染器（只用于设置弧长），留空自动获取")]
        public Renderer target;

        [Header("弧段")]
        [Range(0.01f, 1f)]
        [Tooltip("弧长 0~1：0.25 = 90 度，0.33 = 120 度，0.5 = 180 度")]
        public float arcLength = 0.33f;

        [Header("粗细")]
        [Range(0.005f, 0.5f)]
        [Tooltip("环带半宽（UV 单位）。0.5 = 实心扇形；0.05 = 细线；0.15 = 中等")]
        public float thickness = 0.5f;

        [Range(0f, 0.5f)]
        [Tooltip("环带中心半径（UV 单位）。细线时一般是 0.35~0.45")]
        public float radius = 0.35f;

        [Range(0.001f, 0.2f)]
        [Tooltip("环带内外边缘的柔化宽度")]
        public float radialSoftness = 0.02f;

        [Header("扫动")]
        [Tooltip("总扫角（度）")]
        public float sweepAngle = 60f;

        [Tooltip("扫动中心角度（度）")]
        public float centerAngle = 0f;

        [Tooltip("单程耗时（秒），越大越慢")]
        public float moveTime = 1.4f;

        [Tooltip("端点停顿（秒）")]
        public float holdTime = 0.6f;

        [Tooltip("节奏模式：Smooth = 缓慢摆动，Bounce = Q 弹")]
        public EaseMode easing = EaseMode.Smooth;

        [Tooltip("仅 Bounce 模式有效：过冲强度")]
        [Range(0f, 1f)]
        public float overshoot = 0.2f;

        [Tooltip("每秒打印一次当前角度（调试用）")]
        public bool debugLog = false;

        private Quaternion _baseRotation;
        private float _elapsed;
        private bool _goingForward = true;

        private void Start()
        {
            _baseRotation = transform.localRotation;

            if (target == null) target = GetComponent<Renderer>();
            if (target != null)
            {
                var mat = target.material;
                if (mat != null && mat.HasProperty("_ArcLength"))
                    mat.SetFloat("_ArcLength", Mathf.Clamp(arcLength, 0.01f, 1f));

                if (mat != null && mat.HasProperty("_Thickness"))
                    mat.SetFloat("_Thickness", Mathf.Clamp(thickness, 0.001f, 0.5f));

                if (mat != null && mat.HasProperty("_Radius"))
                    mat.SetFloat("_Radius", Mathf.Clamp(radius, 0f, 0.5f));

                if (mat != null && mat.HasProperty("_RadialSoftness"))
                    mat.SetFloat("_RadialSoftness", Mathf.Clamp(radialSoftness, 0.001f, 0.2f));
                else
                    Debug.LogWarning("[ArcSweep] 材质没有 _ArcLength，确认 Shader 是 RXJH/FX/ArcRing");
            }

            ApplyAngle(_goingForward ? 0f : 1f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;

            if (_elapsed < moveTime)
            {
                float p = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, moveTime));
                float k = easing == EaseMode.Smooth ? EaseInOut(p) : EaseOutBack(p, overshoot);
                ApplyAngle(_goingForward ? k : 1f - k);
            }
            else if (_elapsed < moveTime + holdTime)
            {
                ApplyAngle(_goingForward ? 1f : 0f);
            }
            else
            {
                _elapsed = 0f;
                _goingForward = !_goingForward;
            }

            if (debugLog && Time.frameCount % 60 == 0)
                Debug.Log("[ArcSweep] 角度 = " + CurrentAngle().ToString("F1"));
        }

        private float CurrentAngle()
        {
            float t = _elapsed < moveTime
                ? Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, moveTime))
                : 1f;
            if (!_goingForward) t = 1f - t;
            return centerAngle + Mathf.Lerp(-sweepAngle * 0.5f, sweepAngle * 0.5f, t);
        }

        private void ApplyAngle(float t)
        {
            float angle = centerAngle + Mathf.Lerp(-sweepAngle * 0.5f, sweepAngle * 0.5f, t);
            transform.localRotation = _baseRotation * Quaternion.AngleAxis(angle, Vector3.forward);
        }

        // 缓入缓出（三次曲线）：起步慢、中间快、结尾慢
        private static float EaseInOut(float p)
        {
            return p < 0.5f
                ? 4f * p * p * p
                : 1f - Mathf.Pow(-2f * p + 2f, 3f) * 0.5f;
        }

        private static float EaseOutBack(float p, float strength)
        {
            float c1 = 1.70158f * Mathf.Lerp(0f, 1.6f, strength);
            float c3 = c1 + 1f;
            float x = p - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }
    }
}
