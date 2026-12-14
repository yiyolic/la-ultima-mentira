using UnityEngine;

namespace LUM
{
    /// <summary>Componente del prefab «Pirata»: referencias a sus partes y colores por jugador.</summary>
    public class PirateView : MonoBehaviour
    {
        [Header("Personaje")]
        public string Nombre = "Pirata";
        public Color ColorJugador = Color.cyan;
        [Range(0.5f, 1.5f)] public float Agresividad = 1f;
        [Tooltip("Si es falso, el modelo conserva sus colores y solo se tiñen los brillos (GlowRenderers).")]
        public bool TintarCuerpo = true;

        [Header("Partes")]
        public Transform Body;
        public Transform Head;
        public Transform Muzzle;

        [Header("Vidas y credibilidad")]
        public Transform HeartsRoot;
        public Transform CoinsRoot;
        public GameObject[] Hearts;
        public GameObject[] Coins;

        [Header("Renderers que se tiñen")]
        public Renderer[] CoatRenderers;
        public Renderer[] SkinRenderers;
        public Renderer[] GlowRenderers;

        public void ApplyColors(Color coat, Color skin)
        {
            if (TintarCuerpo)
            {
                foreach (var r in CoatRenderers) Kit.SetColor(r, coat * 0.75f);
                foreach (var r in SkinRenderers) Kit.SetColor(r, skin);
            }
            foreach (var r in GlowRenderers)
            {
                var m = r.material;
                m.SetColor("_BaseColor", coat);
                m.SetColor("_EmissionColor", coat * 3f);
            }
        }

        public void SetDead()
        {
            var esp = GetComponent<PersonajeEspacio>();
            if (esp != null) esp.Una("Death");
            var grey = new Color(0.25f, 0.25f, 0.28f);
            foreach (var r in CoatRenderers)
                foreach (var m in r.materials) { m.SetColor("_BaseColor", grey); m.SetColor("_Color", grey); }
            foreach (var r in SkinRenderers) Kit.SetColor(r, grey);
            foreach (var r in GlowRenderers) r.material.SetColor("_EmissionColor", Color.black);
            if (HeartsRoot) HeartsRoot.gameObject.SetActive(false);
            if (CoinsRoot) CoinsRoot.gameObject.SetActive(false);
        }
    }
}
