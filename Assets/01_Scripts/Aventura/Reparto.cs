using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LUM
{
    public enum Papel { Protagonista, Rival, Guardia, Informante, Enemigo, Polizon, Portero }

    /// <summary>Un personaje del Ultimate Space Kit con su ficha (nombre, color, modelo y voz).</summary>
    public class FichaEspacio
    {
        public string Id, Nombre, Apodo, Modelo, Especie, Estilo;
        public Color Color;
        public Papel Papel;
        public float Altura = 1.8f;
        public CapitanDef Def;     // para la mesa de cartas
    }

    /// <summary>
    /// El reparto de la aventura espacial: 4 protagonistas elegibles (astronautas con toque pirata),
    /// la tripulación robot que juega al mentiroso, los guardias, el informante y los bichos del precipicio.
    /// Los prefabs están en Resources/Aventura/Personajes/&lt;Id&gt; (los crea el menú del editor).
    /// </summary>
    public static class Reparto
    {
        static CapitanDef D(string id, string nombre, Color c, Ability? com, Ataque at, Tic tic, float farol, int cartas, bool imita,
                            float sospecha, float calculo, float ticM, float ticV, string estilo, params string[] burlas)
        {
            return new CapitanDef
            {
                Id = id, Nombre = nombre, Color = c, Comodin = com, Ataque = at, Tic = tic,
                Farol = farol, CartasAlMentir = cartas, Imita = imita, Sospecha = sospecha, Calculo = calculo,
                TicMentira = ticM, TicVerdad = ticV, Estilo = estilo, Burlas = burlas,
            };
        }

        public static readonly FichaEspacio[] Protagonistas =
        {
            new FichaEspacio { Id = "finn", Nombre = "Finn", Apodo = "Lengua de Plata", Modelo = "Astronaut_FinnTheFrog", Especie = "Finn",
                Color = new Color(1f, 0.6f, 0.25f), Papel = Papel.Protagonista,
                Estilo = "Gato charlatán. Sus mentiras saltan antes de pensarlas… y, como buen gato, siempre caen de pie.",
                Def = D("finn", "Finn «Lengua de Plata»", new Color(1f, 0.6f, 0.25f), Ability.Intercambio, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0f, 0f,
                    "Gato charlatán: miente rápido y con una sonrisa.") },
            new FichaEspacio { Id = "barbara", Nombre = "Bárbara", Apodo = "Aguijón", Modelo = "Astronaut_BarbaraTheBee", Especie = "Barbara",
                Color = new Color(1f, 0.8f, 0.2f), Papel = Papel.Protagonista,
                Estilo = "Abeja de pocas palabras. Cuando pica, no avisa: su farol es un zumbido que nadie oye venir.",
                Def = D("barbara", "Bárbara «Aguijón»", new Color(1f, 0.8f, 0.2f), Ability.Sabotaje, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0f, 0f,
                    "Abeja seca y directa: el farol que no ves venir.") },
            new FichaEspacio { Id = "fernando", Nombre = "Fernando", Apodo = "Pico de Oro", Modelo = "Astronaut_FernandoTheFlamingo", Especie = "Fernando",
                Color = new Color(1f, 0.5f, 0.72f), Papel = Papel.Protagonista,
                Estilo = "Flamenco elegante. Miente sobre una sola pata y con la cabeza bien alta.",
                Def = D("fernando", "Fernando «Pico de Oro»", new Color(1f, 0.5f, 0.72f), Ability.Escudo, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0f, 0f,
                    "Flamenco con estilo: miente con elegancia.") },
            new FichaEspacio { Id = "rae", Nombre = "Rae", Apodo = "Cola Roja", Modelo = "Astronaut_RaeTheRedPanda", Especie = "Rae",
                Color = new Color(1f, 0.45f, 0.25f), Papel = Papel.Protagonista,
                Estilo = "Panda roja astuta. Cuenta las cartas, cuenta los doblones… y cuenta mentiras.",
                Def = D("rae", "Rae «Cola Roja»", new Color(1f, 0.45f, 0.25f), Ability.Radar, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0f, 0f,
                    "Panda calculadora: sabe qué cartas quedan.") },
        };

        /// <summary>La tripulación robot de La Última Mentira: los que juegan al mentiroso contra ti.</summary>
        public static readonly FichaEspacio[] Rivales =
        {
            new FichaEspacio { Id = "zumbido", Nombre = "Zumbido de Acero", Modelo = "Mech_BarbaraTheBee", Especie = "Barbara", Altura = 2.3f,
                Color = new Color(1f, 0.75f, 0.2f), Papel = Papel.Rival,
                Def = D("zumbido", "Zumbido de Acero", new Color(1f, 0.75f, 0.2f), Ability.Sabotaje, Ataque.Trabuco, Tic.GolpeaMesa, 0.35f, 3, false, 1.25f, 0.4f, 0.55f, 0.08f,
                    "Robot abeja: farolea a lo grande y golpea la mesa cuando miente.",
                    "¡Bzzz! Esa carta huele a mentira.", "Mi aguijón es de titanio.", "Zumba, zumba… y pierde.") },
            new FichaEspacio { Id = "piston", Nombre = "Flamenco Pistón", Modelo = "Mech_FernandoTheFlamingo", Especie = "Fernando", Altura = 2.3f,
                Color = new Color(1f, 0.45f, 0.65f), Papel = Papel.Rival,
                Def = D("piston", "Flamenco Pistón", new Color(1f, 0.45f, 0.65f), Ability.Escudo, Ataque.Cuchillas, Tic.MiraAOtroLado, 0.2f, 1, true, 0.9f, 0.8f, 0.5f, 0.1f,
                    "Robot flamenco: calcula cada carta y aparta la mirada al mentir.",
                    "Calculado. Recalculado. Perdiste.", "Sobre una pata y aún te gano.", "Elegancia hidráulica.") },
            new FichaEspacio { Id = "croac", Nombre = "Croac el Tramposo", Modelo = "Mech_FinnTheFrog", Especie = "Finn", Altura = 2.3f,
                Color = new Color(0.4f, 0.85f, 0.4f), Papel = Papel.Rival,
                Def = D("croac", "Croac el Tramposo", new Color(0.4f, 0.85f, 0.4f), Ability.Intercambio, Ataque.Latigo, Tic.Tentaculos, 0.45f, 2, true, 1.1f, 0.3f, 0.6f, 0.15f,
                    "Robot rana: copia tus jugadas y se le escapa la lengua cuando miente.",
                    "¡Croac! ¿Seguro que es verdad?", "Salto de charca en charca… y de mentira en mentira.", "Te copio y te gano.") },
            new FichaEspacio { Id = "panda", Nombre = "Panda Pólvora", Modelo = "Mech_RaeTheRedPanda", Especie = "Rae", Altura = 2.3f,
                Color = new Color(1f, 0.4f, 0.2f), Papel = Papel.Rival,
                Def = D("panda", "Panda Pólvora", new Color(1f, 0.4f, 0.2f), Ability.Radar, Ataque.Ectoplasma, Tic.OjosParpadean, 0.25f, 2, false, 1.4f, 0.6f, 0.5f, 0.1f,
                    "Robot panda: desconfía de todo y le parpadean los ojos al mentir.",
                    "Te estoy vigilando, terrícola.", "Mis sensores no fallan.", "¡Pólvora y cartas!") },
        };

        public static readonly FichaEspacio Grog = new FichaEspacio
        {
            Id = "grog", Nombre = "Grog el Tuerto", Modelo = "Enemy_Large", Altura = 2.6f, Color = new Color(0.55f, 0.9f, 0.45f), Papel = Papel.Informante,
            Def = D("grog", "Grog el Tuerto", new Color(0.55f, 0.9f, 0.45f), null, Ataque.Trabuco, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0.3f, 0.1f, "Informante del puerto."),
        };

        public static readonly FichaEspacio Guardia = new FichaEspacio
        {
            Id = "guardia", Nombre = "Guardia Grandullón", Modelo = "Enemy_Large", Altura = 2.9f, Color = new Color(0.9f, 0.3f, 0.25f), Papel = Papel.Guardia,
            Def = D("guardia", "Guardia Grandullón", new Color(0.9f, 0.3f, 0.25f), null, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0.3f, 0.1f, "Guarda la puerta."),
        };

        public static readonly FichaEspacio Vortice = new FichaEspacio
        {
            Id = "vortice", Nombre = "Gordo Vórtice", Modelo = "Enemy_Large", Altura = 2.7f, Color = new Color(0.65f, 0.5f, 1f), Papel = Papel.Informante,
            Def = D("vortice", "Gordo Vórtice", new Color(0.65f, 0.5f, 1f), null, Ataque.Trabuco, Tic.GolpeaMesa, 0.38f, 3, false, 1.35f, 0.85f, 0.35f, 0.08f,
                "Jefe de la mesa de Apuestas: calcula, farolea fuerte y casi nunca se deja pillar.",
                "La casa siempre gana.", "¿Eso es todo lo que tienes, polizón?", "Seis vidas tengo yo. ¿Cuántas te quedan a ti?"),
        };

        /// <summary>Pobres diablos sin boleto (dos modelos, para que no se parezca al tuyo).</summary>
        public static readonly FichaEspacio[] Polizones =
        {
            new FichaEspacio { Id = "polizon", Nombre = "Polizón", Modelo = "Astronaut_RaeTheRedPanda", Especie = "Rae", Altura = 1.75f, Color = new Color(0.7f, 0.7f, 0.75f), Papel = Papel.Polizon,
                Def = D("polizon", "Polizón", new Color(0.7f, 0.7f, 0.75f), null, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0.3f, 0.1f, "Sin boleto.") },
            new FichaEspacio { Id = "polizon2", Nombre = "Polizón", Modelo = "Astronaut_FinnTheFrog", Especie = "Finn", Altura = 1.75f, Color = new Color(0.7f, 0.7f, 0.75f), Papel = Papel.Polizon,
                Def = D("polizon2", "Polizón", new Color(0.7f, 0.7f, 0.75f), null, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0.3f, 0.1f, "Sin boleto.") },
        };

        /// <summary>Los dos hombres de las puertas: uno siempre dice la verdad, el otro siempre miente.</summary>
        public static readonly FichaEspacio[] Porteros =
        {
            new FichaEspacio { Id = "portero_rojo", Nombre = "Portero de rojo", Modelo = "Enemy_Large", Altura = 2.6f, Color = new Color(0.95f, 0.25f, 0.2f), Papel = Papel.Portero,
                Def = D("portero_rojo", "Portero de rojo", new Color(0.95f, 0.25f, 0.2f), null, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0f, 0f, "Guarda una de las puertas.") },
            new FichaEspacio { Id = "portero_azul", Nombre = "Portero de azul", Modelo = "Enemy_Large", Altura = 2.6f, Color = new Color(0.3f, 0.55f, 1f), Papel = Papel.Portero,
                Def = D("portero_azul", "Portero de azul", new Color(0.3f, 0.55f, 1f), null, Ataque.Pistola, Tic.Ninguno, 0.3f, 2, false, 1f, 0.5f, 0f, 0f, "Guarda una de las puertas.") },
        };

        public static readonly FichaEspacio Bestia = new FichaEspacio
        {
            Id = "bestia", Nombre = "La bestia", Modelo = "Enemy_Large", Altura = 6.5f, Color = new Color(0.8f, 0.1f, 0.1f), Papel = Papel.Enemigo,
        };

        public static readonly FichaEspacio Bruto = new FichaEspacio
        {
            Id = "bruto_empuje", Nombre = "Bruto de empuje", Modelo = "Mech_FernandoTheFlamingo", Altura = 2.3f, Color = new Color(0.9f, 0.5f, 0.2f), Papel = Papel.Enemigo,
        };

        /// <summary>El tripulante que te descubre en el barco: el tercer robot de la tripulación.</summary>
        public static FichaEspacio Tripulante
        {
            get
            {
                var p = Prota;
                var l = Rivales.Where(r => r.Especie != p.Especie).ToList();
                return l.Count > 2 ? l[2] : l[l.Count - 1];
            }
        }

        public static FichaEspacio PolizonPara(FichaEspacio prota) => Polizones[0].Especie != prota.Especie ? Polizones[0] : Polizones[1];

        public static readonly FichaEspacio[] Enemigos =
        {
            new FichaEspacio { Id = "babosa", Nombre = "Babosa estelar", Modelo = "Enemy_ExtraSmall", Altura = 0.9f, Color = new Color(0.6f, 1f, 0.5f), Papel = Papel.Enemigo },
            new FichaEspacio { Id = "ojete", Nombre = "Ojo saltarín", Modelo = "Enemy_Small", Altura = 1.1f, Color = new Color(1f, 0.5f, 0.6f), Papel = Papel.Enemigo },
            new FichaEspacio { Id = "volador", Nombre = "Medusa del vacío", Modelo = "Enemy_Flying", Altura = 1.2f, Color = new Color(0.5f, 0.8f, 1f), Papel = Papel.Enemigo },
        };

        public static IEnumerable<FichaEspacio> Todos =>
            Protagonistas.Concat(Rivales).Concat(new[] { Grog, Guardia, Vortice }).Concat(Polizones).Concat(Porteros).Concat(new[] { Bestia, Bruto }).Concat(Enemigos);

        public static FichaEspacio Buscar(string id) => id == "polizon" ? PolizonPara(Prota) : id == "tripulante" ? Tripulante : Todos.FirstOrDefault(f => f.Id == id);
        public static FichaEspacio BuscarDef(CapitanDef d) => d == null ? null : Todos.FirstOrDefault(f => f.Def == d || (f.Def != null && f.Def.Id == d.Id));

        public static FichaEspacio Prota => Buscar(Aventura.D.Protagonista) ?? Protagonistas[0];

        /// <summary>Tres rivales para la mesa: los robots de especies distintas a la tuya.</summary>
        public static List<CapitanDef> RivalesMesa(int cuantos)
        {
            var p = Prota;
            var l = Rivales.Where(r => r.Especie != p.Especie).Select(r => r.Def).ToList();
            while (l.Count < cuantos) l.Add(Rivales[l.Count % Rivales.Length].Def);
            return l.Take(cuantos).ToList();
        }

        // ───────── Prefabs y retratos (Resources) ─────────

        public static GameObject Prefab(string id) => Resources.Load<GameObject>("Aventura/Personajes/" + id);
        /// <summary>Retratos hechos en tiempo de juego (p. ej. el capitán gigante): tienen prioridad sobre los generados.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, Sprite> RetratoExtra = new System.Collections.Generic.Dictionary<string, Sprite>();
        public static Sprite Retrato(string id) => id != null && RetratoExtra.TryGetValue(id, out var s) && s != null ? s : Resources.Load<Sprite>("Aventura/Retratos/" + id);

        /// <summary>Crea el personaje en la escena (con su PersonajeEspacio listo para animar).</summary>
        public static PersonajeEspacio Crear(string id, Vector3 pos, float yaw, Transform padre = null)
        {
            var pf = Prefab(id);
            GameObject go;
            if (pf != null) go = Object.Instantiate(pf, pos, Quaternion.Euler(0, yaw, 0), padre);
            else
            {
                // respaldo si aún no se han generado los prefabs: una cápsula del color del personaje
                go = new GameObject(id);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                var f = Buscar(id);
                Kit.Prim(PrimitiveType.Capsule, go.transform, Vector3.up * 0.9f, new Vector3(0.7f, 0.9f, 0.7f), Kit.Lit(f != null ? f.Color : Color.gray), default, false, true);
            }
            go.name = id;
            var pe = go.GetComponent<PersonajeEspacio>();
            if (pe == null) pe = go.AddComponent<PersonajeEspacio>();
            pe.Id = id;
            if (id == "finn" && pf != null && go.GetComponent<GatoFinn>() == null)
            {
                go.AddComponent<GatoFinn>();   // Finn ahora es un gato atigrado…
                var cg = go.AddComponent<CuerpoAnimal>(); cg.Especie = "gato";   // …también de cuerpo
            }
            var fi = Buscar(id);
            if (pf != null && fi != null && fi.Modelo == "Enemy_Large" && id != "vortice" && id != "bestia" && go.GetComponent<AlienGrandullon>() == null)
                go.AddComponent<AlienGrandullon>();   // los grandullones (guardia, porteros, Grog…) con su cuerpo nuevo
            string especie = fi != null && id != "finn" ? CabezaAnimal.EspecieDe(fi.Modelo) : null;
            if (pf != null && especie != null && go.GetComponent<CabezaAnimal>() == null)
            {
                var ca = go.AddComponent<CabezaAnimal>();   // abeja, flamenco, panda rojo y rana rediseñados
                ca.Especie = especie; ca.EsMech = fi.Modelo.StartsWith("Mech");
                var cu = go.AddComponent<CuerpoAnimal>();     // y su cuerpo nuevo, con la forma de cada especie
                cu.Especie = especie; cu.EsMech = ca.EsMech;
            }
            return pe;
        }
    }
}
