using System.Collections;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Intro de película en Puerto Chatarra (no se controla nada): el cielo, el puerto, Grog contándote
    /// lo del barco y el oro, tu primera mentira, y la barcaza diminuta del muelle siete.
    /// </summary>
    public class DirectorIntro : DirectorBase
    {
        PersonajeEspacio grog;

        IEnumerator Start()
        {
            HUD.Ocultar(true);
            HUD.Negro(1f);
            if (RecursosAventura.I != null) Musica(RecursosAventura.I.MusicaPuerto);

            CrearProta("ProtaEntrada", false);
            grog = Reparto.Crear("grog", P("Grog"), Yaw("Grog"));

            // 1 · El cielo y el título
            Cam.Plano(P("CamCielo"), P("MiraCielo"), true);
            Cam.Plano(P("CamCielo") + Vector3.right * 3f + Vector3.down * 1.5f, P("MiraCielo") + Vector3.down * 4f, false, 0.25f);
            yield return HUD.Fundido(0f, 2f);
            yield return HUD.Titulo("LA ÚLTIMA MENTIRA", 3.4f, "Prólogo · Puerto Chatarra");

            // 2 · El puerto
            Cam.Plano(P("CamPuerto"), P("MiraPuerto"), false, 0.5f);
            yield return Decir(GuionAventura.IntroPuerto(), true);

            // 3 · Llega el protagonista
            Cam.Plano(P("CamLlegada"), Prota.Cabeza, false, 1.2f);
            var seguir = StartCoroutine(SeguirConCamara(Prota, 30f));
            yield return Prota.IrA(P("ProtaGrog"), 1.7f);
            StopCoroutine(seguir);
            yield return Prota.Girar(grog.transform.position);
            yield return grog.Girar(Prota.transform.position);
            grog.Una("Wave");

            // 4 · La conversación, con cortes de cámara por línea
            DialogoUI.AlLinea = (i, l) =>
            {
                bool hablaGrog = l.Quien == "GROG";
                if (l.Quien == "NARRADOR") Cam.Plano(Prota.Cabeza + Prota.transform.forward * 1.6f + Vector3.up * 0.2f, Prota.Cabeza, true, 3f);
                else if (hablaGrog) PlanoHombro(Prota, grog, 0.75f);
                else PlanoHombro(grog, Prota, -0.75f);
                if (l.Id == "I07") grog.Una("Wave");
                else if (l.Id == "I08") Prota.Una("No");
                else if (l.Id == "I09") grog.Una("Yes");
                else if (hablaGrog && Random.value < 0.5f) grog.Una(Random.value < 0.5f ? "Yes" : "Punch");
            };
            yield return Decir(GuionAventura.IntroGrog(), true);

            // 5 · Grog le enseña el barco en el muelle: diminuto por fuera
            yield return HUD.Fundido(1f, 0.6f);
            grog.transform.SetPositionAndRotation(P("GrogMuelle"), Quaternion.Euler(0, Yaw("GrogMuelle"), 0));
            Prota.transform.SetPositionAndRotation(P("ProtaMuelle"), Quaternion.Euler(0, Yaw("ProtaMuelle"), 0));
            Cam.Plano(P("CamBarca"), P("Barca"), true);
            yield return HUD.Fundido(0f, 0.8f);
            DialogoUI.AlLinea = (i, l) =>
            {
                if (l.Id == "I10") { grog.Una("Wave"); Cam.Plano(P("CamBarca"), P("Barca"), false, 1f); }
                else if (l.Id == "I11" || l.Id == "I13" || l.Id == "I16") { PlanoHombro(grog, Prota, -0.8f); Prota.Una(l.Id == "I11" ? "No" : "Yes"); }
                else if (l.Id == "I12" || l.Id == "I15") { PlanoHombro(Prota, grog, 0.8f); grog.Una(l.Id == "I15" ? "Wave" : "Yes"); }
                else if (l.Id == "I14") Cam.Plano(Prota.Cabeza + Prota.transform.forward * 1.6f + Vector3.up * 0.2f, Prota.Cabeza, true, 3f);
                else if (l.Id == "I17")
                {
                    Cam.Plano(P("CamBarca"), P("Barca"), false, 0.8f);
                    StartCoroutine(Prota.IrA(P("PuertaBarca"), 1.7f));
                    StartCoroutine(grog.IrA(P("PuertaBarca") + Vector3.right * 1.2f, 1.7f));
                }
            };
            yield return Decir(GuionAventura.IntroBarca(), true);
            yield return new WaitForSeconds(1.2f);
            yield return HUD.Fundido(1f, 1.4f);

            // escena 3: el barco por dentro
            Aventura.D.Paso = PasoAventura.BarcoLlegada;
            Aventura.D.Vidas = Aventura.MaxVidas;
            Aventura.Guardar();
            Aventura.Ir(Aventura.EscBarco);
        }

        IEnumerator SeguirConCamara(PersonajeEspacio p, float dur)
        {
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                Cam.Plano(p.transform.position - p.transform.forward * 3.6f + p.transform.right * 1.2f + Vector3.up * 2.2f, p.Cabeza, false, 1.5f);
                yield return null;
            }
        }
    }
}
