using System.Collections.Generic;

namespace LUM
{
    /// <summary>Frases cortas al perder: qué hiciste mal y qué probar la próxima vez.</summary>
    public static class Consejos
    {
        static readonly Dictionary<MotivoDerrota, string[]> General = new Dictionary<MotivoDerrota, string[]>
        {
            { MotivoDerrota.AcusoVerdad, new[] { "Acusaste muy pronto: espera a que dude.", "Decía la verdad. Fíjate en su tic antes de acusar.", "No acuses solo por miedo: cuenta las cartas." } },
            { MotivoDerrota.PilladoMintiendo, new[] { "Te pillaron: miente cuando ya hayan acusado hace poco.", "Alterna verdades y mentiras para que no te lean.", "Mentir siempre te hace predecible." } },
            { MotivoDerrota.FarolGrande, new[] { "Demasiadas cartas para un farol: suelta una o dos.", "Un farol grande llama la atención. Hazlo pequeño." } },
            { MotivoDerrota.NoAcuso, new[] { "Dejaste pasar una mentira clave.", "Si la apuesta es imposible, ¡grita mentiroso!" } },
            { MotivoDerrota.SinCredibilidad, new[] { "Perdiste credibilidad poco a poco: arriesga menos.", "Guarda tus mentiras para el final." } },
            { MotivoDerrota.Tiempo, new[] { "Se acabó el tiempo: decide antes.", "Empieza por la pista más segura." } },
            { MotivoDerrota.Otro, new[] { "Observa cómo miente cada capitán.", "Cada rival tiene un tic: apréndetelo." } },
        };

        public static string Para(ResultadoMinijuego r)
        {
            if (r.Victoria) return "";
            if (!string.IsNullOrEmpty(r.Detalle) && r.MinijuegoId != "cartas") return r.Detalle;
            if (!General.TryGetValue(r.Motivo, out var lista)) lista = General[MotivoDerrota.Otro];
            return lista[UnityEngine.Random.Range(0, lista.Length)];
        }
    }

    /// <summary>Trofeos: se comprueban al terminar cada partida.</summary>
    public static class Trofeos
    {
        public struct Def { public string Id, Nombre, Desc; }

        public static readonly Def[] Lista =
        {
            new Def { Id = "primera",   Nombre = "Primer botín",        Desc = "Gana tu primera partida." },
            new Def { Id = "aprendiz",  Nombre = "Aprendiz de mentiroso",Desc = "Pierde una partida y aprende." },
            new Def { Id = "v10",       Nombre = "Lengua afilada",      Desc = "Gana 10 partidas." },
            new Def { Id = "v50",       Nombre = "Embustero de taberna",Desc = "Gana 50 partidas." },
            new Def { Id = "v150",      Nombre = "Rey de los faroles",  Desc = "Gana 150 partidas." },
            new Def { Id = "acto1",     Nombre = "Dueño del puerto",    Desc = "Completa el Acto 1." },
            new Def { Id = "acto2",     Nombre = "Superviviente",       Desc = "Completa el Acto 2." },
            new Def { Id = "acto3",     Nombre = "La última mentira",   Desc = "Completa la Historia." },
            new Def { Id = "jefelimpio",Nombre = "Sin pestañear",       Desc = "Vence a un jefe sin perder ni una vez." },
            new Def { Id = "n10",       Nombre = "Oficial",             Desc = "Llega al nivel 10." },
            new Def { Id = "n25",       Nombre = "Capitán temido",      Desc = "Llega al nivel 25." },
            new Def { Id = "n50",       Nombre = "Leyenda",             Desc = "Llega al nivel 50." },
            new Def { Id = "racha5",    Nombre = "Imparable",           Desc = "Racha de 5 en Arcade." },
            new Def { Id = "racha10",   Nombre = "Maldición del mar",   Desc = "Racha de 10 en Arcade." },
            new Def { Id = "rico",      Nombre = "Cofre lleno",         Desc = "Junta 1000 doblones." },
            new Def { Id = "todos",     Nombre = "Maestro del engaño",  Desc = "Supera los 18 minijuegos." },
        };

        public static bool Tiene(string id) => Perfil.D.Trofeos.Contains(id);

        /// <summary>Da el trofeo si no lo tenía. Devuelve el nombre si es nuevo, o null.</summary>
        public static string Dar(string id)
        {
            if (Tiene(id)) return null;
            Perfil.D.Trofeos.Add(id);
            foreach (var d in Lista) if (d.Id == id) return "Trofeo: " + d.Nombre;
            return null;
        }

        /// <summary>Comprueba los trofeos generales y añade los nuevos a la lista.</summary>
        public static void Comprobar(ResultadoMinijuego r, List<string> novedades, int rachaArcade = 0)
        {
            var d = Perfil.D;
            System.Action<bool, string> T = (cond, id) => { if (cond) { var nuevo = Dar(id); if (nuevo != null) novedades.Add(nuevo); } };
            T(r.Victoria, "primera");
            T(!r.Victoria, "aprendiz");
            T(d.Victorias >= 10, "v10");
            T(d.Victorias >= 50, "v50");
            T(d.Victorias >= 150, "v150");
            int n = Perfil.Nivel;
            T(n >= 10, "n10");
            T(n >= 25, "n25");
            T(n >= 50, "n50");
            T(rachaArcade >= 5, "racha5");
            T(rachaArcade >= 10, "racha10");
            T(d.Doblones >= 1000, "rico");
            int superados = 0;
            foreach (var m in d.Minijuegos) if (m.Superado) superados++;
            T(superados >= 18, "todos");
            Perfil.Guardar();
        }
    }
}
