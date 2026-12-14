using UnityEngine;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Filtro retro: la cámara del juego dibuja en una textura de baja resolución y se muestra
    /// a pantalla completa con un material de pixelado, tramado (dithering) y tono sepia.
    /// La interfaz se dibuja encima a resolución completa.
    /// </summary>
    public class PantallaRetro : MonoBehaviour
    {
        Camera src;
        RawImage img;
        RenderTexture rt;
        int alto;

        public static PantallaRetro Crear(Camera cam, Material mat, int alto)
        {
            var go = new GameObject("PantallaRetro");
            var pr = go.AddComponent<PantallaRetro>();
            pr.src = cam;
            pr.alto = Mathf.Clamp(alto, 120, 1080);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;

            var imgGO = new GameObject("Imagen", typeof(RectTransform));
            imgGO.transform.SetParent(go.transform, false);
            var rect = (RectTransform)imgGO.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            pr.img = imgGO.AddComponent<RawImage>();
            pr.img.material = mat;
            pr.img.raycastTarget = false;

            // Cámara que solo limpia la pantalla (la escena la dibuja la cámara principal en la textura)
            var pc = new GameObject("CamaraPantalla").AddComponent<Camera>();
            pc.transform.SetParent(go.transform, false);
            pc.cullingMask = 0;
            pc.clearFlags = CameraClearFlags.SolidColor;
            pc.backgroundColor = Color.black;
            pc.depth = cam.depth + 1;
            pc.useOcclusionCulling = false;

            pr.Ajustar();
            return pr;
        }

        void Ajustar()
        {
            int h = alto;
            int w = Mathf.Max(16, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (rt != null && rt.width == w && rt.height == h) return;
            if (rt != null)
            {
                src.targetTexture = null;
                rt.Release();
                Destroy(rt);
            }
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "RT_Retro", filterMode = FilterMode.Point };
            rt.Create();
            src.targetTexture = rt;
            img.texture = rt;
        }

        void Update() => Ajustar();

        void OnDestroy()
        {
            if (src != null) src.targetTexture = null;
            if (rt != null) rt.Release();
        }

        public Vector2 ScreenToRT(Vector2 s) =>
            rt == null ? s : new Vector2(s.x * rt.width / Screen.width, s.y * rt.height / Screen.height);

        public Vector3 RTToScreen(Vector3 p) =>
            rt == null ? p : new Vector3(p.x * Screen.width / rt.width, p.y * Screen.height / rt.height, p.z);
    }
}
