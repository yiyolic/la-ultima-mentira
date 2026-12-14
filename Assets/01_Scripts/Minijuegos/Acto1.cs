using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using URandom = UnityEngine.Random;

namespace LUM
{
    // ═══════════════════════ 2. EL TRILE DE LA PERLA ═══════════════════════
    public class MJPerla : MinijuegoBase
    {
        public override string Id => "perla";
        protected override string Reglas =>
            "Trile con doblones. Cuando el estafador mueve las conchas, apuesta y elige… o grita «¡TRAMPA!» si crees que se guardó la perla en la manga.\n" +
            "Cuando te toca a ti, escóndela o PALMÉALA tú, y miente sobre dónde está. Si te pillan palmeando, pagas multa.\n" +
            "Más conchas y más rápido en cada combate. Gana quien tenga más doblones al final.";

        int n, perlaEn = -1, mj = 10, mr = 10, palmeosJ, trampasCazadas;
        float[] xs;
        Transform[] conchas;
        ClicMundo[] clics;
        int[] slotDe;
        Transform perla, pilaJ, pilaR;
        string pista;
        float confianza = 0.6f;
        bool eligiendoConcha;
        const float ZConchas = -0.55f, Alto = 0.42f;
        static readonly Color ColConcha = new Color(0.86f, 0.74f, 0.58f);

        protected override bool En3D => true;
        protected override string Pista() => pista;

        string Nombre(int s)
        {
            if (n == 3) return s == 0 ? "Izquierda" : s == 1 ? "Centro" : "Derecha";
            return "Concha " + (s + 1);
        }

        Vector3 PosSlot(int slot) => new Vector3(xs[slot], 0f, ZConchas);

        void Montar()
        {
            n = D <= 1 ? 3 : D == 2 ? 4 : 5;
            float paso = n == 3 ? 0.62f : n == 4 ? 0.5f : 0.42f;
            xs = new float[n]; conchas = new Transform[n]; clics = new ClicMundo[n]; slotDe = new int[n];
            // tapete del trile
            Pieza(PrimitiveType.Cube, new Vector3(0, 0.004f, ZConchas), new Vector3(paso * n + 0.4f, 0.008f, 0.7f), new Color(0.12f, 0.32f, 0.2f), 0.1f);
            var nacar = Kit.Lit(ColConcha, 0.55f, 0.1f);
            var borde = Kit.Lit(new Color(0.55f, 0.4f, 0.28f), 0.4f);
            for (int i = 0; i < n; i++)
            {
                xs[i] = (i - (n - 1) / 2f) * paso;
                var c = new GameObject("Concha" + i).transform;
                c.SetParent(Mesa3D, false);
                c.localPosition = PosSlot(i);
                // cúpula de la concha + borde + estrías
                Kit.Prim(PrimitiveType.Sphere, c, new Vector3(0, 0.0f, 0), new Vector3(0.3f, 0.2f, 0.26f), nacar);
                Kit.Prim(PrimitiveType.Cylinder, c, new Vector3(0, 0.01f, 0), new Vector3(0.31f, 0.01f, 0.27f), borde);
                for (int k = -2; k <= 2; k++)
                    Kit.Prim(PrimitiveType.Cube, c, new Vector3(k * 0.045f, 0.085f, 0), new Vector3(0.012f, 0.02f, 0.2f), borde, new Vector3(0, 0, k * 12f));
                var col = c.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.05f, 0); col.size = new Vector3(0.32f, 0.2f, 0.3f);
                int idx = i;
                clics[i] = Clicable(c.gameObject, i, () => eligiendoConcha);
                Texto3D(null, Nombre(i).ToUpper(), PosSlot(i) + new Vector3(0, 0.01f, -0.24f), 0.06f, new Color(1, 0.95f, 0.8f), true).name = "Etiqueta";
                conchas[i] = c;
                slotDe[i] = i;
            }
            perla = Pieza(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.1f, new Color(0.97f, 0.96f, 1f), 0.95f, 0.2f).transform;
            var brillo = new GameObject("Brillo").AddComponent<Light>();
            brillo.transform.SetParent(perla, false); brillo.transform.localPosition = Vector3.up * 2f;
            brillo.type = LightType.Point; brillo.range = 0.6f; brillo.intensity = 1.5f; brillo.color = new Color(0.85f, 0.95f, 1f);
            perla.gameObject.SetActive(false);
            Pintar();
        }

        /// <summary>Las etiquetas viajan con la concha; tras barajar se renombran según su hueco.</summary>
        void Reetiquetar() { for (int i = 0; i < n; i++) clics[i].Valor = slotDe[i]; }

        int ConchaEn(int slot) { for (int i = 0; i < n; i++) if (slotDe[i] == slot) return i; return 0; }

        void PonerPerla(int concha)
        {
            perla.gameObject.SetActive(true);
            perla.localPosition = PosSlot(slotDe[concha]) + new Vector3(0, 0.05f, 0);
        }

