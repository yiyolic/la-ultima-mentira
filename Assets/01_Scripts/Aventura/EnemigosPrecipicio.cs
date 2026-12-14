using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Base de los bichos nuevos del precipicio (2D, plano z = 0): contacto que hiere, pisotón que mata (si se deja),
    /// muerte por disparo y un modelo del Space Kit teñido y con piezas propias.
    /// </summary>
    public abstract class EnemigoBase : MonoBehaviour
    {
        public float Radio = 0.6f, Alto = 1f;
        /// <summary>false = tiene pinchos encima: pisarlo te hace daño.</summary>
        public bool Pisable = true;
        /// <summary>Disparos que aguanta (el pisotón siempre lo mata, si se deja pisar).</summary>
        public int Vida = 1;
        protected Color tinte = Color.white;
        float flash;
        protected PersonajeEspacio pe;
        protected bool muerto;
        public bool Muerto => muerto;

        protected static ControlJugador J => ControlJugador.I;

        protected static Material Mat(Color c, float brillo = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.color = c;
            if (brillo > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * brillo); }
            return m;
        }

        protected static Transform Prim(PrimitiveType t, Transform padre, Vector3 pos, Vector3 esc, Material m, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(t);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot ?? Vector3.zero);
            go.transform.localScale = esc;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go.transform;
        }

        /// <summary>Crea el bicho: modelo del Space Kit (teñido y escalado) + el componente.</summary>
        public static T Crear<T>(string modelo, Vector3 pos, Color tinte, float escala) where T : EnemigoBase
        {
            var p = Reparto.Crear(modelo, pos, 270f);
            p.name = typeof(T).Name;
            p.transform.localScale = Vector3.one * escala;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in p.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", tinte);
                mpb.SetColor("_Color", tinte);
                r.SetPropertyBlock(mpb);
            }
            var e = p.gameObject.AddComponent<T>();
            e.pe = p;
            e.tinte = tinte;
            return e;
        }

        protected virtual void Start()
        {
            if (pe == null) pe = GetComponent<PersonajeEspacio>();
        }

        /// <summary>Contacto con el jugador: pisotón (si se puede) o daño.</summary>
        protected void Contacto()
        {
            var j = J;
            if (j == null || muerto) return;
            var jp = j.transform.position;
            var c = transform.position;
            float dx = Mathf.Abs(jp.x - c.x);
            float pies = jp.y, cabeza = c.y + Alto;
            if (dx < Radio + 0.35f && pies < cabeza + 0.15f && pies + 1.7f > c.y)
            {
                if (j.VelY < -0.5f && pies > cabeza - 0.45f)
                {
                    if (Pisable) { j.Rebote(9f); Matar(true); }
                    else { j.Rebote(7f); Herir(c); HUD_Aviso("¡Tiene pinchos! No lo pises"); }
                }
                else Herir(c);
            }
        }

        protected static void Herir(Vector3 desde)
        {
            var j = J;
            if (j == null || j.Invencible || DirectorSaltos.I == null) return;
            DirectorSaltos.I.Herido(desde);
        }

        protected static void HUD_Aviso(string s)
        {
            var h = Object.FindAnyObjectByType<HUDAventura>();
            if (h != null) h.Toast(s, new Color(1f, 0.55f, 0.45f), 1.6f);
        }

        /// <summary>¿El jugador está a la vista (cerca, a una altura parecida)?</summary>
        protected bool Ve(float distancia, float alto = 2.5f)
        {
            var j = J; if (j == null) return false;
            var d = j.transform.position - transform.position;
            return Mathf.Abs(d.x) < distancia && Mathf.Abs(d.y) < alto;
        }

        protected void MirarA(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.01f) return;
            var obj = Quaternion.LookRotation(new Vector3(Mathf.Sign(dirX), 0, -0.3f));
            transform.rotation = Quaternion.Slerp(transform.rotation, obj, Time.deltaTime * 10f);
        }

        /// <summary>Le dan un disparo: destello blanco, un saltito, y muere si se queda sin vida.</summary>
        public virtual void Golpe(int dano = 1)
        {
            if (muerto) return;
            Vida -= dano;
            if (Vida <= 0) { Matar(false); return; }
            Sonido.Fx3D("impacto", transform.position, 0.6f, 1.4f, 20f);
            flash = 0.12f;
            Pintar(Color.white * 3f);
            transform.position += Vector3.up * 0.08f;
            Proyectil.Salpicar(transform.position + Vector3.up * Alto * 0.6f, tinte, 5, 0.35f);
        }

        void Pintar(Color c)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponent<Light>() != null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                r.SetPropertyBlock(mpb);
            }
        }

        protected virtual void LateUpdate()
        {
            if (flash > 0f) { flash -= Time.deltaTime; if (flash <= 0f) Pintar(tinte); }
        }

        public virtual void Matar(bool pisoton)
        {
            if (muerto) return;
            muerto = true;
            StartCoroutine(Aplastado());
        }

        IEnumerator Aplastado()
        {
            Sonido.Fx("muerte_alien", 0.9f);
            Proyectil.Salpicar(transform.position + Vector3.up * Alto * 0.5f, tinte, 18, 0.8f);
            SlimeExplosivo.Estallido(transform.position + Vector3.up * Alto * 0.5f, 0.8f);
            Aventura.D.Doblones += 8;
            if (DirectorSaltos.I != null) DirectorSaltos.I.Puntos(transform.position, "+8");
            if (pe != null) pe.Una("Death");
            var esc = transform.localScale;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.35f) { transform.localScale = new Vector3(esc.x * (1 + t * 0.3f), esc.y * (1 - t * 0.85f), esc.z); yield return null; }
            Destroy(gameObject, 0.1f);
        }

        /// <summary>¿Hay suelo un poco por delante? (para no caerse de la plataforma).</summary>
        protected bool SueloDelante(float dir, float adelante = 0.8f) =>
            Physics.Raycast(transform.position + new Vector3(dir * adelante, 0.6f, 0), Vector3.down, 1.4f, ~0, QueryTriggerInteraction.Ignore);
    }

    // ───────────────────────────── 1. Escupidor ─────────────────────────────

    /// <summary>Se queda quieto y escupe bolas de ácido en parábola hacia ti. Se puede pisar.</summary>
    public class Escupidor : EnemigoBase
    {
        float espera = 1.5f;
        int disparos;
        Transform boca;
        protected override void Start()
        {
            base.Start();
            Alto = 1.3f; Radio = 0.65f; Vida = 2;
            // un tubo-cañón verde y unas burbujas en la espalda
            var verde = Mat(new Color(0.45f, 1f, 0.3f), 1.2f);
            boca = Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.75f, 0.55f), new Vector3(0.32f, 0.22f, 0.32f), Mat(new Color(0.2f, 0.35f, 0.15f)), new Vector3(90, 0, 0));
            Prim(PrimitiveType.Sphere, boca, new Vector3(0, 1f, 0), new Vector3(0.8f, 0.2f, 0.8f), verde);
            for (int i = 0; i < 3; i++) Prim(PrimitiveType.Sphere, transform, new Vector3(-0.15f + i * 0.15f, 1.15f + (i % 2) * 0.1f, -0.25f), Vector3.one * 0.16f, verde);
            if (pe != null) pe.Bucle("Idle");
        }

        void Update()
        {
            if (muerto) return;
            Contacto();
            var j = J; if (j == null) return;
            var d = j.transform.position - transform.position;
            if (Mathf.Abs(d.x) < 13f && Mathf.Abs(d.y) < 7f) MirarA(d.x);
            espera -= Time.deltaTime;
            if (espera <= 0f && Mathf.Abs(d.x) < 12f && Mathf.Abs(d.y) < 7f)
            {
                espera = Random.Range(1.8f, 2.6f);
                StartCoroutine(Escupir(j.transform.position + Vector3.up * 0.8f));
            }
        }

        IEnumerator Escupir(Vector3 objetivo)
        {
            // se hincha antes de escupir (aviso)
            var esc = transform.localScale;
            for (float t = 0; t < 0.35f; t += Time.deltaTime) { transform.localScale = esc * (1f + Mathf.Sin(t / 0.35f * Mathf.PI) * 0.12f); yield return null; }
            transform.localScale = esc;
            if (muerto) yield break;
            if (pe != null) pe.Una("Punch");
            Sonido.Fx3D("escupitajo", transform.position, 0.9f, Random.Range(0.9f, 1.1f), 25f);
            var ini = transform.position + Vector3.up * 1f + new Vector3(Mathf.Sign(objetivo.x - transform.position.x) * 0.6f, 0, 0);
            // cada tercera vez escupe una ráfaga de tres (una corta, una justa y una larga)
            disparos++;
            var desvios = disparos % 3 == 0 ? new[] { -1.8f, 0f, 1.8f } : new[] { 0f };
            foreach (var dx in desvios)
            {
                var obj = objetivo + Vector3.right * dx;
                // velocidad para caer en el objetivo en un tiempo según la distancia
                float tVuelo = Mathf.Clamp(Mathf.Abs(obj.x - ini.x) / 7f, 0.55f, 1.4f);
                var v = new Vector3((obj.x - ini.x) / tVuelo, (obj.y - ini.y) / tVuelo + 0.5f * 18f * tVuelo, 0);
                Proyectil.Lanzar(ini, v, 18f, 0.28f, new Color(0.45f, 1f, 0.3f), "salpicadura");
            }
        }
    }

    // ───────────────────────────── 2. Embestidor ─────────────────────────────

    /// <summary>
    /// Bicho con cuernos: patrulla despacio; si te ve en su plataforma, rasca el suelo, se pone rojo y EMBISTE a toda velocidad.
    /// Al frenar queda aturdido un momento: es cuando mejor se le pisa.
    /// </summary>
    public class Embestidor : EnemigoBase
    {
        public float Rango = 3f;
        Vector3 origen;
        float dir = 1f, espera;
        bool embistiendo, aturdido;
        Transform estrellas;
        Material ojos;

        protected override void Start()
        {
            base.Start();
            origen = transform.position;
            Alto = 1.25f; Radio = 0.85f; Vida = 3;
            var hueso = Mat(new Color(0.95f, 0.9f, 0.75f));
            foreach (var s in new[] { -1f, 1f })
            {
                var c = Prim(PrimitiveType.Capsule, transform, new Vector3(s * 0.32f, 1.0f, 0.35f), new Vector3(0.14f, 0.28f, 0.14f), hueso, new Vector3(-50, 0, s * -30));
                Prim(PrimitiveType.Sphere, c, new Vector3(0, 1f, 0), Vector3.one * 0.9f, hueso);
            }
            ojos = Mat(new Color(1f, 0.2f, 0.1f), 0f);
            foreach (var s in new[] { -1f, 1f }) Prim(PrimitiveType.Sphere, transform, new Vector3(s * 0.18f, 0.72f, 0.48f), Vector3.one * 0.12f, ojos);
            estrellas = new GameObject("Estrellas").transform;
            estrellas.SetParent(transform, false);
            estrellas.localPosition = new Vector3(0, 1.6f, 0);
            var amarillo = Mat(new Color(1f, 0.9f, 0.3f), 2f);
            for (int i = 0; i < 3; i++) Prim(PrimitiveType.Sphere, estrellas, Quaternion.Euler(0, i * 120f, 0) * new Vector3(0.4f, 0, 0), Vector3.one * 0.14f, amarillo);
            estrellas.gameObject.SetActive(false);
            if (pe != null) pe.Bucle("Walk");
        }

        void Update()
        {
            if (muerto) return;
            Contacto();
            if (embistiendo || aturdido) return;
            espera -= Time.deltaTime;
            // patrulla
            var p = transform.position;
            p.x += dir * 1.2f * Time.deltaTime;
            if (Mathf.Abs(p.x - origen.x) > Rango || !SueloDelante(dir)) dir = -dir;
            else transform.position = p;
            MirarA(dir);
            var j = J;
            if (j != null && espera <= 0f && Ve(9f, 1.4f)) StartCoroutine(Embestir(Mathf.Sign(j.transform.position.x - transform.position.x)));
        }

        IEnumerator Embestir(float d)
        {
            embistiendo = true;
            if (pe != null) pe.Bucle("Idle");
            // aviso: rasca el suelo, se le encienden los ojos y bufa
            Sonido.Fx3D("embestida", transform.position, 1f, Random.Range(0.9f, 1.1f), 25f);
            ojos.EnableKeyword("_EMISSION");
            var baseRot = transform.rotation;
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                MirarA(d);
                ojos.SetColor("_EmissionColor", new Color(1f, 0.15f, 0.05f) * (2f + Mathf.Sin(t * 30f) * 1.5f));
                transform.position += Vector3.right * Mathf.Sin(t * 50f) * 0.01f;
                yield return null;
            }
            if (muerto) yield break;
            if (pe != null) pe.Bucle("Run");
            // ¡CARGA!
            float recorrido = 0f;
            bool golpeo = false;
            while (recorrido < 9f && SueloDelante(d, 0.9f) && !muerto)
            {
                float paso = 9.5f * Time.deltaTime;
                if (Random.value < 0.35f) Proyectil.Salpicar(transform.position + new Vector3(-d * 0.6f, 0.1f, 0), new Color(0.6f, 0.5f, 0.45f), 1, 0.3f);
                transform.position += Vector3.right * d * paso;
                recorrido += paso;
                var j = J;
                if (!golpeo && j != null && !j.Invencible && Mathf.Abs(j.transform.position.x - transform.position.x) < Radio + 0.4f && Mathf.Abs(j.transform.position.y - transform.position.y) < 1.3f)
                {
                    golpeo = true;
                    Sonido.Fx("choque", 1f);
                    j.Empujar(new Vector3(d * 11f, 8f, 0));
                    Herir(transform.position);
                }
                yield return null;
            }
            ojos.SetColor("_EmissionColor", Color.black);
            // frena y queda aturdido (¡ahora!)
            embistiendo = false;
            aturdido = true;
            if (pe != null) pe.Bucle("Idle");
            Sonido.Fx3D("aturdido", transform.position, 0.8f, 1f, 20f);
            estrellas.gameObject.SetActive(true);
            for (float t = 0; t < 1.6f && !muerto; t += Time.deltaTime)
            {
                estrellas.Rotate(0, 360f * Time.deltaTime, 0);
                yield return null;
            }
            estrellas.gameObject.SetActive(false);
            aturdido = false;
            espera = 1.2f;
            dir = -d;
            if (pe != null) pe.Bucle("Walk");
        }
    }

    // ───────────────────────────── 3. Bombardero ─────────────────────────────

    /// <summary>Medusa naranja que vuela alto, te sigue por encima y suelta bombas que explotan al tocar el suelo.</summary>
    public partial class Bombardero : EnemigoBase
    {
        public float Desde, Hasta;     // tramo del camino que vigila (x)
        float altura, espera = 1.5f, fase;

        protected override void Start()
        {
            base.Start();
            altura = transform.position.y;
            Alto = 1.3f; Radio = 0.7f; Vida = 2;
            var gris = Mat(new Color(0.15f, 0.15f, 0.18f));
            var rojo = Mat(new Color(1f, 0.3f, 0.1f), 2f);
            // bomba colgando debajo (se ve venir)
            var b = Prim(PrimitiveType.Sphere, transform, new Vector3(0, -0.2f, 0), Vector3.one * 0.4f, gris);
            Prim(PrimitiveType.Sphere, b, new Vector3(0, -0.4f, 0.35f), Vector3.one * 0.3f, rojo);
            if (pe != null) pe.Bucle("Flying_Idle");
        }

        void Update()
        {
            if (muerto) return;
            Contacto();
            fase += Time.deltaTime;
            var j = J; if (j == null) return;
            var p = transform.position;
            float objetivoX = Mathf.Clamp(j.transform.position.x, Desde, Hasta);
            bool cerca = j.transform.position.x > Desde - 8f && j.transform.position.x < Hasta + 8f;
            if (cerca) p.x = Mathf.MoveTowards(p.x, objetivoX, 3.2f * Time.deltaTime);
            p.y = altura + Mathf.Sin(fase * 2f) * 0.4f;
            MirarA(objetivoX - p.x);
            transform.position = p;
            espera -= Time.deltaTime;
            if (cerca && espera <= 0f && Mathf.Abs(j.transform.position.x - p.x) < 1.6f && j.transform.position.y < p.y - 1f)
            {
                espera = Random.Range(1.8f, 2.4f);
                Sonido.Fx3D("bomba_silbido", p, 0.7f, 1f, 30f);
                Bomba.Soltar(p + Vector3.down * 0.6f);
                if (Random.value < 0.4f) StartCoroutine(OtraBomba());
            }
        }
    }

    public partial class Bombardero
    {
        IEnumerator OtraBomba()
        {
            yield return new WaitForSeconds(0.35f);
            if (!muerto) Bomba.Soltar(transform.position + Vector3.down * 0.6f);
        }
    }

    // ───────────────────────────── 4. Erizo saltarín ─────────────────────────────

    /// <summary>Bola con pinchos que salta hacia ti en arcos. NO se puede pisar: hay que esquivarlo (o dispararle).</summary>
    public class ErizoSaltarin : EnemigoBase
    {
        public float Rango = 3.5f;
        Vector3 origen;
        float espera = 1f;
        int saltos;
        bool saltando;

        protected override void Start()
        {
            base.Start();
            origen = transform.position;
            Alto = 1f; Radio = 0.6f; Vida = 2;
            Pisable = false;
            var pincho = Mat(new Color(0.85f, 0.85f, 0.95f), 0.4f);
            for (int i = 0; i < 9; i++)
            {
                float a = -80f + i * 20f;
                var t = Prim(PrimitiveType.Capsule, transform, Quaternion.Euler(0, 0, a) * new Vector3(0, 0.95f, 0) + new Vector3(0, -0.1f, 0), new Vector3(0.1f, 0.25f, 0.1f), pincho, new Vector3(0, 0, a));
                t.localScale = new Vector3(0.09f, 0.22f, 0.09f);
            }
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Capsule, transform, new Vector3(0, 0.8f, -0.25f + i * 0.12f) + Vector3.up * 0.1f, new Vector3(0.09f, 0.22f, 0.09f), pincho, new Vector3(-30 + i * 15, 0, 0));
            if (pe != null) pe.Bucle("Idle");
        }

        void Update()
        {
            if (muerto) return;
            Contacto();
            if (saltando) return;
            espera -= Time.deltaTime;
            if (espera <= 0f)
            {
                espera = Random.Range(1.1f, 1.7f);
                var j = J;
                float d = j != null && Ve(10f, 4f) ? Mathf.Sign(j.transform.position.x - transform.position.x) : (Random.value < 0.5f ? -1f : 1f);
                float destino = Mathf.Clamp(transform.position.x + d * Random.Range(1.8f, 2.8f), origen.x - Rango, origen.x + Rango);
                StartCoroutine(Saltar(destino));
            }
        }

        IEnumerator Saltar(float destinoX)
        {
            saltando = true;
            var ini = transform.position;
            var fin = new Vector3(destinoX, origen.y, 0);
            MirarA(destinoX - ini.x);
            // se encoge y… ¡boing!
            var esc = transform.localScale;
            for (float t = 0; t < 0.18f; t += Time.deltaTime) { transform.localScale = new Vector3(esc.x * 1.15f, esc.y * 0.8f, esc.z); yield return null; }
            transform.localScale = esc;
            Sonido.Fx3D("boing", ini, 0.7f, Random.Range(0.9f, 1.15f), 20f);
            for (float k = 0; k < 1f && !muerto; k += Time.deltaTime / 0.6f)
            {
                transform.position = Vector3.Lerp(ini, fin, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.2f;
                transform.Rotate(0, 0, -Mathf.Sign(destinoX - ini.x) * 600f * Time.deltaTime, Space.World);
                yield return null;
            }
            saltos++;
            if (!muerto && saltos % 2 == 0)
            {
                // ¡lanza pinchos! (arriba-izquierda, arriba y arriba-derecha)
                Sonido.Fx3D("disparo_1", fin, 0.5f, 0.7f, 20f);
                foreach (var v in new[] { new Vector3(-5f, 7f, 0), new Vector3(0, 9f, 0), new Vector3(5f, 7f, 0) })
                    Proyectil.Lanzar(fin + Vector3.up * 1f, v, 16f, 0.14f, new Color(0.85f, 0.75f, 1f), "impacto");
            }
            if (!muerto)
            {
                transform.position = fin;
                transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sign(destinoX - ini.x + 0.001f), 0, -0.3f));
            }
            saltando = false;
        }
    }

    // ───────────────────────────── 5. Centinela láser ─────────────────────────────

    /// <summary>
    /// Ojo en un poste: se carga (línea roja fina de aviso) y dispara un RAYO horizontal a la altura del pecho.
    /// Hay que saltarlo justo a tiempo. Se puede pisar.
    /// </summary>
    public class CentinelaLaser : EnemigoBase
    {
        public float Direccion = -1f, Largo = 12f;
        float espera = 2f;
        Transform rayo;
        Material rayoMat;

        protected override void Start()
        {
            base.Start();
            Alto = 1.4f; Radio = 0.55f; Vida = 2;
            var metal = Mat(new Color(0.3f, 0.3f, 0.35f));
            Prim(PrimitiveType.Cylinder, transform, new Vector3(0, -0.35f, 0), new Vector3(0.22f, 0.4f, 0.22f), metal);
            rayoMat = Mat(new Color(1f, 0.15f, 0.1f), 0f);
            rayoMat.EnableKeyword("_EMISSION");
            rayo = Prim(PrimitiveType.Cube, null, Vector3.zero, Vector3.one, rayoMat);
            rayo.gameObject.SetActive(false);
            transform.rotation = Quaternion.LookRotation(new Vector3(Direccion, 0, -0.3f));
            if (pe != null) pe.Bucle("Idle");
        }

        void OnDestroy() { if (rayo != null) Destroy(rayo.gameObject); }

        void Update()
        {
            if (muerto) { if (rayo != null) rayo.gameObject.SetActive(false); return; }
            Contacto();
            espera -= Time.deltaTime;
            if (espera <= 0f && Ve(Largo + 2f, 4f))
            {
                espera = 3.2f;
                StartCoroutine(Disparar());
            }
        }

        IEnumerator Disparar()
        {
            float y = transform.position.y + 0.85f;
            float x0 = transform.position.x + Direccion * 0.5f;
            float x1 = x0 + Direccion * Largo;
            void Poner(float grosor)
            {
                rayo.position = new Vector3((x0 + x1) * 0.5f, y, 0);
                rayo.localScale = new Vector3(Mathf.Abs(x1 - x0), grosor, grosor);
            }
            // aviso: línea fina que parpadea
            Sonido.Fx3D("laser_carga", transform.position, 0.8f, 1f, 30f);
            rayo.gameObject.SetActive(true);
            for (float t = 0; t < 0.9f && !muerto; t += Time.deltaTime)
            {
                Poner(0.04f);
                rayoMat.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.05f) * (Mathf.Repeat(t * 8f, 1f) < 0.5f ? 1.5f : 0.3f));
                yield return null;
            }
            if (muerto) { rayo.gameObject.SetActive(false); yield break; }
            // ¡RAYO!
            Sonido.Fx3D("laser_rayo", transform.position, 1f, 1f, 35f);
            for (float t = 0; t < 0.55f && !muerto; t += Time.deltaTime)
            {
                Poner(0.35f + Mathf.Sin(t * 60f) * 0.05f);
                rayoMat.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.15f) * 6f);
                var j = J;
                if (j != null)
                {
                    var jp = j.transform.position;
                    bool enX = Direccion < 0 ? (jp.x < x0 && jp.x > x1) : (jp.x > x0 && jp.x < x1);
                    if (enX && y > jp.y + 0.1f && y < jp.y + 1.6f) Herir(new Vector3(jp.x - Direccion, jp.y, 0));
                }
                yield return null;
            }
            rayo.gameObject.SetActive(false);
        }
    }

    // ───────────────────────────── proyectiles ─────────────────────────────

    /// <summary>Bola de ácido: vuela en parábola, te hiere si te toca y salpica al chocar con algo.</summary>
    public class Proyectil : MonoBehaviour
    {
        Vector3 vel; float g, radio, vida = 4f; string sonidoFin; Color color;

        public static void Lanzar(Vector3 pos, Vector3 vel, float gravedad, float radio, Color c, string sonidoFin)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * radio * 2f;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2.5f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = 2.5f; l.intensity = 2f;
            var p = go.AddComponent<Proyectil>();
            p.vel = vel; p.g = gravedad; p.radio = radio; p.sonidoFin = sonidoFin; p.color = c;
        }

        void Update()
        {
            vida -= Time.deltaTime;
            vel += Vector3.down * g * Time.deltaTime;
            var paso = vel * Time.deltaTime;
            if (Physics.SphereCast(transform.position, radio * 0.7f, paso.normalized, out var hit, paso.magnitude, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<ControlJugador>() == null)
            { Fin(); return; }
            transform.position += paso;
            var j = ControlJugador.I;
            if (j != null)
            {
                var c = j.transform.position + Vector3.up * 0.85f;
                if (Mathf.Abs(c.x - transform.position.x) < radio + 0.35f && Mathf.Abs(c.y - transform.position.y) < radio + 0.85f)
                {
                    if (!j.Invencible && DirectorSaltos.I != null) DirectorSaltos.I.Herido(transform.position);
                    Fin(); return;
                }
            }
            if (vida <= 0f) Fin();
        }

        void Fin()
        {
            Sonido.Fx3D(sonidoFin, transform.position, 0.7f, 1f, 20f);
            Salpicar(transform.position, color, 10, 0.5f);
            Destroy(gameObject);
        }

        public static void Salpicar(Vector3 pos, Color c, int n, float tam)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2f);
            for (int i = 0; i < n; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(g.GetComponent<Collider>());
                g.GetComponent<Renderer>().sharedMaterial = m;
                g.transform.position = pos;
                g.transform.localScale = Vector3.one * Random.Range(0.06f, 0.15f) * tam * 2f;
                var v = Random.insideUnitSphere * 4f; v.y = Mathf.Abs(v.y) + 2f; v.z *= 0.3f;
                g.AddComponent<Gota>().Vel = v;
            }
        }
    }

    public class Gota : MonoBehaviour
    {
        public Vector3 Vel; float vida = 0.6f;
        void Update()
        {
            Vel += Vector3.down * 15f * Time.deltaTime;
            transform.position += Vel * Time.deltaTime;
            vida -= Time.deltaTime;
            transform.localScale *= 1f - Time.deltaTime * 1.2f;
            if (vida <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>Bomba que cae: al tocar el suelo explota con radio y te lanza si estás cerca.</summary>
    public class Bomba : MonoBehaviour
    {
        float vy, vida = 4f; Light chispa;

        public static void Soltar(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.5f;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            m.SetColor("_BaseColor", new Color(0.12f, 0.12f, 0.14f)); m.SetFloat("_Smoothness", 0.7f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            var b = go.AddComponent<Bomba>();
            b.chispa = new GameObject("Mecha").AddComponent<Light>();
            b.chispa.transform.SetParent(go.transform, false);
            b.chispa.transform.localPosition = Vector3.up * 0.6f;
            b.chispa.type = LightType.Point; b.chispa.color = new Color(1f, 0.6f, 0.2f); b.chispa.range = 2f;
        }

        void Update()
        {
            vida -= Time.deltaTime;
            vy -= 14f * Time.deltaTime;
            var paso = Vector3.up * vy * Time.deltaTime;
            if (chispa != null) chispa.intensity = 2f + Mathf.Sin(Time.time * 40f) * 1.5f;
            bool choca = Physics.Raycast(transform.position, Vector3.down, Mathf.Abs(paso.y) + 0.25f, ~0, QueryTriggerInteraction.Ignore);
            var j = ControlJugador.I;
            bool tocaJugador = j != null && Vector3.Distance(j.transform.position + Vector3.up * 0.8f, transform.position) < 0.8f;
            if (choca || tocaJugador || vida <= 0f) { Explotar(); return; }
            transform.position += paso;
        }

        void Explotar()
        {
            var p = transform.position;
            Sonido.Fx3D("explosion_grande", p, 0.8f, 1.2f, 30f);
            SlimeExplosivo.Estallido(p, 1.6f);
            Proyectil.Salpicar(p, new Color(1f, 0.55f, 0.15f), 14, 0.6f);
            var j = ControlJugador.I;
            if (j != null)
            {
                var d = j.transform.position + Vector3.up * 0.8f - p;
                if (d.magnitude < 1.9f && !j.Invencible)
                {
                    j.Empujar(new Vector3(Mathf.Sign(d.x + 0.001f) * 7f, 8f, 0));
                    if (DirectorSaltos.I != null) DirectorSaltos.I.Herido(p);
                }
            }
            Destroy(gameObject);
        }
    }
}
