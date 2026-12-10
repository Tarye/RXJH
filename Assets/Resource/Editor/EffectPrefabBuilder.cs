using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 把场景里的特效对象生成 Prefab，放到 Assets/Art/Effect/Prefabs，
    /// 并把内部引用从 Resource 原件重定向到 Art 副本。
    /// 菜单：RXJH/工具/生成特效预制体
    /// </summary>
    public static class EffectPrefabBuilder
    {
        private const string OutDir = "Assets/Art/Effect/Prefabs";

        private static readonly (string scene, string obj, string prefab)[] Jobs =
        {
            ("Assets/Out_scenes/Role_1.unity",   "FX_Aura_2",    "ef_aura_01"),
            ("Assets/Out_scenes/weapon_1.unity", "Projectile 4", "ef_projectile_01"),
        };

        [MenuItem("RXJH/工具/生成特效预制体", false, 92)]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art/Effect/Prefabs"))
                AssetDatabase.CreateFolder("Assets/Art/Effect", "Prefabs");

            var map = BuildGuidMap();
            Debug.Log("[Prefab] 建立了 " + map.Count + " 条引用映射");

            foreach (var job in Jobs)
            {
                if (!File.Exists(job.scene)) { Debug.LogWarning("[Prefab] 场景不存在 " + job.scene); continue; }

                var scene = EditorSceneManager.OpenScene(job.scene, OpenSceneMode.Additive);
                var target = FindDeep(scene.GetRootGameObjects(), job.obj);
                if (target == null)
                {
                    Debug.LogWarning("[Prefab] 场景 " + job.scene + " 里找不到 " + job.obj);
                    EditorSceneManager.CloseScene(scene, true);
                    continue;
                }

                string dst = OutDir + "/" + job.prefab + ".prefab";
                var saved = PrefabUtility.SaveAsPrefabAsset(target, dst);
                EditorSceneManager.CloseScene(scene, true);

                if (saved == null) { Debug.LogError("[Prefab] 保存失败 " + dst); continue; }

                int changed = Repoint(dst, map);
                Debug.Log("[Prefab] 生成 " + dst + "（改写引用 " + changed + " 处）");
            }

            AssetDatabase.Refresh();
            AssetDatabase.SaveAssets();
        }

        private static GameObject FindDeep(GameObject[] roots, string name)
        {
            foreach (var r in roots)
            {
                var found = FindDeep(r.transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        // 建立「原文件 GUID → Art 副本 GUID」映射（按文件名唯一匹配）
        private static Dictionary<string, string> BuildGuidMap()
        {
            string assetsRoot = Path.GetFullPath("Assets");
            string artRoot = Path.GetFullPath("Assets/Art");

            var byName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(assetsRoot, "*", SearchOption.AllDirectories))
            {
                if (f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string n = Path.GetFileName(f);
                if (!byName.ContainsKey(n)) byName[n] = new List<string>();
                byName[n].Add(f);
            }

            var map = new Dictionary<string, string>();
            foreach (var artFile in Directory.GetFiles(artRoot, "*", SearchOption.AllDirectories))
            {
                if (artFile.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                string n = Path.GetFileName(artFile);
                if (!byName.TryGetValue(n, out var list)) continue;

                var originals = list.Where(p => !p.StartsWith(artRoot, StringComparison.OrdinalIgnoreCase)).ToList();
                if (originals.Count != 1) continue;   // 有歧义就跳过

                string oldGuid = ReadGuid(originals[0] + ".meta");
                string newGuid = ReadGuid(artFile + ".meta");
                if (!string.IsNullOrEmpty(oldGuid) && !string.IsNullOrEmpty(newGuid) && oldGuid != newGuid)
                    map[oldGuid] = newGuid;
            }
            return map;
        }

        private static string ReadGuid(string metaPath)
        {
            if (!File.Exists(metaPath)) return null;
            var m = Regex.Match(File.ReadAllText(metaPath), "guid: ([0-9a-f]{32})");
            return m.Success ? m.Groups[1].Value : null;
        }

        private static int Repoint(string prefabPath, Dictionary<string, string> map)
        {
            string abs = Path.GetFullPath(prefabPath);
            if (!File.Exists(abs) || map.Count == 0) return 0;
            string text = File.ReadAllText(abs);
            int count = 0;
            string result = Regex.Replace(text, "[0-9a-f]{32}", m =>
            {
                if (map.TryGetValue(m.Value, out var ng)) { count++; return ng; }
                return m.Value;
            });
            if (count > 0) File.WriteAllText(abs, result);
            return count;
        }
    }
}
