using PeliCode.Authentication;
using PeliCode.Data;
using PeliCode.Localization;
using PeliCode.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PeliCode.Menu
{
    /// <summary>
    /// Panel de Usuario/Perfil. Muestra el nombre (grande), el top ranked y la mejor racha,
    /// la racha actual como un numero dentro de una insignia (solo desde
    /// ProfileRules.StreakBadgeMinDays dias seguidos) y el porcentaje de acierto de las 5
    /// categorias: cada una con sus tres dificultades a la vez (Facil | Medio | Dificil),
    /// cada casilla del color de su dificultad.
    /// </summary>
    public class ProfilePanelUI : MonoBehaviour
    {
        [Header("Datos generales")]
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text rankedTopText;
        [SerializeField] private TMP_Text highestStreakText;

        [Header("Insignia de racha (se muestra con racha activa de 5 dias o mas)")]
        [SerializeField] private GameObject streakBadge;
        [SerializeField] private TMP_Text currentStreakText; // solo el numero

        [Header("Porcentajes: 5 categorias, cada una con Facil | Medio | Dificil")]
        [SerializeField] private TMP_Text[] categoryTitles = new TMP_Text[5];          // en orden de MiniGameCategory
        [SerializeField] private TMP_Text[] percentageTexts = new TMP_Text[15];        // categoria * 3 + dificultad
        [SerializeField] private Image[] percentageBackgrounds = new Image[15];        // el color de cada dificultad

        private PlayerProfileData _profile;

        private void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
        }

        public void Refresh()
        {
            _profile = AuthManager.Instance.CurrentProfile;
            if (_profile == null) return;

            playerNameText.text = _profile.userName;
            rankedTopText.text = Loc.Format("profile.rankedTop", _profile.rankedHighScore);
            highestStreakText.text = Loc.Format("profile.highestStreak", _profile.highestStreak);

            // El numero se ve con cualquier racha (menos 0); la imagen solo desde 5 dias.
            if (streakBadge != null)
            {
                streakBadge.SetActive(ProfileRules.ShowsStreakNumber(_profile.currentStreak));
                var image = streakBadge.GetComponentInChildren<Image>(true);
                if (image != null) image.enabled = ProfileRules.ShowsStreakBadge(_profile.currentStreak);
            }
            currentStreakText.text = _profile.currentStreak.ToString();
            currentStreakText.color = StreakNumberColor(ProfileRules.ShowsStreakBadge(_profile.currentStreak));

            ShowPercentages();
        }

        /// <summary>Posicion de una categoria y dificultad en percentageTexts y percentageBackgrounds.</summary>
        public static int CellIndex(MiniGameCategory category, Difficulty difficulty) => (int)category * 3 + (int)difficulty;

        /// <summary>Oscuro sobre la imagen clara de la racha; claro sobre el fondo cuando no hay imagen.</summary>
        public static Color StreakNumberColor(bool onBadgeImage) => onBadgeImage ? UITheme.TextOnAccent : UITheme.Text;

        /// <summary>Una casilla: el nombre de la dificultad y debajo el porcentaje grande, en negrita.</summary>
        public static string FormatCell(string difficultyName, float percentage) =>
            $"{difficultyName}\n<size=150%><b>{percentage:0}%</b></size>";

        public static float PercentageOf(MiniGameStat stat, Difficulty difficulty) => stat == null ? 0f : difficulty switch
        {
            Difficulty.Facil => stat.easyPercentage,
            Difficulty.Medio => stat.mediumPercentage,
            Difficulty.Dificil => stat.hardPercentage,
            _ => 0f
        };

        /// <summary>Las 5 categorias, cada una con sus 3 dificultades a la vez (ya no hay que elegir dificultad).</summary>
        private void ShowPercentages()
        {
            foreach (MiniGameCategory category in System.Enum.GetValues(typeof(MiniGameCategory)))
            {
                int c = (int)category;
                if (c < categoryTitles.Length && categoryTitles[c] != null)
                    categoryTitles[c].text = Loc.Get("category." + category);

                _profile.minigameStats.TryGetValue(category.ToString(), out var stat);
                foreach (Difficulty difficulty in System.Enum.GetValues(typeof(Difficulty)))
                {
                    int i = CellIndex(category, difficulty);
                    if (i < percentageBackgrounds.Length && percentageBackgrounds[i] != null)
                        percentageBackgrounds[i].color = UITheme.ForDifficulty(difficulty);
                    if (i >= percentageTexts.Length || percentageTexts[i] == null) continue;
                    percentageTexts[i].text = FormatCell(Loc.Get("difficulty." + difficulty), PercentageOf(stat, difficulty));
                    percentageTexts[i].color = UITheme.TextOnDifficulty;
                }
            }
        }
    }
}
