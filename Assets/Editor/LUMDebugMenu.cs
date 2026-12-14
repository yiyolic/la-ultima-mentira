using LUM;
using UnityEditor;
using UnityEngine;

namespace LUM.EditorSetup
{
    /// <summary>Atajos de prueba: desbloquear minijuegos, saltar en la Historia, borrar el perfil.</summary>
    public static class LUMDebugMenu
    {
        [MenuItem("La Última Mentira/Depuración/Desbloquear todos los minijuegos")]
        static void DesbloquearTodo()
        {
            foreach (var m in CatalogoMinijuegos.Todos) Perfil.De(m.Id).Superado = true;
            Perfil.D.TutorialVisto = true;
            Perfil.Guardar();
            Debug.Log("[Mentiroso] Todos los minijuegos desbloqueados para Arcade y Multijugador.");
        }

        [MenuItem("La Última Mentira/Depuración/Historia: siguiente minijuego")]
        static void Siguiente()
        {
            var d = Perfil.D;
            if (d.HistoriaIdx < CatalogoMinijuegos.Todos.Count)
            {
                Perfil.De(CatalogoMinijuegos.Todos[d.HistoriaIdx].Id).Superado = true;
                d.HistoriaIdx++;
            }
            d.Combate = 0; d.RachaJefe = 0;
            Perfil.Guardar();
            Debug.Log("[Mentiroso] Historia: " + Historia.Etiqueta());
        }

        [MenuItem("La Última Mentira/Depuración/Historia: ir al jefe")]
        static void IrJefe()
        {
            Perfil.D.Combate = Historia.Combates;
            Perfil.D.RachaJefe = 0;
            Perfil.Guardar();
            Debug.Log("[Mentiroso] Historia: " + Historia.Etiqueta());
        }

        [MenuItem("La Última Mentira/Depuración/Dar 5000 puntos")]
        static void Puntos()
        {
            Perfil.D.Puntos += 5000;
            Perfil.D.Doblones += 500;
            Perfil.Guardar();
            Debug.Log("[Mentiroso] Nivel " + Perfil.Nivel + " · " + Perfil.Rango);
        }

        static void Ver(Escenario e)
        {
            if (!Application.isPlaying || GameManager.I == null) { Debug.LogWarning("[Mentiroso] Pulsa Play primero."); return; }
            GameManager.VerEscenario = e;
            GameManager.I.Recargar(null);
        }

        [MenuItem("La Última Mentira/Depuración/Ver escenario: Taberna (Acto 1)")] static void VerTaberna() => Ver(Escenario.Taberna);
        [MenuItem("La Última Mentira/Depuración/Ver escenario: Cubierta (Acto 2)")] static void VerCubierta() => Ver(Escenario.Cubierta);
        [MenuItem("La Última Mentira/Depuración/Ver escenario: Isla (Acto 3)")] static void VerIsla() => Ver(Escenario.Isla);
        [MenuItem("La Última Mentira/Depuración/Ver escenario: Camarote")] static void VerCamarote() => Ver(Escenario.Camarote);

        [MenuItem("La Última Mentira/Depuración/Probar diálogo: inicio del Acto 1")]
        static void Dialogo1()
        {
            if (!Application.isPlaying || GameManager.I == null) { Debug.LogWarning("[Mentiroso] Pulsa Play primero."); return; }
            GameManager.I.StartCoroutine(DialogoUI.Mostrar(Guion.IntroActo(1)));
        }

        [MenuItem("La Última Mentira/Depuración/Probar diálogo: final (traición de Maw)")]
        static void DialogoFinal()
        {
            if (!Application.isPlaying || GameManager.I == null) { Debug.LogWarning("[Mentiroso] Pulsa Play primero."); return; }
            GameManager.I.StartCoroutine(DialogoUI.Mostrar(Guion.FinActo(3)));
        }

        [MenuItem("La Última Mentira/Depuración/Borrar perfil")]
        static void Borrar()
        {
            Perfil.Borrar();
            Debug.Log("[Mentiroso] Perfil borrado.");
        }

        [MenuItem("La Última Mentira/Depuración/Abrir carpeta del guardado")]
        static void Carpeta() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
