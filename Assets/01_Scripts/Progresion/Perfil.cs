using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LUM
{
    /// <summary>Progreso de un minijuego concreto.</summary>
    [Serializable]
    public class ProgresoMinijuego
    {
        public string Id;
        public bool Superado;       // jefe vencido en la Historia → disponible en Arcade y Multijugador
        public int Victorias, Derrotas;
        public int MejorArcade;     // mejor racha en Arcade
        public bool IntroVista;     // ya vio la explicación de 10 segundos
    }

    /// <summary>Formas de mentir que se desbloquean al subir de nivel.</summary>
    public enum Habilidad { Pista, OjoHalcon, CaraDePiedra, SieteVidas, DoblonSuerte }

    /// <summary>Todo lo que se guarda del jugador. Se escribe en JSON en persistentDataPath.</summary>
    [Serializable]
    public class DatosPerfil
    {
        public int Version = 1;
        public string Nombre = "Capitán";
        public int Puntos;
        public int Doblones;
        public int Partidas, Victorias, Derrotas;
        public bool TutorialVisto;

        // Historia
        public int HistoriaIdx;     // 0..17 · 18 = Historia completada
        public int Combate;         // 0..2 combates normales · 3 = jefe
        public int RachaJefe;       // victorias seguidas contra el jefe (hacen falta 3)
        public bool JefeSinPerder = true;
        public List<int> ActosVistos = new List<int>();

        public List<ProgresoMinijuego> Minijuegos = new List<ProgresoMinijuego>();
        public List<string> Trofeos = new List<string>();

        // Opciones
        public float Volumen = 1f;
        public float SensibilidadRaton = 1f;
        public int Calidad = -1;
        public bool PantallaCompleta = true;
        /// <summary>Modo de prueba: vidas extra en todas las partidas y sin perder progreso.</summary>
        public bool ControlMaestro;
        /// <summary>Volumen del sonido de fondo (música y ambiente) y de las voces de los diálogos (0..1).</summary>
        public float VolumenFondo = 1f, VolumenVoces = 1f;
    }

    public static class Perfil
    {
        static DatosPerfil datos;
        public static DatosPerfil D { get { if (datos == null) Cargar(); return datos; } }
        /// <summary>El interruptor directo del menú de inicio sólo sale en el editor o en builds de desarrollo.</summary>
        public static bool PuedeMaestro => Application.isEditor || Debug.isDebugBuild;
        /// <summary>Control maestro: se activa en la pausa con la contraseña (también en el juego publicado).</summary>
        public static bool Maestro => D.ControlMaestro;
        public const int VidasMaestro = 5;

        static string Ruta => Path.Combine(Application.persistentDataPath, "perfil_lum.json");

        // ───────────── Guardado ─────────────

        public static void Cargar()
        {
            try
            {
                datos = File.Exists(Ruta) ? JsonUtility.FromJson<DatosPerfil>(File.ReadAllText(Ruta)) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Mentiroso] Perfil dañado, se crea uno nuevo: " + e.Message);
                datos = null;
            }
            if (datos == null)
            {
                datos = new DatosPerfil();
                Migrar();
                Guardar();
            }
            if (datos.Minijuegos == null) datos.Minijuegos = new List<ProgresoMinijuego>();
            if (datos.Trofeos == null) datos.Trofeos = new List<string>();
            if (datos.ActosVistos == null) datos.ActosVistos = new List<int>();
        }

        public static void Guardar()
        {
            try { File.WriteAllText(Ruta, JsonUtility.ToJson(datos ?? new DatosPerfil(), true)); }
            catch (Exception e) { Debug.LogWarning("[Mentiroso] No se pudo guardar el perfil: " + e.Message); }
        }

        /// <summary>Primera vez: conserva lo que ya estaba en PlayerPrefs (versiones anteriores).</summary>
        static void Migrar()
        {
            datos.Puntos = PlayerPrefs.GetInt("LUM_mejor_arcade", 0) * 100;
            datos.TutorialVisto = PlayerPrefs.HasKey("LUM_principal_rape");
        }

        public static void Borrar()
        {
            datos = new DatosPerfil();
            Guardar();
        }

        // ───────────── Nivel y rango ─────────────

        public const int NivelMax = 50;

        /// <summary>Puntos totales necesarios para llegar a un nivel.</summary>
        public static int PuntosParaNivel(int nivel) => 20 * (nivel - 1) * nivel;

        public static int Nivel
        {
            get
            {
                int n = 1;
                while (n < NivelMax && D.Puntos >= PuntosParaNivel(n + 1)) n++;
                return n;
            }
        }

        public static float ProgresoNivel
        {
            get
            {
                int n = Nivel;
                if (n >= NivelMax) return 1f;
                int a = PuntosParaNivel(n), b = PuntosParaNivel(n + 1);
                return Mathf.Clamp01((D.Puntos - a) / (float)(b - a));
            }
        }

        static readonly string[] Rangos =
        {
            "Grumete", "Marinero", "Contramaestre", "Artillero", "Timonel",
            "Primer oficial", "Capitán", "Corsario", "Señor de los mares", "Leyenda de los 7 mares"
        };

        public static string Rango => RangoDe(Nivel);
        public static string RangoDe(int nivel) => Rangos[Mathf.Clamp((nivel - 1) / 5, 0, Rangos.Length - 1)];

        // ───────────── Formas de mentir (por nivel) ─────────────

        public static readonly int[] NivelHabilidad = { 3, 6, 10, 15, 20 };
        public static readonly string[] NombreHabilidad = { "Pista del loro", "Ojo de halcón", "Cara de piedra", "Siete vidas", "Doblón de la suerte" };
        public static readonly string[] DescHabilidad =
        {
            "Una pista por partida.",
            "Los tics de los rivales se notan más.",
            "Los rivales te pillan menos cuando mientes.",
            "Una vida extra en los duelos con vidas.",
            "Ganas un 25 % más de doblones.",
        };

        public static bool Tiene(Habilidad h) => Nivel >= NivelHabilidad[(int)h];

        // ───────────── Minijuegos ─────────────

        public static ProgresoMinijuego De(string id)
        {
            foreach (var m in D.Minijuegos) if (m.Id == id) return m;
            var nuevo = new ProgresoMinijuego { Id = id };
            D.Minijuegos.Add(nuevo);
            return nuevo;
        }

        /// <summary>Disponible fuera de la Historia: superado, o el de cartas desde el principio.</summary>
        public static bool Disponible(string id) => id == "cartas" || De(id).Superado;

        // ───────────── Recompensas ─────────────

        public struct Recompensa
        {
            public int Puntos, Doblones, NivelAntes, NivelDespues;
            public List<string> Novedades;   // trofeos, habilidades, capitanes…
        }

        /// <summary>Suma puntos y doblones de una partida y devuelve lo ganado.</summary>
        public static Recompensa Aplicar(ResultadoMinijuego r, bool cuentaEstadisticas = true)
        {
            var rec = new Recompensa { NivelAntes = Nivel, Novedades = new List<string>() };
            rec.Puntos = Mathf.Max(0, r.Puntos);
            rec.Doblones = Mathf.RoundToInt(rec.Puntos / 10f * (Tiene(Habilidad.DoblonSuerte) ? 1.25f : 1f));
            D.Puntos += rec.Puntos;
            D.Doblones += rec.Doblones;
            if (cuentaEstadisticas)
            {
                D.Partidas++;
                var m = De(r.MinijuegoId);
                if (r.Victoria) { D.Victorias++; m.Victorias++; }
                else { D.Derrotas++; m.Derrotas++; }
            }
            rec.NivelDespues = Nivel;
            for (int i = 0; i < NivelHabilidad.Length; i++)
                if (rec.NivelAntes < NivelHabilidad[i] && rec.NivelDespues >= NivelHabilidad[i])
                    rec.Novedades.Add("Nueva forma de mentir: " + NombreHabilidad[i] + " (" + DescHabilidad[i] + ")");
            if (rec.NivelDespues > rec.NivelAntes)
                rec.Novedades.Insert(0, "¡Nivel " + rec.NivelDespues + "! Rango: " + RangoDe(rec.NivelDespues));
            Guardar();
            return rec;
        }
    }
}
