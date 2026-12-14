using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Marca qué escena es cada archivo .unity. Si das Play directamente en una escena de acto
    /// (Acto1_Taberna, Acto2_Cubierta, Acto3_Isla) aparece un selector con sus 6 minijuegos.
    /// </summary>
    public class InicioEscena : MonoBehaviour
    {
        public Escenario Escenario = Escenario.Camarote;
        public int Acto;            // 0 = menú principal
        public GameObject VistaPrevia;   // copia del escenario solo para verlo en el editor

        void Awake()
        {
            // en juego el escenario lo construye TableWorld: la vista previa sobra
            if (VistaPrevia != null) Destroy(VistaPrevia);
        }
        public static InicioEscena Actual => FindAnyObjectByType<InicioEscena>();
    }

    public static class Escenas
    {
        public const string Menu = "LaUltimaMentira";
        public static readonly string[] PorEscenario = { Menu, "Acto1_Taberna", "Acto2_Cubierta", "Acto3_Isla" };

        public static string De(Escenario e) => PorEscenario[Mathf.Clamp((int)e, 0, PorEscenario.Length - 1)];

        /// <summary>Carga la escena por nombre; si no está en Build Settings, recarga la actual.</summary>
        public static void Cargar(string nombre)
        {
            if (!string.IsNullOrEmpty(nombre) && Application.CanStreamedLevelBeLoaded(nombre)) SceneManager.LoadScene(nombre);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Pantalla de «Play» directo en una escena de acto: la cámara recorre el escenario y eliges minijuego.</summary>
        public static void MostrarSelector(GameManager gm, InicioEscena ie)
        {
            gm.UI.OcultarHUD();
            gm.World.enabled = false;
            var cam = gm.World.Cam.gameObject.AddComponent<CamaraPanoramica>();
            cam.Centro = new Vector3(0f, 1.3f, 0f); cam.Radio = 7.5f; cam.Altura = 2.4f; cam.Velocidad = 6f;

            var lienzo = UIKit.Lienzo("SelectorEscena", 6);
            var raiz = lienzo.transform;
            var lat = UIKit.Caja(raiz, new Color(0.05f, 0.04f, 0.03f, 0.82f), "Panel");
            UIKit.Anclar(lat.rectTransform, 0.02f, 0.05f, 0.36f, 0.95f);
            var col = UIKit.Columna(lat.transform, 12);
            col.padding = new RectOffset(28, 28, 28, 28);
            col.childForceExpandHeight = false;
            UIKit.Anclar((RectTransform)col.transform, 0, 0, 1, 1);

            var tit = UIKit.Texto(col.transform, "ACTO " + ie.Acto + "\n<size=30>" + CatalogoMinijuegos.NombreActo[ie.Acto] + "</size>", 54, TextAnchor.MiddleLeft, UIKit.OroTexto, FontStyle.Bold);
            UIKit.Tam(tit, 560, 150);
            var sub = UIKit.Texto(col.transform, "Escena: " + SceneManager.GetActiveScene().name + " · elige un minijuego para probarlo aquí.", 22, TextAnchor.MiddleLeft, UIKit.Papel);
            UIKit.Tam(sub, 560, 60);

            foreach (var m in CatalogoMinijuegos.DelActo(ie.Acto).OrderBy(x => x.Orden))
            {
                var id = m.Id;
                var b = UIKit.Boton(col.transform, m.Orden + ". " + m.Nombre, UIKit.Madera, () => Flujo.Libre(id, 0), 26);
                UIKit.Tam(b, 560, 74);
            }
            var bj = UIKit.Boton(col.transform, "Jefe del acto (difícil)", UIKit.Peligro, () =>
            {
                var jefe = CatalogoMinijuegos.DelActo(ie.Acto).OrderBy(x => x.Orden).Last();
                Flujo.Libre(jefe.Id, LUM.Historia.Combates);
            }, 24);
            UIKit.Tam(bj, 560, 64);
            var bm = UIKit.Boton(col.transform, "« Menú principal", UIKit.Panel, () => Cargar(Menu), 24);
            UIKit.Tam(bm, 560, 64);
        }
    }
}
