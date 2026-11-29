using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 让光圈"慢慢呼吸"。
    /// 你的 FX_GlowRing 闪得快，是因为 Size over Lifetime 曲线里有 5 个波峰，而粒子寿命只有 1 秒
    /// —— 等于每秒闪 5 次。这个组件会把曲线换成"一个平滑波峰"，并把寿命拉长到呼吸周期，
    /// 再叠加一层整体的亮度呼吸，看起来就是自然的胀缩。
    ///
    /// 挂在 FX_GlowRing 根节点上，Play 即可。
    /// </summary>
    [DisallowMultipleComponent]
    public class FX_Breath : MonoBehaviour
    {
        [Tooltip("要呼吸的粒子系统。留空则取自身/子物体")]
        public ParticleSystem target;

        [Header("节奏")]
        [Range(0.5f, 12f)]
        [Tooltip("一次呼吸多少秒，越大越慢。3~5 最自然")]
        public float breathSeconds = 4f;

        [Range(1, 8)]
        [Tooltip("每个呼吸周期发射几颗，1 = 最干净的一圈，2~3 = 有层次")]
        public int particlesPerBreath = 2;

        [Header("大小")]
        [Range(0.1f, 1.5f)]
        [Tooltip("呼吸最小时的尺寸比例")]
        public float sizeMin = 0.8f;

        [Range(0.5f, 2f)]
        [Tooltip("呼吸最大时的尺寸比例")]
        public float sizeMax = 1.05f;

        [Header("亮度")]
        public bool brightnessBreath = true;

        [Range(0f, 1f)]
        [Tooltip("最暗时保留多少亮度")]
        public float minBrightness = 0.5f;

        private Material _mat;
        private Color _baseColor;
        private bool _hasColor;

        private void Start()
        {
            if (target == null) target = GetComponentInChildren<ParticleSystem>();

            if (target == null)
            {
                Debug.LogWarning("[FX_Breath] 没找到 ParticleSystem");
                return;
            }

            Apply();
        }

        [ContextMenu("应用呼吸参数")]
        public void Apply()
        {
            if (target == null) target = GetComponentInChildren<ParticleSystem>();
            if (target == null) return;

            var main = target.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(Mathf.Max(0.2f, breathSeconds));

            var curve = new AnimationCurve(
                new Keyframe(0f, sizeMin),
                new Keyframe(0.5f, sizeMax),
                new Keyframe(1f, sizeMin));

            for (int i = 0; i < curve.length; i++)
                curve.SmoothTangents(i, 0f);

            var size = target.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var emission = target.emission;
            emission.rateOverTime = Mathf.Max(
                0.05f,
                Mathf.Max(1, particlesPerBreath) / Mathf.Max(0.2f, breathSeconds));

            if (brightnessBreath)
            {
                var pr = target.GetComponent<ParticleSystemRenderer>();
                if (pr != null && pr.sharedMaterial != null)
                {
                    _mat = pr.material;
                    _hasColor = _mat.HasProperty("_Color");
                    if (_hasColor) _baseColor = _mat.GetColor("_Color");
                }
            }

            Debug.Log("[FX_Breath] 呼吸周期 " + breathSeconds + " 秒，每次发射 " + particlesPerBreath + " 颗");
        }

        private void Update()
        {
            if (!brightnessBreath || _mat == null || !_hasColor) return;

            float w = 0.5f - 0.5f * Mathf.Cos(Time.time / Mathf.Max(0.2f, breathSeconds) * Mathf.PI * 2f);
            float k = Mathf.Lerp(minBrightness, 1f, w);

            _mat.SetColor("_Color", new Color(
                _baseColor.r * k,
                _baseColor.g * k,
                _baseColor.b * k,
                _baseColor.a));
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
