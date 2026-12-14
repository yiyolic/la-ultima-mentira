using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LUM
{
    /// <summary>
    /// Interfaz mínima en primera persona: nombres flotantes con la credibilidad, el valor del turno,
    /// el botón de jugar, el comodín y los menús (Historia, Arcade, Entrenamiento, Multijugador, Personajes).
    /// La jerarquía se genera con <see cref="Build"/> desde el editor y se guarda en el prefab «UI_Juego».
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public struct ModalButton
        {
            public string Label;
            public Action Action;
            public Color Color;
            public ModalButton(string label, Action action, Color color) { Label = label; Action = action; Color = color; }
        }

        // Paleta pirata: madera, latón y lacre
        public static readonly Color PanelColor = new Color(0.05f, 0.03f, 0.02f, 0.85f);
        public static readonly Color Accent = new Color(0.36f, 0.22f, 0.12f, 1f);
        public static readonly Color Gold = new Color(0.68f, 0.48f, 0.16f, 1f);
        public static readonly Color Danger = new Color(0.55f, 0.1f, 0.08f, 1f);
        public static readonly Color Grey = new Color(0.2f, 0.17f, 0.15f, 1f);
        public static readonly Color AbilityColor = new Color(0.15f, 0.38f, 0.3f, 1f);
        static readonly Color Papel = new Color(0.95f, 0.9f, 0.8f);
        static readonly Color Ambar = new Color(1f, 0.78f, 0.35f);

        [Header("Recursos")]
        [SerializeField] Font font;
        [SerializeField] Sprite round;
        [SerializeField] Button buttonPrefab;

        [Header("Referencias (las crea Build)")]
        [SerializeField] RectTransform root;
        [SerializeField] GameObject hud;
        [SerializeField] Text topRank;
        [SerializeField] Text[] nameLabels = new Text[4];
        [SerializeField] Text[] sayLabels = new Text[4];
        [SerializeField] Text myStatus;
        [SerializeField] Button comodinBtn;
        [SerializeField] Text comodinTxt;
        [SerializeField] Button playBtn;
        [SerializeField] Text playTxt;
        [SerializeField] GameObject accusePanel;
        [SerializeField] Text accuseText;
        [SerializeField] Button accuseYes, accuseNo;
        [SerializeField] Image accuseTimer;
        [SerializeField] GameObject pasePanel;
        [SerializeField] Text paseText;
        [SerializeField] Button paseBtn;
        [SerializeField] Text banner;
        [SerializeField] CanvasGroup bannerCG;
        [SerializeField] GameObject modal;
        [SerializeField] Text mTitle, mBody;
        [SerializeField] RectTransform mGridRT;
        [SerializeField] GridLayoutGroup mGrid;
        [SerializeField] Image flash;

        [Header("Selección de personaje")]
        [SerializeField] GameObject pjPanel;
        [SerializeField] Text pjTitulo, pjDetalle;
        [SerializeField] Button[] pjCartas = new Button[5];
        [SerializeField] Image[] pjImagenes = new Image[5];
        [SerializeField] Text[] pjNombres = new Text[5];
        [SerializeField] Image[] pjMarcos = new Image[5];
        [SerializeField] Button pjVolver;
        [SerializeField] Sprite[] retratos = new Sprite[0];

        [Header("Menú / Salir (siempre visible)")]
        [SerializeField] Button menuBtn;
        [SerializeField] Text menuTxt;

        GameManager gm;
        readonly Dictionary<int, int> slotByPirate = new Dictionary<int, int>();
        readonly float[] sayT = new float[4];
        float bannerT, flashA;
        Color flashColor;
        Action<bool> accuseCb;
        Action paseCb;

        public bool ModalOpen => modal != null && modal.activeSelf;
        public bool Bloqueando => ModalOpen || (accusePanel != null && accusePanel.activeSelf) || (pasePanel != null && pasePanel.activeSelf)
                                  || (pjPanel != null && pjPanel.activeSelf);

        public Font Fuente => font;
        public Sprite Redondo => round;

        /// <summary>Retrato pintado del capitán (mismo orden que Capitanes.Todos()).</summary>
        public Sprite MarcoDialogo;
        public Sprite RetratoMaw, RetratoFantasma, RetratoAlmirante;

        public Sprite RetratoDe(CapitanDef c)
        {
            if (c == null) return null;
            if (c.Id == "maw") return RetratoMaw;
            if (c.Id == "fantasma") return RetratoFantasma;
            if (c.Id == "almirante") return RetratoAlmirante;
            var esp = Reparto.Retrato(c.Id);
            if (esp != null) return esp;
            int i = 0;
            foreach (var t in Capitanes.Todos()) { if (t == c) break; i++; }
            return i < retratos.Length ? retratos[i] : null;
        }

        public void OcultarHUD() { if (hud != null) hud.SetActive(false); }

        public void SetRetratos(Sprite[] s)
        {
            retratos = s ?? new Sprite[0];
            for (int i = 0; i < pjImagenes.Length; i++)
                if (pjImagenes[i] != null && i < retratos.Length && retratos[i] != null) pjImagenes[i].sprite = retratos[i];
        }

        // ───────────────────────── Construcción (editor) ─────────────────────────

        public void Build(Font f, Sprite r, Button btnPrefab)
        {
            font = f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            round = r != null ? r : MakeRoundSprite();
            buttonPrefab = btnPrefab;

            var canvas = GetOrAdd<Canvas>(gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var sc = GetOrAdd<CanvasScaler>(gameObject);
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            GetOrAdd<GraphicRaycaster>(gameObject);
            root = (RectTransform)transform;

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
            if (Application.isPlaying) es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var h = RT("HUD", root);
            Stretch(h);
            hud = h.gameObject;

            // Valor del turno (arriba, sin panel)
            topRank = Txt(h, "A", 64, TextAnchor.UpperLeft, Ambar);
            topRank.name = "ValorTurno";
            Place(topRank.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34, -18), new Vector2(500, 140));

            // Nombres flotantes (nombre + credibilidad) y bocadillos
            for (int i = 0; i < nameLabels.Length; i++)
            {
                var t = Txt(h, "PIRATA", 40, TextAnchor.LowerCenter, Color.white);
                t.name = "Nombre_" + (i + 1);
                Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(460, 90));
                t.gameObject.SetActive(false);
                nameLabels[i] = t;
                var d = Txt(t.transform, "", 30, TextAnchor.UpperCenter, Ambar);
                d.name = "Dice";
                Place(d.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(560, 80));
                sayLabels[i] = d;
            }

            // Tu credibilidad (abajo a la izquierda)
            myStatus = Txt(h, "", 40, TextAnchor.LowerLeft, Ambar);
            myStatus.name = "MiCredibilidad";
            Place(myStatus.rectTransform, Vector2.zero, Vector2.zero, new Vector2(34, 24), new Vector2(520, 60));

            comodinBtn = CreateButton(h, "COMODÍN", AbilityColor, font, round, 30);
            comodinBtn.name = "Boton_Comodin";
            Place((RectTransform)comodinBtn.transform, Vector2.zero, Vector2.zero, new Vector2(30, 92), new Vector2(300, 64));
            comodinTxt = comodinBtn.GetComponentInChildren<Text>();

            playBtn = CreateButton(h, "JUGAR", Gold, font, round, 34);
            playBtn.name = "Boton_Jugar";
            Place((RectTransform)playBtn.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(320, 72));
            playTxt = playBtn.GetComponentInChildren<Text>();

            // Acusación: compacta, abajo al centro
            var ap = Box(root, "Panel_Acusar", PanelColor);
            accusePanel = ap.gameObject;
            Place(ap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(760, 190));
            accuseText = Txt(ap.transform, "", 40, TextAnchor.MiddleCenter, Papel);
            Anchors(accuseText.rectTransform, new Vector2(0, 0.55f), new Vector2(1, 1));
            accuseYes = CreateButton(ap.transform, "¡MENTIROSO!", Danger, font, round, 34);
            Place((RectTransform)accuseYes.transform, new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-10, 26), new Vector2(330, 70));
            accuseNo = CreateButton(ap.transform, "PASAR", Grey, font, round, 34);
            Place((RectTransform)accuseNo.transform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(10, 26), new Vector2(330, 70));
            var tb = RT("Tiempo", ap.transform);
            Place(tb, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(680, 8));
            accuseTimer = tb.gameObject.AddComponent<Image>();
            accuseTimer.color = Ambar;
            accuseTimer.type = Image.Type.Filled;
            accuseTimer.fillMethod = Image.FillMethod.Horizontal;
            accuseTimer.sprite = round;
            accusePanel.SetActive(false);

            // Cartel central
            banner = Txt(root, "", 64, TextAnchor.MiddleCenter, Ambar);
            banner.name = "Cartel";
            Place(banner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1600, 110));
            bannerCG = banner.gameObject.AddComponent<CanvasGroup>();
            bannerCG.alpha = 0;
            bannerCG.blocksRaycasts = false;

            // Destello de pantalla
            var fr = RT("Destello", root);
            Stretch(fr);
            flash = fr.gameObject.AddComponent<Image>();
            flash.color = new Color(1, 0, 0, 0);
            flash.raycastTarget = false;

            // Pasar el equipo (multijugador local)
            var pp = RT("Pantalla_Pase", root);
            Stretch(pp);
            pp.gameObject.AddComponent<Image>().color = Color.black;
            pasePanel = pp.gameObject;
            paseText = Txt(pp, "", 72, TextAnchor.MiddleCenter, Papel);
            Place(paseText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1400, 260));
            paseBtn = CreateButton(pp, "LISTO", Gold, font, round, 40);
            Place((RectTransform)paseBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(360, 86));
            pasePanel.SetActive(false);

            BuildModal();
            BuildGaleria();

            menuBtn = CreateButton(root, "MENÚ", Danger, font, round, 30);
            menuBtn.name = "Boton_MenuSalir";
            Place((RectTransform)menuBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(250, 66));
            menuTxt = menuBtn.GetComponentInChildren<Text>();
            hud.SetActive(false);
        }

        /// <summary>Galería de personajes: retratos grandes uno junto a otro.</summary>
        void BuildGaleria()
        {
            var pp = RT("Panel_Personajes", root);
            Stretch(pp);
            pp.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.015f, 0.01f, 0.97f);
            pjPanel = pp.gameObject;

            pjTitulo = Txt(pp, "PERSONAJES", 64, TextAnchor.MiddleCenter, Ambar);
            Place(pjTitulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(1400, 90));

            var fila = RT("Retratos", pp);
            Place(fila, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1780, 640));
            var hl = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = true;

            for (int i = 0; i < pjCartas.Length; i++)
            {
                var marco = Box(fila, "Personaje_" + i, new Color(0.25f, 0.18f, 0.1f, 1f));
                marco.sprite = null;
                // el primero (personaje principal) es más grande
                marco.gameObject.AddComponent<LayoutElement>().flexibleWidth = i == 0 ? 1.7f : 1f;
                marco.gameObject.AddComponent<BotonArcade>().EscalaEncima = 1.04f;
                pjMarcos[i] = marco;
                var btn = marco.gameObject.AddComponent<Button>();
                btn.targetGraphic = marco;
                pjCartas[i] = btn;

                var imgRT = RT("Retrato", marco.transform);
                Stretch(imgRT);
                imgRT.offsetMin = new Vector2(5, 5);
                imgRT.offsetMax = new Vector2(-5, -5);
                var img = imgRT.gameObject.AddComponent<Image>();
                img.color = new Color(0.12f, 0.1f, 0.09f);
                img.preserveAspect = true;
                img.raycastTarget = false;
                pjImagenes[i] = img;

                var sombra = RT("Sombra", marco.transform);
                sombra.anchorMin = new Vector2(0, 0);
                sombra.anchorMax = new Vector2(1, 0);
                sombra.pivot = new Vector2(0.5f, 0);
                sombra.anchoredPosition = new Vector2(0, 5);
                sombra.sizeDelta = new Vector2(-10, 150);
                var si = sombra.gameObject.AddComponent<Image>();
                si.color = new Color(0, 0, 0, 0.72f);
                si.raycastTarget = false;

                var nm = Txt(marco.transform, "", 40, TextAnchor.MiddleCenter, Papel);
                var nr = nm.rectTransform;
                nr.anchorMin = new Vector2(0, 0);
                nr.anchorMax = new Vector2(1, 0);
                nr.pivot = new Vector2(0.5f, 0);
                nr.anchoredPosition = new Vector2(0, 14);
                nr.sizeDelta = new Vector2(-16, 130);
                pjNombres[i] = nm;
            }

            pjDetalle = Txt(pp, "", 36, TextAnchor.UpperCenter, Papel);
            Place(pjDetalle.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1600, 110));

            pjVolver = CreateButton(pp, "VOLVER", Grey, font, round, 34);
            Place((RectTransform)pjVolver.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(360, 70));
            pjPanel.SetActive(false);
        }

        void BuildModal()
        {
            var dim = RT("Ventana", root);
            Stretch(dim);
            dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.55f);
            modal = dim.gameObject;

            var panel = Box(dim, "Panel", new Color(0.06f, 0.04f, 0.03f, 0.95f));
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 300));
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(40, 40, 30, 34);
            vl.spacing = 18;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            vl.childAlignment = TextAnchor.UpperCenter;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            mTitle = Txt(panel.transform, "", 64, TextAnchor.MiddleCenter, Ambar);
            mTitle.name = "Titulo";
            mBody = Txt(panel.transform, "", 34, TextAnchor.MiddleCenter, Papel);
            mBody.name = "Cuerpo";

            mGridRT = RT("Botones", panel.transform);
            mGrid = mGridRT.gameObject.AddComponent<GridLayoutGroup>();
            mGrid.spacing = new Vector2(14, 12);
            mGrid.cellSize = new Vector2(420, 64);
            mGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            mGrid.constraintCount = 1;
            mGrid.childAlignment = TextAnchor.UpperCenter;
            modal.SetActive(false);
        }

        // ───────────────────────── Inicio en partida ─────────────────────────

        public void Init(GameManager manager)
        {
            gm = manager;
            var module = GetComponentInChildren<InputSystemUIInputModule>(true);
            if (module != null && module.actionsAsset == null) module.AssignDefaultActions();
            comodinBtn.onClick.AddListener(gm.HumanAbility);
            playBtn.onClick.AddListener(gm.HumanPlaySelected);
            accuseYes.onClick.AddListener(() => Decidir(true));
            accuseNo.onClick.AddListener(() => Decidir(false));
            paseBtn.onClick.AddListener(() =>
            {
                pasePanel.SetActive(false);
                gm.Audio.Click();
                var cb = paseCb;
                paseCb = null;
                cb?.Invoke();
            });
            modal.SetActive(false);
            accusePanel.SetActive(false);
            pasePanel.SetActive(false);
            if (pjPanel == null) BuildGaleria(); // prefab antiguo: se crea la galería al vuelo
            pjPanel.SetActive(false);
            if (menuBtn == null)
            {
                menuBtn = CreateButton(root, "MENÚ", Danger, font, round, 30);
                Place((RectTransform)menuBtn.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(250, 66));
                menuTxt = menuBtn.GetComponentInChildren<Text>();
            }
            menuBtn.onClick.AddListener(AbrirMenu);
            Time.timeScale = 1f;
            SetRetratos(retratos);
            bannerCG.alpha = 0;
            hud.SetActive(false);
        }

        void Decidir(bool si)
        {
            gm.Audio.Click();
            var cb = accuseCb;
            accuseCb = null;
            cb?.Invoke(si);
        }

        public void SetupPirates(List<Pirate> pirates)
        {
            slotByPirate.Clear();
            for (int i = 0; i < pirates.Count && i < nameLabels.Length; i++)
            {
                slotByPirate[pirates[i].Index] = i;
                nameLabels[i].gameObject.SetActive(true);
                sayLabels[i].text = "";
            }
            hud.SetActive(true);
        }
        // ───────────────────────── Helpers ─────────────────────────

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static RectTransform RT(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Anchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Stretch(RectTransform rt, float pad = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        static Image Box(Transform parent, string name, Color c, Sprite sprite)
        {
            var rt = RT(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = c;
            return img;
        }

        Image Box(Transform parent, string name, Color c) => Box(parent, name, c, round);

        static Text Txt(Transform parent, string s, int size, TextAnchor anchor, Color c, Font f, FontStyle style = FontStyle.Normal)
        {
            var rt = RT("Texto", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f;
            t.text = s;
            t.fontSize = Mathf.RoundToInt(size * Escala(f));
            t.alignment = anchor;
            t.color = c;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.75f);
            sh.effectDistance = new Vector2(2, -2);
            return t;
        }

        Text Txt(Transform parent, string s, int size, TextAnchor anchor, Color c, FontStyle style = FontStyle.Normal)
            => Txt(parent, s, size, anchor, c, font, style);

        /// <summary>Crea un botón (también se usa para generar el prefab «UI_Boton»).</summary>
        public static Button CreateButton(Transform parent, string label, Color bg, Font f, Sprite sprite, int size = 24)
        {
            var img = Box(parent, "Boton_" + label.Replace(" ", "_"), bg, sprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.highlightedColor = Color.white;
            cb.selectedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            cb.disabledColor = new Color(0.35f, 0.35f, 0.38f, 0.65f);
            b.colors = cb;
            var t = Txt(img.transform, label, size, TextAnchor.MiddleCenter, Color.white, f, FontStyle.Bold);
            Stretch(t.rectTransform, 6);
            img.gameObject.AddComponent<BotonArcade>();
            return b;
        }

        Button SpawnButton(Transform parent, string label, Color bg, Action onClick)
        {
            Button b;
            if (buttonPrefab != null)
            {
                b = Instantiate(buttonPrefab, parent);
                b.GetComponent<Image>().color = bg;
                var bt = b.GetComponentInChildren<Text>();
                bt.text = label;
                bt.font = font;
                bt.fontSize = Mathf.RoundToInt(34 * Escala(font));
            }
            else b = CreateButton(parent, label, bg, font, round);
            b.name = "Boton";
            if (b.GetComponent<BotonArcade>() == null) b.gameObject.AddComponent<BotonArcade>();
            b.onClick.AddListener(() => onClick?.Invoke());
            return b;
        }

        public static Sprite MakeRoundSprite()
        {
            var tex = MakeRoundTexture();
            const int r = 18;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        /// <summary>Textura 64x64 de rectángulo redondeado (el generador la guarda en 02_Sprites/UI).</summary>
        public static Texture2D MakeRoundTexture()
        {
            const int s = 64, r = 18;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + 0.5f) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Las fuentes pixeladas se ven pequeñas; las normales se reducen para igualar tamaños.</summary>
        static float Escala(Font f) => f == null ? 0.7f : f.name.Contains("VT323") ? 1f : f.name.Contains("PressStart") ? 0.5f : 0.7f;

        static string Puntos(int on, int total)
        {
            total = Mathf.Max(total, on);
            return "<color=#ffc75a>" + new string('●', Mathf.Max(0, on)) + "</color><color=#3a2e25>" + new string('●', Mathf.Max(0, total - on)) + "</color>";
        }

        // ───────────────────────── Actualización ─────────────────────────

        float popModal = 1f, popBanner = 1f;
        bool pausa;

        static float Rebote(float t)
        {
            // easeOutBack: llega, se pasa un poco y vuelve
            const float c = 1.9f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (c + 1f) * t * t * t + c * t * t;
        }

        bool EnPartida => gm != null && ((gm.Config != null && gm.Phase != Phase.GameOver) ||
                                         (gm.Gestor != null && gm.Gestor.Actual != null && gm.Gestor.Actual.EnCurso));

        void LateUpdate()
        {
            if (gm == null) return;

            // animaciones de interfaz (tiempo sin escalar: también en pausa)
            if (popModal < 1f && modal.activeSelf)
            {
                popModal = Mathf.Min(1f, popModal + Time.unscaledDeltaTime / 0.22f);
                modal.transform.GetChild(0).localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, Rebote(popModal));
            }
            if (popBanner < 1f)
            {
                popBanner = Mathf.Min(1f, popBanner + Time.unscaledDeltaTime / 0.25f);
                banner.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, Rebote(popBanner));
            }

            // botón Menú / Salir siempre encima y accesible (también con Escape)
            if (menuBtn != null)
            {
                if (menuBtn.transform.GetSiblingIndex() != menuBtn.transform.parent.childCount - 1) menuBtn.transform.SetAsLastSibling();
                string label = EnPartida ? "MENÚ" : "SALIR";
                if (menuTxt.text != label) menuTxt.text = label;
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    if (MenuPausa.Abierto) { MenuPausa.Cerrar(); if (pausa) { pausa = false; MostrarPausa(); } }
                    else if (pausa) CerrarPausa();
                    else AbrirMenu();
                }
            }
            UpdateBanner();
            UpdateFlash();
            if (gm.Pirates.Count == 0) return;
            RefreshHud();
            FollowNames();
        }

        /// <summary>Desafío de la mesa: el valor que toca jugar va al centro, debajo del cartel «Partida X de 4».</summary>
        public void ValorAlCentro()
        {
            if (topRank == null) return;
            var rt = topRank.rectTransform;
            rt.anchorMin = new Vector2(0.4f, 0.73f);
            rt.anchorMax = new Vector2(0.6f, 0.905f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            topRank.alignment = TextAnchor.UpperCenter;
        }

        void RefreshHud()
        {
            int rank = gm.CurrentRank;
            topRank.text = Rules.RankSymbol(rank) + "\n<size=21>" + Rules.RankPlural(rank).ToUpper() + "</size>";

            var me = gm.Viewer;
            bool vivo = me != null && me.Alive && gm.Phase != Phase.GameOver;
            myStatus.text = vivo ? Puntos(me.Credibility, Rules.StartCredibility) + (me.Escudo ? "  <size=21>ESCUDO</size>" : "") : "";

            bool my = vivo && gm.Phase == Phase.HumanChoose && !Bloqueando;
            bool hasCom = vivo && me.Comodin.HasValue && me.Cargas > 0;
            if (comodinBtn.gameObject.activeSelf != hasCom) comodinBtn.gameObject.SetActive(hasCom);
            if (hasCom)
            {
                comodinTxt.text = "COMODÍN · " + Rules.AbilityNames[(int)me.Comodin.Value].ToUpper() + "  ×" + me.Cargas;
                comodinBtn.interactable = my && gm.CanUseComodin(me);
            }

            // Ya no hay botón: las cartas se juegan deslizándolas hacia adelante
            if (playBtn.gameObject.activeSelf) playBtn.gameObject.SetActive(false);

            for (int i = 0; i < sayT.Length; i++)
                if (sayT[i] > 0f)
                {
                    sayT[i] -= Time.deltaTime;
                    if (sayT[i] <= 0f) sayLabels[i].text = "";
                }
        }

        void FollowNames()
        {
            var w = gm.World;
            if (w.Cam == null) return;
            foreach (var p in gm.Pirates)
            {
                if (!slotByPirate.TryGetValue(p.Index, out int slot)) continue;
                var label = nameLabels[slot];
                bool show = p != gm.Viewer && !Bloqueando;
                var sp = w.WorldToScreen(w.HudAnchor(p.Index));
                if (sp.z < 0) show = false;
                if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
                if (!show) continue;
                string nombre = gm.Current == p ? "<color=#ffc75a>" + p.Name.ToUpper() + "</color>" : p.Name.ToUpper();
                label.text = p.Eliminated ? "<color=#6b5f55>" + p.Name.ToUpper() + "</color>" : nombre + "\n<size=21>" + Puntos(p.Credibility, Rules.StartCredibility) + "</size>";
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
                label.rectTransform.anchoredPosition = local;
            }
        }

        void UpdateBanner()
        {
            if (bannerT > 0)
            {
                bannerT -= Time.deltaTime;
                bannerCG.alpha = Mathf.Clamp01(bannerT / 0.4f);
            }
            else bannerCG.alpha = 0;
        }

        void UpdateFlash()
        {
            if (flashA <= 0f) return;
            flashA = Mathf.MoveTowards(flashA, 0f, Time.deltaTime * 1.6f);
            flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashA);
        }

        // ───────────────────────── Mensajes en partida ─────────────────────────

        public void Banner(string s, float seconds = 1.8f)
        {
            banner.text = s;
            bannerT = seconds;
            popBanner = 0f;
        }

        public void Flash(Color c)
        {
            flashColor = c;
            flashA = c.a;
            flash.color = c;
        }

        /// <summary>Texto corto bajo el nombre de un pirata (lo que dice).</summary>
        public void Dialogo(Pirate p, string s, float seconds = 2.6f)
        {
            if (p == gm.Viewer) { Banner(s, seconds); return; }
            if (!slotByPirate.TryGetValue(p.Index, out int slot)) return;
            sayLabels[slot].text = s;
            sayT[slot] = seconds;
        }

        Text tutorTexto;
        Image tutorCaja;
        float tutorHasta;

        /// <summary>Consejo del tutor (nivel 1 de la aventura): caja fija arriba a la izquierda.</summary>
        public void Tutor(Pirate quien, string texto, float seconds)
        {
            if (tutorCaja == null)
            {
                tutorCaja = UIKit.Caja(root, new Color(0.05f, 0.04f, 0.08f, 0.9f), "Tutor");
                tutorCaja.raycastTarget = false;
                UIKit.Anclar(tutorCaja.rectTransform, 0.015f, 0.6f, 0.34f, 0.82f);
                tutorTexto = UIKit.Texto(tutorCaja.transform, "", 22, TextAnchor.UpperLeft, UIKit.Papel);
                tutorTexto.raycastTarget = false;
                UIKit.Anclar(tutorTexto.rectTransform, 0.05f, 0.06f, 0.95f, 0.94f);
            }
            tutorTexto.text = "<b><color=" + quien.Hex + ">" + quien.Name.ToUpper() + "</color></b>\n" + texto;
            tutorCaja.gameObject.SetActive(true);
            tutorHasta = Time.time + seconds;
            StopCoroutine("OcultarTutor");
            StartCoroutine("OcultarTutor");
        }

        System.Collections.IEnumerator OcultarTutor()
        {
            while (Time.time < tutorHasta) yield return null;
            if (tutorCaja != null) tutorCaja.gameObject.SetActive(false);
        }

        public void Anuncio(Pirate p, string anuncio) => Dialogo(p, "«" + anuncio + "»");

        /// <summary>Entrenamiento: señala el tic del capitán.</summary>
        public void Pista(Pirate p, string tic) => Dialogo(p, "<color=#9fe6c8>(" + tic + ")</color>", 2.2f);

        public void ShowAccusePrompt(Pirate player, int count, int rank, bool lastCard, Action<bool> onDecide)
        {
            accuseCb = onDecide;
            accuseText.text = "<size=18>" + player.Name.ToUpper() + (lastCard ? " · ÚLTIMA CARTA" : "") + "</size>\n«" + Rules.Announce(count, rank).ToUpper() + "»";
            accuseTimer.fillAmount = 1f;
            accusePanel.SetActive(true);
            accusePanel.transform.SetAsLastSibling();
        }

        public void UpdateAccuseTimer(float frac) => accuseTimer.fillAmount = Mathf.Clamp01(frac);

        public void HideAccusePrompt()
        {
            accuseCb = null;
            accusePanel.SetActive(false);
        }

        public void ShowPaseDispositivo(Pirate p, Action onReady)
        {
            paseCb = onReady;
            paseText.text = "PASA EL EQUIPO A\n<color=" + p.Hex + ">" + p.Name.ToUpper() + "</color>";
            pasePanel.SetActive(true);
            pasePanel.transform.SetAsLastSibling();
        }

        // ───────────────────────── Ventanas ─────────────────────────

        public void CloseModal() => modal.SetActive(false);

        public void ShowModal(string title, string body, List<ModalButton> buttons, int cols = 1, float cellW = 0)
        {
            modal.SetActive(true);
            modal.transform.SetAsLastSibling();
            popModal = 0f;
            mTitle.text = title;
            mTitle.gameObject.SetActive(!string.IsNullOrEmpty(title));
            mBody.text = body;
            mBody.gameObject.SetActive(!string.IsNullOrEmpty(body));

            for (int i = mGridRT.childCount - 1; i >= 0; i--)
            {
                var ch = mGridRT.GetChild(i).gameObject;
                ch.SetActive(false);
                Destroy(ch);
            }
            cols = Mathf.Max(1, cols);
            if (cellW <= 0) cellW = cols == 1 ? 460f : (820f - (cols - 1) * 14f) / cols;
            mGrid.constraintCount = cols;
            mGrid.cellSize = new Vector2(cellW, 66);
            foreach (var b in buttons)
            {
                var act = b.Action;
                SpawnButton(mGridRT, b.Label, b.Color, () =>
                {
                    CloseModal();
                    gm.Audio.Click();
                    act?.Invoke();
                });
            }
        }

        // ───────────────────────── Menú / Salir ─────────────────────────

        public void AbrirMenu()
        {
            gm.Audio.Click();
            if (pjPanel != null && pjPanel.activeSelf)
            {
                pjPanel.SetActive(false);
                ShowMainMenu();
                return;
            }
            if (EnPartida)
            {
                MostrarPausa();
                return;
            }
            ShowModal("¿SALIR?", "", new List<ModalButton>
            {
                new ModalButton("SALIR DEL JUEGO", Salir, Danger),
                new ModalButton("MENÚ PRINCIPAL", ShowMainMenu, Accent),
            });
        }

        void MostrarPausa()
        {
            if (MenuPausa.Abierto) return;
            pausa = true;
            Time.timeScale = 0f; // la partida se congela
            ShowModal("PAUSA", "", new List<ModalButton>
            {
                new ModalButton("CONTINUAR", CerrarPausa, Gold),
                new ModalButton("CONTROL MAESTRO", () => MenuPausa.Maestro(MostrarPausa, MaestroEnMesa), Perfil.Maestro ? UIKit.Verde : UIKit.Madera),
                new ModalButton("AJUSTES DE SONIDO", () => MenuPausa.AjustesSonido(MostrarPausa), UIKit.Madera),
                new ModalButton("MENÚ PRINCIPAL", () => { CerrarPausa(); gm.IrAlMenu(); }, Accent),
                new ModalButton("SALIR DEL JUEGO", Salir, Danger),
            });
        }

        /// <summary>Al activar el control maestro en plena partida: tus vidas (credibilidad) suben ya mismo.</summary>
        void MaestroEnMesa(bool activo)
        {
            if (gm == null || gm.Pirates == null || gm.Pirates.Count == 0) return;
            var yo = gm.Pirates[0];
            if (yo.Eliminated) return;
            yo.Credibility = activo ? yo.Credibility + Perfil.VidasMaestro : Mathf.Max(1, yo.Credibility - Perfil.VidasMaestro);
            RefreshHud();
        }

        void CerrarPausa()
        {
            pausa = false;
            Time.timeScale = 1f;
            if (modal.activeSelf && mTitle.text == "PAUSA") CloseModal();
        }

        public static void Salir()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ───────────────────────── Menús ─────────────────────────

        public void ShowMainMenu()
        {
            hud.SetActive(false);
            if (modal.activeSelf) CloseModal();
            HubUI.Abrir(gm);
        }

        /// <summary>Menú antiguo (solo cartas). Se conserva por si hace falta volver a él.</summary>
        public void ShowMainMenuClasico()
        {
            hud.SetActive(false);
            var pj = Progreso.Elegido;
            ShowModal("LA ÚLTIMA MENTIRA", "<size=20>Personaje: <color=#ffc75a>" + pj.Nombre.ToUpper() + "</color></size>", new List<ModalButton>
            {
                new ModalButton("HISTORIA", () => { var p = GameManager.NuevaHistoria(Progreso.Elegido); ShowCapitulo(p, () => gm.Comenzar(p)); }, Gold),
                new ModalButton("ARCADE", () => { var p = GameManager.NuevoArcade(Progreso.Elegido); ShowRivalArcade(p, () => gm.Comenzar(p)); }, Gold),
                new ModalButton("ENTRENAMIENTO", ShowEntrenamiento, Accent),
                new ModalButton("MULTIJUGADOR", ShowMultijugador, Accent),
                new ModalButton("PERSONAJES", () => ShowPersonajes(false, null), Accent),
                new ModalButton("REGLAS", () => ShowModal("REGLAS", "<size=20>" + Rules.RulesText + "</size>",
                    new List<ModalButton> { new ModalButton("VOLVER", ShowMainMenu, Grey) }), Grey),
            });
        }

        static string Ficha(CapitanDef c)
        {
            string com = c.Comodin.HasValue ? Rules.AbilityNames[(int)c.Comodin.Value].ToUpper() + ": " + Rules.AbilityDesc[(int)c.Comodin.Value] : "SIN COMODÍN";
            return "<color=#" + ColorUtility.ToHtmlStringRGB(c.Color) + ">" + c.Nombre.ToUpper() + "</color>\n<size=18>" + com + "\n" + c.Estilo + "</size>";
        }

        /// <summary>Selección de personaje con retratos. En entrenamiento se puede usar cualquiera.</summary>
        public void ShowPersonajes(bool entrenamiento, Action<CapitanDef> onPick)
        {
            var todos = Capitanes.Todos().ToList();
            var actual = Progreso.Elegido;
            pjPanel.SetActive(true);
            pjPanel.transform.SetAsLastSibling();
            pjTitulo.text = entrenamiento ? "¿CON QUIÉN PRACTICAS?" : "PERSONAJES";

            for (int i = 0; i < pjCartas.Length; i++)
            {
                bool hay = i < todos.Count;
                pjCartas[i].gameObject.SetActive(hay);
                if (!hay) continue;
                var c = todos[i];
                bool libre = entrenamiento || Progreso.Desbloqueado(c);
                bool elegido = !entrenamiento && c == actual;
                bool tieneRetrato = i < retratos.Length && retratos[i] != null;
                pjImagenes[i].sprite = tieneRetrato ? retratos[i] : null;
                // bloqueado = silueta oscura
                pjImagenes[i].color = !tieneRetrato ? new Color(0.12f, 0.1f, 0.09f) : libre ? Color.white : new Color(0.07f, 0.07f, 0.08f);
                pjMarcos[i].color = elegido ? new Color(1f, 0.78f, 0.35f) : new Color(0.25f, 0.18f, 0.1f);
                string com = c.Comodin.HasValue ? Rules.AbilityNames[(int)c.Comodin.Value].ToUpper() : "SIN COMODÍN";
                pjNombres[i].lineSpacing = 1.6f;
                pjNombres[i].text = libre
                    ? "<color=#" + ColorUtility.ToHtmlStringRGB(c.Color) + ">" + c.Nombre.ToUpper() + "</color>\n<size=20>" + com + "</size>"
                    : "???\n<size=20>BLOQUEADO</size>";

                pjCartas[i].onClick.RemoveAllListeners();
                pjCartas[i].onClick.AddListener(() =>
                {
                    gm.Audio.Click();
                    if (!libre)
                    {
                        pjDetalle.text = "<color=#ffc75a>Gánale en Arcade o Historia para desbloquearlo.</color>";
                        return;
                    }
                    if (entrenamiento)
                    {
                        pjPanel.SetActive(false);
                        onPick?.Invoke(c);
                        return;
                    }
                    Progreso.Elegido = c;
                    ShowPersonajes(false, null);
                });
            }

            pjDetalle.lineSpacing = 1.6f;
            var det = entrenamiento ? null : actual;
            pjDetalle.text = det == null ? "" :
                (det.Comodin.HasValue ? Rules.AbilityNames[(int)det.Comodin.Value].ToUpper() + ": " + Rules.AbilityDesc[(int)det.Comodin.Value] + "\n" : "") +
                "<size=18>" + det.Estilo + "</size>";

            pjVolver.onClick.RemoveAllListeners();
            pjVolver.onClick.AddListener(() =>
            {
                gm.Audio.Click();
                pjPanel.SetActive(false);
                ShowMainMenu();
            });
        }

        void ShowEntrenamiento()
        {
            ShowModal("ENTRENAMIENTO", "<size=20>Sin premios. Los tics se señalan.</size>", new List<ModalButton>
            {
                new ModalButton("1 RIVAL", () => ElegirEntreno(1), Accent),
                new ModalButton("2 RIVALES", () => ElegirEntreno(2), Accent),
                new ModalButton("3 RIVALES", () => ElegirEntreno(3), Accent),
                new ModalButton("VOLVER", ShowMainMenu, Grey),
            });
        }

        void ElegirEntreno(int rivales)
        {
            ShowPersonajes(true, c => gm.Comenzar(GameManager.NuevoEntrenamiento(c, rivales)));
        }

        void ShowMultijugador()
        {
            ShowModal("MULTIJUGADOR", "<size=20>En este equipo, por turnos.</size>", new List<ModalButton>
            {
                new ModalButton("2 JUGADORES", () => gm.Comenzar(GameManager.NuevoMultijugador(2)), Accent),
                new ModalButton("3 JUGADORES", () => gm.Comenzar(GameManager.NuevoMultijugador(3)), Accent),
                new ModalButton("4 JUGADORES", () => gm.Comenzar(GameManager.NuevoMultijugador(4)), Accent),
                new ModalButton("VOLVER", ShowMainMenu, Grey),
            });
        }

        public void ShowCapitulo(Partida p, Action onStart)
        {
            string titulo = p.Final ? "CAPÍTULO FINAL" : "CAPÍTULO " + (p.Etapa + 1);
            string cuerpo = p.Final
                ? "Los capitanes que venciste se unen contra ti. El tesoro espera al último mentiroso."
                : p.Rivales[0].Capitulo;
            ShowModal(titulo, "<size=21>" + cuerpo + "</size>", new List<ModalButton>
            {
                new ModalButton("A LA MESA", onStart, Gold),
                new ModalButton("MENÚ", gm.IrAlMenu, Grey),
            }, 2);
        }

        public void ShowRivalArcade(Partida p, Action onStart)
        {
            var r = p.Rivales[0];
            ShowModal("RIVAL " + (p.Etapa + 1) + " / " + p.Escalera.Count, Ficha(r), new List<ModalButton>
            {
                new ModalButton("A LA MESA", onStart, Gold),
                new ModalButton("MENÚ", gm.IrAlMenu, Grey),
            }, 2);
        }

        public void ChooseRival(string title, List<Pirate> rivals, Action<Pirate> onPick)
        {
            if (rivals.Count == 1) { onPick(rivals[0]); return; }
            var list = rivals.Select(r => new ModalButton(r.Name.ToUpper(), () => onPick(r), Accent)).ToList();
            list.Add(new ModalButton("CANCELAR", null, Grey));
            ShowModal(title, "", list);
        }

        public void ShowRadar(Pirate target)
        {
            ShowModal("RADAR · " + target.Name.ToUpper(), string.Join("  ", target.Hand.Select(c => c.Rich)),
                new List<ModalButton> { new ModalButton("CERRAR", null, Accent) });
        }

        public void ChoosePileCard(List<Card> pile, Card give, Action<Card> onPick)
        {
            var list = pile.Select(c => new ModalButton(c.Rich, () => onPick(c), Grey)).ToList();
            list.Add(new ModalButton("CANCELAR", null, Accent));
            ShowModal("INTERCAMBIO", "<size=20>Das " + give.Rich + ". ¿Cuál tomas?</size>", list, 6, 128f);
        }

        // ───────────────────────── Fin de partida ─────────────────────────

        public void ShowVictoriaCampana(Partida p, List<CapitanDef> nuevos, bool haySiguiente, Action onNext, Action onMenu)
        {
            string body = "";
            foreach (var c in nuevos)
                body += "<size=20>DESBLOQUEADO</size>\n" + Ficha(c) + "\n";
            if (!haySiguiente)
                body += p.Modo == Modo.Arcade ? "\n<size=21>¡Venciste a todos los capitanes!</size>" : "\n<size=21>El tesoro es tuyo. Fin de la historia.</size>";
            var list = new List<ModalButton>();
            if (haySiguiente) list.Add(new ModalButton(p.Modo == Modo.Arcade ? "SIGUIENTE CAPITÁN" : "SIGUIENTE CAPÍTULO", onNext, Gold));
            list.Add(new ModalButton("MENÚ", onMenu, Grey));
            ShowModal(haySiguiente ? "¡VICTORIA!" : "¡LEYENDA!", body.TrimEnd('\n'), list, list.Count);
        }

        public void ShowDerrota(Partida p, Pirate rival, Action onRetry, Action onMenu)
        {
            string body = rival != null ? "<size=21>" + rival.Name + " te descubrió.</size>" : "";
            ShowModal("DERROTA", body, new List<ModalButton>
            {
                new ModalButton("REINTENTAR", onRetry, Gold),
                new ModalButton("MENÚ", onMenu, Grey),
            }, 2);
        }

        public void ShowFin(string title, Action onAgain, Action onMenu)
        {
            ShowModal(title, "", new List<ModalButton>
            {
                new ModalButton("OTRA VEZ", onAgain, Gold),
                new ModalButton("MENÚ", onMenu, Grey),
            }, 2);
        }
    }
}
