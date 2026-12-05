using System;
using System.Collections.Generic;
using UnityEngine;

namespace RXJH
{
    /// <summary>
    /// 运行时覆盖骨骼旋转，把"盘成环"的龙掰直，并叠加一条向前传播的 S 形波浪。
    /// 不改动画文件，随时可以关掉恢复原状。
    ///
    /// 挂在龙（SkinnedMeshRenderer 所在物体或其父级）上。
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class FX_DragonSwim : MonoBehaviour
    {
        [Header("骨骼收集")]
        [Tooltip("骨骼名字前缀，通常是 Bone")]
        public string bonePrefix = "Bone";

        [Header("调试")]
        [Tooltip("勾上则每秒打印一次运行状态")]
        public bool debugLog = false;

        [Tooltip("勾上则强行把第 15 节骨骼掰 60 度，用来验证写入是否生效")]
        public bool forceTestBend = false;

        [Header("掰直")]
        [Tooltip("0 = 保持原动画姿态；1 = 完全掰直成一条线")]
        [Range(0f, 1f)]
        public float straighten = 1f;

        [Tooltip("勾上则朝「无旋转」掰直；不勾则朝「第一帧姿态」掰直")]
        public bool straightenToIdentity = false;

        [Header("游动波纹")]
        [Tooltip("每节骨骼左右摆动的角度")]
        public float waveAmplitude = 10f;

        [Tooltip("一个完整 S 形跨多少节骨骼")]
        public float wavelength = 10f;

        [Tooltip("波浪向前传播的速度")]
        public float waveSpeed = 2.5f;

        public enum SwingMode
        {
            AutoHorizontal,
            AutoVertical,
            Custom
        }

        [Tooltip("AutoHorizontal = 左右蛇形（绕世界Y）；AutoVertical = 上下起伏；Custom = 自己指定轴")]
        public SwingMode swingMode = SwingMode.AutoHorizontal;

        [Tooltip("自定义摆动轴（swingMode = Custom 时使用）")]
        public Vector3 worldWaveAxis = new Vector3(0f, 1f, 0f);

        [Tooltip("局部摆动轴（useWorldAxis 关闭时使用）")]
        public Vector3 waveAxis = new Vector3(0f, 0f, 1f);

        [Tooltip("整体上下起伏（米）")]
        public float bobAmplitude = 0f;
        [Tooltip("起伏速度")]
        public float bobSpeed = 1.2f;

        private Transform[] _bones;
        private Quaternion[] _captured;
        private Vector3 _basePos;
        private string _boneSource = "none";
        private float _time;

        // 在 Awake 里取骨骼的绑定姿势（此时动画还没开始写骨骼）
        private void Awake()
        {
            CollectBones();
            _captured = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++)
                _captured[i] = _bones[i].localRotation;
            _basePos = transform.localPosition;

            if (_bones == null || _bones.Length == 0)
            {
                Debug.LogWarning("[DragonSwim] 没有找到任何骨骼！检查 Bone Prefix，或脚本挂错了物体。");
            }
            else
            {
                Debug.Log($"[DragonSwim] 来源={_boneSource}，共 {_bones.Length} 节，第一个={_bones[0].name}，最后一个={_bones[_bones.Length - 1].name}");
            }
        }

        private void CollectBones()
        {
            _boneSource = "none";

            // 方式 1：直接取蒙皮网格的骨骼数组（最可靠）
            var smr = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null) smr = GetComponentInParent<SkinnedMeshRenderer>();
            if (smr == null)
            {
                // 兜底：脚本可能挂在了没有渲染器的空物体上
                smr = UnityEngine.Object.FindObjectOfType<SkinnedMeshRenderer>(true);
                if (smr != null)
                    Debug.LogWarning("[DragonSwim] 在自己和父级都没找到 SkinnedMeshRenderer，改用了场景里的：" + smr.name);
            }
            if (smr != null && smr.bones != null && smr.bones.Length > 0)
            {
                var list = new List<Transform>();
                foreach (var b in smr.bones)
                {
                    if (b == null) continue;
                    if (!list.Contains(b)) list.Add(b);
                }
                list.Sort((a, b) => BoneIndex(a.name).CompareTo(BoneIndex(b.name)));
                _bones = list.ToArray();
                _boneSource = "SkinnedMeshRenderer (" + list.Count + ")";
                return;
            }

