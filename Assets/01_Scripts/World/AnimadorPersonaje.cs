using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Animación procedural de los capitanes: respiración, habla, ataque, golpe y celebración.
    /// Si el modelo trae piezas con nombre (Pirata Rape: señuelo, boca, arpón, aletas)
    /// las articula por separado; si no, anima el modelo entero.
    /// </summary>
    public class AnimadorPersonaje : MonoBehaviour
    {
        public Transform Modelo;

        Transform senuelo, mandibula, arpon, aletas;
        Light luzSenuelo;
        Vector3 baseEscala = Vector3.one, basePos;
        Quaternion baseRot = Quaternion.identity;
        float fase;

        float hablaT, ataqueT, golpeT, celebraT;
        const float HablaDur = 1.3f, AtaqueDur = 0.9f, GolpeDur = 0.7f, CelebraDur = 1.8f;

        void Awake()
        {
            if (Modelo == null)
            {
                var r = GetComponentInChildren<Renderer>();
                if (r != null) Modelo = r.transform.parent != null && r.transform.parent != transform ? r.transform.parent : r.transform;
            }
            if (Modelo == null) return;
            baseEscala = Modelo.localScale;
            basePos = Modelo.localPosition;
            baseRot = Modelo.localRotation;
            fase = Random.value * 10f;
            ArticularPiezas();
        }

        // ───────────── Montaje de articulaciones (en tiempo de ejecución) ─────────────

        Transform Pieza(string nombre)
        {
            foreach (var t in Modelo.GetComponentsInChildren<Transform>(true))
                if (t != Modelo && t.name == nombre) return t;
            return null;
        }

        /// <summary>Caja de la pieza en el espacio local del modelo (independiente de la rotación del asiento).</summary>
        bool CajaLocal(Transform pieza, out Bounds caja)
        {
            caja = default;
            var mf = pieza != null ? pieza.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return false;
            var b = mf.sharedMesh.bounds;
            bool primero = true;
            for (int k = 0; k < 8; k++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                var l = Modelo.InverseTransformPoint(pieza.TransformPoint(p));
                if (primero) { caja = new Bounds(l, Vector3.zero); primero = false; }
                else caja.Encapsulate(l);
            }
            return true;
        }

        Transform Articulacion(string nombre, Vector3 puntoLocal, params Transform[] piezas)
        {
            var go = new GameObject(nombre);
            var t = go.transform;
            t.SetParent(Modelo, false);
            t.localPosition = puntoLocal;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            foreach (var p in piezas)
                if (p != null) p.SetParent(t, true);
            return t;
        }

        void ArticularPiezas()
        {
            // Señuelo de rape: se balancea desde la base del tallo y su luz late.
            var tallo = Pieza("Tallo_Senuelo");
            var luz = Pieza("Senuelo_Luz");
            if (tallo != null && CajaLocal(tallo, out var bt))
            {
                senuelo = Articulacion("Art_Senuelo", new Vector3(bt.center.x, bt.min.y, bt.min.z), tallo, luz);
                if (luz != null && CajaLocal(luz, out var bl))
                {
                    var lgo = new GameObject("LuzSenuelo");
                    lgo.transform.SetParent(senuelo, false);
                    lgo.transform.position = Modelo.TransformPoint(bl.center);
                    luzSenuelo = lgo.AddComponent<Light>();
                    luzSenuelo.type = LightType.Point;
                    luzSenuelo.color = new Color(0.55f, 1f, 0.85f);
                    luzSenuelo.range = 1.2f * Modelo.lossyScale.y;
                    luzSenuelo.intensity = 0.3f;
                    luzSenuelo.shadows = LightShadows.None;
                }
            }

            // Boca: dientes e interior castañetean al hablar.
            var boca = Pieza("Boca_Interior");
            var dientes = Pieza("Dientes");
            if (boca != null && CajaLocal(boca, out var bb))
                mandibula = Articulacion("Art_Mandibula", new Vector3(bb.center.x, bb.max.y, bb.min.z), boca, dientes);

            // Arpón: madera, cuerda y punta giran desde la empuñadura.
            var madera = Pieza("Madera_Arpon");
            if (madera != null && CajaLocal(madera, out var ba))
            {
                var agarre = new Vector3(ba.center.x, ba.min.y + ba.size.y * 0.25f, ba.center.z);
                arpon = Articulacion("Art_Arpon", agarre, madera, Pieza("Cuerda"), Pieza("Arpon_Metal"));
            }

            // Aletas y espinas: aletean.
            var al = Pieza("Aletas_Espinas");
            if (al != null && CajaLocal(al, out var bf))
                aletas = Articulacion("Art_Aletas", bf.center, al);
        }

        // ───────────── Gestos públicos ─────────────

        // los personajes del espacio tienen animaciones de verdad: se usan además del movimiento procedural
        PersonajeEspacio Esp => esp != null ? esp : (esp = GetComponent<PersonajeEspacio>());
        PersonajeEspacio esp;
        public void Hablar() { hablaT = HablaDur; if (Esp != null) Esp.Una(Random.value < 0.5f ? "Yes" : "No"); }
        public void Atacar() { ataqueT = AtaqueDur; if (Esp != null) Esp.Una("Shoot"); }
        public void Golpe() { golpeT = GolpeDur; if (Esp != null) Esp.Una("HitReact"); }
        public void Celebrar() { celebraT = CelebraDur; if (Esp != null) Esp.Una("Dance"); }

        static float Campana(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);

        void Update()
        {
            if (Modelo == null) return;
            float dt = Time.deltaTime;
            float t = Time.time + fase;
            hablaT = Mathf.Max(0, hablaT - dt);
            ataqueT = Mathf.Max(0, ataqueT - dt);
            golpeT = Mathf.Max(0, golpeT - dt);
            celebraT = Mathf.Max(0, celebraT - dt);

            float habla = hablaT / HablaDur;               // 1 → 0
            float ataque = 1f - ataqueT / AtaqueDur;       // 0 → 1
            bool atacando = ataqueT > 0;
            float golpe = golpeT / GolpeDur;
            float celebra = celebraT / CelebraDur;

            // Cuerpo entero: respiración + gestos
            float resp = Mathf.Sin(t * 1.7f);
            var escala = new Vector3(1f - resp * 0.008f, 1f + resp * 0.016f, 1f - resp * 0.008f);
            var pos = Vector3.zero;
            var rot = Vector3.zero;

            // inclinación lenta, como quien estudia a sus rivales
            rot.y += Mathf.Sin(t * 0.37f) * 4f;
            rot.x += Mathf.Sin(t * 0.53f) * 1.5f;

            if (habla > 0)
            {
                float charla = Mathf.Abs(Mathf.Sin((1f - habla) * Mathf.PI * 5f)) * habla;
                rot.x += charla * 6f;
                escala.y += charla * 0.03f;
            }
            if (atacando)
            {
                // carga (echarse atrás) y estocada hacia delante
                float carga = ataque < 0.3f ? Mathf.SmoothStep(0, 1, ataque / 0.3f) : 0f;
                float estocada = ataque >= 0.3f ? Campana((ataque - 0.3f) / 0.7f) : 0f;
                pos.z += -carga * 0.12f + estocada * 0.35f;
                rot.x += -carga * 8f + estocada * 14f;
            }
            if (golpe > 0)
            {
                pos.x += Mathf.Sin(golpe * 60f) * 0.05f * golpe;
                rot.z += Mathf.Sin(golpe * 45f) * 7f * golpe;
                escala.y -= 0.05f * golpe;
            }
            if (celebra > 0)
            {
                float salto = Mathf.Abs(Mathf.Sin((1f - celebra) * Mathf.PI * 3f)) * celebra;
                pos.y += salto * 0.3f;
                rot.y += Mathf.Sin((1f - celebra) * Mathf.PI * 6f) * 12f * celebra;
            }

            Modelo.localPosition = basePos + pos;
            Modelo.localRotation = baseRot * Quaternion.Euler(rot);
            Modelo.localScale = Vector3.Scale(baseEscala, escala);

            // Piezas articuladas (Pirata Rape)
            if (senuelo != null)
            {
                float vaiven = Mathf.Sin(t * 2.1f) * 9f + (habla > 0 ? Mathf.Sin(t * 14f) * 6f * habla : 0f);
                float lado = Mathf.Sin(t * 1.3f + 1f) * 7f;
                if (atacando) vaiven += Campana(ataque) * -25f;
                if (golpe > 0) vaiven += Mathf.Sin(golpe * 50f) * 20f * golpe;
                senuelo.localRotation = Quaternion.Euler(vaiven, 0, lado);
            }
            if (luzSenuelo != null)
            {
                float pulso = 0.3f + Mathf.Sin(t * 3.2f) * 0.1f + Mathf.PerlinNoise(t * 2f, 0.5f) * 0.12f;
                if (habla > 0) pulso += habla * 0.25f;
                if (atacando) pulso += Campana(ataque) * 0.7f;
                luzSenuelo.intensity = pulso;
            }
            if (mandibula != null)
            {
                float abre = habla > 0 ? Mathf.Abs(Mathf.Sin((1f - habla) * Mathf.PI * 6f)) * 9f : 0f;
                if (atacando) abre = Mathf.Max(abre, Campana(ataque) * 12f);
                if (celebra > 0) abre = Mathf.Max(abre, celebra * 10f);
                mandibula.localRotation = Quaternion.Euler(abre, 0, 0);
            }
            if (arpon != null)
            {
                float giro = Mathf.Sin(t * 0.8f) * 2f;
                if (atacando)
                {
                    float alza = ataque < 0.3f ? Mathf.SmoothStep(0, 1, ataque / 0.3f) : 1f - Mathf.SmoothStep(0, 1, (ataque - 0.3f) / 0.25f);
                    float estocada = ataque >= 0.3f ? Campana((ataque - 0.3f) / 0.7f) : 0f;
                    giro += -alza * 15f + estocada * 40f;
                }
                if (celebra > 0) giro += -Mathf.Abs(Mathf.Sin((1f - celebra) * Mathf.PI * 3f)) * 25f * celebra;
                arpon.localRotation = Quaternion.Euler(giro, 0, 0);
            }
            if (aletas != null)
            {
                float aleteo = 1f + Mathf.Sin(t * 6f) * 0.04f + (golpe > 0 ? golpe * 0.15f : 0f) + (atacando ? Campana(ataque) * 0.12f : 0f);
                aletas.localScale = new Vector3(aleteo, 1f + (aleteo - 1f) * 0.5f, aleteo);
            }
        }
    }
}
