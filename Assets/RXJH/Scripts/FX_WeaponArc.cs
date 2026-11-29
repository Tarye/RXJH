using System.Collections;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 武器弧光（刀光/剑光）拖尾。
    ///
    /// 原理：在刀尖生成一个 TrailRenderer，宽度 = 刀身长度，Alignment = View。
    /// 挥砍时刀尖扫过一条弧线，拖尾面片把这条弧"抹"成一片光，就是弧光。
    ///
    /// 用法（两种都行）：
    /// A. 直接挂在武器预制体上，Weapon 留空，自动取自身的 Renderer。
    /// B. 挂在独立的 FX_WPN_xxx_Arc 预制体上，把 Weapon 拖成武器物体。
    ///
    /// 触发：
    /// 1) autoSwing 勾上：按武器角速度自动开关，不用配动画。
    /// 2) 动画事件调用 ArcOn() / ArcOff()，精确对齐攻击帧。
    /// 3) 代码调用 PlayArc() / PlayArc(0.3f)。
    /// </summary>
    [DefaultExecutionOrder(210)]
    [DisallowMultipleComponent]
    public class FX_WeaponArc : MonoBehaviour
    {
        [Header("1. 武器")]
        [Tooltip("要出弧光的武器。留空则取自身或子物体上的 MeshRenderer / SkinnedMeshRenderer")]
        public Transform weapon;

        [Header("2. 材质")]
        [Tooltip("拖尾材质。建议 MAT_FX_Arc（Shader: RXJH/FX/Particle，Blend 1/1）。留空会创建一个运行时材质")]
        public Material trailMaterial;

        [Header("3. 形状")]
        [Range(0.1f, 2f)]
        [Tooltip("拖尾宽度 = 刀身长度 × 这个系数。1 = 正好一个刀身")]
        public float widthScale = 1f;

        [Tooltip("拖尾跑到刀柄那头时勾上，把刀尖翻到另一端")]
        public bool reverseTip = false;

        [Tooltip("自动算出的刀身长度不对时，手动填长度。0 = 自动")]
        public float bladeLengthOverride = 0f;

        [Range(0.05f, 2f)]
        [Tooltip("拖尾停留时间，越大弧线越长、越飘")]
        public float trailTime = 0.35f;

        [Range(0.005f, 0.2f)]
        [Tooltip("采样间距，越小越顺滑，顶点越多")]
        public float minVertexDistance = 0.03f;

        [Tooltip("沿刀光的颜色与透明度（左 = 拖尾末端，右 = 刀尖起点）")]
        public Gradient colorOverTrail = DefaultGradient();

        [Header("4. 触发")]
        [Tooltip("按武器角速度自动开关，不配动画也能出弧光")]
        public bool autoSwing = true;

        [Tooltip("角速度超过这个值（度/秒）算一次挥砍")]
        public float swingSpeedThreshold = 240f;

        [Tooltip("挥砍结束后再保持多少秒，避免弧光被提前切断")]
        public float swingHoldTime = 0.06f;

        [Tooltip("PlayArc() 不传参数时，一次播多久")]
        public float arcDuration = 0.25f;

        private TrailRenderer _trail;
        private GameObject _tip;
        private Material _runtimeMaterial;

        private Quaternion _lastRotation;
        private float _smoothedSpeed;
        private float _holdUntil;
        private float _manualUntil = float.NegativeInfinity;

        private Transform SwingTarget
        {
            get { return weapon != null ? weapon : transform; }
        }

        private void Start()
        {
            BuildTrail();
        }

        private void OnDestroy()
        {
            if (_runtimeMaterial != null) Destroy(_runtimeMaterial);
        }

        /// <summary>重建刀尖与拖尾。换武器、改尺寸后可从右键菜单调用。</summary>
        [ContextMenu("重建弧光拖尾")]
        public void BuildTrail()
        {
            RemoveTrail();

            var target = SwingTarget;
            var rend = FindWeaponRenderer(target);
            if (rend == null)
            {
                Debug.LogWarning("[FX_WeaponArc] 没找到武器网格，弧光没有生成。请把 Weapon 指定为武器物体");
                return;
            }

            float bladeLength;
            Vector3 localTip = GetTipLocalPosition(rend, out bladeLength);

            if (reverseTip)
            {
                Vector3 c = rend.localBounds.center;
                localTip = c - (localTip - c);
            }

            if (bladeLengthOverride > 0.001f) bladeLength = bladeLengthOverride;

            _tip = new GameObject("_Socket_Tip");
            _tip.transform.SetParent(target, false);
            _tip.transform.localPosition = target.InverseTransformPoint(rend.transform.TransformPoint(localTip));
            _tip.transform.localRotation = Quaternion.identity;

            _trail = _tip.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = ResolveMaterial();
            _trail.time = trailTime;
            _trail.minVertexDistance = minVertexDistance;
            _trail.widthCurve = AnimationCurve.Linear(0f, 0.45f, 1f, 1f);
            _trail.widthMultiplier = Mathf.Max(0.01f, bladeLength * widthScale);
            _trail.colorGradient = colorOverTrail;
            _trail.alignment = LineAlignment.View;
            _trail.textureMode = LineTextureMode.Stretch;
            _trail.numCapVertices = 2;
            _trail.numCornerVertices = 2;
            _trail.autodestruct = false;
            _trail.emitting = false;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;

            _lastRotation = target.rotation;
        }

        private void Update()
        {
            if (_trail == null) return;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Quaternion now = SwingTarget.rotation;
            float degPerSec = Quaternion.Angle(_lastRotation, now) / dt;
            _lastRotation = now;
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, degPerSec, 0.35f);

            if (_smoothedSpeed >= swingSpeedThreshold)
                _holdUntil = Time.time + swingHoldTime;

            bool manual = Time.time < _manualUntil;
            bool swing = autoSwing && Time.time < _holdUntil;
            _trail.emitting = manual || swing;
        }

        /// <summary>手动播一次弧光。</summary>
        public void PlayArc()
        {
            PlayArc(arcDuration);
        }

        /// <summary>手动播一次弧光，持续 duration 秒。</summary>
        public void PlayArc(float duration)
        {
            if (_trail == null) BuildTrail();
            if (_trail == null) return;

            StopAllCoroutines();
            _trail.Clear();
            _trail.emitting = true;
            _manualUntil = Time.time + Mathf.Max(0.02f, duration);
            StartCoroutine(StopAfter(duration));
        }

        /// <summary>动画事件用：开始出弧光（攻击动作第一帧）。</summary>
        public void ArcOn()
        {
            if (_trail == null) BuildTrail();
            if (_trail == null) return;

            _trail.Clear();
            _trail.emitting = true;
            _manualUntil = float.PositiveInfinity;
        }

        /// <summary>动画事件用：停止出弧光（攻击动作最后一帧）。</summary>
        public void ArcOff()
        {
            _manualUntil = float.NegativeInfinity;
            if (_trail != null) _trail.emitting = false;
        }

        private IEnumerator StopAfter(float duration)
        {
            yield return new WaitForSeconds(duration);
            if (Time.time >= _manualUntil) _manualUntil = float.NegativeInfinity;
        }

        private static Renderer FindWeaponRenderer(Transform target)
        {
            var skin = target.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin != null) return skin;

            var mesh = target.GetComponentInChildren<MeshRenderer>();
            if (mesh != null) return mesh;

            return target.GetComponentInChildren<Renderer>();
        }

        private static Vector3 GetTipLocalPosition(Renderer rend, out float bladeLength)
        {
            Bounds b = rend.localBounds;
            Vector3 size = b.size;

            int axis = 0;
            if (size.y > size[axis]) axis = 1;
            if (size.z > size[axis]) axis = 2;

            bladeLength = size[axis];

            Vector3 dir = axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
            return b.center + dir * (b.extents[axis] * 0.98f);
        }

        private Material ResolveMaterial()
        {
            if (trailMaterial != null) return trailMaterial;

            var shader = Shader.Find("RXJH/FX/Particle");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (shader == null) return null;

            _runtimeMaterial = new Material(shader);
            _runtimeMaterial.name = "MAT_FX_Arc_Runtime";
            if (_runtimeMaterial.HasProperty("_Intensity")) _runtimeMaterial.SetFloat("_Intensity", 2f);
            if (_runtimeMaterial.HasProperty("_SrcBlend"))
                _runtimeMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (_runtimeMaterial.HasProperty("_DstBlend"))
                _runtimeMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (_runtimeMaterial.HasProperty("_Cull"))
                _runtimeMaterial.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            return _runtimeMaterial;
        }

        private void RemoveTrail()
        {
            if (_trail != null)
            {
                if (Application.isPlaying) Destroy(_trail);
                else DestroyImmediate(_trail);
                _trail = null;
            }

            if (_tip != null)
            {
                if (Application.isPlaying) Destroy(_tip);
                else DestroyImmediate(_tip);
                _tip = null;
            }
        }

        private static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.65f),
                    new GradientAlphaKey(1f, 1f)
                });
            return g;
        }
    }
}
