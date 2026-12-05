using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 让物体沿"类莫比乌斯"的 3D 轨道游动。
    /// 原理：绕圆环运动 + 垂直方向正弦起伏 + 每圈自转半圈（莫比乌斯的半扭转）。
    ///
    /// 用法：
    /// 1. 在武器/人物中心建空物体 DragonOrbit，Position 归零
    /// 2. 把龙拖成它的子物体，龙的 Position 归零
    /// 3. 把本脚本挂在 DragonOrbit 上
    /// 4. Center 留空则用父级位置
    /// </summary>
    public class FX_MobiusOrbit : MonoBehaviour
    {
        [Tooltip("环绕中心；留空则用父级的位置")]
        public Transform center;

        [Header("轨道形状")]
        [Tooltip("水平半径（米）")]
        public float radius = 1.4f;

        [Tooltip("垂直起伏幅度（米），0 = 纯平面圆")]
        public float verticalWave = 0.55f;

        [Tooltip("垂直起伏的次数：2 = 8 字形，3 = 三叶，1 = 上下各一次")]
        public int waveCycles = 2;

        [Header("运动")]
        [Tooltip("每秒转多少度")]
        public float degreesPerSecond = 70f;

        [Tooltip("每圈自转多少度：180 = 莫比乌斯半扭转，360 = 整圈翻滚")]
        public float twistPerLap = 180f;

        [Tooltip("额外侧倾角（度）")]
        public float bankAngle = 20f;

        [Header("朝向")]
        [Tooltip("勾上则头部朝运动方向")]
        public bool faceTangent = true;

        [Tooltip("模型自身朝向修正：模型朝 +Z 填 0；朝 -Z 填 180；朝 +X 填 -90")]
        public float modelYawOffset = 0f;

        [Tooltip("勾上则绕自身局部坐标，不勾则绕世界 Y 轴")]
        public bool useLocalSpace = true;

        private float _angle;

        private void Start()
        {
            Vector3 p = transform.position;
            Vector3 t = PosAt(_angle);
            transform.position = p + ToWorld(t);
        }

        private void Update()
        {
            _angle += degreesPerSecond * Mathf.Deg2Rad * Time.deltaTime;

            Vector3 cur = PosAt(_angle);
            Vector3 next = PosAt(_angle + 0.02f);

            Vector3 worldCur = ToWorld(cur);
            Vector3 worldNext = ToWorld(next);

            transform.position = worldCur;

            if (faceTangent)
            {
                Vector3 forward = worldNext - worldCur;
                if (forward.sqrMagnitude > 0.000001f)
                {
                    Quaternion look = Quaternion.LookRotation(forward.normalized, Vector3.up);
                    float roll = _angle * (twistPerLap / 360f) + bankAngle * Mathf.Sin(_angle * 2f);
                    transform.rotation = look * Quaternion.AngleAxis(modelYawOffset + roll, Vector3.forward);
                }
            }
        }

        private Vector3 PosAt(float a)
        {
            return new Vector3(
                Mathf.Cos(a) * radius,
                Mathf.Sin(a * waveCycles) * verticalWave,
                Mathf.Sin(a) * radius);
        }

        private Vector3 ToWorld(Vector3 local)
        {
            Vector3 origin = center != null ? center.position : (transform.parent != null ? transform.parent.position : Vector3.zero);
            Quaternion rot = useLocalSpace
                ? (center != null ? center.rotation : (transform.parent != null ? transform.parent.rotation : Quaternion.identity))
                : Quaternion.identity;
            return origin + rot * local;
        }
    }
}
