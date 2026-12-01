using PeliCode.Core;
using PeliCode.Data;
using PeliCode.Localization;
using PeliCode.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PeliCode.Menu
{
    /// <summary>
    /// Panel principal de Minijuegos: el selector de dificultad "◄ DIFICULTAD ►" arriba y los
    /// 5 botones de categoria debajo. Las flechas recorren Facil -> Medio -> Dificil en bucle;
    /// el fondo del selector y los botones de categoria toman el color de la dificultad
    /// (UITheme.ForDifficulty). Al pulsar una categoria, se guarda la sesion y se carga la
    /// escena MiniGame.
    /// </summary>
    public class MinigamesPanelUI : MonoBehaviour
    {
        [Header("Botones de categoria (orden segun MiniGameCategory)")]
        [SerializeField] private Button[] categoryButtons = new Button[5];

        [Header("Selector de dificultad")]
        [SerializeField] private Button previousDifficultyButton;
        [SerializeField] private Button nextDifficultyButton;
        [SerializeField] private TMP_Text difficultyText;        // solo el nombre: "Fácil"
        [SerializeField] private Image difficultyBackground;     // toma el color de la dificultad

        private Difficulty _selectedDifficulty;

        public Difficulty SelectedDifficulty => _selectedDifficulty;

        private void Awake()
        {
            // Al volver de una partida se mantiene la dificultad con la que se jugo.
            _selectedDifficulty = MiniGameSessionData.Difficulty;

            for (int i = 0; i < categoryButtons.Length; i++)
            {
                var category = (MiniGameCategory)i;
                categoryButtons[i].onClick.AddListener(() => StartMiniGame(category));
            }

            previousDifficultyButton.onClick.AddListener(() => SelectDifficulty(DifficultyCycle.Previous(_selectedDifficulty)));
            nextDifficultyButton.onClick.AddListener(() => SelectDifficulty(DifficultyCycle.Next(_selectedDifficulty)));

            SelectDifficulty(_selectedDifficulty);
        }

        private void OnEnable() => Loc.LanguageChanged += ShowDifficulty;
        private void OnDisable() => Loc.LanguageChanged -= ShowDifficulty;

        public void SelectDifficulty(Difficulty difficulty)
        {
            _selectedDifficulty = difficulty;
            ShowDifficulty();
        }

        private void ShowDifficulty()
        {
            Color color = UITheme.ForDifficulty(_selectedDifficulty);
            if (difficultyText != null)
            {
                difficultyText.text = Loc.Get("difficulty." + _selectedDifficulty);
                difficultyText.color = UITheme.TextOnDifficulty;
            }
            if (difficultyBackground != null) difficultyBackground.color = color;

            foreach (var button in categoryButtons)
            {
                if (button == null) continue;
                UITheme.Paint(button, color);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = UITheme.TextOnDifficulty;
            }
        }

        private void StartMiniGame(MiniGameCategory category)
        {
            MiniGameSessionData.SetNormalSession(category, _selectedDifficulty);
            SceneLoader.LoadMiniGame();
        }
    }
}
