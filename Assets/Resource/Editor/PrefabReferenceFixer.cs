using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 修正预制体引用：把预制体里指向 Art 之外的引用，改为指向 Art 下的同名副本。
    /// 采用「从引用反查」的方式，不依赖原文件唯一性。
    /// 菜单：RXJH/工具/修正预制体引用
    /// </summary>
    public static class PrefabReferenceFixer
    {
        private const string PrefabDir = "Assets/Art/Effect/Prefabs";
        private const string ArtRoot = "Assets/Art";

        [MenuItem("RXJH/工具/修正预制体引用", false, 93)]
        public static void Fix()
        {
            var guidToPath = BuildGuidToPath();
            var artByName = BuildArtIndex();

            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir })
                                       .Select(AssetDatabase.GUIDToAssetPath)
                                       .ToList();

            if (prefabs.Count == 0) { Debug.LogWarning("[修正] " + PrefabDir + " 下没有预制体"); return; }

            foreach (var pf in prefabs)
            {
                string abs = Path.GetFullPath(pf);
                string text = File.ReadAllText(abs);
                var guids = Regex.Matches(text, "[0-9a-f]{32}").Cast<Match>().Select(m => m.Value).Distinct();
                int changed = 0;

                foreach (var g in guids)
                {
                    if (g.StartsWith("00000000")) continue;
                    if (!guidToPath.TryGetValue(g, out var path)) continue;
                    if (path.StartsWith(ArtRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    if (path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) continue;   // 脚本不动

                    string name = Path.GetFileName(path);
                    if (!artByName.TryGetValue(name, out var artPath)) continue;
                    string newGuid = AssetDatabase.AssetPathToGUID(artPath);
                    if (string.IsNullOrEmpty(newGuid) || newGuid == g) continue;

                    string replaced = text.Replace(g, newGuid);
                    if (replaced != text) { text = replaced; changed++; }
                }

                if (changed > 0)
                {
                    File.WriteAllText(abs, text);
                    Debug.Log("[修正] " + pf + " 改写 " + changed + " 处引用");
                }
                else
                {
                    Debug.Log("[修正] " + pf + " 无需修改");
                }
            }

            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
        }

        private static Dictionary<string, string> BuildGuidToPath()
        {
            var map = new Dictionary<string, string>();
            string root = Path.GetFullPath(".");
            foreach (var m in Directory.GetFiles(Path.GetFullPath("Assets"), "*.meta", SearchOption.AllDirectories))
            {
                string asset = m.Substring(0, m.Length - 5);
                if (!File.Exists(asset)) continue;
                var mm = Regex.Match(File.ReadAllText(m), "guid: ([0-9a-f]{32})");
                if (mm.Success)
                {
                    string rel = asset.Substring(root.Length + 1).Replace("\\", "/");
                    map[mm.Groups[1].Value] = rel;
                }
            }
            return map;
        }

        private static Dictionary<string, string> BuildArtIndex()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string root = Path.GetFullPath(ArtRoot);
            foreach (var f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                if (f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string name = Path.GetFileName(f);
                if (!map.ContainsKey(name)) map[name] = Path.GetFullPath(".").Length > 0
                    ? f.Substring(Path.GetFullPath(".").Length + 1).Replace("\\", "/")
                    : f;
            }
            return map;
        }
    }
}