        IEnumerator Levantar(int concha, bool conPerla)
        {
            var t3 = conchas[concha];
            var basePos = PosSlot(slotDe[concha]);
            if (conPerla && concha == perlaEn) PonerPerla(concha);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.25f) { t3.localPosition = basePos + Vector3.up * Alto * t + Vector3.forward * 0.18f * t; t3.localRotation = Quaternion.Euler(40f * t, 0, 0); yield return null; }
            yield return Pausa(0.8f);
            for (float t = 1; t > 0; t -= Time.deltaTime / 0.25f) { t3.localPosition = basePos + Vector3.up * Alto * t + Vector3.forward * 0.18f * t; t3.localRotation = Quaternion.Euler(40f * t, 0, 0); yield return null; }
            t3.localPosition = basePos; t3.localRotation = Quaternion.identity;
            perla.gameObject.SetActive(false);
        }

        IEnumerator LevantarTodas()
        {
            if (perlaEn >= 0) PonerPerla(perlaEn);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.3f)
            {
                for (int i = 0; i < n; i++) { conchas[i].localPosition = PosSlot(slotDe[i]) + Vector3.up * Alto * t + Vector3.forward * 0.18f * t; conchas[i].localRotation = Quaternion.Euler(40f * t, 0, 0); }
                yield return null;
            }
            yield return Pausa(1.6f);
            for (int i = 0; i < n; i++) { conchas[i].localPosition = PosSlot(slotDe[i]); conchas[i].localRotation = Quaternion.identity; }
            perla.gameObject.SetActive(false);
        }

        IEnumerator Intercambiar(int a, int b, float dur, bool brillo)
        {
            int ca = ConchaEn(a), cb = ConchaEn(b);
            Vector3 pa = PosSlot(a), pb = PosSlot(b);
            var rend = conchas[ca].GetComponentInChildren<Renderer>();
            Color baseC = ColConcha;
            for (float t = 0; t < 1; t += Time.deltaTime / dur)
            {
                float e = Mathf.SmoothStep(0, 1, t), arco = Mathf.Sin(e * Mathf.PI) * 0.22f;
                // una pasa por delante y la otra por detrás, deslizándose sobre el tapete
                conchas[ca].localPosition = Vector3.Lerp(pa, pb, e) + Vector3.forward * arco;
                conchas[cb].localPosition = Vector3.Lerp(pb, pa, e) - Vector3.forward * arco;
                if (brillo && rend != null) rend.material.SetColor("_BaseColor", Color.Lerp(baseC, new Color(1.6f, 1.5f, 1.2f), Mathf.Sin(e * Mathf.PI)));
                yield return null;
            }
            if (brillo && rend != null) rend.material.SetColor("_BaseColor", baseC);
            conchas[ca].localPosition = pb;
            conchas[cb].localPosition = pa;
            slotDe[ca] = b; slotDe[cb] = a;
        }

        IEnumerator Barajar(int cambios, float dur)
        {
            int brilloEn = URandom.value < 0.75f - 0.15f * D ? URandom.Range(0, cambios) : -1;   // destello delator
            for (int k = 0; k < cambios; k++)
            {
                int a = URandom.Range(0, n), b = (a + URandom.Range(1, n)) % n;
                bool brilla = k == brilloEn && perlaEn >= 0 && (ConchaEn(a) == perlaEn || ConchaEn(b) == perlaEn);
                if (brilla && ConchaEn(a) != perlaEn) { int x = a; a = b; b = x; }
                if (D >= 2 && URandom.value < 0.2f) { yield return Intercambiar(a, b, dur * 0.5f, false); yield return Intercambiar(b, a, dur * 0.5f, false); continue; }
                yield return Intercambiar(a, b, dur, brilla);
                if (Audio != null && k % 2 == 0) Audio.Coin();
            }
            Reetiquetar();
        }

        /// <summary>Elegir concha: pulsando la concha en 3D o con los botones de abajo.</summary>
        IEnumerator ElegirConcha(string msg, params string[] extra)
        {
            var ops = Enumerable.Range(0, n).Select(Nombre).Concat(extra).ToArray();
            eligiendoConcha = true;
            yield return Opciones(msg + "  <color=#ffe08a>(pulsa una concha)</color>", ops);
            eligiendoConcha = false;
        }

        void Pintar()
        {
            Marcador("Tú " + mj + " · " + mr + " " + R.Nombre + " (doblones)");
            Doblones(ref pilaJ, new Vector3(-1.05f, 0, -0.45f), mj);
            Doblones(ref pilaR, new Vector3(0.9f, 0, 0.45f), mr);
        }

        protected override IEnumerator Jugar()
        {
            if (Maestro) mj += 10;
            if (Jefe) mr = 14;
            Montar();
            int rondas = Jefe ? 8 : 6;
            for (int ronda = 1; ronda <= rondas && mj > 0 && mr > 0; ronda++)
            {
                Estado("Ronda " + ronda + "/" + rondas);
                Pintar();
                Dice("");
                pista = null;
                if (ronda % 2 == 1) yield return RondaAdivinar();
                else yield return RondaEsconder();
                Pintar();
                yield return Opciones(null, "Siguiente ronda");
            }
            Fin(mj > mr, MotivoDerrota.Otro,
                trampasCazadas == 0 && mr > mj ? "Si te dice dónde está con demasiada seguridad… quizá no esté en ninguna. Grita «¡TRAMPA!»." :
                palmeosJ >= 3 ? "Palmeas demasiado: ya te vigila la manga." : "Sigue el destello de la concha buena, no lo que te dice.",
                (mj - mr) / 4);
        }

        IEnumerator RondaAdivinar()
        {
            perlaEn = URandom.Range(0, n);
            Mensaje("Mira bien dónde está la perla…");
            yield return Levantar(perlaEn, true);
            bool palmea = URandom.value < Farol(0.18f + 0.05f * D);
            int cambios = 3 + 2 * D;
            float dur = Mathf.Max(0.14f, 0.48f - 0.08f * D);
            yield return Barajar(cambios, dur);
            int real = palmea ? -1 : slotDe[perlaEn];
            if (palmea) perlaEn = -1;

            bool miente = palmea || URandom.value < Farol(0.4f);
            int dicho = real >= 0 && !miente ? real : URandom.Range(0, n);
            if (real >= 0 && miente && dicho == real) dicho = (real + 1) % n;
            Dice("«Está en la " + Nombre(dicho).ToLower() + ", te lo juro.»");
            EventosJuego.PublicarAnuncio(1, dicho, miente);
            Tic(miente);
            pista = palmea ? "¡Esa perla no está en ninguna concha!" : "No está en la " + Nombre(Enumerable.Range(0, n).First(s => s != real && s != dicho)).ToLower() + ".";

            var apuestas = new[] { 1, 2, 3 }.Where(a => a <= mj).ToArray();
            yield return Opciones("¿Cuánto apuestas?", apuestas.Select(a => a + " doblón" + (a > 1 ? "es" : "")).ToArray());
            int ap = apuestas[Mathf.Max(0, Eleccion)];
            yield return ElegirConcha("Apuestas " + ap + ". ¿Dónde está la perla?", "!¡TRAMPA!");
            if (Eleccion == n)
            {
                EventosJuego.PublicarAcusacion(0, 1);
                if (Audio != null) Audio.Accuse();
                yield return LevantarTodas();
                if (palmea) { mj += ap * 3; mr -= ap * 3; trampasCazadas++; Mensaje("<color=#9fe6c8>¡La tenía en la manga! Cobras " + ap * 3 + ".</color>"); Dice("«…Maldito ojo de lince.»"); }
                else { mj -= ap * 2; mr += ap * 2; Mensaje("<color=#ff8a70>No había trampa. Pagas " + ap * 2 + ".</color>"); Dice("«¿Yo, tramposo? Paga.»"); }
            }
            else
            {
                int elegido = Eleccion;
                yield return Levantar(ConchaEn(elegido), true);
                if (elegido == real) { mj += ap * 2; mr -= ap * 2; Mensaje("<color=#9fe6c8>¡La encontraste! Cobras " + ap * 2 + ".</color>"); }
                else
                {
                    mj -= ap; mr += ap;
                    Mensaje(palmea ? "<color=#ff8a70>Vacía… ¡y todas lo estaban! Se la había guardado. Pierdes " + ap + ".</color>"
                                   : "<color=#ff8a70>Ahí no estaba. Pierdes " + ap + ".</color>");
                    if (!palmea) yield return Levantar(perlaEn, true);
                    else Dice("«Je, je…»");
                }
            }
            if (Audio != null) Audio.Coin();
        }

        IEnumerator RondaEsconder()
        {
            perlaEn = -1;
            yield return ElegirConcha("Te toca hacer de trilero: ¿dónde escondes la perla?", "*Palmearla (manga)");
            bool palmeo = Eleccion == n;
            int real = palmeo ? -1 : Eleccion;
            if (!palmeo) perlaEn = ConchaEn(real);
            if (palmeo)
            {
                palmeosJ++;
                if (URandom.value < Pilla(0.15f + 0.12f * palmeosJ))
                {
                    yield return Piensa();
                    Dice("«¡Eh! ¡Te he visto la manga!»");
                    if (Audio != null) Audio.Accuse();
                    mj -= 3; mr += 3;
                    Mensaje("<color=#ff8a70>Te pillaron palmeando: multa de 3.</color>");
                    yield break;
                }
            }
            yield return Opciones("¿Qué le dices a " + R.Nombre + "?", Enumerable.Range(0, n).Select(s => "«" + Nombre(s) + "»").ToArray());
            int dicho = Eleccion;
            bool mientes = palmeo || dicho != real;
            EventosJuego.PublicarAnuncio(0, dicho, mientes);
            yield return Piensa();
            int ap = Mathf.Clamp(URandom.Range(1, 4), 1, Mathf.Max(1, mr));
            float sospechaManga = Mathf.Clamp01(0.1f + 0.15f * palmeosJ) * R.Sospecha;
            int accion; // -1 trampa, otro = slot
            if (URandom.value < sospechaManga * (D >= 3 ? 1.3f : 1f)) accion = -1;
            else if (mientes && !palmeo && URandom.value < Pilla(0.25f + (1f - confianza) * 0.4f))
                accion = Azar(Enumerable.Range(0, n).Where(s => s != dicho).ToList());
            else if (!mientes && URandom.value > confianza) accion = Azar(Enumerable.Range(0, n).Where(s => s != dicho).ToList());
            else accion = dicho;

            if (accion < 0)
            {
                Dice("«Apuesto " + ap + "… ¡y digo TRAMPA!»");
                yield return LevantarTodas();
                if (palmeo) { mj -= ap * 3; mr += ap * 3; Mensaje("<color=#ff8a70>Te cazó la perla en la manga. Pagas " + ap * 3 + ".</color>"); }
                else { mj += ap * 2; mr -= ap * 2; Mensaje("<color=#9fe6c8>¡No había trampa! Cobras " + ap * 2 + ".</color>"); }
            }
            else
            {
                Dice("«Apuesto " + ap + " a la " + Nombre(accion).ToLower() + ".»");
                yield return Levantar(ConchaEn(accion), true);
                if (accion == real) { mj -= ap * 2; mr += ap * 2; Mensaje("<color=#ff8a70>¡La encontró! Pagas " + ap * 2 + ".</color>"); }
                else { mj += ap; mr -= ap; Mensaje("<color=#9fe6c8>¡Falló! Cobras " + ap + ".</color>"); }
            }
            confianza = Mathf.Clamp(confianza + (mientes ? -0.15f : 0.1f), 0.15f, 0.9f);
            if (Audio != null) Audio.Coin();
        }
    }

    // ═══════════════════════ 3. FAROLES DE RON ═══════════════════════
    public class MJRon : MinijuegoBase
    {
        public override string Id => "ron";
        protected override string Reglas =>
            "Cada mano os sirven una jarra de ron con fuerza del 1 al 10. Solo ves la tuya.\n" +
            "Apuesta para que el otro se retire, o aguanta su farol. Gana la jarra más fuerte.\n7 manos: gana quien acabe con más monedas.";

        int mj = 10, mr = 10, a, b, apuestasJ, farolesJ, retiradasJ;
        Text info;

        protected override string Pista() => b == 0 ? null : (b >= 6 ? "Su jarra es fuerte." : "Su jarra es floja.");

        protected override IEnumerator Jugar()
        {
            if (Jefe) mr = 14;
            if (Maestro) mj += 10;
            info = MesaTexto("", 40);
            for (int mano = 0; mano < 7 && mj > 0 && mr > 0; mano++)
            {
                do { a = URandom.Range(1, 11); b = URandom.Range(1, 11); } while (a == b);
                Estado("Mano " + (mano + 1) + "/7");
                Dice("");
                int bote = 2; mj--; mr--;
                Pintar(bote, false);
                int ganador = -1; // 0 jugador, 1 rival
                if (mano % 2 == 0)
                {
                    yield return Opciones("Hablas tú.", "Pasar", mj >= 2 ? "*Apostar 2" : "Pasar");
                    if (Eleccion == 1 && mj >= 2)
                    {
                        mj -= 2; bote += 2; apuestasJ++; if (a <= 4) farolesJ++;
                        Pintar(bote, false);
                        yield return Piensa();
                        if (BotIguala()) { mr -= 2; bote += 2; Dice("«Lo veo.»"); }
                        else { Dice("«Me retiro.»"); ganador = 0; }
                    }
                    else
                    {
                        yield return Piensa();
                        if (BotApuesta(out bool farol))
                        {
                            mr -= 2; bote += 2; Dice("«Apuesto 2.»"); Tic(farol);
                            Pintar(bote, false);
                            yield return Opciones("Apostó 2. ¿Lo ves?", mj >= 2 ? "*Igualar" : "Igualar (todo)", "!Retirarse");
                            if (Eleccion == 0) { int p = Mathf.Min(2, mj); mj -= p; bote += p; }
                            else { ganador = 1; retiradasJ++; }
                        }
                        else Dice("«Paso.»");
                    }
                }
                else
                {
                    yield return Piensa();
                    if (BotApuesta(out bool farol))
                    {
                        mr -= 2; bote += 2; Dice("«Apuesto 2.»"); Tic(farol);
                        Pintar(bote, false);
                        yield return Opciones("Apostó 2. ¿Lo ves?", mj >= 2 ? "*Igualar" : "Igualar (todo)", "!Retirarse");
                        if (Eleccion == 0) { int p = Mathf.Min(2, mj); mj -= p; bote += p; }
                        else { ganador = 1; retiradasJ++; }
                    }
                    else
                    {
                        Dice("«Paso.»");
                        yield return Opciones("Pasó. ¿Y tú?", "Pasar", mj >= 2 ? "*Apostar 2" : "Pasar");
                        if (Eleccion == 1 && mj >= 2)
                        {
                            mj -= 2; bote += 2; apuestasJ++; if (a <= 4) farolesJ++;
                            yield return Piensa();
                            if (BotIguala()) { mr -= 2; bote += 2; Dice("«Lo veo.»"); }
                            else { Dice("«Me retiro.»"); ganador = 0; }
                        }
                    }
                }
                if (ganador < 0) ganador = a > b ? 0 : 1;
                if (ganador == 0) mj += bote; else mr += bote;
                Pintar(bote, true);
                if (Audio != null) Audio.Coin();
                Mensaje(ganador == 0 ? "<color=#9fe6c8>Te llevas el bote de " + bote + ".</color>" : "<color=#ff8a70>" + R.Nombre + " se lleva el bote de " + bote + ".</color>");
                yield return Opciones(null, "Siguiente mano");
            }
            bool gana = mj > mr;
            Fin(gana, MotivoDerrota.Otro,
                retiradasJ >= 3 ? "Te retiras demasiado: a veces solo farolea." :
                farolesJ >= 3 ? "Faroleas tanto que ya no te cree." : "Apuesta fuerte cuando tu ron sea fuerte.", mj / 5);
        }

        void Pintar(int bote, bool revelar)
        {
            info.text = "Tu ron: <color=#ffcc66>" + a + "</color>      Ron de " + R.Nombre + ": " + (revelar ? "<color=#ff8a70>" + b + "</color>" : "?") +
                        "\n\n<size=30>Bote: " + bote + "</size>";
            Marcador("Tú " + mj + " · " + mr + " " + R.Nombre);
        }

        bool BotApuesta(out bool farol)
        {
            float s = b / 10f;
            farol = false;
            if (mr < 2) return false;
            if (s >= 0.65f - 0.03f * D) return true;
            if (URandom.value < Farol(0.22f)) { farol = true; return true; }
            return false;
        }

        bool BotIguala()
        {
            if (mr < 2) return false;
            float s = b / 10f;
            float tasaFarol = apuestasJ > 0 ? farolesJ / (float)apuestasJ : 0.3f;
            float umbral = 0.58f - 0.05f * D - tasaFarol * 0.3f;
            if (a <= 4 && URandom.value < Pilla(0.2f)) return true;
            return s >= umbral;
        }
    }

    // ═══════════════════════ 4. DADOS DEL MENTIROSO ═══════════════════════
    public class MJDados : MinijuegoBase
    {
        public override string Id => "dados";
        public override bool SoportaMultijugador => true;
        protected override string Reglas =>
            "Cada uno agita sus dados en secreto. Por turnos se apuesta cuántos dados de una cara hay EN TOTAL en la mesa, siempre subiendo.\n" +
            "Si no te lo crees, grita «¡Mentiroso!». Quien falle pierde un dado. El último con dados gana.";

        class J { public string Nombre; public bool Humano; public CapitanDef Def; public List<int> Dados = new List<int>(); public Transform Raiz, Cubilete; public int Asiento; }
        readonly List<J> js = new List<J>();
        int q, f, quien = -1;
        Text info;
        TextMesh cartel;

        protected override bool En3D => true;

        int Total => js.Sum(j => j.Dados.Count);
        int Cuenta(J j, int cara) => j.Dados.Count(x => x == cara);

        protected override string Pista()
        {
            if (q == 0) return null;
            var yo = js[0];
            float esperado = Cuenta(yo, f) + (Total - yo.Dados.Count) / 6f;
            return "Se espera que haya unos " + Mathf.RoundToInt(esperado) + " dados de " + f + ".";
        }

        protected override IEnumerator Jugar()
        {
            if (MP)
                for (int i = 0; i < Mathf.Clamp(Ctx.Humanos, 2, 4); i++) js.Add(new J { Nombre = "Jugador " + (i + 1), Humano = true });
            else
            {
                js.Add(new J { Nombre = "Tú", Humano = true });
                js.Add(new J { Nombre = R.Nombre, Def = R });
            }
            foreach (var j in js) for (int k = 0; k < (j.Humano ? 5 + VidasExtra : (Jefe ? 6 : 5)); k++) j.Dados.Add(0);

            info = MesaTexto("", 30, 0.02f, 0.7f, 0.98f, 1f);
            for (int i = 0; i < js.Count; i++) js[i].Asiento = MP ? 0 : i;
            if (MP)   // en multijugador cada jugador ocupa un lado de la mesa
                for (int i = 0; i < js.Count; i++) js[i].Asiento = -1 - i;
            cartel = Texto3D(null, "", new Vector3(0, 0.55f, 0.15f), 0.14f, new Color(1f, 0.85f, 0.4f));
            int turno = 0;

            while (js.Count(j => j.Dados.Count > 0) > 1)
            {
                foreach (var j in js) for (int k = 0; k < j.Dados.Count; k++) j.Dados[k] = URandom.Range(1, 7);
                q = 0; f = 0; quien = -1;
                if (Audio != null) Audio.Shuffle();
                Montar3D();
                yield return Agitar();
                while (true)
                {
                    var j = js[turno];
                    if (j.Dados.Count == 0) { turno = (turno + 1) % js.Count; continue; }
                    bool llama = false;
                    if (j.Humano)
                    {
                        if (MP) { MostrarDados(null); yield return PasarA(j.Nombre); }
                        MostrarDados(j);
                        Pintar();
                        var ops = new List<string> { "Cara 1", "Cara 2", "Cara 3", "Cara 4", "Cara 5", "Cara 6" };
                        if (q > 0) ops.Add("!¡MENTIROSO!");
                        yield return Opciones(j.Nombre + ": sube la apuesta (elige cara) o acusa.", ops.ToArray());
                        if (Eleccion == 6) llama = true;
                        else
                        {
                            int cara = Eleccion + 1;
                            int min = q == 0 ? 1 : (cara > f ? q : q + 1);
                            var cant = new List<string>();
                            for (int c = min; c <= Mathf.Min(Total, min + 5); c++) cant.Add(c + " × " + cara);
                            if (cant.Count == 0) { llama = q > 0; if (!llama) continue; }
                            else
                            {
                                yield return Opciones("¿Cuántos dados de " + cara + "?", cant.ToArray());
                                q = min + Eleccion; f = cara; quien = turno;
                                EventosJuego.PublicarAnuncio(turno, q, false);
                            }
                        }
                    }
                    else
                    {
                        MostrarDados(js[0]);
                        Pintar();
                        yield return Piensa();
                        llama = BotDecide(j, turno);
                        if (!llama) { Dice("«" + q + " dados de " + f + ".»"); }
                    }
                    if (llama)
                    {
                        EventosJuego.PublicarAcusacion(turno, quien);
                        if (Audio != null) Audio.Accuse();
                        if (!j.Humano) Dice("«¡MENTIROSO!»");
                        Mensaje("");
                        int hay = js.Sum(x => Cuenta(x, f));
                        bool eraMentira = hay < q;
                        EventosJuego.PublicarRevelacion(quien, eraMentira);
                        int pierde = eraMentira ? quien : turno;
                        MostrarTodos();
                        yield return Pausa(0.4f);
                        info.text = "Apuesta: " + q + " × " + f + "   ·   Había <color=#ffcc66>" + hay + "</color>\n" +
                                    "<color=#ff8a70>" + js[pierde].Nombre + " pierde un dado.</color>";
                        js[pierde].Dados.RemoveAt(0);
                        if (Audio != null) Audio.Reveal();
                        yield return Opciones(null, "Seguir");
                        turno = pierde;
                        break;
                    }
                    turno = (turno + 1) % js.Count;
                }
                Marcador(string.Join("  ", js.Select(x => x.Nombre + ": " + x.Dados.Count)));
                if (!MP && js[0].Dados.Count == 0) break;
            }
            var ganador = js.First(x => x.Dados.Count > 0);
            Fin(ganador == js[0], MotivoDerrota.Otro,
                "Antes de subir, cuenta tus dados: lo demás es estadística.", js[0].Dados.Count, ganador.Nombre + " gana");
        }

        void Pintar()
        {
            info.text = (q == 0 ? "Nadie ha apostado todavía." : "Apuesta actual: <color=#ffcc66>" + q + " × " + f + "</color>  (de " + js[quien].Nombre + ")") +
                        "\n<size=22>Dados en la mesa: " + Total + "</size>";
            if (cartel != null) { cartel.text = q == 0 ? "" : q + " × " + f; MirarCamara(cartel.transform); }
            Marcador(string.Join("  ", js.Select(x => x.Nombre + ": " + x.Dados.Count)));
        }

        // ───── 3D: cubilete y dados delante de cada jugador ─────

        Vector3 Hacia(J j)
        {
            if (j.Asiento >= 0 && World != null)
            {
                var w = Mesa3D.InverseTransformPoint(World.PosAsiento(j.Asiento)); w.y = 0;
                return w.normalized;
            }
            // multijugador en una sola pantalla: lados de la mesa (abajo, arriba, izquierda, derecha)
            int k = -1 - j.Asiento;
            return k == 0 ? Vector3.back : k == 1 ? Vector3.forward : k == 2 ? Vector3.left : Vector3.right;
        }

        void Montar3D()
        {
            var madera = Kit.Lit(new Color(0.35f, 0.2f, 0.1f), 0.3f);
            var cuero = Kit.Lit(new Color(0.22f, 0.12f, 0.07f), 0.25f);
            var hueso = Kit.Lit(new Color(0.96f, 0.93f, 0.84f), 0.55f);
            foreach (var j in js)
            {
                if (j.Raiz != null) Destroy(j.Raiz.gameObject);
                j.Raiz = new GameObject("Dados_" + j.Nombre).transform;
                j.Raiz.SetParent(Mesa3D, false);
                var dir = Hacia(j);
                bool soyYo = j == js[0] && !MP;
                j.Raiz.localPosition = dir * (soyYo ? 0.75f : 1.0f);
                j.Raiz.localRotation = Quaternion.LookRotation(-dir, Vector3.up);   // mirando al centro
                if (soyYo) j.Raiz.localRotation = Quaternion.identity;
                int c = j.Dados.Count;
                int porFila = c > 6 ? Mathf.CeilToInt(c / 2f) : c;
                for (int k = 0; k < c; k++)
                {
                    int fila = k / porFila, enFila = Mathf.Min(porFila, c - fila * porFila);
                    float x = (k % porFila - (enFila - 1) / 2f) * 0.2f;
                    var d = Kit.Prim(PrimitiveType.Cube, j.Raiz, new Vector3(x, 0.07f, fila * 0.2f - (c > porFila ? 0.1f : 0f)), Vector3.one * 0.14f, hueso, new Vector3(0, URandom.Range(-12f, 12f), 0)).transform;
                    d.name = "Dado" + k;
                    var t = Texto3D(d, j.Dados[k].ToString(), new Vector3(0, 0.51f, 0), 0.6f, new Color(0.15f, 0.08f, 0.05f), true);
                    t.fontStyle = FontStyle.Bold;
                    if (!soyYo) t.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
                }
                // cubilete (boca abajo tapando los dados)
                var cub = new GameObject("Cubilete").transform;
                cub.SetParent(j.Raiz, false);
                float ancho = Mathf.Max(0.36f, Mathf.Min(c, porFila) * 0.2f + 0.08f);
                Kit.Prim(PrimitiveType.Cylinder, cub, new Vector3(0, 0.13f, 0), new Vector3(ancho, 0.13f, c > porFila ? 0.52f : 0.34f), cuero);
                Kit.Prim(PrimitiveType.Cylinder, cub, new Vector3(0, 0.265f, 0), new Vector3(ancho * 0.9f, 0.01f, c > porFila ? 0.46f : 0.3f), madera);
                j.Cubilete = cub;
                Tapar(j, true);
            }
        }

        void Tapar(J j, bool tapado)
        {
            if (j.Cubilete == null) return;
            j.Cubilete.localPosition = tapado ? Vector3.zero : new Vector3(0, 0, 0.5f);
            // destapado: el cubilete se aparta a un lado y queda levantado
            if (!tapado) j.Cubilete.localPosition = new Vector3(-(j.Dados.Count > 6 ? 0.75f : 0.65f) - Mathf.Min(j.Dados.Count, 6) * 0.06f, 0.45f, 0.05f);
            // el texto 3D se dibuja por encima de todo: los números tapados se ocultan
            foreach (var tm in j.Raiz.GetComponentsInChildren<TextMesh>(true)) tm.gameObject.SetActive(!tapado);
        }

        IEnumerator Agitar()
        {
            foreach (var j in js) Tapar(j, true);
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                foreach (var j in js)
                    if (j.Cubilete != null)
                        j.Cubilete.localPosition = new Vector3(Mathf.Sin(t * 40f + j.Asiento) * 0.04f, Mathf.Abs(Mathf.Sin(t * 25f)) * 0.08f, Mathf.Cos(t * 33f) * 0.03f);
                yield return null;
            }
            foreach (var j in js) Tapar(j, true);
            if (Audio != null) Audio.Shuffle();
        }

        void MostrarDados(J j)
        {
            foreach (var x in js) Tapar(x, x != j);
            Pintar();
        }

        void MostrarTodos()
        {
            foreach (var x in js)
            {
                Tapar(x, false);
                if (x.Raiz == null) continue;
                for (int k = 0; k < x.Dados.Count; k++)
                {
                    var d = x.Raiz.Find("Dado" + k);
                    if (d != null && x.Dados[k] == f) Kit.SetColor(d.GetComponent<Renderer>(), new Color(1f, 0.8f, 0.3f));
                }
            }
        }

        bool BotDecide(J j, int idx)
        {
            int desconocidos = Total - j.Dados.Count;
            if (q > 0)
            {
                float esperado = Cuenta(j, f) + desconocidos / 6f + 0.6f;   // quien apuesta suele tener alguno
                float margen = 1.0f - 0.15f * D + URandom.Range(-0.4f, 0.4f);
                margen /= Mathf.Max(0.5f, j.Def.Sospecha);
                if (q > esperado + margen || q > Total) return true;
            }
            // subir: la cara con más apoyo
            int mejorCara = 1; float mejorPunt = -99; int mejorQ = 1;
            for (int cara = 1; cara <= 6; cara++)
            {
                int min = q == 0 ? 1 : (cara > f ? q : q + 1);
                float punt = Cuenta(j, cara) + desconocidos / 6f - min + URandom.Range(0f, 0.4f);
                if (punt > mejorPunt) { mejorPunt = punt; mejorCara = cara; mejorQ = min; }
            }
            bool farol = URandom.value < Farol(0.18f);
            if (farol)
            {
                mejorCara = URandom.Range(1, 7);
                mejorQ = q == 0 ? 1 : (mejorCara > f ? q : q + 1);
            }
            if (mejorQ > Total) return true;
            q = mejorQ; f = mejorCara; quien = idx;
            bool miente = mejorQ > Cuenta(j, f) + Mathf.Round(desconocidos / 6f);
            EventosJuego.PublicarAnuncio(idx, q, miente);
            Tic(miente, j.Def);
            return false;
        }
    }

    // ═══════════════════════ 5. TRUEQUE EN LA ISLA ═══════════════════════
    public class MJTrueque : MinijuegoBase
    {
        public override string Id => "trueque";
        protected override string Reglas =>
            "Tú y tu rival tenéis 3 mercancías. Sabes cuánto valen las tuyas, no las suyas.\n" +
            "Por turnos, uno ofrece un cambio y DICE cuánto vale lo que ofrece (puede mentir). Al final gana quien tenga más valor.";

        static readonly string[] Nombres = { "Especias", "Barril de ron", "Perlas", "Seda", "Pólvora", "Marfil", "Tabaco", "Brújula" };
        class Bien { public string Nombre; public int Valor; public bool Mio; public bool LoConozco; public int Dicho; }
        readonly List<Bien> bienes = new List<Bien>();
        float confianza = 0.65f;
        int mentirasJ;

        IEnumerable<Bien> Mios => bienes.Where(x => x.Mio);
        IEnumerable<Bien> Suyos => bienes.Where(x => !x.Mio);

        protected override string Pista()
        {
            var peor = Suyos.Where(x => !x.LoConozco).OrderBy(x => x.Valor).FirstOrDefault();
            return peor != null ? "Su «" + peor.Nombre + "» vale poco." : null;
        }

        protected override IEnumerator Jugar()
        {
            var nombres = Nombres.ToList(); Barajar(nombres);
            for (int i = 0; i < 6; i++)
                bienes.Add(new Bien { Nombre = nombres[i], Valor = URandom.Range(1, 10), Mio = i < 3, LoConozco = i < 3 });
            int rondas = Jefe ? 8 : 6;
            for (int r = 0; r < rondas; r++)
            {
                Estado("Trato " + (r + 1) + "/" + rondas);
                Pintar();
                Dice("");
                if (r % 2 == 0) yield return Propones();
                else yield return Propone();
                yield return Pausa(0.6f);
            }
            int sj = Mios.Sum(x => x.Valor) + (Maestro ? 8 : 0), sr = Suyos.Sum(x => x.Valor);
            foreach (var b in bienes) b.LoConozco = true;
            Pintar();
            Mensaje("Tu valor: " + sj + (Maestro ? " (con +8 del control maestro)" : "") + "   ·   " + R.Nombre + ": " + sr);
            yield return Opciones(null, "Ver resultado");
            Fin(sj > sr, MotivoDerrota.Otro, mentirasJ >= 3 ? "Te pillaron mintiendo y dejaron de creerte." : "Desconfía de quien te ofrece algo «valiosísimo».", (sj - sr) / 3);
        }

        void Pintar()
        {
            UIKit.Vaciar(Mesa);
            MesaTexto("TUS MERCANCÍAS", 24, 0.02f, 0.86f, 0.98f, 0.98f);
            var f1 = FilaMesa(0.52f, 0.86f);
            foreach (var b in Mios) Ficha(f1.transform, b.Nombre + "\n<size=34>" + b.Valor + "</size>", UIKit.Papel, 250, 150, 24);
            MesaTexto("LAS DE " + R.Nombre.ToUpper(), 24, 0.02f, 0.4f, 0.98f, 0.52f);
            var f2 = FilaMesa(0.05f, 0.4f);
            foreach (var b in Suyos)
                Ficha(f2.transform, b.Nombre + "\n<size=34>" + (b.LoConozco ? b.Valor.ToString() : b.Dicho > 0 ? "¿" + b.Dicho + "?" : "?") + "</size>", new Color(0.8f, 0.7f, 0.6f), 250, 150, 24);
            Marcador("Confianza de " + R.Nombre + ": " + Mathf.RoundToInt(confianza * 100) + "%");
        }

        IEnumerator Propones()
        {
            var mios = Mios.ToList(); var suyos = Suyos.ToList();
            yield return Opciones("Ofreces un cambio. ¿Qué das?", mios.Select(x => x.Nombre + " (" + x.Valor + ")").ToArray());
            var doy = mios[Eleccion];
            yield return Opciones("¿Qué pides a cambio?", suyos.Select(x => x.Nombre).ToArray());
            var pido = suyos[Eleccion];
            yield return Opciones("¿Cuánto dices que vale tu " + doy.Nombre + "? (vale " + doy.Valor + ")", Enumerable.Range(1, 9).Select(v => v.ToString()).ToArray());
            int dicho = Eleccion + 1;
            doy.Dicho = dicho;
            bool mientes = dicho - doy.Valor >= 2;
            EventosJuego.PublicarAnuncio(0, dicho, mientes);
            yield return Piensa();
            bool pilla = mientes && URandom.value < Pilla(0.25f + (dicho - doy.Valor) * 0.06f);
            float estimado = dicho * confianza + 5f * (1f - confianza);
            if (!pilla && estimado >= pido.Valor + (D >= 3 ? 1 : 0))
            {
                Dice("«Trato hecho.»");
                Cambiar(doy, pido);
                if (mientes) { confianza = Mathf.Max(0.1f, confianza - 0.2f); mentirasJ++; yield return Pausa(0.8f); Dice("«…¡Esto no vale " + dicho + "! Me la guardo.»"); }
                else confianza = Mathf.Min(0.95f, confianza + 0.08f);
            }
            else Dice(pilla ? "«Eso no vale ni la mitad. No.»" : "«No me interesa.»");
            Pintar();
            yield return Opciones(null, "Seguir");
        }

        IEnumerator Propone()
        {
            yield return Piensa();
            var ofrece = Suyos.OrderBy(x => x.Valor).First();
            var pide = Mios.OrderByDescending(x => x.Dicho > 0 ? x.Dicho : URandom.Range(1, 10)).First();
            bool miente = URandom.value < Farol(0.55f);
            int dicho = miente ? Mathf.Min(9, ofrece.Valor + URandom.Range(2, 6)) : ofrece.Valor;
            ofrece.Dicho = dicho;
            Dice("«Te cambio mi " + ofrece.Nombre + " por tu " + pide.Nombre + ". Vale " + dicho + ", palabra.»");
            EventosJuego.PublicarAnuncio(1, dicho, miente);
            Tic(miente);
            Pintar();
            yield return Opciones("Tu " + pide.Nombre + " vale " + pide.Valor + ". ¿Aceptas?", "*Aceptar", "!Rechazar");
            if (Eleccion == 0)
            {
                Cambiar(pide, ofrece);
                Mensaje(ofrece.Valor < dicho ? "<color=#ff8a70>Valía " + ofrece.Valor + ". Te engañó.</color>" : "<color=#9fe6c8>Valía " + ofrece.Valor + ". Fue honesto.</color>");
                Pintar();
                yield return Opciones(null, "Seguir");
            }
        }

        static void Cambiar(Bien a, Bien b)
        {
            a.Mio = !a.Mio; b.Mio = !b.Mio;
            a.LoConozco = true; b.LoConozco = true;
        }
    }

    // ═══════════════════════ 6. SUBASTA TRAMPOSA ═══════════════════════
    public class MJSubasta : MinijuegoBase
    {
        public override string Id => "subasta";
        protected override string Reglas =>
            "Se subastan 5 cofres cerrados. A veces puedes espiar uno; tu rival también.\n" +
            "Antes de pujar, el rival dice qué cree que hay dentro (puede mentir). Pujáis en secreto: gana la puja más alta.\nAl final cuentan monedas + tesoros.";

        static readonly int[] Valores = { 0, 0, 2, 4, 6, 8, 10, 12, 15 };
        int mj = 15, mr = 15, tj, tr, valor;
        bool lo_se;

        protected override string Pista() => valor >= 0 && !lo_se ? (valor >= 8 ? "Este cofre pesa mucho." : "Este cofre suena hueco.") : null;

        protected override IEnumerator Jugar()
        {
            if (Jefe) mr = 18;
            if (Maestro) mj += 10;
            for (int c = 1; c <= 5; c++)
            {
                valor = Valores[URandom.Range(0, Valores.Length)];
                lo_se = URandom.value < 0.5f;
                bool rivalSabe = URandom.value < 0.35f + 0.12f * D;
                Estado("Cofre " + c + "/5");
                UIKit.Vaciar(Mesa);
                MesaTexto("COFRE " + c + "\n\n<size=60>" + (lo_se ? "<color=#ffcc66>" + valor + " monedas</color>" : "?") + "</size>\n\n" +
                          (lo_se ? "<size=22>(lo espiaste)</size>" : "<size=22>(no pudiste espiarlo)</size>"), 36);
                Marcador("Tú " + mj + "+" + tj + " · " + mr + "+" + tr + " " + R.Nombre);

                // el rival habla
                yield return Piensa();
                bool miente = false;
                if (rivalSabe)
                {
                    if (valor >= 8) { miente = URandom.value < Farol(0.6f); Dice(miente ? "«Bah, ese está vacío.»" : "«Ese me lo llevo yo.»"); }
                    else { miente = URandom.value < Farol(0.5f); Dice(miente ? "«¡Ese está lleno de oro!»" : "«No me interesa.»"); }
                }
                else Dice("«Mmm… quién sabe.»");
                EventosJuego.PublicarAnuncio(1, valor, miente);
                Tic(miente);

                var pujas = new[] { 0, 1, 2, 3, 5, 8, 12 }.Where(p => p <= mj).ToArray();
                yield return Opciones("Tu puja secreta:", pujas.Select(p => p == 0 ? "No pujo" : p.ToString()).ToArray());
                int pj = pujas[Mathf.Max(0, Eleccion)];
                float est = rivalSabe ? valor : 6f;
                int pr = Mathf.Clamp(Mathf.RoundToInt(est * (0.5f + 0.06f * D) + URandom.Range(-1f, 2f)), 0, mr);
                Dice("«Pujo " + pr + ".»");
                string res;
                if (pj > pr) { mj -= pj; tj += valor; res = "Te lo llevas por " + pj + "."; }
                else if (pr > pj) { mr -= pr; tr += valor; res = R.Nombre + " se lo lleva por " + pr + "."; }
                else res = "Empate: nadie se lo lleva.";
                UIKit.Vaciar(Mesa);
                MesaTexto("Dentro había <color=#ffcc66>" + valor + "</color> monedas.\n\n" + res, 40);
                if (Audio != null) Audio.Coin();
                Marcador("Tú " + mj + "+" + tj + " · " + mr + "+" + tr + " " + R.Nombre);
                yield return Opciones(null, "Siguiente cofre");
            }
            int sj = mj + tj, sr = mr + tr;
            Fin(sj > sr, MotivoDerrota.Otro, "Cuando dice «está vacío» con muchas ganas… quizá no lo esté.", (sj - sr) / 4);
        }
    }
}
