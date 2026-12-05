using System.IO;
using UnityEditor;
using UnityEngine;

namespace RXJH.EditorTools
{
    /// <summary>
    /// 一键生成"凤凰盘旋向上"武器特效（7 层结构）。
    /// 菜单：RXJH/特效工具/创建凤凰盘旋特效（7 层）
    /// </summary>
    public static class PhoenixFXBuilder
    {
        private const string TexDir = "Assets/RXJH/Art/FX/Textures";
        private const string MatDir = "Assets/RXJH/Material";
        private const string PrefabDir = "Assets/RXJH/FX/Weapon";

        [MenuItem("RXJH/特效工具/创建凤凰盘旋特效（7 层）", false, 60)]
        public static void Build()
        {
            EnsureFolder(MatDir);
            EnsureFolder(PrefabDir);

            var mFeather = MakeMat("MAT_FX_Phoenix_Feather", "TEX_FX_Feather_01", new Color(2.4f, 1.3f, 0.45f, 1f), 5, 1);
            var mFeather2 = MakeMat("MAT_FX_Phoenix_Feather_Soft", "TEX_FX_Feather_01", new Color(1.2f, 0.75f, 0.35f, 1f), 5, 1);
            var mStreak = MakeMat("MAT_FX_Phoenix_Streak", "TEX_FX_Streak_01", new Color(1.6f, 1.1f, 0.6f, 1f), 5, 1);
            var mGlow = MakeMat("MAT_FX_Phoenix_Glow", "TEX_FX_Glow_01", new Color(1.8f, 0.9f, 0.35f, 1f), 5, 1);
            var mEmber = MakeMat("MAT_FX_Phoenix_Ember", "TEX_FX_Ember_01", new Color(2.6f, 1.7f, 0.6f, 1f), 5, 1);
            var mSmoke = MakeMat("MAT_FX_Phoenix_Smoke", "TEX_FX_Smoke_01", new Color(0.5f, 0.25f, 0.12f, 1f), 5, 10);

            var root = new GameObject("FX_WPN_Phoenix_01");

            BuildFeatherMain(root.transform, mFeather, mStreak);
            BuildFeatherSub(root.transform, mFeather2);
            BuildRibbon(root.transform, mStreak);
            BuildGlow(root.transform, mGlow);
            BuildStars(root.transform, mGlow);
            BuildSmoke(root.transform, mSmoke);
            BuildSparks(root.transform, mEmber);

            string path = PrefabDir + "/FX_WPN_Phoenix_01.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[凤凰] 7 层特效已生成：" + path);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // ============ 7 层 ============

