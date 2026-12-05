using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 生成 8 个"残缺"线框几何体 Mesh 资产（全部带缺口，没有完整形状）。
    /// 菜单：RXJH/特效工具/生成残缺线框几何体
    /// </summary>
    public static class WireCubeMeshBuilder
    {
        private const float Thickness = 0.035f;
        private const string Dir = "Assets/RXJH/Art/FX/Meshes";

        [MenuItem("RXJH/特效工具/生成残缺线框几何体", false, 70)]
        public static void BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Dir))
                AssetDatabase.CreateFolder("Assets/RXJH/Art/FX", "Meshes");

            // ---------- 立方体 ----------
            var cube = new Vector3[8];
            for (int i = 0; i < 8; i++)
                cube[i] = new Vector3((i & 1) == 0 ? -0.5f : 0.5f,
                                      (i & 2) == 0 ? -0.5f : 0.5f,
                                      (i & 4) == 0 ? -0.5f : 0.5f);
            var cubeEdges = new List<int[]>();
            for (int a = 0; a < 8; a++)
                for (int b = a + 1; b < 8; b++)
                {
                    Vector3 d = cube[b] - cube[a];
                    int diff = 0;
                    if (Mathf.Abs(d.x) > 0.001f) diff++;
                    if (Mathf.Abs(d.y) > 0.001f) diff++;
                    if (Mathf.Abs(d.z) > 0.001f) diff++;
                    if (diff == 1) cubeEdges.Add(new[] { a, b });
                }
            SaveBroken("WireCubeBrokenA", cube, cubeEdges, new[] { 0, 3, 6 });
            SaveBroken("WireCubeBrokenB", cube, cubeEdges, new[] { 1, 4, 7, 10, 2 });

            // ---------- 八面体 ----------
            var octa = new[]
            {
                new Vector3( 0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 0f),
                new Vector3( 0f, 0.5f, 0f), new Vector3( 0f,-0.5f, 0f),
                new Vector3( 0f, 0f, 0.5f), new Vector3( 0f, 0f,-0.5f)
            };
            var octaEdges = new List<int[]>
            {
                new[]{0,2}, new[]{0,3}, new[]{0,4}, new[]{0,5},
                new[]{1,2}, new[]{1,3}, new[]{1,4}, new[]{1,5},
                new[]{2,4}, new[]{2,5}, new[]{3,4}, new[]{3,5}
            };
            SaveBroken("WireOctaBrokenA", octa, octaEdges, new[] { 2, 6, 10 });
            SaveBroken("WireOctaBrokenB", octa, octaEdges, new[] { 1, 4, 7, 11, 0 });

            // ---------- 四面体 ----------
            float s = 0.42f;
            var tetra = new[]
            {
                new Vector3( s, s, s), new Vector3( s,-s,-s),
                new Vector3(-s, s,-s), new Vector3(-s,-s, s)
            };
            var tetraEdges = new List<int[]>
            {
                new[]{0,1}, new[]{0,2}, new[]{0,3},
                new[]{1,2}, new[]{1,3}, new[]{2,3}
            };
            SaveBroken("WireTetraBrokenA", tetra, tetraEdges, new[] { 1, 4 });
            SaveBroken("WireTetraBrokenB", tetra, tetraEdges, new[] { 0, 3, 5 });

            // ---------- 三棱柱 ----------
            var prism = new Vector3[6];
            for (int i = 0; i < 3; i++)
            {
                float ang = Mathf.Deg2Rad * (90f + i * 120f);
                float px = Mathf.Cos(ang) * 0.5f;
                float pz = Mathf.Sin(ang) * 0.5f;
                prism[i] = new Vector3(px, -0.5f, pz);
                prism[i + 3] = new Vector3(px, 0.5f, pz);
            }
            var prismEdges = new List<int[]>
            {
                new[]{0,1}, new[]{1,2}, new[]{2,0},
                new[]{3,4}, new[]{4,5}, new[]{5,3},
                new[]{0,3}, new[]{1,4}, new[]{2,5}
            };
            SaveBroken("WireTriPrismBrokenA", prism, prismEdges, new[] { 0, 3, 6 });

            // ---------- 六棱柱 ----------
            var hex = new Vector3[12];
            for (int i = 0; i < 6; i++)
            {
                float ang = Mathf.Deg2Rad * (i * 60f);
                float px = Mathf.Cos(ang) * 0.5f;
                float pz = Mathf.Sin(ang) * 0.5f;
                hex[i] = new Vector3(px, -0.5f, pz);
                hex[i + 6] = new Vector3(px, 0.5f, pz);
            }
            var hexEdges = new List<int[]>();
            for (int i = 0; i < 6; i++)
            {
                hexEdges.Add(new[] { i, (i + 1) % 6 });
                hexEdges.Add(new[] { i + 6, ((i + 1) % 6) + 6 });
                hexEdges.Add(new[] { i, i + 6 });
            }
            SaveBroken("WireHexPrismBrokenA", hex, hexEdges, new[] { 0, 4, 8, 12 });
            SaveBroken("WireHexPrismBrokenB", hex, hexEdges, new[] { 2, 5, 9, 13, 16 });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[WireMesh] 已生成 8 个残缺线框几何体到 " + Dir);
        }

        private static void SaveBroken(string name, Vector3[] pts, List<int[]> edges, int[] removeIdx)
        {
            var keep = new List<int[]>();
            var skip = new HashSet<int>(removeIdx);
            for (int i = 0; i < edges.Count; i++)
                if (!skip.Contains(i)) keep.Add(edges[i]);

            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (var e in keep)
                AddBar(verts, tris, pts[e[0]], pts[e[1]], Thickness);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string path = Dir + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
        }

        private static void AddBar(List<Vector3> verts, List<int> tris, Vector3 from, Vector3 to, float h)
        {
            Vector3 dir = (to - from).normalized;
            Vector3 helper = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 n1 = Vector3.Cross(dir, helper).normalized * h;
            Vector3 n2 = Vector3.Cross(dir, n1).normalized * h;

            int baseIndex = verts.Count;
            verts.Add(from - n1 - n2);
            verts.Add(to - n1 - n2);
            verts.Add(to + n1 - n2);
            verts.Add(from + n1 - n2);
            verts.Add(from - n1 + n2);
            verts.Add(to - n1 + n2);
            verts.Add(to + n1 + n2);
            verts.Add(from + n1 + n2);

            AddQuad(tris, baseIndex, 0, 1, 2, 3);
            AddQuad(tris, baseIndex, 4, 5, 6, 7);
            AddQuad(tris, baseIndex, 0, 1, 5, 4);
            AddQuad(tris, baseIndex, 3, 2, 6, 7);
        }

        private static void AddQuad(List<int> tris, int baseIndex, int i0, int i1, int i2, int i3)
        {
            tris.Add(baseIndex + i0); tris.Add(baseIndex + i1); tris.Add(baseIndex + i2);
            tris.Add(baseIndex + i0); tris.Add(baseIndex + i2); tris.Add(baseIndex + i3);
        }
    }
}