            // 方式 2：按名字前缀搜索
            var all = GetComponentsInChildren<Transform>(true);
            var found = new List<Transform>();
            foreach (var t in all)
            {
                if (t == transform) continue;
                if (!t.name.StartsWith(bonePrefix, StringComparison.OrdinalIgnoreCase)) continue;
                found.Add(t);
            }
            found.Sort((a, b) => BoneIndex(a.name).CompareTo(BoneIndex(b.name)));
            _bones = found.ToArray();
            _boneSource = "NamePrefix (" + found.Count + ")";
        }

        private static int BoneIndex(string name)
        {
            int dot = name.IndexOf('.');
            if (dot < 0) return 0;
            int idx;
            return int.TryParse(name.Substring(dot + 1), out idx) ? idx + 1 : 0;
        }

        private void LateUpdate()
        {
            if (_bones == null || _bones.Length == 0) return;

            _time += Time.deltaTime * waveSpeed;

            if (debugLog && Time.frameCount % 60 == 0)
            {
                Debug.Log($"[DragonSwim] 运行中 帧={Time.frameCount} 骨骼={_bones.Length} 振幅={waveAmplitude} 掰直={straighten}");
            }

            float step = Mathf.PI * 2f / Mathf.Max(0.1f, wavelength);

            // 用首尾骨骼算身体朝向，确保旋转轴垂直于身体长轴
            Vector3 bodyDir = Vector3.right;
            if (_bones.Length > 1 && _bones[0] != null && _bones[_bones.Length - 1] != null)
            {
                bodyDir = _bones[_bones.Length - 1].position - _bones[0].position;
                if (bodyDir.sqrMagnitude < 0.000001f) bodyDir = Vector3.right;
                bodyDir.Normalize();
            }

            Vector3 swingAxis;
            switch (swingMode)
            {
                case SwingMode.AutoHorizontal:
                    // 身体接近垂直时，绕世界 Y 转会变成"绕自身翻滚"，这里自动避开
                    if (Mathf.Abs(Vector3.Dot(bodyDir, Vector3.up)) > 0.85f)
                    {
                        swingAxis = Vector3.Cross(bodyDir, Vector3.forward);
                        if (swingAxis.sqrMagnitude < 0.0001f) swingAxis = Vector3.right;
                        swingAxis.Normalize();
                    }
                    else
                    {
                        swingAxis = Vector3.up;
                    }
                    break;
                case SwingMode.AutoVertical:
                    swingAxis = Vector3.Cross(bodyDir, Vector3.up);
                    if (swingAxis.sqrMagnitude < 0.0001f) swingAxis = Vector3.forward;
                    swingAxis.Normalize();
                    break;
                default:
                    swingAxis = worldWaveAxis.normalized;
                    break;
            }

            for (int i = 0; i < _bones.Length; i++)
            {
                Transform bone = _bones[i];
                if (bone == null) continue;

                Quaternion target = straightenToIdentity
                    ? Quaternion.identity
                    : _captured[i];

                Quaternion relaxed = Quaternion.Slerp(bone.localRotation, target, straighten);

                bone.localRotation = relaxed;

                float angle = waveAmplitude * Mathf.Sin(_time - i * step);
                if (Mathf.Abs(angle) > 0.0001f)
                {
                    bone.rotation = Quaternion.AngleAxis(angle, swingAxis) * bone.rotation;
                }
            }

            if (forceTestBend && _bones.Length > 15 && _bones[15] != null)
            {
                _bones[15].localRotation = _bones[15].localRotation * Quaternion.Euler(0f, 0f, 60f);
            }

            if (bobAmplitude > 0.0001f)
            {
                transform.localPosition = _basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
            }
        }

        [ContextMenu("重新收集骨骼")]
        public void RecaptureBones()
        {
            CollectBones();
            _captured = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++)
                _captured[i] = _bones[i].localRotation;
        }
    }
}
