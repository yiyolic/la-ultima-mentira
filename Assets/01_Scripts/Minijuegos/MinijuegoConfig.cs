using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    public enum Escenario { Camarote, Taberna, Cubierta, Isla }

    /// <summary>Ficha de un minijuego: qué es, en qué acto va y contra quién se juega.</summary>
    [CreateAssetMenu(menuName = "La Última Mentira/Minijuego", fileName = "Minijuego")]
    public class MinijuegoConfig : ScriptableObject
    {
        public string Id = "cartas";
        public string Nombre = "Cartas del mentiroso";
        [Range(1, 3)] public int Acto = 1;
        [Range(1, 18)] public int Orden = 1;
        [TextArea] public string Descripcion;
        [Tooltip("Ids de CapitanDef. Vacío = rivales por defecto del acto.")]
        public string[] RivalIds = new string[0];
        public Escenario Escenario = Escenario.Camarote;
        [Tooltip("¿Ya está programado? Los que no, aparecen como «próximamente».")]
        public bool Implementado;

        public static MinijuegoConfig Crear(string id, string nombre, int acto, int orden, Escenario esc, string desc, bool hecho = false)
        {
            var c = CreateInstance<MinijuegoConfig>();
            c.name = id;
            c.Id = id; c.Nombre = nombre; c.Acto = acto; c.Orden = orden;
            c.Escenario = esc; c.Descripcion = desc; c.Implementado = hecho;
            return c;
        }
    }

    /// <summary>Los 18 minijuegos de la Historia, en orden. Fuente única de verdad.</summary>
    public static class CatalogoMinijuegos
    {
        static List<MinijuegoConfig> lista;

        public static IReadOnlyList<MinijuegoConfig> Todos
        {
            get
            {
                if (lista == null) Construir();
                return lista;
            }
        }

        public static MinijuegoConfig Buscar(string id)
        {
            foreach (var c in Todos) if (c.Id == id) return c;
            return null;
        }

        public static IEnumerable<MinijuegoConfig> DelActo(int acto)
        {
            foreach (var c in Todos) if (c.Acto == acto) yield return c;
        }

        public static readonly string[] NombreActo = { "", "El puerto", "La travesía", "La isla del tesoro" };

        static void Construir()
        {
            const Escenario T = Escenario.Taberna, C = Escenario.Cubierta, I = Escenario.Isla;
            lista = new List<MinijuegoConfig>
            {
                // Acto 1 · El puerto: te haces un nombre
                MinijuegoConfig.Crear("cartas",      "Cartas del mentiroso",   1, 1,  T, "Juega cartas boca abajo y declara su rango. Miente o acusa."),
                MinijuegoConfig.Crear("perla",       "El trile de la perla",   1, 2,  T, "Trile con doblones: sigue la perla, apuesta y caza al estafador si la palmea."),
                MinijuegoConfig.Crear("ron",         "Faroles de ron",         1, 3,  T, "Cada ronda se apuesta; aguantas el farol o te retiras."),
                MinijuegoConfig.Crear("dados",       "Dados del mentiroso",    1, 4,  T, "Dados bajo el cubilete: sube la apuesta o grita «¡mentiroso!»."),
                MinijuegoConfig.Crear("trueque",     "Trueque en la isla",     1, 5,  T, "Intercambias mercancía; el otro exagera lo que vale la suya."),
                MinijuegoConfig.Crear("subasta",     "Subasta tramposa",       1, 6,  T, "Pujas por cofres cerrados mientras los rivales farolean sobre su contenido."),
                // Acto 2 · La travesía: todos buscan el tesoro
                MinijuegoConfig.Crear("mapa",        "El mapa falso",          2, 7,  C, "Dos capitanes te venden mapas; uno es falso. Interrógalos y elige."),
                MinijuegoConfig.Crear("contrabando", "Contrabando en el puerto",2, 8, C, "Pasa mercancía por la aduana mintiendo; el guardia decide si te revisa."),
                MinijuegoConfig.Crear("botella",     "La botella con mensaje", 2, 9,  C, "Mensajes en botellas: algunos verdaderos, otros trampas."),
                MinijuegoConfig.Crear("tormenta",    "La tormenta",            2, 10, C, "La tripulación vota el rumbo y alguien miente sobre la brújula."),
                MinijuegoConfig.Crear("interrogatorio","Interrogatorio",       2, 11, C, "Un espía cuenta su historia; señala qué partes son mentira."),
                MinijuegoConfig.Crear("testigo",     "El testigo",             2, 12, C, "Robaron algo del barco; cada capitán da su versión. Encuentra al ladrón."),
                // Acto 3 · La isla del tesoro: la venganza
                MinijuegoConfig.Crear("fantasma",    "El pirata fantasma",     3, 13, I, "Un fantasma solo responde con verdades a medias."),
                MinijuegoConfig.Crear("botin",       "Botín compartido",       3, 14, I, "Repartes un cofre declarando en secreto cuánto te llevas."),
                MinijuegoConfig.Crear("canon",       "Ruleta del cañón",       3, 15, I, "Cargas balas en secreto y declaras cuántas hay; el otro decide si dispara."),
                MinijuegoConfig.Crear("juicio",      "El juicio del almirante",3, 16, I, "Defiéndete ante el almirante: tu coartada debe cuadrar."),
                MinijuegoConfig.Crear("juramento",   "El juramento",           3, 17, I, "Pactos con aliados: ¿quién romperá su palabra primero?"),
                MinijuegoConfig.Crear("motin",       "El motín",               3, 18, I, "Final: descubre al traidor de tu tripulación, o engaña a todos si lo eres."),
            };
        }
    }
}
