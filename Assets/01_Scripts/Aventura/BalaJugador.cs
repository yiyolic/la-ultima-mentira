using UnityEngine;

namespace LUM
{
    /// <summary>Disparo de la pistola del protagonista: tumba bichos y molesta a quien no debe.</summary>
    public class BalaJugador : MonoBehaviour
    {
        public Vector3 Direccion;
        public float Velocidad = 26f, Vida = 1.4f;
        public PersonajeEspacio Dueno;

        public static void Disparar(PersonajeEspacio dueno, Vector3 origen, Vector3 dir)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "Bala";
            go.transform.position = origen;
            go.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
            var m = Kit.Lit(new Color(0.4f, 1f, 0.9f), 0.8f, 0f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1.5f, 5f, 4.5f));
            go.GetComponent<Renderer>().sharedMaterial = m;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.4f, 1f, 0.9f); l.range = 3f; l.intensity = 3f;
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.12f; tr.widthMultiplier = 0.08f; tr.material = m;
            var b = go.AddComponent<BalaJugador>();
            b.Direccion = dir.normalized; b.Dueno = dueno;
            Sonido.Fx("disparo_1", 0.6f, 1.3f);
        }

        void Update()
        {
            float paso = Velocidad * Time.deltaTime;
            var pos = transform.position;
            // ¿personaje en el camino?
            foreach (var pe in FindObjectsByType<PersonajeEspacio>(FindObjectsSortMode.None))
            {
                if (pe == Dueno) continue;
                var f = Reparto.Buscar(pe.Id);
                float alto = f != null ? f.Altura : 1.8f;
                var centro = pe.transform.position + Vector3.up * alto * 0.5f;
                var a = pos; var bb = pos + Direccion * paso;
                var cerca = a + Vector3.Project(centro - a, Direccion);
                if (Vector3.Dot(cerca - a, Direccion) < 0 || (cerca - a).magnitude > paso) cerca = (centro - a).sqrMagnitude < (centro - bb).sqrMagnitude ? a : bb;
                if (Vector3.Distance(cerca, centro) < 0.35f + alto * 0.3f) { Impacto(pe); return; }
            }
            RaycastHit hit;
            if (Physics.Raycast(pos, Direccion, out hit, paso, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                Sonido.Fx("impacto", 0.4f, 1.4f);
                Destroy(gameObject);
                return;
            }
            transform.position += Direccion * paso;
            Vida -= Time.deltaTime;
            if (Vida <= 0) Destroy(gameObject);
        }

        void Impacto(PersonajeEspacio pe)
        {
            var e = pe.GetComponent<EnemigoPatrulla>();
            var sl = pe.GetComponent<SlimeExplosivo>();
            var em = pe.GetComponent<Empujador>();
            var eb = pe.GetComponent<EnemigoBase>();
            if (eb != null) eb.Golpe(1);
            else if (sl != null) sl.Morir(false);
            else if (em != null) em.Recibir();
            else if (e != null) e.Matar(false);
            else if (DirectorBarco.I != null) DirectorBarco.I.Atacado(pe);
            else pe.Una("HitReact");
            Destroy(gameObject);
        }
    }
}
