using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 让"自身动画已是绕圈形态"的模型沿武器轴向上下滑动（盘龙沿刀身游走）。
    /// 不改变模型的朝向，避免和骨骼动画里的旋转打架。
    ///
    /// 用法：挂在龙（或它的父节点）上，Axis 保持默认的本地 Y。
    /// </summary>
    public class FX_BladeGlide : MonoBehaviour
    {
        [Header("沿轴滑动")]
        [Tooltip("滑动方向（本地坐标）。默认沿 Y 轴（刀身方向）")]
        public Vector3 axis = Vector3.up;

        [Tooltip("滑动幅度（米）")]
        public float amplitude = 0.6f;

        [Tooltip("滑动速度（往返一次多少秒）")]
        public float period = 4f;

        [Tooltip("起始偏移（相对初始位置）")]
        public float phaseOffset = 0f;

        [Header("自转")]
        [Tooltip("绕滑动轴每秒转多少度，0 = 不转")]
        public float spinDegreesPerSecond = 0f;

        [Header("呼吸缩放")]
        [Tooltip("缩放脉动幅度，0 = 不变")]
        public float pulseScale = 0f;

        private Vector3 _basePos;
        private Vector3 _baseScale;
        private float _time;

        private void Start()
        {
            _basePos = transform.localPosition;
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            _time += Time.deltaTime;

            float t = (period > 0.01f) ? (_time / period) * Mathf.PI * 2f : 0f;
            float wave = Mathf.Sin(t + phaseOffset);

            transform.localPosition = _basePos + axis.normalized * (wave * amplitude);

            if (Mathf.Abs(spinDegreesPerSecond) > 0.01f)
                transform.Rotate(axis, spinDegreesPerSecond * Time.deltaTime, Space.Self);

            if (pulseScale > 0.001f)
                transform.localScale = _baseScale * (1f + Mathf.Sin(t * 2f) * pulseScale);
        }
    }
}
