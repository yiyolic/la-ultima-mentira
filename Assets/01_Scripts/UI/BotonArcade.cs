using UnityEngine;
using UnityEngine.EventSystems;

namespace LUM
{
    /// <summary>Animación arcade de los botones: crece al pasar el ratón, se hunde al pulsar y rebota al soltar.</summary>
    public class BotonArcade : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float EscalaEncima = 1.07f;
        public float EscalaPulsado = 0.94f;

        Vector3 baseScale = Vector3.one;
        float objetivo = 1f, actual = 1f, vel;
        bool encima;

        void Awake() => baseScale = transform.localScale;

        void OnDisable()
        {
            encima = false;
            objetivo = actual = 1f;
            transform.localScale = baseScale;
        }

        public void OnPointerEnter(PointerEventData e) { encima = true; objetivo = EscalaEncima; }
        public void OnPointerExit(PointerEventData e) { encima = false; objetivo = 1f; }
        public void OnPointerDown(PointerEventData e) { objetivo = EscalaPulsado; }
        public void OnPointerUp(PointerEventData e) { objetivo = encima ? EscalaEncima : 1f; actual = objetivo + 0.05f; }

        void Update()
        {
            // tiempo sin escalar: funciona también con el juego en pausa
            actual = Mathf.SmoothDamp(actual, objetivo, ref vel, 0.06f, Mathf.Infinity, Time.unscaledDeltaTime);
            transform.localScale = baseScale * actual;
        }
    }
}
