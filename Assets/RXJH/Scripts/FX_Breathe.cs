using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 呼吸律动：同时驱动粒子的整体大小倍率和点光源强度。
    /// 挂在粒子系统所在物体上。
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class FX_Breathe : MonoBehaviour
    {
        [Header("粒子大小呼吸")]
        [Tooltip("基础大小倍率")]
        public float baseSize = 1f;
        [Tooltip("呼吸幅度（0.08 = ±8%）")]
        public float sizeAmplitude = 0.08f;
        [Tooltip("每秒呼吸几次")]
        public float speed = 0.4f;

        [Header("灯光呼吸")]
        [Tooltip("要联动的灯光，可留空")]
        public Light targetLight;
        [Tooltip("灯光基础强度")]
        public float baseLight = 2.5f;
        [Tooltip("灯光呼吸幅度（0.35 = ±35%）")]
        public float lightAmplitude = 0.35f;

        private ParticleSystem _ps;
        private float _seed;

        private void Start()
        {
            _ps = GetComponent<ParticleSystem>();
            _seed = Random.Range(0f, 10f);
        }

        private void Update()
        {
            float t = (Time.time + _seed) * speed;
            float wave = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f);   // 0..1

            if (_ps != null)
            {
                var main = _ps.main;
                main.startSizeMultiplier = baseSize * (1f + (wave - 0.5f) * 2f * sizeAmplitude);
            }

            if (targetLight != null)
            {
                targetLight.intensity = Mathf.Max(0f, baseLight * (1f + (wave - 0.5f) * 2f * lightAmplitude));
            }
        }
    }
}
