using UnityEngine;

namespace LUM
{
    /// <summary>Utilidades para materiales URP y primitivas.</summary>
    public static class Kit
    {
        static Shader lit, unlit;

        static Shader LitShader
        {
            get
            {
                if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) lit = Shader.Find("Standard");
                return lit;
            }
        }

        static Shader UnlitShader
        {
            get
            {
                if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlit == null) unlit = Shader.Find("Unlit/Texture");
                return unlit;
            }
        }

        public static Material Lit(Color c, float smooth = 0.35f, float metal = 0f)
        {
            var m = new Material(LitShader);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        public static Material Glow(Color baseColor, Color emission, float smooth = 0.5f)
        {
            var m = Lit(baseColor, smooth);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        public static Material Unlit(Color c, Texture tex = null, bool cutout = false, bool twoSided = false)
        {
            var m = new Material(UnlitShader);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
            }
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = 2450;
            }
            if (twoSided) m.SetFloat("_Cull", 0f);
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
            Material mat, Vector3 euler = default, bool keepCollider = false, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!keepCollider) DestroySafe(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static void DestroySafe(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        public static void SetColor(Renderer r, Color c)
        {
            var m = r.material;
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
        }

        /// <summary>Activa la keyword _EMISSION en los materiales que tienen color de emisión (URP la quita al importar).</summary>
        public static void FixEmission(Material m)
        {
            if (m == null || !m.HasProperty("_EmissionColor")) return;
            if (m.GetColor("_EmissionColor").maxColorComponent <= 0.001f) return;
            if (!m.IsKeywordEnabled("_EMISSION")) m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        public static void FixEmission(GameObject root)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials) FixEmission(m);
        }

        public static float Hash(int n, int salt)
        {
            float s = Mathf.Sin(n * 12.9898f + salt * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }
}
