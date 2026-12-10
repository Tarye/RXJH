using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 场景依赖报告：列出选中场景（或 Out_scenes 下所有场景）依赖的全部资源，
    /// 按类型分组、统计体积，并高亮"脚本 / Shader"这类导出有风险的文件。
    /// 菜单：RXJH/工具/场景依赖报告
    /// </summary>
    public static class AssetDependencyReport
    {
        [MenuItem("RXJH/工具/场景依赖报告", false, 80)]
        public static void Report()
        {
            var scenes = new List<string>();

            foreach (var obj in Selection.objects)
            {
                string p = AssetDatabase.GetAssetPath(obj);
                if (p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    scenes.Add(p);
            }

            // 没选场景时，扫描 Out_scenes 下全部
            if (scenes.Count == 0)
            {
                string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Out_scenes" });
                foreach (var g in guids)
                    scenes.Add(AssetDatabase.GUIDToAssetPath(g));
            }

            if (scenes.Count == 0)
            {
                Debug.LogWarning("[依赖报告] 没有找到场景，请选中 .unity 文件或确认 Assets/Out_scenes 存在");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("场景依赖报告  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();

            long grandTotal = 0;
            var allDeps = new HashSet<string>();

            foreach (var scene in scenes)
            {
                string[] deps = AssetDatabase.GetDependencies(scene, true);
                var byExt = new Dictionary<string, List<string>>();
                long total = 0;

                foreach (var d in deps)
                {
                    if (d == scene) continue;
                    if (!d.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;

                    string ext = Path.GetExtension(d).ToLowerInvariant();
                    if (string.IsNullOrEmpty(ext)) ext = "(无扩展名)";
                    if (!byExt.ContainsKey(ext)) byExt[ext] = new List<string>();
                    byExt[ext].Add(d);
                    allDeps.Add(d);

                    string full = Path.GetFullPath(d);
                    if (File.Exists(full)) total += new FileInfo(full).Length;
                }

                grandTotal += total;
                sb.AppendLine("========================================");
                sb.AppendLine("场景：" + scene);
                sb.AppendLine("依赖文件数：" + deps.Length + "   体积：" + FormatSize(total));
                sb.AppendLine("========================================");

                foreach (var kv in byExt.OrderByDescending(k => k.Value.Count))
                {
                    long size = kv.Value.Sum(f => File.Exists(Path.GetFullPath(f)) ? new FileInfo(Path.GetFullPath(f)).Length : 0);
                    sb.AppendLine();
                    sb.AppendLine("[" + kv.Key + "]  " + kv.Value.Count + " 个   " + FormatSize(size));
                    foreach (var f in kv.Value.OrderBy(x => x))
                        sb.AppendLine("    " + f);
                }
                sb.AppendLine();
            }

            // 风险提示
            sb.AppendLine("========================================");
            sb.AppendLine("风险提示");
            sb.AppendLine("========================================");

            var scripts = allDeps.Where(d => d.EndsWith(".cs")).ToList();
            var shaders = allDeps.Where(d => d.EndsWith(".shader")).ToList();
            var thirdParty = allDeps.Where(d => d.StartsWith("Assets/Resource/", StringComparison.OrdinalIgnoreCase)).ToList();

            sb.AppendLine();
            sb.AppendLine("① 脚本 " + scripts.Count + " 个（客户工程若没有这些类，预制体会 Missing Script）：");
            foreach (var s in scripts.OrderBy(x => x)) sb.AppendLine("    " + s);

            sb.AppendLine();
            sb.AppendLine("② Shader " + shaders.Count + " 个（需确认客户工程是否支持自定义 shader）：");
            foreach (var s in shaders.OrderBy(x => x)) sb.AppendLine("    " + s);

            sb.AppendLine();
            sb.AppendLine("③ 来自 Assets/Resource 的第三方资源 " + thirdParty.Count + " 个（体积/版权/依赖最多）");

            sb.AppendLine();
            sb.AppendLine("合计依赖（去重）：" + allDeps.Count + " 个文件，" + FormatSize(grandTotal));

            string outPath = Path.Combine(Application.dataPath, "../场景依赖报告.txt");
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));

            Debug.Log("[依赖报告] 已生成：" + Path.GetFullPath(outPath) + "\n" + sb);
            EditorUtility.RevealInFinder(Path.GetFullPath(outPath));
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("F1") + " KB";
            return (bytes / 1024.0 / 1024.0).ToString("F2") + " MB";
        }
    }
}
