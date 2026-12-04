using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Botón táctil/en pantalla para invocar a los aliados. Se crea solo en
    /// runtime debajo del Canvas del HUD, así no hay que editar la escena.
    /// </summary>
    public class AllyHudButton : MonoBehaviour {
        static readonly Color ActivePanel = new Color(0.05f, 0.06f, 0.09f, 0.88f);
        static readonly Color DisabledPanel = new Color(0.05f, 0.06f, 0.09f, 0.55f);
        static readonly Color AccentColor = new Color(0.93f, 0.16f, 0.2f, 1f);

        AllySquadron squadron;
        Button button;
        Image panel;
        Image icon;
        TextMeshProUGUI label;
        bool built;

        void Start() {
            squadron = AllySquadron.Instance;
            if (squadron == null) squadron = FindObjectOfType<AllySquadron>();
            Build();
        }

        void Build() {
            Canvas canvas = FindHudCanvas();
            if (canvas == null) return;

            if (canvas.GetComponent<GraphicRaycaster>() == null && canvas.renderMode != RenderMode.WorldSpace) {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            GameObject root = new GameObject("AllySummonButton",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            root.layer = LayerMask.NameToLayer("UI");
            root.transform.SetParent(canvas.transform, false);

            RectTransform rect = (RectTransform)root.transform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-28f, 28f);
            rect.sizeDelta = new Vector2(260f, 88f);

            panel = root.GetComponent<Image>();
            panel.sprite = WhiteSprite();
            panel.color = ActivePanel;
            panel.raycastTarget = true;

            button = root.GetComponent<Button>();
            button.targetGraphic = panel;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.82f, 0.85f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(OnClick);

            // Franja roja superior.
            CreateImage("Accent", root.transform, WhiteSprite(), AccentColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 5f), Vector2.zero);

            // Icono del dron UNIFRANZ.
            Sprite iconSprite = Resources.Load<Sprite>("Allies/ally_drone_a");
            icon = CreateImage("Icon", root.transform, iconSprite, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(13f, 0f), new Vector2(68f, 68f), Vector2.zero);
            if (icon != null) icon.preserveAspect = true;

            // Texto de cargas.
            GameObject textObject = new GameObject("Label",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.layer = LayerMask.NameToLayer("UI");
            textObject.transform.SetParent(root.transform, false);

            RectTransform textRect = (RectTransform)textObject.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(90f, 8f);
            textRect.offsetMax = new Vector2(-10f, -8f);

            label = textObject.GetComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 20f;
            label.fontStyle = FontStyles.Bold;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.text = "ALIADOS  [Q]";

            built = true;
        }

        void Update() {
            if (!built) return;

            bool canSummon = squadron != null && squadron.CanSummon;
            int charges = squadron != null ? squadron.Charges : 0;

            button.interactable = canSummon;
            panel.color = canSummon ? ActivePanel : DisabledPanel;

            if (icon != null) {
                icon.color = canSummon ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }

            if (label != null) {
                label.color = canSummon ? Color.white : new Color(1f, 1f, 1f, 0.5f);
                label.text = canSummon
                    ? "ALIADOS x" + squadron.NextSquadSize + " [Q]\nCARGAS: " + charges
                    : "SIN ALIADOS";
            }
        }

        void OnClick() {
            if (squadron == null) return;
            SoundManager.PlayClick();
            squadron.TrySummon();
        }

        static Canvas FindHudCanvas() {
            Canvas[] canvases = FindObjectsOfType<Canvas>();
            Canvas fallback = null;

            for (int i = 0; i < canvases.Length; i++) {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.isActiveAndEnabled) continue;
                if (canvas.renderMode == RenderMode.WorldSpace) continue;

                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) return canvas;
                if (fallback == null) fallback = canvas;
            }

            return fallback;
        }

        static Image CreateImage(string name, Transform parent, Sprite sprite, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 sizeDelta, Vector2 offset) {

            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.offsetMin += offset;
            rect.offsetMax += offset;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Sprite whiteSprite;

        static Sprite WhiteSprite() {
            if (whiteSprite == null) {
                whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f), 1f);
            }
            return whiteSprite;
        }
    }
}
