using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 给选中的粒子系统填充"残缺线框几何体"。
    /// 不依赖 ParticleSystemRenderer.meshes API（不同版本名字不同），直接用序列化属性写。
    /// </summary>
    public static class AssignWireMeshes
    {
        private static readonly string[] Names =
        {
            "WireCubeBrokenA",
            "WireCubeBrokenB",
            "WireOctaBrokenA",
            "WireOctaBrokenB",
            "WireTetraBrokenA",
            "WireTetraBrokenB",
            "WireTriPrismBrokenA",
            "WireHexPrismBrokenA",
            "WireHexPrismBrokenB"
        };

        [MenuItem("RXJH/特效工具/给选中粒子填充残缺线框", false, 71)]
        public static void Fill()
        {
            int count = 0;
            foreach (var obj in Selection.objects)
            {
                var go = obj as GameObject;
                if (go == null) continue;

                var r = go.GetComponent<ParticleSystemRenderer>();
                if (r == null) continue;

                var list = new List<Mesh>();
                foreach (var n in Names)
                {
                    string path = "Assets/RXJH/Art/FX/Meshes/" + n + ".asset";
                    var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (m != null) list.Add(m);
                    else Debug.LogWarning("[WireMesh] 缺少：" + path);
                }

                if (list.Count == 0)
                {
                    Debug.LogWarning("[WireMesh] " + go.name + " 找不到线框 Mesh，请先跑生成菜单");
                    continue;
                }

                Undo.RecordObject(r, "Fill wire meshes");

                r.renderMode = ParticleSystemRenderMode.Mesh;

                var so = new SerializedObject(r);
                var arr = so.FindProperty("m_Meshes");
                if (arr == null || !arr.isArray)
                {
                    Debug.LogWarning("[WireMesh] 这个版本的序列化字段不叫 m_Meshes，请手动拖入");
                    continue;
                }

                arr.arraySize = list.Count;
                for (int i = 0; i < list.Count; i++)
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];

                var dist = so.FindProperty("m_MeshDistribution");
                if (dist != null) dist.intValue = 0;   // 0 = Uniform Random

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(r);

                count++;
                Debug.Log("[WireMesh] " + go.name + " → 已填入 " + list.Count + " 个 Mesh");
            }

            if (count == 0)
                Debug.LogWarning("[WireMesh] 请先在 Hierarchy 选中带 ParticleSystemRenderer 的物体");
            else
                SceneView.RepaintAll();
        }
    }
}
