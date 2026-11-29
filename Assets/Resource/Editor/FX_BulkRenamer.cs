using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 批量改名：把选中的资源重命名为「前缀 + 编号」。
    /// 可选同时修改 prefab 内部根节点的名字（游戏里显示的是这个，不是文件名）。
    /// </summary>
    public class FX_BulkRenamer : EditorWindow
    {
        private string prefix = "FX_WPN_";
        private int startIndex = 1;
        private int digits = 2;
        private bool renamePrefabRoot = true;

        [MenuItem("RXJH/资源工具/5 批量改名（选中资源 → 前缀+编号）", false, 50)]
        public static void Open()
        {
            GetWindow<FX_BulkRenamer>("批量改名");
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("在 Project 窗口选中要改名的资源（prefab / 材质 / 贴图），设置前缀后执行。", MessageType.Info);

            prefix = EditorGUILayout.TextField("前缀", prefix);
            startIndex = Mathf.Max(0, EditorGUILayout.IntField("起始编号", startIndex));
            digits = Mathf.Clamp(EditorGUILayout.IntField("编号位数", digits), 1, 4);
            renamePrefabRoot = EditorGUILayout.Toggle("同时改 prefab 根节点名", renamePrefabRoot);

            var paths = GetSelectedPaths();
            EditorGUILayout.LabelField("选中资源", paths.Length + " 个");

            EditorGUILayout.Space();
            if (GUILayout.Button("预览新名字")) Preview(paths);
            if (GUILayout.Button("执行改名")) Apply(paths);
        }

        private static string[] GetSelectedPaths()
        {
            return Selection.objects
                .Select(AssetDatabase.GetAssetPath)
                .Where(p => !string.IsNullOrEmpty(p) && p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p))
                .OrderBy(p => p)
                .ToArray();
        }

        private string NewBaseName(int index)
        {
            return prefix + (startIndex + index).ToString("D" + digits);
        }

        private void Preview(string[] paths)
        {
            if (paths.Length == 0) { Debug.LogWarning("[改名] 没有选中资源"); return; }
            for (int i = 0; i < paths.Length; i++)
                Debug.Log("[预览] " + Path.GetFileName(paths[i]) + "  ->  " + NewBaseName(i) + Path.GetExtension(paths[i]));
        }

        private void Apply(string[] paths)
        {
            if (paths.Length == 0) { Debug.LogWarning("[改名] 没有选中资源"); return; }

            int ok = 0, fail = 0;

            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                string dir = Path.GetDirectoryName(path).Replace("\\", "/");
                string newName = NewBaseName(i);
                string ext = Path.GetExtension(path);
                string target = dir + "/" + newName + ext;

                if (AssetDatabase.LoadAssetAtPath<Object>(target) != null)
                {
                    Debug.LogWarning("[跳过] 已存在：" + target);
                    fail++;
                    continue;
                }

                string err = AssetDatabase.RenameAsset(path, newName);
                if (!string.IsNullOrEmpty(err))
                {
                    Debug.LogError("[失败] " + path + " : " + err);
                    fail++;
                    continue;
                }

                ok++;
                Debug.Log("[改名] " + Path.GetFileName(path) + "  ->  " + newName + ext);

                if (renamePrefabRoot && ext.Equals(".prefab", System.StringComparison.OrdinalIgnoreCase))
                    TryRenameRoot(target, newName);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[改名] 完成：成功 " + ok + "，失败 " + fail);
        }

        private static void TryRenameRoot(string prefabPath, string newName)
        {
            try
            {
                var contents = PrefabUtility.LoadPrefabContents(prefabPath);
                if (contents == null) return;
                contents.name = newName;
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                PrefabUtility.UnloadPrefabContents(contents);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[改名] 根节点改名失败 " + prefabPath + " : " + e.Message);
            }
        }
    }
}
