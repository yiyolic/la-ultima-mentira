using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>
    /// La credibilidad (◆◆◆) es tu vida extra: cuando vas a morir puedes arriesgar 1.
    /// Quien te va a matar dice tres cosas; una es mentira. Si la descubres, vives. Si fallas, mueres.
    /// </summary>
    public static class UltimaOportunidad
    {
        // { verdad, verdad, mentira } — se barajan al mostrarlas. Todo se puede deducir de lo que has visto.
        static readonly string[][] Barco =
        {
            new[] { "Este barco se llama La Última Mentira.", "El gordo Vórtice reparte las cartas.", "Yo nunca le he disparado a nadie." },
            new[] { "Llevo un pañuelo rojo.", "La puerta dorada lleva a la cubierta de los capitanes.", "Los boletos se compran en el muelle." },
            new[] { "El polizón de la entrada no tenía boleto.", "Trabajo para este barco.", "Tengo tres ojos." },
            new[] { "En la mesa de Apuestas se ganan premios.", "Mi sombrero es negro.", "Grog es el capitán de este barco." },
            new[] { "Por fuera este barco parece una barcaza.", "Aquí dentro se juega a las Apuestas.", "Ganar la partida no sirve de nada." },
        };

        static readonly string[][] Vacio =
        {
            new[] { "Los bichos mueren si los pisas.", "Caíste por una trampilla.", "Los doblones de aquí son de chocolate." },
            new[] { "Este precipicio no tiene fondo.", "Llevas un sombrero de pirata.", "Saltar está prohibido en el vacío." },
            new[] { "Hay una puerta al final del camino.", "Los corazones te curan.", "Eres un robot." },
            new[] { "Las plataformas azules se mueven.", "Puedes disparar con el ratón.", "Aquí abajo hay sol todo el día." },
        };

        /// <summary>resultado[0] = true si sobrevives.</summary>
        public static IEnumerator Jugar(HUDAventura hud, string quien, bool enElBarco, bool[] resultado)
        {
            resultado[0] = false;
            var d = Aventura.D;
            if (d.Credibilidad <= 0) yield break;

            var r = new int[1];
            yield return hud.Elegir("¿TE ARRIESGAS?\n<size=26>Gasta 1 de credibilidad (◆ " + d.Credibilidad + "): descubre su mentira y vivirás.</size>",
                new[] { "*Arriesgarme · descubrir la mentira", "!Aceptar mi destino" }, r);
            if (r[0] != 0) yield break;
            d.Credibilidad--;
            Aventura.Guardar();

            var lista = enElBarco ? Barco : Vacio;
            var trio = lista[Random.Range(0, lista.Length)];
            var orden = new List<int> { 0, 1, 2 };
            for (int i = 0; i < 3; i++) { int j = Random.Range(i, 3); int t = orden[i]; orden[i] = orden[j]; orden[j] = t; }
            var ops = new string[3];
            for (int i = 0; i < 3; i++) ops[i] = "«" + trio[orden[i]] + "»";
            yield return hud.Elegir(quien + " dice tres cosas. ¿Cuál es la MENTIRA?", ops, r);
            resultado[0] = orden[r[0]] == 2;
            if (resultado[0]) { Sonido.Fx("victoria", 0.7f); hud.Toast("¡La pillaste! Sigues vivo.", new Color(0.6f, 1f, 0.7f), 2.5f); }
            else { Sonido.Fx("derrota", 0.8f); hud.Toast("Era verdad. La mentira era: «" + trio[2] + "»", new Color(1f, 0.5f, 0.45f), 3f); }
        }
    }
}
