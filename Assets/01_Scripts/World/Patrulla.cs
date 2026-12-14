using UnityEngine;

namespace LUM
{
    /// <summary>Un personaje 3D (Mixamo) que camina entre puntos del escenario y a veces mira a la mesa.</summary>
    public class Patrulla : MonoBehaviour
    {
        public Animator Anim;
        public Vector3[] Puntos = new Vector3[0];   // en el espacio del padre
        public float Velocidad = 1.6f;
        public float Pausa = 1.5f;
        public bool Flota;                          // fantasma: flota y vibra
        int i;
        float espera;

        void Start()
        {
            if (Puntos.Length > 0) transform.localPosition = Puntos[0];
            if (Anim != null) Anim.applyRootMotion = false;
        }

        void Update()
        {
            if (Flota)
            {
                var p = transform.localPosition;
                p.y = (Puntos.Length > 0 ? Puntos[i].y : 0f) + 0.35f + Mathf.Sin(Time.time * 1.7f) * 0.2f;
                transform.localPosition = p;
            }
            if (Puntos.Length < 2) return;
            if (espera > 0)
            {
                espera -= Time.deltaTime;
                if (Anim != null) Anim.speed = Mathf.MoveTowards(Anim.speed, 0f, Time.deltaTime * 3f);
                // mira hacia la mesa mientras espera
                var aMesa = -transform.position;
                aMesa.y = 0;
                if (aMesa.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(aMesa), Time.deltaTime * 2f);
                return;
            }
            if (Anim != null) Anim.speed = Mathf.MoveTowards(Anim.speed, 1f, Time.deltaTime * 2f);
            var destino = Puntos[i];
            var pos = transform.localPosition;
            var d = destino - pos;
            d.y = 0;
            if (d.magnitude < 0.15f)
            {
                i = (i + 1) % Puntos.Length;
                espera = Pausa * Random.Range(0.6f, 1.4f);
                return;
            }
            var paso = d.normalized * Velocidad * Time.deltaTime;
            transform.localPosition = pos + paso;
            var dirMundo = transform.parent != null ? transform.parent.TransformDirection(d) : d;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirMundo.normalized), Time.deltaTime * 5f);
        }
    }
}
