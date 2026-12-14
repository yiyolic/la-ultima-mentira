using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LUM
{
    /// <summary>
    /// Genera la voz de TODAS las líneas de diálogo con las voces en español de macOS (comando «say»):
    /// aventura, historia clásica y el tutorial de la mesa. Cada personaje tiene su voz; las líneas del
    /// protagonista se graban una vez por cada pirata elegible (Finn, Bárbara, Fernando, Rae).
    /// Los audios van a Assets/Resources/Voces/&lt;Id&gt;.wav y el juego los reproduce solo.
    /// Si grabas tú una línea con el mismo nombre, no se pisa: sólo se rehacen las que generó esta herramienta.
    /// </summary>
    public static class LUMVoces
    {
        const string Carpeta = "Assets/Resources/Voces";
        const string Manifiesto = "Assets/Resources/Voces/_generadas.txt";

        struct Voz { public string Nombre; public int Velocidad; }

        [MenuItem("La Última Mentira/Voces: generar todas (voces de macOS)", false, 150)]
        public static void Generar()
        {
            if (Application.platform != RuntimePlatform.OSXEditor) { Debug.LogError("[Voces] Esta herramienta usa las voces de macOS: ábrela en el Mac."); return; }
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Voces] Detén el modo Play primero."); return; }

            var voces = VocesEspanol();
            if (voces.Count == 0) { Debug.LogError("[Voces] No hay voces en español instaladas (Ajustes del Sistema › Accesibilidad › Contenido leído)."); return; }
            Debug.Log("[Voces] Voces en español: " + string.Join(", ", voces));

            // ── todas las líneas ──
            var trabajos = new List<(string id, string quien, string texto)>();
            var d = Aventura.D;
            string protaOriginal = d.Protagonista;
            try
            {
                foreach (var p in Reparto.Protagonistas)
                {
                    d.Protagonista = p.Id;
                    foreach (var l in Lineas())
                    {
                        string quien = (l.Quien ?? "NARRADOR").ToUpperInvariant();
                        string id = l.Id ?? Sonido.IdDeTexto(quien, l.Texto);
                        if (quien == "PROTA") trabajos.Add((id + "_" + p.Id, "PROTA_" + p.Id.ToUpperInvariant(), l.Texto));
                        else if (p == Reparto.Protagonistas[0]) trabajos.Add((id, quien, l.Texto));
                    }
                }
            }
            finally { d.Protagonista = protaOriginal; }
            trabajos = trabajos.GroupBy(t => t.id).Select(g => g.First()).Where(t => !string.IsNullOrWhiteSpace(t.texto)).ToList();

            Directory.CreateDirectory(Carpeta);
            var generadas = File.Exists(Manifiesto) ? new HashSet<string>(File.ReadAllLines(Manifiesto)) : new HashSet<string>();
            var hechas = new List<string>();
            var informe = new StringBuilder();
            int saltadas = 0, fallos = 0;
            try
            {
                for (int i = 0; i < trabajos.Count; i++)
                {
                    var t = trabajos[i];
                    if (EditorUtility.DisplayCancelableProgressBar("Generando voces", t.id + " · " + t.quien, i / (float)trabajos.Count)) break;
                    string destino = Carpeta + "/" + t.id + ".wav";
                    // grabaciones propias (mismo nombre, otra extensión o no generadas por aquí): no se tocan
                    bool propia = new[] { ".wav", ".ogg", ".mp3", ".aiff" }.Any(ext => File.Exists(Carpeta + "/" + t.id + ext)) && !generadas.Contains(t.id);
                    if (propia) { saltadas++; continue; }
                    var v = VozPara(t.quien, voces);
                    if (Decir(v, Limpiar(t.texto), destino) && Normalizar(destino)) { hechas.Add(t.id); informe.AppendLine(t.id + "\t" + t.quien + "\t" + v.Nombre); }
                    else fallos++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            generadas.UnionWith(hechas);
            File.WriteAllLines(Manifiesto, generadas.OrderBy(x => x));
            AssetDatabase.Refresh();
            // compresión ligera para que el juego no pese de más
            foreach (var id in hechas)
            {
                var imp = AssetImporter.GetAtPath(Carpeta + "/" + id + ".wav") as AudioImporter;
                if (imp == null) continue;
                var s = imp.defaultSampleSettings;
                s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.55f; s.loadType = AudioClipLoadType.CompressedInMemory;
                imp.defaultSampleSettings = s; imp.forceToMono = true;
                imp.SaveAndReimport();
            }
            string res = "[Voces] Generadas " + hechas.Count + " de " + trabajos.Count + " líneas · propias respetadas: " + saltadas + " · fallos: " + fallos;
            Debug.Log(res);
            File.WriteAllText(Path.Combine(Application.dataPath, "../Logs/voces.txt"), res + "\n\n" + informe);
        }

        [MenuItem("La Última Mentira/Voces: subir volumen (sin regenerar)", false, 151)]
        public static void SubirVolumen()
        {
            if (!File.Exists(Manifiesto)) { Debug.LogWarning("[Voces] Aún no hay voces generadas."); return; }
            int n = 0;
            foreach (var id in File.ReadAllLines(Manifiesto))
            {
                string ruta = Carpeta + "/" + id + ".wav";
                if (File.Exists(ruta) && Normalizar(ruta)) { n++; AssetDatabase.ImportAsset(ruta); }
            }
            Debug.Log("[Voces] Volumen nivelado en " + n + " voces.");
        }

        /// <summary>
        /// Sube y nivela el volumen de una voz (PCM 16 bits): todas quedan igual de fuertes, bien por encima
        /// de la música, con un limitador suave para que no se rompan los picos.
        /// </summary>
        static bool Normalizar(string ruta)
        {
            byte[] b = File.ReadAllBytes(ruta);
            if (b.Length < 44 || Encoding.ASCII.GetString(b, 0, 4) != "RIFF") return false;
            int pos = 12, datos = -1, largo = 0, bits = 16;
            while (pos + 8 <= b.Length)
            {
                string id = Encoding.ASCII.GetString(b, pos, 4);
                int tam = System.BitConverter.ToInt32(b, pos + 4);
                if (id == "fmt ") bits = System.BitConverter.ToInt16(b, pos + 22);
                if (id == "data") { datos = pos + 8; largo = Mathf.Min(tam, b.Length - datos); break; }
                pos += 8 + tam + (tam & 1);
            }
            if (datos < 0 || bits != 16) return false;
            int n = largo / 2;
            double suma = 0; int sonoras = 0;
            for (int i = 0; i < n; i++)
            {
                float x = System.BitConverter.ToInt16(b, datos + i * 2) / 32768f;
                if (Mathf.Abs(x) > 0.01f) { suma += x * x; sonoras++; }
            }
            if (sonoras == 0) return true;
            float rms = Mathf.Sqrt((float)(suma / sonoras));
            float meta = Mathf.Pow(10f, -13f / 20f);             // volumen medio de la voz hablando: -13 dB
            float gan = Mathf.Clamp(meta / rms, 1f, 8f);
            for (int i = 0; i < n; i++)
            {
                float y = System.BitConverter.ToInt16(b, datos + i * 2) / 32768f * gan;
                float a = Mathf.Abs(y);
                if (a > 0.85f) y = Mathf.Sign(y) * (0.85f + 0.14f * (float)System.Math.Tanh((a - 0.85f) / 0.14f));
                short v = (short)Mathf.Clamp(Mathf.RoundToInt(y * 32767f), -32767, 32767);
                b[datos + i * 2] = (byte)(v & 0xff); b[datos + i * 2 + 1] = (byte)((v >> 8) & 0xff);
            }
            File.WriteAllBytes(ruta, b);
            return true;
        }

        // ───────── líneas ─────────

        static IEnumerable<Linea> Lineas()
        {
            foreach (var esc in GuionAventura.Escenas()) foreach (var l in esc) yield return l;
            foreach (var l in GuionAventura.TutorVoces()) yield return l;
            // resto de métodos públicos que devuelven diálogos (aventura e historia), con todos sus parámetros posibles
            foreach (var tipo in new[] { typeof(GuionAventura), typeof(Guion) })
                foreach (var m in tipo.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (m.ReturnType != typeof(List<Linea>)) continue;
                    foreach (var args in Argumentos(m.GetParameters()))
                    {
                        List<Linea> r = null;
                        try { r = (List<Linea>)m.Invoke(null, args); } catch { }
                        if (r != null) foreach (var l in r) yield return l;
                    }
                }
        }

        static IEnumerable<object[]> Argumentos(ParameterInfo[] ps)
        {
            if (ps.Length == 0) { yield return new object[0]; yield break; }
            var opciones = ps.Select(p =>
                p.ParameterType == typeof(int) ? Enumerable.Range(0, 7).Cast<object>().ToArray() :
                p.ParameterType == typeof(bool) ? new object[] { true, false } :
                p.ParameterType.IsEnum ? System.Enum.GetValues(p.ParameterType).Cast<object>().ToArray() : null).ToArray();
            if (opciones.Any(o => o == null)) yield break;
            IEnumerable<object[]> combos = new[] { new object[0] };
            foreach (var o in opciones) combos = combos.SelectMany(c => o.Select(x => c.Concat(new[] { x }).ToArray()));
            foreach (var c in combos) yield return c;
        }

        static string Limpiar(string s)
        {
            s = Regex.Replace(s ?? "", "<[^>]+>", "");
            s = s.Replace("«", "").Replace("»", "").Replace("…", "... ").Replace("·", ",").Replace("\n", " ");
            return s.Trim();
        }

        // ───────── voces ─────────

        static List<string> VocesEspanol()
        {
            var r = new List<string>();
            string salida = Ejecutar("/usr/bin/say", "-v ?", out _);
            foreach (var linea in salida.Split('\n'))
            {
                var m = Regex.Match(linea, @"^(.*?)\s+([a-z]{2}_[A-Z0-9]{2,3})\s+#");
                if (m.Success && m.Groups[2].Value.StartsWith("es_")) r.Add(m.Groups[1].Value.Trim());
            }
            return r;
        }

        static string Normal(string s)
        {
            var f = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in f) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString().ToLowerInvariant();
        }

        static string Buscar(List<string> voces, params string[] preferidas)
        {
            foreach (var p in preferidas)
            {
                var v = voces.FirstOrDefault(x => Normal(x).StartsWith(Normal(p)));
                if (v != null) return v;
            }
            return voces[0];
        }

        const string MX = " (Español (México))", ES = " (Español (España))";

        static Voz VozPara(string quien, List<string> voces)
        {
            Voz V(int vel, params string[] p) => new Voz { Nombre = Buscar(voces, p), Velocidad = vel };
            switch (quien)
            {
                case "NARRADOR": return V(165, "Paulina", "Mónica", "Grandma" + MX);
                case "VORTICE": return V(150, "Grandpa" + MX, "Grandpa", "Rocko");
                case "GROG": return V(170, "Rocko" + MX, "Rocko", "Grandpa");
                case "GUARDIA": case "PORTERO_ROJO": case "BESTIA": return V(160, "Reed" + MX, "Reed");
                case "PORTERO_AZUL": return V(165, "Eddy" + ES, "Eddy");
                case "TRIPULANTE": return V(185, "Eddy" + MX, "Eddy");
                case "POLIZON": return V(190, "Shelley" + MX, "Shelley", "Sandy");
                case "PROTA_FINN": return V(180, "Reed" + ES, "Reed");
                case "PROTA_BARBARA": return V(180, "Flo" + MX, "Flo", "Mónica");
                case "PROTA_FERNANDO": return V(170, "Rocko" + ES, "Rocko");
                case "PROTA_RAE": return V(180, "Sandy" + MX, "Sandy", "Paulina");
                case "TU": return V(175, "Eddy" + ES, "Eddy");
                case "MAW": case "ESPECTRAL": return V(150, "Grandpa" + ES, "Grandpa");
            }
            if (quien.StartsWith("PROTA")) return V(175, "Mónica", "Paulina");
            // resto de capitanes de la historia: una voz estable según el nombre
            int h = 0; foreach (var ch in quien) h = h * 31 + ch;
            var pool = new[] { "Rocko" + MX, "Reed" + ES, "Grandpa" + ES, "Grandma" + MX, "Eddy" + ES, "Rocko" + ES };
            return V(170, pool[Mathf.Abs(h) % pool.Length], "Reed");
        }

        static bool Decir(Voz v, string texto, string destino)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "lum_voz.txt");
            File.WriteAllText(tmp, texto, new UTF8Encoding(false));
            string ruta = Path.GetFullPath(destino);
            string args = "-v \"" + v.Nombre.Replace("\"", "\\\"") + "\" -r " + v.Velocidad + " -f \"" + tmp + "\" -o \"" + ruta + "\" --file-format=WAVE --data-format=LEI16@22050";
            Ejecutar("/usr/bin/say", args, out int codigo);
            return codigo == 0 && File.Exists(ruta) && new FileInfo(ruta).Length > 1000;
        }

        static string Ejecutar(string exe, string args, out int codigo)
        {
            var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd();
                p.StandardError.ReadToEnd();
                p.WaitForExit(60000);
                codigo = p.HasExited ? p.ExitCode : -1;
                return o;
            }
        }
    }
}
