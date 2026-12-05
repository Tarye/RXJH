using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 生成无盖圆柱网格（UV 水平绕一圈），用于电路生长等环绕特效。
    /// 菜单：RXJH/特效工具/生成圆柱网格
    /// </summary>
    public static class CylinderMeshBuilder
    {
        private const int Segments = 64;
        private const string Dir = "Assets/RXJH/Art/FX/Meshes";
        private const string Name = "CylinderOpenMesh";

        [MenuItem("RXJH/特效工具/生成圆柱网格", false, 72)]
        [MenuItem("GameObject/RXJH/生成圆柱网格", false, 20)]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir))
                AssetDatabase.CreateFolder("Assets/RXJH/Art/FX", "Meshes");

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= Segments; i++)
            {
                float t = (float)i / Segments;
                float ang = t * Mathf.PI * 2f;
                float x = Mathf.Cos(ang) * 0.5f;
                float z = Mathf.Sin(ang) * 0.5f;

                // 下沿
                verts.Add(new Vector3(x, -0.5f, z));
                uvs.Add(new Vector2(t, 0f));
                normals.Add(new Vector3(x, 0f, z).normalized);

                // 上沿
                verts.Add(new Vector3(x, 0.5f, z));
                uvs.Add(new Vector2(t, 1f));
                normals.Add(new Vector3(x, 0f, z).normalized);
            }

            for (int i = 0; i < Segments; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 2); tris.Add(b + 1); tris.Add(b + 3);
            }

            var mesh = new Mesh { name = Name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            string path = Dir + "/" + Name + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Cylinder] 已生成 " + path + "（" + (Segments * 2) + " 顶点，" + (Segments * 2) + " 三角面）");
        }
    }
}
