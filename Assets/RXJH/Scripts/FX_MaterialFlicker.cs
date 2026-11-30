using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 给 WFX_MeshMaterialEffect 覆盖上来的材质加"闪烁/呼吸"。
    ///
    /// 原理：每个渲染器的材质都会被实例化（renderer.material），
    /// 然后每帧改一个 float 属性（默认 _Opacity），不会影响其他武器。
    ///
    /// 用法：挂在 MeshEffect 或武器根节点上，Target 留空会自动向上找 Renderer。
    /// </summary>
    [DefaultExecutionOrder(300)]
    [DisallowMultipleComponent]
    public class FX_MaterialFlicker : MonoBehaviour
    {
        [Tooltip("要闪烁的渲染器。留空则从自身/父物体向上找")]
        public Renderer target;

        [Header("闪烁")]
        [Tooltip("要改的材质 float 属性。Hovl DissolveNoise 用 _Opacity")]
        public string floatProperty = "_Opacity";

        [Range(0.1f, 40f)]
        [Tooltip("闪烁速度，越大越急")]
        public float speed = 6f;

        [Range(0f, 1f)]
        public float minValue = 0.25f;

        [Range(0f, 1f)]
        public float maxValue = 1f;

        [Tooltip("勾上 = 噪声闪烁（不规则）；关掉 = 正弦呼吸（规律）")]
        public bool useNoise = true;

        [Tooltip("多个特效同时存在时，勾上让它们的闪烁相位不同")]
        public bool randomPhase = true;

        [Header("颜色（可选）")]
        public bool alsoFlickerColor = false;

        [Tooltip("Hovl DissolveNoise 用 _Maincolor")]
        public string colorProperty = "_Maincolor";

        private Material _mat;
        private Color _baseColor;
        private float _phase;
        private bool _hasColor;

        private void Start()
        {
            if (target == null) target = GetComponentInParent<Renderer>();
            if (target == null) target = GetComponentInChildren<Renderer>();

            if (target == null)
            {
                Debug.LogWarning("[FX_MaterialFlicker] 没找到 Renderer");
                return;
            }

            var mats = target.materials;

            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].HasProperty(floatProperty))
                {
                    _mat = mats[i];
                    break;
                }
            }

            if (_mat == null && mats.Length > 0) _mat = mats[0];
            if (_mat == null) return;

            if (_mat.HasProperty(colorProperty))
            {
                _hasColor = true;
                _baseColor = _mat.GetColor(colorProperty);
            }

            _phase = randomPhase ? Random.Range(0f, 100f) : 0f;
        }

        private void Update()
        {
            if (_mat == null) return;

            float t;

            if (useNoise)
            {
                t = Mathf.PerlinNoise(Time.time * speed + _phase, _phase + 0.37f);
            }
            else
            {
                t = 0.5f - 0.5f * Mathf.Cos((Time.time * speed + _phase) * Mathf.PI * 2f);
            }

            float v = Mathf.Lerp(minValue, maxValue, t);
            _mat.SetFloat(floatProperty, v);

            if (alsoFlickerColor && _hasColor)
            {
                _mat.SetColor(colorProperty, new Color(
                    _baseColor.r * v,
                    _baseColor.g * v,
                    _baseColor.b * v,
                    _baseColor.a));
            }
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
