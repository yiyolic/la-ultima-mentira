using UnityEngine;

namespace LUM
{
    /// <summary>Prueba del nivel de plataformas: corre a la derecha y salta en los bordes y ante los bichos.</summary>
    public class PilotoAutomatico : MonoBehaviour
    {
        float espera;
        void OnEnable() { ControlJugador.Piloto = true; }
        void OnDisable() { ControlJugador.Piloto = false; }

        void Update()
        {
            var j = ControlJugador.I;
            if (j == null) return;
            ControlJugador.PilotoMov = new Vector2(1, 0);
            espera -= Time.deltaTime;
            if (!j.EnSuelo || espera > 0) return;
            var p = j.transform.position;
            bool hayPisoDelante = Physics.Raycast(p + new Vector3(1.1f, 1f, 0), Vector3.down, 1.6f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            bool pared = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.right, 1.2f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            bool bicho = false;
            foreach (var e in FindObjectsByType<EnemigoPatrulla>(FindObjectsSortMode.None))
            {
                var d = e.transform.position - p;
                if (d.x > 0.5f && d.x < 2.6f && Mathf.Abs(d.y) < 1.5f) bicho = true;
            }
            if (!hayPisoDelante || pared || bicho) { ControlJugador.PilotoSalto = true; espera = 0.25f; }
        }
    }
}
