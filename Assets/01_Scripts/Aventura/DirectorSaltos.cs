using UnityEngine;

namespace LUM
{
    /// <summary>Base de las escenas de saltos (Precipicio 2D y Abismo 3D): a ella avisan trampas, slimes y bichos.</summary>
    public abstract class DirectorSaltos : DirectorBase
    {
        public static DirectorSaltos I;

        protected override void Awake() { base.Awake(); I = this; }
        protected virtual void OnDestroy() { if (I == this) I = null; }

        public abstract void Herido(Vector3 desde, bool caida = false);
        public virtual void Puntos(Vector3 pos, string s) => HUD.Toast(s, UIKit.OroTexto, 0.8f);
    }
}
