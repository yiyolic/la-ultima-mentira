using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Anima un personaje del Ultimate Space Kit por nombre de animación (Idle, Walk, Run, Yes, No, Wave,
    /// HitReact, Death…). Si una animación no existe en ese modelo usa una parecida.
    /// También sabe caminar hasta un punto (para las cinemáticas).
    /// </summary>
    public class PersonajeEspacio : MonoBehaviour
    {
        public string Id;
        public Animator Anim;
        /// <summary>Avisa de cada gesto (Wave, Yes, Punch…) a un cuerpo hecho a mano que sustituye al modelo (p. ej. el capitán gigante).</summary>
        public System.Action<string> AlGesto;
        string actual = "";
        bool bloqueada;   // una animación de una sola vez (Yes, Wave…) en curso

        void Awake()
        {
            if (Anim == null) Anim = GetComponentInChildren<Animator>();
            if (Anim != null) { Anim.applyRootMotion = false; Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        }

        void Start() { if (actual == "") Bucle("Idle"); }

        static readonly string[][] Equivalencias =
        {
            new[] { "Idle", "Flying_Idle" },
            new[] { "Walk", "Fast_Flying", "Flying_Idle", "Run" },
            new[] { "Run", "Fast_Flying", "Walk" },
            new[] { "Wave", "Hello", "Yes" },
            new[] { "Hello", "Wave", "Yes" },
            new[] { "HitReact", "HitRecieve_1", "No" },
            new[] { "HitRecieve_1", "HitReact", "No" },
            new[] { "Dance", "Wave", "Yes" },
            new[] { "Punch", "Kick", "Headbutt", "Shoot_Small", "Weapon" },
            new[] { "Shoot", "Run_Gun_Shoot", "Shoot_Small", "Punch" },
            new[] { "Jump", "Jump_NoHeight", "Jump_Idle" },
            new[] { "Jump_Land", "Jump_Landing" },
            new[] { "Jump_Idle", "Jump", "Fast_Flying" },
        };

        bool Existe(string n) => Anim != null && Anim.runtimeAnimatorController != null && Anim.HasState(0, Animator.StringToHash(n));

        string Resolver(string n)
        {
            if (Existe(n)) return n;
            foreach (var eq in Equivalencias)
                if (eq[0] == n)
                    foreach (var alt in eq) if (Existe(alt)) return alt;
            return Existe("Idle") ? "Idle" : null;
        }

        /// <summary>Animación en bucle (Idle, Walk, Run…).</summary>
        public void Bucle(string n, float fundido = 0.18f)
        {
            if (bloqueada) return;
            var r = Resolver(n);
            if (r == null || r == actual) return;
            actual = r;
            Anim.CrossFadeInFixedTime(r, fundido);
        }

        /// <summary>Animación de una sola vez (Yes, No, Wave, HitReact, Death…). Tras ella vuelve a Idle salvo Death.</summary>
        public void Una(string n, float fundido = 0.12f)
        {
            AlGesto?.Invoke(n);
            var r = Resolver(n);
            if (r == null) return;
            StopAllCoroutines();
            StartCoroutine(UnaVez(r, fundido, n == "Death"));
        }

        IEnumerator UnaVez(string r, float fundido, bool quedarse)
        {
            bloqueada = true;
            actual = r;
            Anim.CrossFadeInFixedTime(r, fundido);
            yield return null;
            yield return null;
            float dur = 1f;
            var info = Anim.GetNextAnimatorStateInfo(0);
            if (info.length > 0.05f) dur = info.length; else { info = Anim.GetCurrentAnimatorStateInfo(0); if (info.length > 0.05f) dur = info.length; }
            yield return new WaitForSeconds(Mathf.Clamp(dur - fundido, 0.2f, 4f));
            if (quedarse) yield break;
            bloqueada = false;
            actual = "";
            Bucle("Idle");
        }

        public void Desbloquear() { StopAllCoroutines(); bloqueada = false; actual = ""; }

        /// <summary>Camina (o corre) hasta un punto del suelo y se para mirando hacia donde iba.</summary>
        public IEnumerator IrA(Vector3 destino, float velocidad = 1.6f, bool correr = false)
        {
            Desbloquear();
            Bucle(correr ? "Run" : "Walk");
            // solo en horizontal: si la altura cambia (cae, sube un escalón) nunca se inclina
            while (true)
            {
                var d = destino - transform.position; d.y = 0;
                if (d.sqrMagnitude <= 0.02f) break;
                var paso = Mathf.Min(d.magnitude, velocidad * Time.deltaTime);
                transform.position += d.normalized * paso;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), Time.deltaTime * 8f);
                yield return null;
            }
            Bucle("Idle");
        }

        public IEnumerator Girar(Vector3 mirarA, float dur = 0.35f)
        {
            var d = mirarA - transform.position; d.y = 0;
            if (d.sqrMagnitude < 0.001f) yield break;
            var ini = transform.rotation; var fin = Quaternion.LookRotation(d);
            for (float t = 0; t < 1; t += Time.deltaTime / dur) { transform.rotation = Quaternion.Slerp(ini, fin, t); yield return null; }
            transform.rotation = fin;
        }

        /// <summary>Altura aproximada de la cabeza (para encuadrar con la cámara).</summary>
        public Vector3 Cabeza
        {
            get
            {
                var b = new Bounds(transform.position + Vector3.up, Vector3.one * 0.1f);
                bool primero = true;
                foreach (var r in GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || !r.enabled) continue;
                    if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
                }
                return new Vector3(transform.position.x, b.min.y + b.size.y * 0.82f, transform.position.z);
            }
        }
    }
}
