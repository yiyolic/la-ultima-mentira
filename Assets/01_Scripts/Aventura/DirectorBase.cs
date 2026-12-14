using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>Base de los directores de escena: marcas, jugador, cámara, HUD y efectos comunes.</summary>
    public abstract class DirectorBase : MonoBehaviour
    {
        protected HUDAventura HUD;
        protected CamaraAventura Cam;
        protected PersonajeEspacio Prota;
        protected ControlJugador Jugador;

        protected virtual void Awake()
        {
            var c = Camera.main;
            if (c == null) { var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); go.tag = "MainCamera"; c = go.GetComponent<Camera>(); }
            Cam = c.GetComponent<CamaraAventura>();
            if (Cam == null) Cam = c.gameObject.AddComponent<CamaraAventura>();
            HUD = HUDAventura.Crear();
        }

        /// <summary>Busca un objeto vacío «Marca_nombre» colocado por el generador de escenas.</summary>
        protected Transform Marca(string n)
        {
            var go = GameObject.Find("Marca_" + n);
            if (go == null) { Debug.LogWarning("[Aventura] Falta la marca " + n); return transform; }
            return go.transform;
        }

        protected Vector3 P(string n) => Marca(n).position;
        protected float Yaw(string n) => Marca(n).eulerAngles.y;

        /// <summary>Crea al protagonista elegido; con control = se puede manejar.</summary>
        protected PersonajeEspacio CrearProta(string marca, bool control, ControlJugador.Modo modo = ControlJugador.Modo.Libre)
        {
            var m = Marca(marca);
            Prota = Reparto.Crear(Reparto.Prota.Id, m.position, m.eulerAngles.y);
            Prota.gameObject.layer = 2;   // Ignore Raycast: la cámara no choca con él
            foreach (Transform t in Prota.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            if (control)
            {
                var cc = Prota.gameObject.AddComponent<CharacterController>();
                float h = 1.75f;
                cc.height = h; cc.radius = 0.38f; cc.center = Vector3.up * (h * 0.5f + 0.02f); cc.stepOffset = 0.35f; cc.slopeLimit = 50f;
                Jugador = Prota.gameObject.AddComponent<ControlJugador>();
                Jugador.Tipo = modo;
                Jugador.PlanoZ = m.position.z;
            }
            return Prota;
        }

        protected IEnumerator Decir(List<Linea> l, bool auto = false)
        {
            bool antes = Jugador != null && Jugador.Bloqueado;
            if (Jugador != null) Jugador.Bloqueado = true;
            HUD.Aviso(null);
            yield return DialogoUI.Mostrar(l, null, auto);
            if (Jugador != null) Jugador.Bloqueado = antes;
        }

        /// <summary>Plano de diálogo: cámara por encima del hombro de «desde» mirando a «hacia».</summary>
        protected void PlanoHombro(PersonajeEspacio desde, PersonajeEspacio hacia, float lado = 0.7f, bool corte = true)
        {
            if (desde == null || hacia == null) return;
            var a = desde.Cabeza; var b = hacia.Cabeza;
            var dir = (b - a); dir.y = 0; dir.Normalize();
            var der = Vector3.Cross(Vector3.up, dir);
            // si el que está de espaldas es mucho más alto (los grandullones), la cámara se abre y baja
            // a la altura del otro para que su cabeza no tape el plano
            float alto = Mathf.Max(0f, a.y - b.y);
            var pos = a - dir * (1.4f + alto * 0.6f) + der * lado * (1f + alto * 1.2f);
            pos.y = Mathf.Lerp(a.y, b.y, Mathf.Clamp01(alto * 1.5f)) + 0.25f;
            Cam.Plano(pos, Vector3.Lerp(a, b, 0.75f) + Vector3.down * 0.15f, corte, 3f);
        }

        /// <summary>Disparo de un guardia: fogonazo, línea de bala, sonido y el jugador cae.</summary>
        protected IEnumerator Disparo(PersonajeEspacio tirador, PersonajeEspacio victima) => Disparo(tirador, victima, true);

        protected IEnumerator Disparo(PersonajeEspacio tirador, PersonajeEspacio victima, bool esJugador)
        {
            tirador.Una("Shoot");
            yield return tirador.Girar(victima.transform.position, 0.2f);
            yield return new WaitForSeconds(0.35f);
            var desde = tirador.Cabeza + tirador.transform.forward * 0.6f + Vector3.down * 0.7f;
            var hasta = victima.Cabeza + Vector3.down * 0.5f;
            var go = new GameObject("Bala");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2; lr.SetPosition(0, desde); lr.SetPosition(1, hasta);
            lr.widthMultiplier = 0.06f;
            lr.material = Kit.Lit(new Color(1f, 0.85f, 0.4f), 0.5f, 0f);
            lr.material.EnableKeyword("_EMISSION"); lr.material.SetColor("_EmissionColor", new Color(4f, 3f, 1f));
            var luz = new GameObject("Fogonazo").AddComponent<Light>();
            luz.transform.position = desde; luz.type = LightType.Point; luz.color = new Color(1f, 0.75f, 0.3f); luz.intensity = 12f; luz.range = 8f;
            Sonido.Fx("disparo_pistola", 1f);
            victima.Una("Death");
            if (Cam != null) StartCoroutine(Temblor(0.35f, 0.25f));
            yield return new WaitForSeconds(0.12f);
            Destroy(go); Destroy(luz.gameObject, 0.08f);
            Sonido.Fx(esJugador ? "muerte_jugador" : "muerte_alien", 0.8f);
            yield return new WaitForSeconds(1.2f);
        }

        protected IEnumerator Temblor(float dur, float fuerza)
        {
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                Cam.transform.position += Random.insideUnitSphere * fuerza * (1f - t / dur);
                yield return null;
            }
        }

        protected void Musica(AudioClip c) { Sonido.Musica(c); }
    }
}
