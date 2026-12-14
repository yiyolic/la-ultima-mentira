using LUM;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LUM.EditorSetup
{
    /// <summary>Atajos para probar la aventura sin jugarla entera.</summary>
    public static class LUMAventuraDebug
    {
        static void Ir(string escena, System.Action<DatosAventura> ajustar)
        {
            var d = Aventura.D;
            ajustar(d);
            Aventura.Guardar();
            if (EditorApplication.isPlaying) { Aventura.Ir(escena); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(LUMPrefabBuilder.Scenes + "/" + escena + ".unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("La Última Mentira/Aventura (probar)/1 · Inicio (elegir pirata)", false, 1)]
        static void Inicio() => Ir(Aventura.EscInicio, d => { });

        [MenuItem("La Última Mentira/Aventura (probar)/2 · Intro: Puerto Chatarra", false, 2)]
        static void Intro() => Ir(Aventura.EscIntro, d => { d.Paso = PasoAventura.Intro; });

        [MenuItem("La Última Mentira/Aventura (probar)/3 · Barco: llegada (guardia y boleto)", false, 3)]
        static void Barco() => Ir(Aventura.EscBarco, d => { d.Paso = PasoAventura.BarcoLlegada; d.GanóMesa = false; d.ResultadoPendiente = false; d.Premio = Premio.Ninguno; d.HablóConGuardia = false; });

        [MenuItem("La Última Mentira/Aventura (probar)/3b · Barco: ya tengo boleto (ir a la trampilla)", false, 3)]
        static void ConBoleto() => Ir(Aventura.EscBarco, d => { d.Paso = PasoAventura.ConBoleto; d.Premio = Premio.Boleto; d.GanóMesa = true; d.ResultadoPendiente = false; });

        [MenuItem("La Última Mentira/Aventura (probar)/4 · Precipicio (el de antes, 2D)", false, 4)]
        static void Precipicio() => Ir(Aventura.EscPrecipicio, d => { d.Paso = PasoAventura.Precipicio; d.Vidas = Aventura.MaxVidas; });

        [MenuItem("La Última Mentira/Aventura (probar)/5 · Abismo 3D desde el principio", false, 5)]
        static void Abismo() => Ir(Aventura.EscAbismo, d => { d.Paso = PasoAventura.Abismo; d.ControlPrecipicio = 0; d.Vidas = Aventura.MaxVidas; });

        [MenuItem("La Última Mentira/Aventura (probar)/5b · Abismo 3D: el acertijo de las puertas", false, 5)]
        static void Acertijo() => Ir(Aventura.EscAbismo, d => { d.Paso = PasoAventura.Abismo; d.ControlPrecipicio = 4; d.Vidas = Aventura.MaxVidas; });

        [MenuItem("La Última Mentira/Aventura (probar)/En el Abismo: ir al león ya (puerta falsa)", false, 30)]
        static void LeonYa()
        {
            var dir = Object.FindFirstObjectByType<DirectorAbismo>();
            if (EditorApplication.isPlaying && dir != null) dir.ProbarLeon();
            else Debug.Log("[Aventura] Primero entra al Abismo en Play (5 o 5b).");
        }

        [MenuItem("La Última Mentira/Aventura (probar)/En el Abismo: saltar al siguiente punto de control", false, 31)]
        static void SiguienteControl()
        {
            var dir = Object.FindFirstObjectByType<DirectorAbismo>();
            if (EditorApplication.isPlaying && dir != null) dir.ProbarSiguienteControl();
            else Debug.Log("[Aventura] Primero entra al Abismo en Play (5 o 5b).");
        }

        [MenuItem("La Última Mentira/Aventura (probar)/En el Abismo: ir a la plaza de las puertas", false, 32)]
        static void Plaza()
        {
            var dir = Object.FindFirstObjectByType<DirectorAbismo>();
            if (EditorApplication.isPlaying && dir != null) dir.ProbarPlaza();
        }

        [MenuItem("La Última Mentira/Aventura (probar)/En el Abismo: abrir la puerta derecha (prueba)", false, 33)]
        static void PuertaDer()
        {
            var dir = Object.FindFirstObjectByType<DirectorAbismo>();
            if (EditorApplication.isPlaying && dir != null) dir.ProbarPuerta(1);
        }

        [MenuItem("La Última Mentira/Aventura (probar)/En el Abismo: abrir la puerta izquierda (prueba)", false, 33)]
        static void PuertaIzq()
        {
            var dir = Object.FindFirstObjectByType<DirectorAbismo>();
            if (EditorApplication.isPlaying && dir != null) dir.ProbarPuerta(0);
        }

        [MenuItem("La Última Mentira/Aventura (probar)/6 · Manotazo (cuarto del capitán)", false, 6)]
        static void Manotazo() => Ir(Aventura.EscManotazo, d => { d.Paso = PasoAventura.Manotazo; });

        [MenuItem("La Última Mentira/Aventura (probar)/Mesa de cartas del barco", false, 7)]
        static void Mesa()
        {
            if (!EditorApplication.isPlaying) { EditorSceneManager.OpenScene(LUMPrefabBuilder.Scenes + "/" + Aventura.EscBarco + ".unity", OpenSceneMode.Single); EditorApplication.isPlaying = true; }
            else Aventura.JugarMesa();
        }

        [MenuItem("La Última Mentira/Aventura (probar)/En el barco: hablar con el guardia ya", false, 20)]
        static void Guardia() { if (EditorApplication.isPlaying && DirectorBarco.I != null) DirectorBarco.I.ProbarGuardia(); else Debug.Log("[Aventura] Primero entra al barco en Play."); }

        [MenuItem("La Última Mentira/Aventura (probar)/En el precipicio 2D: piloto automático", false, 21)]
        static void Piloto()
        {
            if (!EditorApplication.isPlaying || ControlJugador.I == null) { Debug.Log("[Aventura] Primero entra al precipicio en Play."); return; }
            var p = Object.FindAnyObjectByType<PilotoAutomatico>();
            if (p != null) Object.Destroy(p.gameObject); else new GameObject("PilotoAutomatico").AddComponent<PilotoAutomatico>();
        }

        [MenuItem("La Última Mentira/Aventura (probar)/Mesa: ganar esta partida (prueba)", false, 8)]
        static void MesaGanar() { if (EditorApplication.isPlaying && GameManager.I != null) GameManager.I.ForzarFin(true); }

        [MenuItem("La Última Mentira/Aventura (probar)/Mesa: perder esta partida (prueba)", false, 9)]
        static void MesaPerder() { if (EditorApplication.isPlaying && GameManager.I != null) GameManager.I.ForzarFin(false); }

        [MenuItem("La Última Mentira/Aventura (probar)/Mesa: reiniciar el desafío (partida 1 y tutorial)", false, 10)]
        static void MesaReiniciar() { Aventura.D.PartidaMesa = 1; Aventura.D.TutorialMesaVisto = false; Aventura.Guardar(); Debug.Log("[Aventura] Desafío de la mesa reiniciado."); }

        [MenuItem("La Última Mentira/Aventura (probar)/Pausa: abrir (prueba)", false, 11)]
        static void PausaAbrir()
        {
            if (!EditorApplication.isPlaying) return;
            if (GameManager.I != null && GameManager.I.UI != null && GameManager.I.Pirates.Count > 0) GameManager.I.UI.AbrirMenu();
            else MenuPausa.Pausa();
        }

        [MenuItem("La Última Mentira/Aventura (probar)/Pausa: control maestro (prueba)", false, 12)]
        static void PausaMaestro() { if (EditorApplication.isPlaying) MenuPausa.Maestro(null); }

        [MenuItem("La Última Mentira/Aventura (probar)/Pausa: ajustes de sonido (prueba)", false, 13)]
        static void PausaSonido() { if (EditorApplication.isPlaying) MenuPausa.AjustesSonido(null); }

        [MenuItem("La Última Mentira/Aventura (probar)/En el Abismo: preguntar al portero rojo (prueba)", false, 34)]
        static void PreguntarRojo()
        {
            if (!EditorApplication.isPlaying) return;
            var d = Object.FindAnyObjectByType<DirectorAbismo>();
            if (d != null) d.ProbarPregunta(0);
        }

        static int tramoPrueba;
        static readonly float[] TramosPrueba = { 44f, 97f, 109f, 118f, 127f, 147f, 156f, 175f, 189f, 197f };
        [MenuItem("La Última Mentira/Aventura (probar)/En el precipicio 2D: saltar al siguiente tramo (prueba)", false, 22)]
        static void SiguienteTramo()
        {
            if (!EditorApplication.isPlaying || ControlJugador.I == null) return;
            var p = Object.FindAnyObjectByType<PilotoAutomatico>(); if (p != null) Object.Destroy(p.gameObject);
            float x = TramosPrueba[tramoPrueba % TramosPrueba.Length];
            tramoPrueba++;
            ControlJugador.I.Teletransportar(new Vector3(x, 14f, 0f), 90f);
            Aventura.D.Vidas = Aventura.MaxVidas;
            Debug.Log("[Aventura] Precipicio: tramo x=" + x);
        }

        [MenuItem("La Última Mentira/Aventura (probar)/Borrar partida de la aventura", false, 30)]
        static void Borrar() { PlayerPrefs.DeleteKey("LUM_Aventura_v1"); PlayerPrefs.Save(); Debug.Log("[Aventura] Partida borrada."); }
    }
}