        // 1. 主羽毛：大事，慢速盘旋，带拖尾
        private static void BuildFeatherMain(Transform p, Material mat, Material trailMat)
        {
            var go = Layer(p, "_Feathers_Main", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 4f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.55f), new Color(1f, 0.5f, 0.15f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 90;
            main.gravityModifier = -0.05f;

            var em = ps.emission; em.rateOverTime = 12f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.45f; sh.radiusThickness = 0f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vol = ps.velocityOverLifetime;
            vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            vol.y = new ParticleSystem.MinMaxCurve(1.0f, 1.4f);
            vol.orbitalY = new ParticleSystem.MinMaxCurve(1.8f, 2.6f);

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.95f, 0.75f, 1f), new Color(1f, 0.55f, 0.15f, 1f), new Color(0.6f, 0.12f, 0.02f, 0f)));

            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0.25f, 1f, 0.3f));

            // 羽毛自身拖尾
            var tr = ps.trails;
            tr.enabled = true;
            tr.ratio = 0.55f;
            tr.lifetime = 0.6f;
            tr.dieWithParticles = true;
            tr.textureMode = ParticleSystemTrailTextureMode.Stretch;
            tr.widthOverTrail = new ParticleSystem.MinMaxCurve(0.3f, Curve(1f, 0.6f, 0f));
            tr.colorOverTrail = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.8f, 0.4f, 0.8f), new Color(1f, 0.4f, 0.1f, 0.4f), new Color(1f, 0.2f, 0f, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.trailMaterial = trailMat;
        }

        // 2. 次羽毛：小、快、更密，增加层次
        private static void BuildFeatherSub(Transform p, Material mat)
        {
            var go = Layer(p, "_Feathers_Sub", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 4f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.65f), new Color(1f, 0.55f, 0.2f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 120;

            var em = ps.emission; em.rateOverTime = 10f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.58f; sh.radiusThickness = 0.6f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vol = ps.velocityOverLifetime;
            vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            vol.y = new ParticleSystem.MinMaxCurve(1.6f, 2.2f);
            vol.orbitalY = new ParticleSystem.MinMaxCurve(3.0f, 4.2f);

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.95f, 0.8f, 0.9f), new Color(1f, 0.6f, 0.2f, 0.7f), new Color(0.5f, 0.1f, 0f, 0f)));

            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0.4f, 1f, 0.2f));
        }

        // 3. 能量丝带：身后长拖尾
        private static void BuildRibbon(Transform p, Material mat)
        {
            var go = Layer(p, "_Ribbon", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 3f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.4f, 0.8f), new Color(1f, 0.45f, 0.15f, 0.6f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 40;

            var em = ps.emission; em.rateOverTime = 8f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.25f; sh.radiusThickness = 0f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vol = ps.velocityOverLifetime;
            vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            vol.y = new ParticleSystem.MinMaxCurve(2.0f, 2.8f);
            vol.orbitalY = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.9f, 0.7f, 0.8f), new Color(1f, 0.5f, 0.15f, 0.5f), new Color(0.5f, 0.1f, 0f, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2.5f;
            r.velocityScale = 0.4f;
        }

        // 4. 光晕：大而淡，撑体积
        private static void BuildGlow(Transform p, Material mat)
        {
            var go = Layer(p, "_Glow", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 3f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 1.9f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.35f, 0.35f), new Color(1f, 0.45f, 0.15f, 0.2f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 20;

            var em = ps.emission; em.rateOverTime = 3f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.35f; sh.radiusThickness = 1f;

            var vol = ps.velocityOverLifetime;
            vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            vol.y = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 0.85f, 0.6f, 0.35f), new Color(1f, 0.5f, 0.2f, 0.18f), new Color(0.5f, 0.1f, 0f, 0f)));

            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0.5f, 1f, 0.4f));
        }

        // 5. 星点：细小闪烁
        private static void BuildStars(Transform p, Material mat)
        {
            var go = Layer(p, "_Stars", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 3f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.8f), new Color(1f, 0.7f, 0.3f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 100;

            var em = ps.emission; em.rateOverTime = 14f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.7f; sh.radiusThickness = 1f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var vol = ps.velocityOverLifetime;
            vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            vol.y = new ParticleSystem.MinMaxCurve(1.5f, 2.4f);
            vol.orbitalY = new ParticleSystem.MinMaxCurve(2.0f, 3.0f);

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 1f, 0.9f, 1f), new Color(1f, 0.8f, 0.4f, 0.8f), new Color(1f, 0.4f, 0.1f, 0f)));
        }

        // 6. 烟：底部氛围（Alpha 混合）
        private static void BuildSmoke(Transform p, Material mat)
        {
            var go = Layer(p, "_Smoke", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 4f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.55f, 0.3f, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 24;
            main.gravityModifier = -0.1f;

            var em = ps.emission; em.rateOverTime = 4f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 18f; sh.radius = 0.25f; sh.length = 0.1f;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(0.9f, 0.5f, 0.25f, 0.35f), new Color(0.6f, 0.25f, 0.1f, 0.2f), new Color(0.3f, 0.08f, 0f, 0f)));

            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, Curve(0.5f, 1f, 0.6f));
        }

        // 7. 火星：从下往上迸溅
        private static void BuildSparks(Transform p, Material mat)
        {
            var go = Layer(p, "_Sparks", mat);
            var ps = go.GetComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 3f; main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.5f, 0.15f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 80;

            var em = ps.emission; em.rateOverTime = 22f;

            var sh = ps.shape;
            sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.3f; sh.radiusThickness = 1f;

            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = new ParticleSystem.MinMaxGradient(Grad(new Color(1f, 1f, 0.85f, 1f), new Color(1f, 0.55f, 0.15f, 0.8f), new Color(0.4f, 0.05f, 0f, 0f)));

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true; limit.dampen = 0.05f; limit.limit = new ParticleSystem.MinMaxCurve(2f);
        }

        // ============ 工具 ============

        private static GameObject Layer(Transform parent, string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.material = mat;
            r.sortMode = ParticleSystemSortMode.None;
            r.maxParticleSize = 3f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private static Gradient Grad(Color a, Color b, Color c)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.55f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(a.a, 0f), new GradientAlphaKey(b.a, 0.55f), new GradientAlphaKey(c.a, 1f) });
            return g;
        }

        private static AnimationCurve Curve(float s, float m, float e)
        {
            var c = new AnimationCurve();
            c.AddKey(new Keyframe(0f, s));
            c.AddKey(new Keyframe(0.5f, m));
            c.AddKey(new Keyframe(1f, e));
            return c;
        }

        private static Material MakeMat(string name, string tex, Color tint, float srcBlend, float dstBlend)
        {
            string path = MatDir + "/" + name + ".mat";
            var shader = Shader.Find("RXJH/FX/Particle");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");

            var mat = new Material(shader);
            mat.name = name;
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1.6f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", srcBlend);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", dstBlend);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);

            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + tex + ".png");
            if (t != null) mat.SetTexture("_MainTex", t);

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = mat.shader;
                existing.CopyPropertiesFromMaterial(mat);
                return existing;
            }
            AssetDatabase.CreateAsset(mat, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
