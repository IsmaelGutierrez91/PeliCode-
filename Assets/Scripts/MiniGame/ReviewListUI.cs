using System.Collections.Generic;
using PeliCode.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PeliCode.MiniGame
{
    /// <summary>
    /// Lista deslizable del panel de resultados: un bloque de texto por pregunta respondida
    /// (QuestionReview.Format). Copia entryTemplate, un TMP_Text inactivo dentro de content.
    /// </summary>
    public class ReviewListUI : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text entryTemplate;
        [SerializeField] private ScrollRect scrollRect;

        private readonly List<GameObject> _entries = new List<GameObject>();

        public void Show(IReadOnlyList<QuestionReview> reviews, IReadOnlyList<int> numbers = null)
        {
            foreach (var entry in _entries)
                if (entry != null) Destroy(entry);
            _entries.Clear();
            if (entryTemplate != null) entryTemplate.gameObject.SetActive(false);
            if (reviews == null) return;

            for (int i = 0; i < reviews.Count; i++)
            {
                var text = Instantiate(entryTemplate, content);
                text.gameObject.SetActive(true);
                text.text = reviews[i].Format(numbers != null && i < numbers.Count ? numbers[i] : i + 1, Loc.Current);
                _entries.Add(text.gameObject);
            }

            Canvas.ForceUpdateCanvases();
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f; // desde la primera
        }
    }
}
