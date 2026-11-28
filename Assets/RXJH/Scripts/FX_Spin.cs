using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 挂在特效根节点上，让整个特效匀速自转。
    /// degreesPerSecond 为负值即反向；useUnscaledTime 勾上后不受 Time.timeScale 影响。
    /// </summary>
    public class FX_Spin : MonoBehaviour
    {
        [Tooltip("旋转轴，默认绕 Y 轴（水平转）")]
        public Vector3 axis = Vector3.up;

        [Tooltip("每秒旋转角度。人物光环建议 8~20，转太快会显得廉价")]
        public float degreesPerSecond = 15f;

        [Tooltip("勾上则使用不受 timeScale 影响的真实时间")]
        public bool useUnscaledTime = false;

        private void Update()
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(axis, degreesPerSecond * dt, Space.Self);
        }
    }
}
