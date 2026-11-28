// RXJH 资源工具  (Unity 2022.3 / 内置渲染管线)
// 安装位置：Assets/Editor/RXJHAssetTools.cs
// 菜单：RXJH/资源工具/
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace RXJH.Tools
{
    public static class RXJHAssetTools
    {
        private const string MenuRoot = "RXJH/资源工具/";
        private const string PlanFile = "重命名计划.csv";

        private static string ProjectRoot
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); }
        }

        private static string DocsDir
        {
            get
            {
                string d = Path.Combine(ProjectRoot, "Docs");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        // ---------------- 1. 命名体检 ----------------
        [MenuItem(MenuRoot + "1 命名体检（Console + CSV）", false, 10)]
        public static void AuditNaming()
        {
            string[] folders = SelectedFolders();
            string[] guids = AssetDatabase.FindAssets("t:Object", folders);
            var rows = new List<string>();
            var byName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            int scanned = 0;
            int issues = 0;

            try
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    if (i % 100 == 0)
                        EditorUtility.DisplayProgressBar("命名体检", "扫描中…", (float)i / Mathf.Max(1, guids.Length));

                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/")) continue;

                    bool isFolder = AssetDatabase.IsValidFolder(path);
                    string fileName = Path.GetFileName(path);
                    string baseName = isFolder ? fileName : Path.GetFileNameWithoutExtension(fileName);
                    string ext = isFolder ? "" : Path.GetExtension(fileName).ToLowerInvariant();
                    scanned++;

                    if (!isFolder)
                    {
                        string key = baseName.ToLowerInvariant() + ext;
                        if (!byName.ContainsKey(key)) byName[key] = new List<string>();
                        byName[key].Add(path);
                    }

                    var found = new List<string>();
                    if (baseName.Contains(" ")) found.Add("含空格");
                    if (Regex.IsMatch(baseName, "[^\\x20-\\x7E]")) found.Add("含非ASCII字符");
                    if (Regex.IsMatch(baseName, "[\\[\\]\\(\\){}\\#%&'\"=+,;]")) found.Add("含特殊字符");
                    if (baseName.Length > 40) found.Add("名字过长");
                    if (baseName.StartsWith("@")) found.Add("@开头缺模型名前缀");
                    if (baseName.StartsWith("_")) found.Add("下划线开头");

                    if (found.Count == 0) continue;
                    issues++;
                    rows.Add(Csv(path, string.Join("|", found), Sanitize(baseName)));
                }

                foreach (KeyValuePair<string, List<string>> kv in byName)
                {
                    if (kv.Value.Count < 2) continue;
                    foreach (string p in kv.Value)
                    {
                        issues++;
                        rows.Add(Csv(p, "重名(" + kv.Value.Count + "处)", ""));
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            string csvPath = Path.Combine(DocsDir, "命名体检_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv");
            File.WriteAllText(csvPath, "path,issue,suggestion" + Environment.NewLine + string.Join(Environment.NewLine, rows), new UTF8Encoding(true));

            Debug.Log("[命名体检] 扫描 " + scanned + " 个资源，发现 " + issues + " 处问题。报告已写入：" + csvPath);
            if (rows.Count > 0) Debug.Log("[命名体检] 前 20 条：\n" + string.Join("\n", rows.Take(20)));
        }

        // ---------------- 2. 按 CSV 重命名 ----------------
        [MenuItem(MenuRoot + "2 按 CSV 重命名（默认只预览）", false, 20)]
        public static void RenameFromPlan()
        {
            string planPath = Path.Combine(DocsDir, PlanFile);
            if (!File.Exists(planPath))
            {
                EditorUtility.DisplayDialog("找不到重命名计划", planPath, "知道了");
                return;
            }

            var plan = new List<string[]>();
            var skipped = new List<string>();
            foreach (string raw in File.ReadAllLines(planPath, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string[] cols = SplitCsv(raw);
                if (cols.Length < 3) continue;
                if (cols[0].Trim().Equals("path", StringComparison.OrdinalIgnoreCase)) continue;

                string path = cols[0].Trim().Replace("\\", "/");
                string newName = cols[2].Trim();
                if (path.Length == 0 || newName.Length == 0) continue;

                if (!File.Exists(Path.Combine(ProjectRoot, path))) { skipped.Add(path + "  (磁盘上找不到)"); continue; }
                if (Path.GetFileNameWithoutExtension(path) == newName) continue;
                plan.Add(new[] { path, newName });
            }

            if (plan.Count == 0)
            {
                EditorUtility.DisplayDialog("没有需要改的", "计划里没有有效条目。", "好");
                return;
            }

            string preview = string.Join("\n", plan.Take(12).Select(p => Path.GetFileName(p[0]) + "   ->   " + p[1]));
            bool go = EditorUtility.DisplayDialog(
                "按 CSV 重命名",
                "有效条目 " + plan.Count + " 条，跳过 " + skipped.Count + " 条。\n\n" + preview + "\n…\n\n执行前请先保存场景（Ctrl+S）。",
                "执行", "只预览");

            if (!go)
            {
                foreach (string s in skipped) Debug.LogWarning("[重命名-跳过] " + s);
                foreach (string[] p in plan) Debug.Log("[重命名-预览] " + p[0] + "   ->   " + p[1]);
                return;
            }

            AssetDatabase.SaveAssets();
            int ok = 0;
            int fail = 0;
            foreach (string[] item in plan)
            {
                string path = item[0];
                string newName = item[1];
                string dir = Path.GetDirectoryName(path);
                if (dir != null) dir = dir.Replace("\\", "/");
                string target = dir + "/" + newName + Path.GetExtension(path);
                if (File.Exists(Path.Combine(ProjectRoot, target)))
                {
                    Debug.LogWarning("[重命名-冲突] 已存在：" + target + "，跳过 " + path);
                    fail++;
                    continue;
                }

                string err = AssetDatabase.RenameAsset(path, newName);
                if (string.IsNullOrEmpty(err))
                {
                    ok++;
                    Debug.Log("[重命名] " + path + "   ->   " + newName);
                }
                else
                {
                    fail++;
                    Debug.LogError("[重命名-失败] " + path + " : " + err);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[重命名] 完成：成功 " + ok + "，失败 " + fail);
        }

        // ---------------- 3. 贴图导入规范 ----------------
        [MenuItem(MenuRoot + "3 贴图导入规范（对选中文件夹）", false, 30)]
        public static void NormalizeTextures()
        {
            string[] folders = SelectedFolders();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", folders);
            if (guids.Length == 0)
            {
                Debug.LogWarning("[贴图规范] 选中范围内没有贴图。");
                return;
            }

            bool go = EditorUtility.DisplayDialog(
                "贴图导入规范",
                "将对 " + guids.Length + " 张贴图应用特效用设置：\n" +
                "Type=Default  sRGB=True  Alpha Is Transparency=True\n" +
                "Mipmap=False  Wrap=Clamp  MaxSize=1024  压缩=High Quality\n" +
                "（名字以 _N 结尾的按法线贴图处理）\n\n继续？",
                "继续", "取消");
            if (!go) return;

            int changed = 0;
            try
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    if (i % 20 == 0)
                        EditorUtility.DisplayProgressBar("贴图导入规范", "处理中…", (float)i / guids.Length);

                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;

                    bool isNormal = ti.textureType == TextureImporterType.NormalMap ||
                                    Path.GetFileNameWithoutExtension(path).EndsWith("_N", StringComparison.OrdinalIgnoreCase);

                    ti.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    ti.sRGBTexture = !isNormal;
                    ti.alphaIsTransparency = !isNormal;
                    ti.mipmapEnabled = false;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.maxTextureSize = 1024;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Debug.Log("[贴图规范] 已更新 " + changed + " 张贴图。");
        }

        // ---------------- 4. 材质检查 ----------------
        [MenuItem(MenuRoot + "4 材质检查（丢 shader / 丢贴图）", false, 40)]
        public static void CheckMaterials()
        {
            string[] folders = SelectedFolders();
            string[] guids = AssetDatabase.FindAssets("t:Material", folders);
            int bad = 0;

            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                string msg = null;
                if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                {
                    msg = "shader 丢失（多半是 URP/HDRP 材质放进了 Built-in 项目）";
                }
                else
                {
                    var empty = new List<string>();
                    foreach (string pn in mat.GetTexturePropertyNames())
                    {
                        if (pn != "_MainTex" && pn != "_BaseMap" && pn != "_BumpMap" && pn != "_EmissionMap") continue;
                        if (mat.GetTexture(pn) == null) empty.Add(pn);
                    }
                    if (empty.Count > 0) msg = "贴图为空：" + string.Join(",", empty);
                }

                if (msg == null) continue;
                bad++;
                Debug.LogWarning("[材质] " + path + "  " + msg, mat);
            }

            Debug.Log("[材质检查] 共 " + guids.Length + " 个材质，异常 " + bad + " 个。");
        }

        // ---------------- 辅助 ----------------
        private static string[] SelectedFolders()
        {
            var set = new List<string>();
            foreach (UnityEngine.Object obj in Selection.objects)
            {
                string p = AssetDatabase.GetAssetPath(obj);
                if (string.IsNullOrEmpty(p)) continue;
                if (AssetDatabase.IsValidFolder(p)) { set.Add(p); continue; }
                string d = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(d)) set.Add(d.Replace("\\", "/"));
            }
            if (set.Count == 0) set.Add("Assets");
            return set.Distinct().ToArray();
        }

        private static string Sanitize(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_' || c == '-' || c == '.';
                sb.Append(ok ? c : '_');
            }
            string s = Regex.Replace(sb.ToString(), "_{2,}", "_").Trim('_', '.', '-');
            return s.Length == 0 ? "asset" : s;
        }

        private static string Csv(params string[] cells)
        {
            return string.Join(",", cells.Select(c => "\"" + (c ?? "").Replace("\"", "\"\"") + "\""));
        }

        private static string[] SplitCsv(string line)
        {
            var parts = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            foreach (char c in line)
            {
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (c == ',' && !inQuotes) { parts.Add(sb.ToString()); sb.Length = 0; continue; }
                sb.Append(c);
            }
            parts.Add(sb.ToString());
            return parts.ToArray();
        }
    }
}
