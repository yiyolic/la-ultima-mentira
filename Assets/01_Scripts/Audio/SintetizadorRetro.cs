using System;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Efectos de sonido 8-bit sintetizados por código (onda cuadrada, triangular y ruido),
    /// como en las consolas arcade. También compone en tiempo real un bucle de música chiptune pirata.
    /// </summary>
    public static class SintetizadorRetro
    {
        const int SR = 22050;
        enum Onda { Cuadrada, Pulso, Triangular, Ruido, Sierra }

        struct Nota
        {
            public float F0, F1, Dur, Vol;
            public Onda Onda;
            public Nota(float f0, float f1, float dur, Onda o, float vol = 0.5f) { F0 = f0; F1 = f1; Dur = dur; Onda = o; Vol = vol; }
        }

        static float Muestra(Onda o, float fase, ref uint ruido, ref float ultimoRuido, float faseAnterior)
        {
            float p = fase - Mathf.Floor(fase);
            switch (o)
            {
                case Onda.Cuadrada: return p < 0.5f ? 1f : -1f;
                case Onda.Pulso: return p < 0.25f ? 1f : -1f;
                case Onda.Triangular: return 4f * Mathf.Abs(p - 0.5f) - 1f;
                case Onda.Sierra: return 2f * p - 1f;
                default:
                    // ruido estilo NES: cambia al pasar de ciclo
                    if (Mathf.Floor(fase) != Mathf.Floor(faseAnterior))
                    {
                        ruido ^= ruido << 13; ruido ^= ruido >> 17; ruido ^= ruido << 5;
                        ultimoRuido = (ruido & 0xFFFF) / 32768f - 1f;
                    }
                    return ultimoRuido;
            }
        }

        /// <summary>Secuencia de notas una tras otra (con barrido de frecuencia y caída de volumen).</summary>
        static AudioClip Secuencia(string nombre, params Nota[] notas)
        {
            int total = 0;
            foreach (var n in notas) total += Mathf.CeilToInt(n.Dur * SR);
            var data = new float[total + SR / 50];
            int i0 = 0;
            uint ruido = 0x12345u;
            float ult = 0f;
            foreach (var n in notas)
            {
                int len = Mathf.CeilToInt(n.Dur * SR);
                float fase = 0f, faseAnt = 0f;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    float f = Mathf.Lerp(n.F0, n.F1, t);
                    faseAnt = fase;
                    fase += f / SR;
                    float env = Mathf.Min(1f, i / (SR * 0.004f)) * (1f - t) * (1f - t * 0.3f);
                    if (n.F0 > 0f) data[i0 + i] += Muestra(n.Onda, fase, ref ruido, ref ult, faseAnt) * env * n.Vol;
                }
                i0 += len;
            }
            var clip = AudioClip.Create(nombre, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        static Nota N(float f0, float f1, float d, Onda o = Onda.Cuadrada, float v = 0.4f) => new Nota(f0, f1, d, o, v);
        static float Nt(int semitono) => 440f * Mathf.Pow(2f, semitono / 12f); // 0 = La4

        /// <summary>Sustituye todos los sonidos del juego por versiones 8-bit.</summary>
        public static void Aplicar(AudioKit a)
        {
            a.Clic = Secuencia("8bit_clic", N(1200, 1200, 0.035f, Onda.Pulso, 0.3f));
            a.CartaDeslizar = new[]
            {
                Secuencia("8bit_sel1", N(660, 990, 0.06f, Onda.Cuadrada, 0.3f)),
                Secuencia("8bit_sel2", N(740, 1100, 0.06f, Onda.Cuadrada, 0.3f)),
            };
            a.CartaColocar = new[]
            {
                Secuencia("8bit_carta1", N(2200, 800, 0.05f, Onda.Ruido, 0.35f), N(330, 220, 0.05f, Onda.Cuadrada, 0.25f)),
                Secuencia("8bit_carta2", N(2600, 900, 0.05f, Onda.Ruido, 0.35f), N(294, 196, 0.05f, Onda.Cuadrada, 0.25f)),
            };
            var bar = new List<Nota>();
            for (int k = 0; k < 10; k++) { bar.Add(N(3000, 1500, 0.035f, Onda.Ruido, 0.3f)); bar.Add(N(0, 0, 0.02f)); }
            a.Barajar = Secuencia("8bit_barajar", bar.ToArray());
            a.CartaRevelar = Secuencia("8bit_revelar", N(Nt(3), Nt(3), 0.06f), N(Nt(7), Nt(7), 0.06f), N(Nt(10), Nt(10), 0.06f), N(Nt(15), Nt(15), 0.12f));
            a.RecogerPila = new[] { Secuencia("8bit_recoger", N(1600, 300, 0.25f, Onda.Ruido, 0.3f), N(220, 110, 0.12f, Onda.Triangular, 0.5f)) };
            a.Acusacion = Secuencia("8bit_mentiroso", N(Nt(3), Nt(3), 0.09f, Onda.Pulso, 0.45f), N(Nt(10), Nt(10), 0.09f, Onda.Pulso, 0.45f),
                                    N(Nt(3), Nt(3), 0.09f, Onda.Pulso, 0.45f), N(Nt(10), Nt(15), 0.2f, Onda.Pulso, 0.45f));
            a.Disparo = Secuencia("8bit_disparo", N(1800, 120, 0.32f, Onda.Ruido, 0.6f));
            a.Canon = Secuencia("8bit_canon", N(600, 40, 0.6f, Onda.Ruido, 0.7f));
            a.Impacto = Secuencia("8bit_impacto", N(220, 55, 0.18f, Onda.Cuadrada, 0.5f), N(900, 200, 0.1f, Onda.Ruido, 0.4f));
            a.DolorHumano = new[] { Secuencia("8bit_dolor", N(520, 260, 0.22f, Onda.Pulso, 0.4f)) };
            a.DolorAlien = Secuencia("8bit_dolor_alien", N(300, 900, 0.1f, Onda.Sierra, 0.35f), N(900, 150, 0.2f, Onda.Sierra, 0.35f));
            a.MuerteJugador = Secuencia("8bit_muerte", N(Nt(7), Nt(7), 0.12f), N(Nt(6), Nt(6), 0.12f), N(Nt(5), Nt(5), 0.12f), N(Nt(4), Nt(-20), 0.6f, Onda.Triangular, 0.6f));
            a.MuerteAlien = Secuencia("8bit_muerte_alien", N(800, 60, 0.7f, Onda.Sierra, 0.4f), N(400, 40, 0.3f, Onda.Ruido, 0.4f));
            a.Risas = new[]
            {
                Secuencia("8bit_risa1", N(Nt(12), Nt(10), 0.08f), N(0, 0, 0.04f), N(Nt(12), Nt(10), 0.08f), N(0, 0, 0.04f), N(Nt(15), Nt(9), 0.16f)),
                Secuencia("8bit_risa2", N(Nt(5), Nt(3), 0.07f, Onda.Pulso), N(0, 0, 0.04f), N(Nt(5), Nt(3), 0.07f, Onda.Pulso), N(0, 0, 0.04f), N(Nt(7), Nt(0), 0.18f, Onda.Pulso)),
            };
            a.Paginas = Secuencia("8bit_radar", N(400, 1600, 0.18f, Onda.Triangular, 0.5f), N(1600, 1600, 0.05f, Onda.Triangular, 0.3f), N(1600, 1600, 0.05f, Onda.Triangular, 0.2f));
            a.Cadenas = Secuencia("8bit_sabotaje", N(110, 90, 0.3f, Onda.Sierra, 0.45f), N(3000, 500, 0.15f, Onda.Ruido, 0.35f));
            a.Victoria = Secuencia("8bit_victoria",
                N(Nt(3), Nt(3), 0.12f), N(Nt(7), Nt(7), 0.12f), N(Nt(10), Nt(10), 0.12f), N(Nt(15), Nt(15), 0.24f),
                N(Nt(10), Nt(10), 0.12f), N(Nt(15), Nt(15), 0.5f, Onda.Pulso, 0.5f));
            a.Derrota = Secuencia("8bit_derrota",
                N(Nt(7), Nt(7), 0.25f, Onda.Triangular, 0.6f), N(Nt(3), Nt(3), 0.25f, Onda.Triangular, 0.6f),
                N(Nt(0), Nt(0), 0.25f, Onda.Triangular, 0.6f), N(Nt(-2), Nt(-5), 0.7f, Onda.Triangular, 0.6f));
            a.MonedaCaida = Secuencia("8bit_moneda", N(988, 988, 0.07f, Onda.Pulso, 0.35f), N(1319, 1319, 0.25f, Onda.Pulso, 0.35f));
            a.Monedas = Secuencia("8bit_monedas", N(988, 988, 0.06f, Onda.Pulso), N(1319, 1319, 0.06f, Onda.Pulso), N(1568, 1568, 0.06f, Onda.Pulso), N(1976, 1976, 0.2f, Onda.Pulso));
            a.Trueno = Secuencia("8bit_trueno", N(300, 40, 1.4f, Onda.Ruido, 0.5f));
            // en modo arcade no hay ambiente realista: suena la música chiptune
            a.Lluvia = null;
            a.Bandera = null;
            a.Crujidos = new AudioClip[0];
        }

        /// <summary>Bucle de música chiptune pirata (Re menor, 140 ppm): melodía cuadrada, bajo triangular y percusión de ruido.</summary>
        public static AudioClip Musica()
        {
            const float bpm = 140f;
            float corchea = 60f / bpm / 2f;
            // melodía (semitonos desde La4; -99 = silencio), 64 corcheas
            int[] mel =
            {
                -7,-99,-7,-5,-3,-99,-3,-2, 0,-99,-2,-3,-5,-99,-7,-99,
                -7,-99,-7,-5,-3,-99,-3,-2, -5,-99,-3,-5,-7,-99,-99,-99,
                0,-99,0,2,3,-99,3,2, 0,-99,-2,-3,-2,-99,0,-99,
                -3,-99,-2,0,-2,-99,-3,-5, -7,-99,-5,-3,-7,-99,-99,-99,
            };
            // bajo: raíz por compás (Re, Re, Fa, Do, Re, Sib, Do, Re)
            int[] bajo = { -19, -19, -16, -21, -19, -23, -21, -19 };
            int pasos = mel.Length;
            int len = Mathf.CeilToInt(pasos * corchea * SR);
            var data = new float[len];
            uint ruido = 0xBEEFu;
            float ult = 0f;
            float fM = 0f, fB = 0f, fR = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SR;
                int paso = Mathf.Min(pasos - 1, (int)(t / corchea));
                float tp = t - paso * corchea; // tiempo dentro de la corchea
                float s = 0f;

                int m = mel[paso];
                if (m > -99)
                {
                    float fm = Nt(m) * (1f + 0.004f * Mathf.Sin(t * 30f)); // vibrato
                    float a = fM; fM += fm / SR;
                    float env = Mathf.Clamp01(1f - tp / (corchea * 1.1f)) * 0.9f + 0.1f;
                    s += Muestra(Onda.Pulso, fM, ref ruido, ref ult, a) * 0.16f * env;
                }

                int compas = Mathf.Min(bajo.Length - 1, paso / 8);
                int nb = bajo[compas] + ((paso % 2 == 1) ? 12 : 0); // bajo saltarín de octavas
                float b0 = fB; fB += Nt(nb) / SR;
                s += Muestra(Onda.Triangular, fB, ref ruido, ref ult, b0) * 0.28f * Mathf.Clamp01(1f - tp / corchea * 0.6f);

                // percusión: bombo en tiempos fuertes, charles en cada corchea
                if (tp < 0.05f)
                {
                    float r0 = fR; fR += (paso % 4 == 0 ? 90f : 7000f) / SR;
                    float env = 1f - tp / 0.05f;
                    s += (paso % 4 == 0
                        ? Muestra(Onda.Triangular, fR, ref ruido, ref ult, r0) * 0.35f
                        : Muestra(Onda.Ruido, fR * 600f, ref ruido, ref ult, r0 * 600f) * 0.06f) * env;
                }
                data[i] = s;
            }
            var clip = AudioClip.Create("8bit_musica_pirata", len, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
