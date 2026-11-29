using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// KriptoFX 的武器特效必须"绑定"到武器网格，否则粒子会从一个点冒出、看起来是一团独立特效。
    /// 绑定后 Shape 模块会切换成 MeshRenderer，粒子沿着刀身表面发射，同时刀身获得发光材质。
    ///
    /// 用法：
    /// 1. 把特效 prefab 拖到场景（或挂到武器下）
    /// 2. 在本组件上把 Weapon 拖成要绑定的武器物体
    /// 3. 按 Play，特效会自动贴合武器
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class WFX_WeaponBinder : MonoBehaviour
    {
        [Tooltip("要绑定的武器物体（需要有 MeshRenderer 或 SkinnedMeshRenderer）")]
        public GameObject weapon;

        [Tooltip("绑定后把特效移动到武器的包围盒中心")]
        public bool centerOnWeapon = true;

        [Tooltip("绑定后把特效设为武器的子物体，跟随武器移动")]
        public bool parentToWeapon = true;

        private void Start()
        {
            Bind();
        }

        [ContextMenu("立即绑定")]
        public void Bind()
        {
            if (weapon == null)
            {
                Debug.LogWarning("[WFX] 没有指定 Weapon，绑定跳过");
                return;
            }

            var updater = GetComponent<PSMeshRendererUpdater>();
            if (updater == null) updater = GetComponentInChildren<PSMeshRendererUpdater>();

            if (updater == null)
            {
                Debug.LogWarning("[WFX] 这个特效上没有 PSMeshRendererUpdater 组件，可能不是武器类特效");
                return;
            }

            updater.UpdateMeshEffect(weapon);

            if (centerOnWeapon)
            {
                var mr = weapon.GetComponentInChildren<MeshRenderer>();
                var sr = weapon.GetComponentInChildren<SkinnedMeshRenderer>();
                if (mr != null) transform.position = mr.bounds.center;
                else if (sr != null) transform.position = sr.bounds.center;
            }

            if (parentToWeapon) transform.SetParent(weapon.transform, true);
        }
    }
}
