using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 不依赖任何第三方插件：把特效里的粒子 Shape 绑定到武器网格。
    /// 作用等价于 KriptoFX 的 PSMeshRendererUpdater.UpdateMeshEffect，
    /// 但只依赖 Unity 原生 API，可以直接复制到任何项目使用。
    ///
    /// 适用：Shape 原本是 Mesh / MeshRenderer 类型、需要指向武器网格的武器特效。
    /// 用法：挂在特效根节点，把 Weapon 拖成武器物体，Play 即可。
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class WeaponMeshBinder : MonoBehaviour
    {
        [Tooltip("要绑定的武器物体（需要有 MeshRenderer 或 SkinnedMeshRenderer）")]
        public GameObject weapon;

        [Tooltip("把所有粒子系统的 Shape 改为指向武器网格")]
        public bool bindShapeToMesh = true;

        [Tooltip("绑定后把特效移动到武器包围盒中心")]
        public bool centerOnWeapon = true;

        [Tooltip("绑定后把特效设为武器的子物体，跟随武器移动")]
        public bool parentToWeapon = true;

        private void Start()
        {
            Bind();
        }

        [ContextMenu("重新绑定")]
        public void Bind()
        {
            if (weapon == null)
            {
                Debug.LogWarning("[Binder] 没有指定 Weapon");
                return;
            }

            var meshRend = weapon.GetComponentInChildren<MeshRenderer>();
            var skinRend = weapon.GetComponentInChildren<SkinnedMeshRenderer>();

            if (meshRend == null && skinRend == null)
            {
                Debug.LogWarning("[Binder] 武器上没有 MeshRenderer / SkinnedMeshRenderer");
                return;
            }

            if (bindShapeToMesh) BindShapes(meshRend, skinRend);
            if (centerOnWeapon) CenterOn(meshRend, skinRend);
            if (parentToWeapon) transform.SetParent(weapon.transform, true);
        }

        private void BindShapes(MeshRenderer meshRend, SkinnedMeshRenderer skinRend)
        {
            var systems = GetComponentsInChildren<ParticleSystem>(true);
            foreach (var ps in systems)
            {
                var shape = ps.shape;

                if (meshRend != null)
                {
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.MeshRenderer;
                    shape.meshRenderer = meshRend;
                }
                else
                {
                    shape.enabled = true;
                    shape.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
                    shape.skinnedMeshRenderer = skinRend;
                }
            }
        }

        private void CenterOn(MeshRenderer meshRend, SkinnedMeshRenderer skinRend)
        {
            if (meshRend != null) transform.position = meshRend.bounds.center;
            else if (skinRend != null) transform.position = skinRend.bounds.center;
        }
    }
}
