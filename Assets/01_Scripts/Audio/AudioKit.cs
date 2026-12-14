using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Sonidos del juego con grabaciones reales (CC0) de 07_sonido.
    /// Ambiente: lluvia sobre el camarote, bandera al viento y crujidos aleatorios del casco.
    /// </summary>
    public class AudioKit : MonoBehaviour
    {
        [Header("Cartas")]
        public AudioClip[] CartaColocar;
        public AudioClip[] CartaDeslizar;
        public AudioClip Barajar;
        public AudioClip CartaRevelar;
        public AudioClip[] RecogerPila;

        [Header("Combate")]
        public AudioClip Disparo;
        public AudioClip Impacto;
        public AudioClip[] DolorHumano;
        public AudioClip DolorAlien;
        public AudioClip MuerteJugador;
        public AudioClip MuerteAlien;
        public AudioClip[] Risas;
        public AudioClip Acusacion;

        [Header("Habilidades")]
        public AudioClip Paginas;
        public AudioClip Cadenas;

        [Header("Final de partida")]
        public AudioClip Victoria;
        public AudioClip Derrota;
        public AudioClip Monedas;
        public AudioClip MonedaCaida;
        public AudioClip Canon;

        [Header("Interfaz")]
        public AudioClip Clic;

        [Header("Ambiente")]
        public AudioClip Lluvia;
        public AudioClip Bandera;
        public AudioClip Trueno;
        public AudioClip[] Crujidos;

        [Header("Volumen")]
        [Range(0f, 1f)] public float VolumenEfectos = 1f;
        [Range(0f, 1f)] public float VolumenAmbiente = 0.6f;

        [Header("Arcade")]
        [Tooltip("Sonidos 8-bit sintetizados y música chiptune en lugar de las grabaciones reales")]
        public bool Retro8Bits = false;
        [Range(0f, 1f)] public float VolumenMusica = 0.35f;

        AudioSource sfx, lluvia, bandera, musica;

        void Awake()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            if (Retro8Bits)
            {
                SintetizadorRetro.Aplicar(this);
                musica = gameObject.AddComponent<AudioSource>();
                musica.clip = SintetizadorRetro.Musica();
                musica.loop = true;
                musica.volume = VolumenMusica;
                musica.Play();
            }
            // en la mesa de la aventura el ambiente (taberna, música) ya lo pone Sonido: no se dobla
            if (EnAventura) return;
            lluvia = Loop(Lluvia, 0.55f);
            bandera = Loop(Bandera, 0.12f);
        }

        static bool EnAventura => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == LUM.Aventura.EscMesa;

        void Start()
        {
            if (!EnAventura) StartCoroutine(CrujidosDelBarco());
        }

        AudioSource Loop(AudioClip clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.clip = clip;
            s.volume = vol * VolumenAmbiente;
            if (clip != null) s.Play();
            return s;
        }

        IEnumerator CrujidosDelBarco()
        {
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(5f, 12f));
                if (Crujidos == null || Crujidos.Length == 0) continue;
                // los crujidos de puerta, más graves, suenan como el casco de madera
                PlayAt(Crujidos[Random.Range(0, Crujidos.Length)], Random.Range(0.25f, 0.5f) * VolumenAmbiente, Random.Range(0.5f, 0.75f));
            }
        }

        // ───────────────────────── Reproducción ─────────────────────────

        void Play(AudioClip c, float vol = 1f)
        {
            if (c != null) sfx.PlayOneShot(c, vol * VolumenEfectos);
        }

        void PlayRandom(AudioClip[] cs, float vol = 1f)
        {
            if (cs == null || cs.Length == 0) return;
            Play(cs[Random.Range(0, cs.Length)], vol);
        }

        /// <summary>Sonido con tono propio (usa una fuente temporal).</summary>
        void PlayAt(AudioClip c, float vol, float pitch)
        {
            if (c == null) return;
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = c;
            s.pitch = pitch;
            s.volume = vol;
            s.Play();
            Destroy(s, c.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }

        IEnumerator Delayed(float t, System.Action a)
        {
            yield return new WaitForSeconds(t);
            a();
        }

        // ───────────────────────── API del juego ─────────────────────────

        public void Click() => Play(Clic, 0.5f);
        public void Select() => PlayRandom(CartaDeslizar, 0.55f);
        public void Shuffle() => Play(Barajar, 0.9f);
        public void Reveal() => Play(CartaRevelar, 0.9f);
        public void Collect() => PlayRandom(RecogerPila, 0.9f);
        public void Accuse() => Play(Acusacion, 0.8f);
        public void Shot() => Play(Disparo, 1f);
        public void Laugh() => PlayRandom(Risas, 0.85f);
        public void Radar() => Play(Paginas, 0.8f);
        public void Sabotage() => Play(Cadenas, 0.8f);
        public void Swap() => PlayRandom(CartaDeslizar, 0.8f);

        /// <summary>Coloca n cartas boca abajo, una tras otra.</summary>
        public void PlaceCards(int n) => StartCoroutine(PlaceRoutine(n));

        IEnumerator PlaceRoutine(int n)
        {
            for (int i = 0; i < Mathf.Max(1, n); i++)
            {
                if (CartaColocar != null && CartaColocar.Length > 0)
                    PlayAt(CartaColocar[Random.Range(0, CartaColocar.Length)], 0.9f * VolumenEfectos, Random.Range(0.94f, 1.08f));
                yield return new WaitForSeconds(0.11f);
            }
        }

        public void Hit(bool alien)
        {
            Play(Impacto, 0.8f);
            StartCoroutine(Delayed(0.05f, () =>
            {
                if (alien) PlayAt(DolorAlien, 0.9f * VolumenEfectos, Random.Range(0.9f, 1.1f));
                else PlayRandom(DolorHumano, 0.9f);
            }));
        }

        public void Death(bool alien) => Play(alien ? MuerteAlien : MuerteJugador, 1f);

        public void Win(bool humanWon)
        {
            // un solo sonido de final de partida
            Play(humanWon ? Victoria : Derrota, 1f);
        }

        public void Coin() => Play(MonedaCaida, 0.7f);

        /// <summary>Golpe en la mesa (tic del Bruto Abisal).</summary>
        public void Thump() => PlayAt(Impacto, 0.55f * VolumenEfectos, Random.Range(0.45f, 0.6f));

        /// <summary>Sonido del ataque propio de cada capitán.</summary>
        public void Attack(Ataque a)
        {
            switch (a)
            {
                case Ataque.Ectoplasma:
                    PlayAt(Disparo, 0.7f * VolumenEfectos, 0.5f);
                    if (Risas != null && Risas.Length > 0) PlayAt(Risas[Random.Range(0, Risas.Length)], 0.45f * VolumenEfectos, 0.6f);
                    break;
                case Ataque.Trabuco:
                    Play(Canon, 0.9f);
                    break;
                case Ataque.Latigo:
                    Play(Cadenas, 0.8f);
                    StartCoroutine(Delayed(0.25f, () => PlayAt(Impacto, 0.8f * VolumenEfectos, 1.3f)));
                    break;
                case Ataque.Cuchillas:
                    for (int k = 0; k < 4; k++)
                    {
                        int kk = k;
                        StartCoroutine(Delayed(0.09f * k, () => PlayAt(Cadenas, 0.35f * VolumenEfectos, 1.6f + kk * 0.1f)));
                    }
                    StartCoroutine(Delayed(0.4f, () => PlayAt(Impacto, 0.7f * VolumenEfectos, 1.3f)));
                    break;
                case Ataque.Acido:
                    PlayAt(CartaDeslizar != null && CartaDeslizar.Length > 0 ? CartaDeslizar[0] : Impacto, 0.8f * VolumenEfectos, 0.6f);
                    StartCoroutine(Delayed(0.45f, () => PlayAt(Impacto, 0.8f * VolumenEfectos, 1.7f)));
                    break;
                default:
                    Shot();
                    break;
            }
        }

        /// <summary>Trueno lejano (lo llama la tormenta tras cada relámpago).</summary>
        public void Thunder(float delay, float volume)
        {
            StartCoroutine(Delayed(delay, () => PlayAt(Trueno, volume * VolumenAmbiente, Random.Range(0.8f, 1.05f))));
        }
    }
}
