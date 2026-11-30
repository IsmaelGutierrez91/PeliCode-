using PeliCode.Localization;
using PeliCode.MiniGame;
using PeliCode.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PeliCode.Menu
{
    /// <summary>
    /// Ventana con las reglas del modo ranked (boton "i" del panel Ranked). Se arma por codigo
    /// encima de todo el canvas, como ChangePasswordPopup: <see cref="Show"/> y listo. Se cierra
    /// con su boton.
    /// </summary>
    public class RankedRulesPopup : MonoBehaviour
    {
        /// <summary>El texto de las reglas, con los segundos por pregunta del cronometro.</summary>
        public static string RulesText(int secondsPerQuestion) =>
            Loc.Format("ranked.rules", secondsPerQuestion, RankedRules.MaxHalfPoints,
                RankedRules.Marks(0), RankedRules.Marks(RankedRules.MaxHalfPoints));

        public static RankedRulesPopup Show(Transform anchor, int secondsPerQuestion)
        {
            var canvas = anchor.GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.rootCanvas.transform : anchor;
            var root = new GameObject("ReglasRanked", typeof(RectTransform), typeof(Image), typeof(RankedRulesPopup));
            var popup = root.GetComponent<RankedRulesPopup>();
            popup.Build((RectTransform)root.transform, parent, secondsPerQuestion);
            return popup;
        }

        private void Build(RectTransform root, Transform parent, int secondsPerQuestion)
        {
            root.SetParent(parent, false);
            Stretch(root);
            root.SetAsLastSibling();
            root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f); // oscurece y bloquea lo de atras

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            var panelRect = (RectTransform)panel.transform;
            panelRect.SetParent(root, false);
            panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(1100f, 760f);
            panel.GetComponent<Image>().color = UITheme.Surface;

            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(56, 56, 44, 44);
            layout.spacing = 24f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = Label(panelRect, Loc.Get("ranked.rulesTitle"), 44f, FontStyles.Bold, 70f);
            title.alignment = TextAlignmentOptions.Center;
            var rules = Label(panelRect, RulesText(secondsPerQuestion), 30f, FontStyles.Normal, 480f);
            rules.alignment = TextAlignmentOptions.TopLeft;

            var button = new GameObject("Boton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            button.transform.SetParent(panelRect, false);
            button.GetComponent<LayoutElement>().preferredHeight = 90f;
            var close = button.GetComponent<Button>();
            close.targetGraphic = button.GetComponent<Image>();
            UITheme.Paint(close, UITheme.Accent);
            var label = Label(button.transform, Loc.Get("ranked.rulesOk"), 34f, FontStyles.Bold, 0f);
            Destroy(label.GetComponent<LayoutElement>());
            Stretch((RectTransform)label.transform);
            label.alignment = TextAlignmentOptions.Center;
            label.color = UITheme.TextOnAccent;
            close.onClick.AddListener(Close);
        }

        private void Close() => Destroy(gameObject);

        private static TMP_Text Label(Transform parent, string text, float size, FontStyles style, float height)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = UITheme.Text;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
