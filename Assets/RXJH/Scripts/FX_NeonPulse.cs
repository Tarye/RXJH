using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 霓虹脉动：让灯光强度和材质发光周期性起伏，制造"通电/闪烁"感。
    /// 挂在带 Light 的物体或特效根节点上。
    /// </summary>
    public class FX_NeonPulse : MonoBehaviour
    {
        [Header("灯光")]
        public Light targetLight;
        [Tooltip("基础亮度")]
        public float baseIntensity = 1.2f;
        [Tooltip("脉动幅度")]
        public float pulseAmount = 0.5f;
        [Tooltip("每秒脉动几次")]
        public float pulseSpeed = 1.2f;
        [Tooltip("随机抖动，制造不良电路感")]
        [Range(0f, 1f)]
        public float flicker = 0.15f;

        [Header("材质发光（可选）")]
        public Renderer[] glowRenderers;
        [Tooltip("材质 _Intensity 的基础值")]
        public float baseGlow = 3.0f;
        public float glowPulse = 1.2f;

        private MaterialPropertyBlock _block;
        private float _seed;

        private void Start()
        {
            _seed = Random.Range(0f, 10f);
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float t = Time.time * pulseSpeed + _seed;
            float wave = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f);

            float noise = 0f;
            if (flicker > 0.001f)
                noise = (Mathf.PerlinNoise(t * 8f, _seed) - 0.5f) * 2f * flicker;

            if (targetLight != null)
                targetLight.intensity = Mathf.Max(0f, baseIntensity + (wave - 0.5f) * 2f * pulseAmount + noise);

            if (glowRenderers != null && glowRenderers.Length > 0)
            {
                float g = baseGlow + (wave - 0.5f) * 2f * glowPulse + noise * glowPulse;
                for (int i = 0; i < glowRenderers.Length; i++)
                {
                    var r = glowRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_block);
                    _block.SetFloat("_Intensity", Mathf.Max(0f, g));
                    r.SetPropertyBlock(_block);
                }
            }
        }
    }
}
