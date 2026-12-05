using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 让模型沿"螺旋线"缠绕在武器上：绕 Y 轴转 + 沿刀身上下移动，头朝切线方向。
    /// 和 FX_MobiusOrbit 的区别：
    ///   MobiusOrbit  = 沿三维曲线平移（像卫星绕行星）
    ///   HelixCoil    = 贴着刀身螺旋缠绕（像龙缠柱子）
    ///
    /// 用法：
    /// 1. 在 weapon_Dao1 下建空物体 DragonCoil，Position 归零
    /// 2. 把龙拖成它的子物体，龙的 Position 归零
    /// 3. 把本脚本挂在 DragonCoil 上
    /// </summary>
    public class FX_HelixCoil : MonoBehaviour
    {
        [Tooltip("缠绕中心（通常留空用父级）")]
        public Transform center;

        [Header("螺旋形状")]
        [Tooltip("离刀身的距离（米），刀很细时 0.25~0.5")]
        public float radius = 0.35f;

        [Tooltip("沿刀身上下摆动的幅度（米）")]
        public float heightAmplitude = 0.55f;

        [Tooltip("螺旋的起点高度（相对刀中心）")]
        public float heightOffset = 0.25f;

        [Tooltip("每转一圈上下起伏几次：1 = 每圈一次，2 = 两圈一次，0.5 = 两圈一次")]
        public float heightCycles = 1f;

        [Header("运动")]
        [Tooltip("每秒转多少度")]
        public float degreesPerSecond = 150f;

        [Header("朝向")]
        [Tooltip("勾上则头朝前进方向")]
        public bool faceTangent = true;

        [Tooltip("模型自身朝向修正：朝 +Z 填 0，朝 -Z 填 180，朝 +X 填 90，朝 -X 填 -90")]
        public float modelYawOffset = 0f;

        [Tooltip("沿身体轴的翻滚角度，用于让龙背朝外")]
        public float modelRollOffset = 0f;

        [Tooltip("勾上则龙背朝外、肚子贴刀；不勾则反过来")]
        public bool backFaceOut = true;

        [Tooltip("勾上跟随武器的旋转")]
        public bool useLocalSpace = true;

        private float _angle;

        private void Update()
        {
            _angle += degreesPerSecond * Mathf.Deg2Rad * Time.deltaTime;

            float a = _angle;
            Vector3 cur = PosAt(a);
            Vector3 next = PosAt(a + 0.03f);

            Vector3 worldCur = ToWorld(cur);
            Vector3 worldNext = ToWorld(next);
            transform.position = worldCur;

            if (!faceTangent) return;

            Vector3 forward = (worldNext - worldCur);
            if (forward.sqrMagnitude < 0.000001f) return;
            forward.Normalize();

            // 径向方向（从刀身指向外侧）
            Quaternion basis = useLocalSpace
                ? (center != null ? center.rotation : (transform.parent != null ? transform.parent.rotation : Quaternion.identity))
                : Quaternion.identity;

            Vector3 radial = basis * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            if (!backFaceOut) radial = -radial;

            Quaternion look = Quaternion.LookRotation(forward, radial);
            transform.rotation = look * Quaternion.Euler(0f, modelYawOffset, modelRollOffset);
        }

        private Vector3 PosAt(float a)
        {
            float y = heightOffset + Mathf.Sin(a * heightCycles * Mathf.PI * 2f) * heightAmplitude;
            return new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
        }

        private Vector3 ToWorld(Vector3 local)
        {
            Vector3 origin = center != null
                ? center.position
                : (transform.parent != null ? transform.parent.position : Vector3.zero);

            Quaternion rot = useLocalSpace
                ? (center != null ? center.rotation : (transform.parent != null ? transform.parent.rotation : Quaternion.identity))
                : Quaternion.identity;

            return origin + rot * local;
        }
    }
}
