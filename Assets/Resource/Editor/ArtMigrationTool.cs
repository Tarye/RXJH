using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 把 Role_1 / weapon_1 的依赖复制到 Assets/Art 规范路径，
    /// 并改写副本内的 GUID 引用，使其完全独立于原始文件。
    /// 菜单：RXJH/工具/复制依赖到 Art（预演 / 执行）
    /// </summary>
    public static class ArtMigrationTool
    {
        private const string Root = "Assets/Art";

        private static readonly Dictionary<string, string> FolderByExt = new Dictionary<string, string>
        {
            { ".png", "Assets/Art/Texture/Effect" },
            { ".tga", "Assets/Art/Texture/Effect" },
            { ".jpg", "Assets/Art/Texture/Effect" },
            { ".jpeg", "Assets/Art/Texture/Effect" },
            { ".psd", "Assets/Art/Texture/Effect" },
            { ".exr", "Assets/Art/Texture/Effect" },
            { ".mat", "Assets/Art/Effect/Material" },
            { ".shader", "Assets/Art/Effect/Shader" },
            { ".cginc", "Assets/Art/Effect/Shader" },
            { ".fbx", "Assets/Art/Models/Weapon" },
            { ".obj", "Assets/Art/Models/Weapon" },
            { ".asset", "Assets/Art/Models/Weapon" },
            { ".anim", "Assets/Art/Effect/Anim" },
            { ".controller", "Assets/Art/Effect/Anim" },
        };

        [MenuItem("RXJH/工具/复制依赖到 Art（预演）", false, 90)]
        public static void DryRun() { Run(true); }

        [MenuItem("RXJH/工具/复制依赖到 Art（执行）", false, 91)]
        public static void Execute() { Run(false); }

        private static void Run(bool dryRun)
        {
            var scenes = new List<string>();
            foreach (var obj in Selection.objects)
            {
                string p = AssetDatabase.GetAssetPath(obj);
                if (p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) scenes.Add(p);
            }
            if (scenes.Count == 0)
            {
                foreach (var g in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Out_scenes" }))
                    scenes.Add(AssetDatabase.GUIDToAssetPath(g));
            }
            if (scenes.Count == 0) { Debug.LogWarning("[复制] 没找到场景"); return; }

            var deps = new HashSet<string>();
            foreach (var s in scenes)
                foreach (var d in AssetDatabase.GetDependencies(s, true))
                    if (d.StartsWith("Assets/") && !d.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                        deps.Add(d);

            var plan = new List<(string src, string dst)>();
            var usedDst = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var src in deps.OrderBy(x => x))
            {
                string ext = Path.GetExtension(src).ToLowerInvariant();
                if (ext == ".cs") continue;   // 脚本不复制，避免同名类冲突
                string folder = FolderByExt.TryGetValue(ext, out var f) ? f : "Assets/Art/Effect/Misc";
                string fileName = Path.GetFileName(src);
                string dst = folder + "/" + fileName;

                if (!usedDst.Add(dst))
                {
                    string name = Path.GetFileNameWithoutExtension(fileName);
                    dst = folder + "/" + name + "_dup" + usedDst.Count + ext;
                    usedDst.Add(dst);
                }
                plan.Add((src, dst));
            }

            var sb = new StringBuilder();
            sb.AppendLine((dryRun ? "【预演】" : "【执行】") + "依赖复制到 " + Root + "，共 " + plan.Count + " 个文件");
            foreach (var p in plan) sb.AppendLine("  " + p.src + "\n    → " + p.dst);
            Debug.Log(sb.ToString());

            if (dryRun) return;

            // ---------- 1. 复制文件（不复制 .meta，让 Unity 重新分配 GUID）----------
            var copied = new List<(string src, string dst)>();
            foreach (var (src, dst) in plan)
            {
                try
                {
                    string absDst = Path.GetFullPath(dst);
                    if (File.Exists(absDst)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(absDst));
                    File.Copy(Path.GetFullPath(src), absDst);
                    copied.Add((src, dst));
                }
                catch (Exception e) { Debug.LogWarning("[复制] 失败 " + src + " : " + e.Message); }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // ---------- 2. 建立 GUID 映射 ----------
            var map = new Dictionary<string, string>();
            foreach (var (src, dst) in copied)
            {
                string srcGuid = GetGuid(src);
                string dstGuid = GetGuid(dst);
                if (!string.IsNullOrEmpty(srcGuid) && !string.IsNullOrEmpty(dstGuid) && srcGuid != dstGuid)
                    map[srcGuid] = dstGuid;
            }

            // ---------- 3. 改写副本内部的 GUID 引用 ----------
            int patched = 0;
            var textExt = new HashSet<string> { ".mat", ".prefab", ".asset", ".anim", ".controller" };
            foreach (var (_, dst) in copied)
            {
                if (!textExt.Contains(Path.GetExtension(dst).ToLowerInvariant())) continue;
                string abs = Path.GetFullPath(dst);
                try
                {
                    string text = File.ReadAllText(abs);
                    string result = Regex.Replace(text, "[0-9a-f]{32}", m =>
                        map.TryGetValue(m.Value, out var ng) ? ng : m.Value);
                    if (result != text) { File.WriteAllText(abs, result); patched++; }
                }
                catch (Exception e) { Debug.LogWarning("[复制] 改写失败 " + dst + " : " + e.Message); }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            Debug.Log("[复制] 完成：复制 " + copied.Count + " 个文件，改写引用 " + patched + " 个。请检查 " + Root);
        }

        private static string GetGuid(string assetPath)
        {
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (!string.IsNullOrEmpty(guid)) return guid;
            string meta = Path.GetFullPath(assetPath) + ".meta";
            if (!File.Exists(meta)) return null;
            var m = Regex.Match(File.ReadAllText(meta), "guid: ([0-9a-f]{32})");
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}