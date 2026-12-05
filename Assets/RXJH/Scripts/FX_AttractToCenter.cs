using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 把粒子从球面往中心吸，靠近中心时消失。
    /// 解决 Shape + Velocity 做不出"真 3D 汇聚"的问题（Unity 的 Radial 只在 XY 平面）。
    ///
    /// 用法：
    /// 1. 粒子系统：Shape = Sphere，Radius 2~3，Radius Thickness = 0（只在外壳生成）
    /// 2. Start Speed 设 0，Start Lifetime 设 3~5 秒
    /// 3. 把这个脚本挂到同一个物体上
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class FX_AttractToCenter : MonoBehaviour
    {
        [Tooltip("吸附中心；留空则用粒子系统自身的位置")]
        public Transform center;

        [Tooltip("飞行速度（单位/秒）。半径 2.5、速度 1.2 时约 2 秒到中心")]
        public float pullSpeed = 1.2f;

        [Tooltip("速度跟随的平滑度，越大越迅速。0.5~2 比较自然")]
        public float pullSmooth = 1.5f;

        [Tooltip("粒子进入这个半径就消失")]
        public float killRadius = 0.05f;

        [Tooltip("额外加速度：越靠近中心飞得越快，0 = 匀速")]
        public float accelerateNearCenter = 1f;

        private ParticleSystem _ps;
        private ParticleSystem.Particle[] _buffer;
        private bool _worldSpace;

        private void Awake()
        {
            _ps = GetComponent<ParticleSystem>();
            _worldSpace = _ps.main.simulationSpace == ParticleSystemSimulationSpace.World;
            _buffer = new ParticleSystem.Particle[Mathf.Max(32, _ps.main.maxParticles)];
        }

        private void LateUpdate()
        {
            int count = _ps.GetParticles(_buffer);
            if (count <= 0) return;

            Vector3 targetWorld = center != null ? center.position : transform.position;
            Vector3 target = _worldSpace ? targetWorld : _ps.transform.InverseTransformPoint(targetWorld);

            float dt = Time.deltaTime;

            for (int i = 0; i < count; i++)
            {
                Vector3 toCenter = target - _buffer[i].position;
                float dist = toCenter.magnitude;

                if (dist <= killRadius)
                {
                    _buffer[i].remainingLifetime = 0f;
                    continue;
                }

                float speed = pullSpeed * (1f + accelerateNearCenter * Mathf.Clamp01(1f - dist / 3f));
                Vector3 desired = toCenter / dist * speed;
                _buffer[i].velocity = Vector3.Lerp(_buffer[i].velocity, desired, Mathf.Clamp01(pullSmooth * dt));
            }

            _ps.SetParticles(_buffer, count);
        }
    }
}
