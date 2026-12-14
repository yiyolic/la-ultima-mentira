using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Dentro de La Última Mentira: exploras la bodega (enorme), el guardia de la puerta dorada pide boleto,
    /// la mesa de Apuestas da premios… y si le mientes al guardia o le das lo que no es, dispara.
    /// </summary>
    public class DirectorBarco : DirectorBase
    {
        public static DirectorBarco I;
        PersonajeEspacio guardia, guardia2, vortice, guardiaEntrada, polizon;
        bool debeJugar;
        float limite;
        const float Minuto = 60f;

        protected override void Awake() { base.Awake(); I = this; }
        void OnDestroy() { if (I == this) I = null; }

        /// <summary>Depuración: te pone delante del guardia y habla con él.</summary>
        public void ProbarGuardia()
        {
            if (Jugador == null) return;
            Jugador.Teletransportar(guardia.transform.position + guardia.transform.forward * 2.2f, guardia.transform.eulerAngles.y + 180f);
            StartCoroutine(HablarGuardia());
        }
        Interactuable intGuardia, intMesa;
        Transform puerta;
        bool ocupado, cayendo;

        IEnumerator Start()
        {
            var d = Aventura.D;
            HUD.Negro(1f);
            if (RecursosAventura.I != null) Musica(RecursosAventura.I.MusicaBarco);

            guardia = Reparto.Crear("guardia", P("Guardia"), Yaw("Guardia"));
            guardia2 = Reparto.Crear("guardia", P("Guardia2"), Yaw("Guardia2"));
            vortice = Reparto.Crear("vortice", P("Vortice"), Yaw("Vortice"));
            guardiaEntrada = Reparto.Crear("guardia", P("GuardiaEntrada"), Yaw("GuardiaEntrada"));
            if (d.Paso == PasoAventura.BarcoLlegada) polizon = Reparto.Crear(Reparto.PolizonPara(Reparto.Prota).Id, P("Polizon"), Yaw("Polizon"));
            // la tripulación robot juega en las otras mesas
            int r = 0;
            foreach (var rob in Reparto.Rivales)
            {
                var m = GameObject.Find("Marca_Robot" + r);
                if (m != null) { var pe = Reparto.Crear(rob.Id, m.transform.position, m.transform.eulerAngles.y); StartCoroutine(Gestos(pe)); }
                r++;
            }
            puerta = GameObject.Find("PuertaDorada") != null ? GameObject.Find("PuertaDorada").transform : null;

            string inicio = d.ResultadoPendiente || d.Paso == PasoAventura.Premio || d.ReaparecerEnMesa ? "JugadorMesa"
                : d.Paso == PasoAventura.ConBoleto ? "JugadorPuerta" : "JugadorEntrada";
            CrearProta(inicio, true);
            Cam.Seguir(Prota.transform, Yaw(inicio));
            Cam.transform.position = Prota.transform.position - Prota.transform.forward * 5f + Vector3.up * 3f;

            intGuardia = Interactivo(guardia.gameObject, "Hablar con el guardia", "", 3.2f, () => StartCoroutine(HablarGuardia()));
            intMesa = Interactivo(GameObject.Find("Marca_Mesa"), "Jugar a las Apuestas", "♠  APUESTAS", 3.4f, () => StartCoroutine(IrAMesa()));
            if (RecursosAventura.I != null) intMesa.IconoSprite = RecursosAventura.I.IconoCartas;
            intMesa.AlturaCartel = 3.6f;

            if (d.Paso == PasoAventura.ConBoleto) AbrirPuerta(true);
            yield return HUD.Fundido(0f, 1f);

            if (d.ResultadoPendiente)
            {
                d.ResultadoPendiente = false;
                Aventura.Guardar();
                yield return ResultadoMesa(d.UltimaVictoria);
            }
            else if (d.Paso == PasoAventura.BarcoLlegada)
            {
                yield return Llegada();
                HUD.Toast("WASD: moverse · Shift: correr · Clic derecho: girar cámara · E: interactuar", null, 6f);
            }
            else if (DebeJugarAhora())
            {
                Jugador.Bloqueado = true;
                yield return guardiaEntrada.Girar(Prota.transform.position);
                PlanoHombro(Prota, guardiaEntrada, 0.8f);
                yield return Decir(GuionAventura.UltimoAviso());
                Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
                Jugador.Bloqueado = false;
                EmpezarCuenta();
            }
            d.ReaparecerEnMesa = false;
            Aventura.Guardar();
            Objetivos();
        }

        bool DebeJugarAhora()
        {
            var d = Aventura.D;
            return d.Paso == PasoAventura.BuscaBoleto && d.Premio == Premio.Ninguno && !d.GanóMesa;
        }

        void EmpezarCuenta() { debeJugar = true; limite = Minuto; }

        /// <summary>La llegada: el guardia de la entrada mata a un polizón sin boleto… y luego te mira a ti.</summary>
        IEnumerator Llegada()
        {
            var d = Aventura.D;
            Jugador.Bloqueado = true;
            Cam.Plano(P("CamPanoramica"), P("MiraPanoramica"), true);
            yield return HUD.Titulo("LA ÚLTIMA MENTIRA", 2.4f, "Por dentro, una ciudad");
            yield return Decir(GuionAventura.LlegadaBarco());

            // el polizón delante de ti, frente al guardia
            if (polizon != null)
            {
                yield return polizon.Girar(guardiaEntrada.transform.position);
                Cam.Plano(Vector3.Lerp(polizon.Cabeza, Prota.Cabeza, 0.5f) + Vector3.left * 3.2f + Vector3.up * 0.4f,
                          Vector3.Lerp(polizon.Cabeza, guardiaEntrada.Cabeza, 0.5f), true, 3f);
                DialogoUI.AlLinea = (i, l) =>
                {
                    if (l.Quien == "POLIZON") { polizon.Una("No"); PlanoHombro(guardiaEntrada, polizon, -0.8f); }
                    else PlanoHombro(polizon, guardiaEntrada, 0.8f);
                };
                yield return Decir(GuionAventura.GuardiaYPolizon());
                // plano lateral amplio: se ven los dos y el que cae
                var medio = Vector3.Lerp(polizon.transform.position, guardiaEntrada.transform.position, 0.5f);
                Cam.Plano(medio + new Vector3(-6.5f, 2.4f, -1.5f), medio + Vector3.up * 1.1f, true, 3f);
                yield return Disparo(guardiaEntrada, polizon, false);
                yield return new WaitForSeconds(0.8f);
            }

            // y ahora te mira a ti
            yield return guardiaEntrada.Girar(Prota.transform.position);
            DialogoUI.AlLinea = (i, l) =>
            {
                if (l.Quien == "VORTICE") { StartCoroutine(vortice.Girar(Prota.transform.position)); Cam.Plano(Prota.Cabeza + (Prota.Cabeza - vortice.Cabeza).normalized * 2.2f + Vector3.up * 0.8f, vortice.Cabeza, true, 3f); }
                else if (l.Quien == "PROTA") PlanoHombro(guardiaEntrada, Prota, -0.8f);
                else PlanoHombro(Prota, guardiaEntrada, 0.8f);
                if (l.Id == "B07") vortice.Una("Wave");
                if (l.Id == "B08") guardiaEntrada.Una("Punch");
            };
            yield return Decir(GuionAventura.JuegaOMuere());
            d.Paso = PasoAventura.BuscaBoleto;
            d.HablóConGuardia = true;
            Aventura.Guardar();
            Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
            Jugador.Bloqueado = false;
            EmpezarCuenta();
        }

        void Objetivos()
        {
            var d = Aventura.D;
            if (debeJugar) { HUD.Objetivo("¡Siéntate en la mesa de Apuestas o te disparan!"); return; }
            if (d.Paso == PasoAventura.ConBoleto) HUD.Objetivo("Investiga el pasillo de la puerta dorada");
            else if (d.Premio != Premio.Ninguno) HUD.Objetivo("Enséñale tu premio al guardia de la puerta dorada");
            else if (d.HablóConGuardia) HUD.Objetivo("Gana un boleto en la mesa de Apuestas");
            else HUD.Objetivo("Cruza la puerta dorada del fondo");
        }

        Interactuable Interactivo(GameObject go, string texto, string icono, float radio, System.Action accion)
        {
            if (go == null) go = new GameObject("Interactivo_" + texto);
            var i = go.AddComponent<Interactuable>();
            i.Texto = texto; i.Icono = icono; i.Radio = radio; i.AlUsar = accion;
            return i;
        }

        IEnumerator Gestos(PersonajeEspacio pe)
        {
            yield return new WaitForSeconds(Random.Range(0.5f, 3f));
            string[] g = { "Yes", "No", "Wave", "Punch", "HitRecieve_1" };
            while (pe != null)
            {
                pe.Una(g[Random.Range(0, g.Length)]);
                yield return new WaitForSeconds(Random.Range(3f, 7f));
            }
        }

        // ───────── Guardia ─────────

        IEnumerator HablarGuardia()
        {
            if (ocupado) yield break;
            ocupado = true;
            var d = Aventura.D;
            Jugador.Bloqueado = true;
            HUD.Aviso(null);
            yield return Prota.Girar(guardia.transform.position);
            yield return guardia.Girar(Prota.transform.position);
            PlanoHombro(Prota, guardia, 0.8f);

            if (d.Premio == Premio.Boleto)
            {
                yield return Decir(GuionAventura.GuardiaBoleto());
                guardia.Una("Yes");
                d.Paso = PasoAventura.ConBoleto;
                d.Premio = Premio.Ninguno;
                Aventura.Guardar();
                AbrirPuerta(false);
                Sonido.Fx("cadenas", 0.9f);
                HUD.Toast("¡La puerta dorada se abre!", UIKit.OroTexto);
                intGuardia.Activo = false;
            }
            else if (d.Premio == Premio.Oro)
            {
                DialogoUI.AlLinea = (i, l) => { if (l.Id == "G07") { guardia.Una("Yes"); Sonido.Fx("monedas"); Aventura.D.Doblones = 0; } };
                yield return Decir(GuionAventura.GuardiaOro());
                yield return Morir("El oro no abre todas las puertas. El boleto, sí.");
                yield break;
            }
            else if (d.Premio == Premio.Mapa)
            {
                yield return Decir(GuionAventura.GuardiaMapa());
                yield return Morir("Un mapa no es un boleto. Elige mejor tu premio.");
                yield break;
            }
            else
            {
                yield return Decir(d.HablóConGuardia ? GuionAventura.GuardiaSinBoletoOtraVez() : GuionAventura.GuardiaPide());
                var res = new int[1];
                yield return HUD.Elegir("¿Qué le dices al guardia?", new[]
                {
                    "No tengo boleto. (verdad)",
                    "!«Ya se lo enseñé a tu compañero.» (mentir)",
                    "!«Soy el capitán de este barco.» (mentir)",
                    "*Irse sin decir nada",
                }, res);
                d.HablóConGuardia = true;
                if (res[0] == 0) yield return Decir(GuionAventura.GuardiaVerdad());
                else if (res[0] == 1 || res[0] == 2)
                {
                    if (d.Credibilidad > 1)
                    {
                        d.Credibilidad--;   // cada mentira que no cuela te cuesta credibilidad
                        guardia.Una("No");
                        yield return Decir(res[0] == 1 ? GuionAventura.GuardiaAviso() : GuionAventura.GuardiaCapitan());
                        HUD.Toast("−1 credibilidad (◆ " + d.Credibilidad + "). Si llegas a 0, dispara.", new Color(1f, 0.5f, 0.4f), 3.5f);
                    }
                    else
                    {
                        d.Credibilidad = 0;
                        yield return Decir(GuionAventura.GuardiaDispara());
                        yield return Morir("Te quedaste sin credibilidad mintiéndole a un guardia que no juega a las cartas.");
                        yield break;
                    }
                }
                Aventura.Guardar();
            }
            Objetivos();
            Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
            Jugador.Bloqueado = false;
            ocupado = false;
        }

        IEnumerator Morir(string motivo) => Morir(motivo, guardia, false);

        IEnumerator Morir(string motivo, PersonajeEspacio tirador, bool volverAMesa)
        {
            debeJugar = false;
            HUD.Contador("");
            ocupado = true;
            Jugador.Bloqueado = true;
            var d = Aventura.D;
            Cam.Plano(Prota.Cabeza + (tirador.transform.position - Prota.transform.position).normalized * -3f + Vector3.up * 1.2f + Vector3.right * 1.5f,
                      Vector3.Lerp(Prota.Cabeza, tirador.Cabeza, 0.5f), true, 3f);
            tirador.Una("Shoot");

            // la credibilidad es tu vida extra: arriesga 1 y descubre su mentira
            var vive = new bool[1];
            yield return UltimaOportunidad.Jugar(HUD, Reparto.Buscar(tirador.Id) != null ? Reparto.Buscar(tirador.Id).Nombre : "El guardia", true, vive);
            if (vive[0])
            {
                tirador.Una("No");
                yield return Decir(GuionAventura.Salvado());
                if (d.Premio == Premio.Oro || d.Premio == Premio.Mapa)
                {
                    d.Premio = Premio.Ninguno; d.ResultadoPendiente = true; d.UltimaVictoria = true;
                    Aventura.Guardar();
                    yield return HUD.Fundido(1f, 0.6f);
                    Aventura.Ir(Aventura.EscBarco);
                    yield break;
                }
                Aventura.Guardar();
                if (volverAMesa)
                {
                    Jugador.Teletransportar(P("JugadorMesa"), Yaw("JugadorMesa"));
                    EmpezarCuenta();
                }
                Objetivos();
                Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
                Jugador.Bloqueado = false;
                ocupado = false;
                yield break;
            }
            yield return Disparo(tirador, Prota, true);
            d.Muertes++;
            yield return HUD.Muerte(motivo, () =>
            {
                d.Credibilidad = Aventura.MaxCredibilidad;
                d.Vidas = Aventura.MaxVidas;
                if (d.Premio == Premio.Oro || d.Premio == Premio.Mapa)
                {
                    // vuelves al momento de elegir premio
                    d.Premio = Premio.Ninguno;
                    d.ResultadoPendiente = true;
                    d.UltimaVictoria = true;
                    d.Doblones = Mathf.Max(d.Doblones, 40);
                }
                if (volverAMesa) d.ReaparecerEnMesa = true;
                Aventura.Guardar();
                Aventura.Ir(Aventura.EscBarco);
            });
        }

        /// <summary>Le has disparado a alguien del barco.</summary>
        public void Atacado(PersonajeEspacio pe)
        {
            pe.Una("HitReact");
            if (ocupado || cayendo) return;
            if (pe == guardia || pe == guardia2 || pe == guardiaEntrada)
            {
                var tirador = pe == guardia2 ? guardia2 : pe;
                StartCoroutine(Represalia(tirador));
            }
            else if (pe != polizon) StartCoroutine(Regaño());
        }

        IEnumerator Represalia(PersonajeEspacio tirador)
        {
            ocupado = true;
            debeJugar = false;
            Jugador.Bloqueado = true;
            yield return tirador.Girar(Prota.transform.position);
            PlanoHombro(Prota, tirador, 0.8f);
            yield return Decir(GuionAventura.DisparasAlGuardia());
            yield return Morir("Le disparaste a un guardia. Mala idea en un barco lleno de guardias.", tirador, DebeJugarAhora());
        }

        IEnumerator Regaño()
        {
            ocupado = true;
            bool contaba = debeJugar;
            Jugador.Bloqueado = true;
            PlanoHombro(Prota, guardiaEntrada, 0.8f);
            yield return Decir(GuionAventura.DisparasAOtro());
            Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
            Jugador.Bloqueado = false;
            ocupado = false;
            debeJugar = contaba;
        }

        IEnumerator Ejecutar(List<Linea> lineas, string motivo)
        {
            ocupado = true;
            debeJugar = false;
            HUD.Contador("");
            Jugador.Bloqueado = true;
            yield return guardiaEntrada.Girar(Prota.transform.position);
            PlanoHombro(Prota, guardiaEntrada, 0.8f);
            yield return Decir(lineas);
            yield return Morir(motivo, guardiaEntrada, true);
        }

        // ───────── Mesa de Apuestas ─────────

        IEnumerator IrAMesa()
        {
            if (ocupado) yield break;
            if (Aventura.D.Paso == PasoAventura.ConBoleto) { HUD.Toast("Ya tienes lo que necesitabas de esta mesa."); yield break; }
            ocupado = true;
            debeJugar = false;
            HUD.Contador("");
            Jugador.Bloqueado = true;
            yield return Prota.Girar(vortice.transform.position);
            PlanoHombro(Prota, vortice, 0.8f);
            vortice.Una("Wave");
            yield return Decir(GuionAventura.VorticeSaluda());
            yield return HUD.Fundido(1f, 0.7f);
            Aventura.JugarMesa();
        }

        IEnumerator ResultadoMesa(bool victoria)
        {
            Jugador.Bloqueado = true;
            yield return Prota.Girar(vortice.transform.position);
            PlanoHombro(Prota, vortice, 0.8f);
            if (!victoria)
            {
                vortice.Una("Yes");
                var tirador = guardiaEntrada;
                Jugador.Teletransportar(Prota.transform.position, Prota.transform.eulerAngles.y);
                StartCoroutine(tirador.IrA(Prota.transform.position + (tirador.transform.position - Prota.transform.position).normalized * 4f, 3f, true));
                DialogoUI.AlLinea = (i, l) => { if (l.Quien == "GUARDIA") PlanoHombro(Prota, tirador, 0.8f); };
                yield return Decir(GuionAventura.PerdioSinBoleto());
                yield return Morir("Perdiste la partida sin boleto. Aquí, o ganas… o mueres.", tirador, true);
                yield break;
            }
            else
            {
                vortice.Una("Wave");
                yield return Decir(GuionAventura.MesaGanada());   // la fanfarria ya sonó al ganar en la mesa
                var res = new int[1];
                yield return HUD.Elegir("Elige tu premio", new[]
                {
                    "*BOLETO DORADO · abre la puerta de los capitanes",
                    "*BOLSA DE ORO · 300 doblones",
                    "*MAPA ESTELAR · lugares que no salen en ningún mapa",
                }, res);
                var d = Aventura.D;
                if (res[0] == 0) { d.Premio = Premio.Boleto; yield return Decir(GuionAventura.EligeBoleto()); HUD.Toast("Conseguido: Boleto dorado", UIKit.OroTexto); }
                else if (res[0] == 1) { d.Premio = Premio.Oro; d.Doblones += 300; Sonido.Fx("monedas"); yield return Decir(GuionAventura.EligeOro()); HUD.Toast("Conseguido: 300 doblones", UIKit.OroTexto); }
                else { d.Premio = Premio.Mapa; yield return Decir(GuionAventura.EligeMapa()); HUD.Toast("Conseguido: Mapa estelar", UIKit.OroTexto); }
                d.Paso = PasoAventura.Premio;
                Aventura.Guardar();
            }
            Objetivos();
            Cam.Seguir(Prota.transform, Prota.transform.eulerAngles.y);
            Jugador.Bloqueado = false;
        }

        // ───────── Puerta y caída ─────────

        void AbrirPuerta(bool ya)
        {
            if (puerta == null) return;
            if (ya) { puerta.position += Vector3.up * 6f; return; }
            StartCoroutine(Subir(puerta, 6f, 2.5f));
        }

        IEnumerator Subir(Transform t, float alto, float dur)
        {
            var ini = t.position;
            for (float k = 0; k < 1; k += Time.deltaTime / dur) { t.position = ini + Vector3.up * alto * Mathf.SmoothStep(0, 1, k); yield return null; }
        }

        void Update()
        {
            if (debeJugar && Jugador != null && !ocupado && !DialogoUI.Activo)
            {
                limite -= Time.deltaTime;
                HUD.Contador(Mathf.CeilToInt(Mathf.Max(0, limite)) + " s");
                if (limite <= 0f) StartCoroutine(Ejecutar(GuionAventura.SeAcaboElMinuto(), "No te sentaste a jugar. En este barco, quien no juega, muere."));
                else if (Prota.transform.position.z < P("JugadorEntrada").z - 3f) StartCoroutine(Ejecutar(GuionAventura.IntentaHuir(), "Intentaste huir. De La Última Mentira nadie baja sin pagar."));
            }
            if (Jugador == null || cayendo || Aventura.D.Paso != PasoAventura.ConBoleto) return;
            var trampa = GameObject.Find("Marca_Trampilla");
            if (trampa == null) return;
            var dd = Prota.transform.position - trampa.transform.position; dd.y = 0;
            if (dd.magnitude < 1.6f) StartCoroutine(Caer(trampa.transform));
        }

        IEnumerator Caer(Transform trampa)
        {
            cayendo = true;
            Jugador.Bloqueado = true;
            yield return Decir(GuionAventura.Pasillo());
            Cam.Plano(trampa.position + new Vector3(2.5f, 2.2f, -3.5f), Prota.Cabeza, true, 4f);
            Sonido.Fx("crujido_2", 1f);
            StartCoroutine(Temblor(1.2f, 0.12f));
            yield return Decir(GuionAventura.Caida());
            var suelo = GameObject.Find("Trampilla");
            if (suelo != null) StartCoroutine(Abrir(suelo.transform));
            Sonido.Fx("crujido_3", 1f);
            Prota.Una("Death");
            var ccCaida = Jugador.GetComponent<CharacterController>();
            Jugador.enabled = false;            // primero el control (depende del CharacterController)
            if (ccCaida != null) ccCaida.enabled = false;
            var ini = Prota.transform.position;
            for (float t = 0; t < 1.4f; t += Time.deltaTime)
            {
                Prota.transform.position = ini + Vector3.down * (t * t * 9f);
                yield return null;
            }
            yield return HUD.Fundido(1f, 0.6f);
            var d = Aventura.D;
            d.Paso = PasoAventura.Precipicio;
            d.Vidas = Aventura.MaxVidas;
            Aventura.Guardar();
            Aventura.Ir(Aventura.EscPrecipicio);
        }

        IEnumerator Abrir(Transform t)
        {
            var ini = t.rotation;
            for (float k = 0; k < 1; k += Time.deltaTime / 0.5f) { t.rotation = ini * Quaternion.Euler(80f * k * k, 0, 0); yield return null; }
            var col = t.GetComponent<Collider>(); if (col != null) col.enabled = false;
        }
    }
}
