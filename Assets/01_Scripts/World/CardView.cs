using UnityEngine;

namespace LUM
{
    /// <summary>Componente del prefab «Carta». Se desliza suavemente hacia su posición objetivo.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CardView : MonoBehaviour
    {
        public const float Width = 0.5f, Length = 0.7f;

        [Header("Referencias del prefab")]
        public Renderer Front;
        public Renderer Back;

        [HideInInspector] public Vector3 TargetPos;
        [HideInInspector] public Quaternion TargetRot = Quaternion.identity;
        [HideInInspector] public float TargetScale = 1f;
        [HideInInspector] public float StartTime;
        [HideInInspector] public float Speed = 9f;

        public Card Card { get; private set; }

        Material frontMat;
        bool highlighted;
        static readonly Color Normal = new Color(0.93f, 0.93f, 0.93f, 1f);
        static readonly Color Selected = new Color(1f, 0.9f, 0.45f, 1f);

        /// <summary>Asigna la carta lógica y su cara.</summary>
        public void Setup(Card card, Texture face)
        {
            Card = card;
            name = "Carta " + card.Short;
            frontMat = Front.material; // instancia propia
            frontMat.SetTexture("_BaseMap", face);
            frontMat.SetTexture("_MainTex", face);
            frontMat.SetColor("_BaseColor", Normal);
        }

        public void SetHighlight(bool on)
        {
            if (on == highlighted || frontMat == null) return;
            highlighted = on;
            frontMat.SetColor("_BaseColor", on ? Selected : Normal);
        }

        public void Snap()
        {
            transform.position = TargetPos;
            transform.rotation = TargetRot;
            transform.localScale = Vector3.one * TargetScale;
        }

        void Update()
        {
            if (Time.time < StartTime) return;
            float k = 1f - Mathf.Exp(-Speed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, TargetPos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, TargetRot, k);
            float s = Mathf.Lerp(transform.localScale.x, TargetScale, k);
            transform.localScale = new Vector3(s, s, s);
        }
    }
}
