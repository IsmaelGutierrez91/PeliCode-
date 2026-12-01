using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using PeliCode.Audio;
using PeliCode.Authentication;
using PeliCode.CloudServices;
using PeliCode.Core;
using PeliCode.Data;
using PeliCode.Localization;
using PeliCode.MiniGame.Questions;
using PeliCode.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PeliCode.MiniGame
{
    /// <summary>
    /// Orquestador de la escena MiniGame. Lee PeliCode.Core.MiniGameSessionData
    /// para saber si es partida normal o ranked, arma el pool de preguntas,
    /// controla el flujo de pregunta -> respuesta -> siguiente, el cronometro
    /// y guarda resultados al finalizar.
    /// Barra de arriba: en normal "SALIR | TIEMPO | N° DE PREGUNTA"; en ranked "○○○ | TIEMPO |
    /// PUNTAJE", sin salir (ver RankedRules). Al final, un resumen deslizable con las preguntas.
    /// </summary>
    public class MiniGameManager : MonoBehaviour, ISceneReadiness
    {
        [Header("Cantidad de preguntas por dificultad (modo normal)")]
        [SerializeField] private int easyQuestionCount = 5;
        [SerializeField] private int mediumQuestionCount = 10;
        [SerializeField] private int hardQuestionCount = 15;

        [Header("Referencias")]
        [SerializeField] private TimerController timer;
        [SerializeField] private TMP_Text feedbackText;   // "Correcto!" / "Incorrecto"
        [SerializeField] private TMP_Text progressText;   // normal: "3 / 10"; ranked: el puntaje
        [SerializeField] private TMP_Text halfPointsText; // ranked: "●○○", los medios puntos usados
        [SerializeField] private GameObject resultsPanel;
        [SerializeField] private TMP_Text resultsHeaderText; // "Condicionales - Fácil" o "Ranked"
        [SerializeField] private TMP_Text resultsText;
        [SerializeField] private ReviewListUI reviewList;   // las preguntas de la partida, con su explicacion
        [SerializeField] private Button exitButton;   // barra superior: abandonar la partida (solo modo normal)
        [SerializeField] private Button retryButton;  // panel de resultados: jugar otra vez

        [Header("Vistas de pregunta (una activa a la vez)")]
        [SerializeField] private MultipleChoiceView multipleChoiceView;
        [SerializeField] private CodeCompletionView codeCompletionView;
        [SerializeField] private DragDropCodeView dragDropCodeView;
        [SerializeField] private FindErrorView findErrorView;

        private const float NextQuestionDelay = 0.6f;
        // Tras un error se muestra la respuesta correcta: cada vista dice cuanto tiempo necesita
        // (IQuestionView.MistakeDelaySeconds; ordenar codigo necesita mas que las demas).

        private readonly ScoreManager _scoreManager = new ScoreManager();
        private List<QuestionData> _pool = new List<QuestionData>();
        private int _poolIndex;
        private RankedQuestionPicker _rankedPicker;
        private QuestionData _currentQuestion;
        private IQuestionView _activeView;
        private bool _isRanked;
        private bool _finished;
        private bool _poolReady;
        private bool _abandoned;
        private int _halfPointsUsed;
        private readonly List<QuestionReview> _reviews = new List<QuestionReview>();
        private float _startedAt = -1f; // cuando se vio la primera pregunta, para la duracion del historial

        /// <summary>La pantalla de carga sigue hasta que las preguntas estan cargadas.</summary>
        public bool IsSceneReady => _poolReady;

        private void Awake()
        {
            if (exitButton != null) exitButton.onClick.AddListener(OnExitButtonPressed);
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryButtonPressed);
        }

        private async void Start()
        {
            resultsPanel.SetActive(false);
            HideAllViews();
            _isRanked = MiniGameSessionData.IsRanked;
            SetFeedback(Loc.Get("game.loading"), UITheme.TextMuted);
            progressText.text = string.Empty;

            timer.OnTimerExpired += OnTimerExpired;
            SetUpTopBar();

            _pool = _isRanked
                ? await BuildRankedPoolAsync()
                : await BuildNormalPoolAsync();
            if (_isRanked) _rankedPicker = new RankedQuestionPicker(_pool);
            if (this == null) return; // se salio de la escena mientras cargaba

            _scoreManager.Reset();
            _poolIndex = 0;
            _poolReady = true;

            // El cronometro arranca cuando ya se ve la pregunta, no detras de la pantalla de carga
            while (SceneTransition.IsTransitioning)
            {
                await System.Threading.Tasks.Task.Yield();
                if (this == null) return;
            }

            if (_pool.Count == 0)
            {
                ShowNoQuestions();
                return;
            }

            ShowNextQuestion();
        }

        /// <summary>Normal: salir a la izquierda. Ranked: los medios puntos en su lugar; no se puede salir.</summary>
        private void SetUpTopBar()
        {
            if (exitButton != null) exitButton.gameObject.SetActive(!_isRanked);
            if (halfPointsText != null)
            {
                halfPointsText.gameObject.SetActive(_isRanked);
                halfPointsText.text = RankedRules.Marks(0);
            }
        }

        private void OnDestroy()
        {
            timer.OnTimerExpired -= OnTimerExpired;
        }

        private async Task<List<QuestionData>> BuildNormalPoolAsync()
        {
            var questions = await QuestionsRepository.Instance.GetQuestionsAsync(
                MiniGameSessionData.Category, MiniGameSessionData.Difficulty);

            int count = MiniGameSessionData.Difficulty switch
            {
                Difficulty.Facil => easyQuestionCount,
                Difficulty.Medio => mediumQuestionCount,
                Difficulty.Dificil => hardQuestionCount,
                _ => easyQuestionCount
            };

            return Shuffle(Playable(questions)).Take(count).ToList();
        }

        private async Task<List<QuestionData>> BuildRankedPoolAsync()
        {
            // Ranked combina las 5 categorias y las 3 dificultades; RankedQuestionPicker
            // decide el orden (la dificultad sube con los aciertos).
            var all = await QuestionsRepository.Instance.GetAllQuestionsAsync();
            return Playable(all);
        }

        private static List<QuestionData> Playable(List<QuestionData> questions)
        {
            var playable = new List<QuestionData>();
            foreach (var q in questions)
            {
                if (QuestionChecks.IsPlayable(q, out string problem)) playable.Add(q);
                else Debug.LogWarning($"[MiniGameManager] Se descarta la pregunta '{q?.id}': {problem}.");
            }
            return playable;
        }

        private static List<QuestionData> Shuffle(List<QuestionData> source)
        {
            return source.OrderBy(_ => Random.value).ToList();
        }

        private void ShowNextQuestion()
        {
            if (_finished) return;

            // Ranked sin fin: el picker vuelve a barajar cada dificultad cuando se le acaba
            if (!_isRanked && _poolIndex >= _pool.Count)
            {
                EndNormalGame();
                return;
            }

            SetFeedback(string.Empty, UITheme.Text);
            progressText.text = _isRanked
                ? Points.Format(_scoreManager.Points)
                : $"{_poolIndex + 1} / {_pool.Count}";

            QuestionData question = _isRanked
                ? _rankedPicker.Next(_scoreManager.CorrectAnswers + _scoreManager.PartialAnswers)
                : _pool[_poolIndex];
            _currentQuestion = question;
            _activeView = GetViewFor(question.type);

            HideAllViews();
            _activeView.GameObject.SetActive(true);
            _activeView.Setup(question);
            _activeView.OnAnswered += OnQuestionAnswered;

            if (_startedAt < 0f) _startedAt = Time.realtimeSinceStartup;
            timer.ResetTimer();
        }

        private IQuestionView GetViewFor(QuestionType type) => type switch
        {
            QuestionType.SeleccionMultiple => multipleChoiceView,
            QuestionType.CompletarCodigo => codeCompletionView,
            QuestionType.ArrastrarCodigo => dragDropCodeView,
            QuestionType.DetectarError => findErrorView,
            _ => multipleChoiceView
        };

        private void HideAllViews()
        {
            multipleChoiceView.GameObject.SetActive(false);
            codeCompletionView.GameObject.SetActive(false);
            dragDropCodeView.GameObject.SetActive(false);
            findErrorView.GameObject.SetActive(false);
        }

        private void OnTimerExpired()
        {
            // Sin respuesta a tiempo = error, en ambos modos.
            HandleAnswer(AnswerResult.Wrong, timedOut: true);
        }

        private void OnQuestionAnswered(AnswerResult result)
        {
            timer.StopTimer();
            HandleAnswer(result);
        }

        private void HandleAnswer(AnswerResult answered, bool timedOut = false)
        {
            if (_finished || _activeView == null) return;

            var view = _activeView;
            var question = _currentQuestion;
            view.OnAnswered -= OnQuestionAnswered;
            view.Clear();
            _activeView = null;

            // En ranked, un casi correcto con los tres medios puntos ya usados cuenta como error.
            var result = _isRanked ? RankedRules.Apply(answered, _halfPointsUsed) : answered;
            if (_isRanked && result == AnswerResult.Partial) _halfPointsUsed++;
            _scoreManager.RegisterAnswer(result);

            string revealed = result == AnswerResult.Correct ? null : view.RevealAnswer();
            _reviews.Add(new QuestionReview
            {
                question = question,
                result = result,
                timedOut = timedOut,
                playerAnswer = view.PlayerAnswer,
                correctAnswer = view.CorrectAnswer
            });

            string explanation = question.ExplanationFor(Loc.Current);
            switch (result)
            {
                case AnswerResult.Correct:
                    SetFeedback(Loc.Get("game.correct"), UITheme.Success);
                    break;
                case AnswerResult.Partial:
                    SetFeedback(PartialFeedback(revealed, explanation), UITheme.Warning);
                    break;
                default:
                    SetFeedback(MistakeFeedback(timedOut, revealed, explanation), UITheme.Error);
                    break;
            }
            var audio = AudioManager.Instance;
            if (audio != null)
            {
                if (result == AnswerResult.Wrong) audio.PlayWrong();
                else audio.PlayCorrect();
            }

            if (_isRanked)
            {
                if (halfPointsText != null) halfPointsText.text = RankedRules.Marks(_halfPointsUsed);
                progressText.text = Points.Format(_scoreManager.Points);
            }

            _poolIndex++;

            if (_isRanked && RankedRules.EndsTheGame(result))
            {
                // En ranked, un fallo termina la partida (despues de ver la respuesta correcta).
                Invoke(nameof(EndRankedGame), view.MistakeDelaySeconds);
            }
            else
            {
                // En modo normal, un fallo solo pasa a la siguiente pregunta.
                Invoke(nameof(ShowNextQuestion), result == AnswerResult.Correct ? NextQuestionDelay : view.MistakeDelaySeconds);
            }
        }

        /// <summary>"¡Casi! Medio punto. La respuesta exacta era: Debug.Log" y la explicacion.</summary>
        public static string PartialFeedback(string revealedAnswer, string explanation)
        {
            string text = Loc.Get("game.partial");
            if (!string.IsNullOrWhiteSpace(revealedAnswer))
                text += " " + Loc.Format("game.exactAnswerWas", CodeText.Plain(revealedAnswer));
            if (!string.IsNullOrWhiteSpace(explanation))
                text += "\n" + CodeText.Plain(explanation);
            return text;
        }

        /// <summary>"Incorrecto. La respuesta era: int" y, si la pregunta la trae, la explicacion.</summary>
        public static string MistakeFeedback(bool timedOut, string revealedAnswer, string explanation)
        {
            string text = Loc.Get(timedOut ? "game.timeUp" : "game.incorrect");
            if (!string.IsNullOrWhiteSpace(revealedAnswer))
                text += ". " + Loc.Format("game.answerWas", CodeText.Plain(revealedAnswer));
            if (!string.IsNullOrWhiteSpace(explanation))
                text += "\n" + CodeText.Plain(explanation);
            return text;
        }

        private void ShowNoQuestions()
        {
            _finished = true;
            timer.StopTimer();
            SetFeedback(string.Empty, UITheme.Text);
            if (exitButton != null) exitButton.gameObject.SetActive(false);
            resultsPanel.SetActive(true);
            // No se guarda nada: una partida sin preguntas no cambia las estadisticas.
            resultsText.text = QuestionsRepository.Instance.LastLoadFailed
                ? Loc.Get("game.loadFailed")
                : Loc.Get("game.noQuestions");
        }

        private async void EndNormalGame()
        {
            if (!BeginEnd()) return;

            ShowResultsHeader(Loc.Format("game.normalHeader",
                Loc.Get("category." + MiniGameSessionData.Category),
                Loc.Get("difficulty." + MiniGameSessionData.Difficulty)));
            resultsText.text = Loc.Format("game.result",
                Points.Format(_scoreManager.Points), _scoreManager.TotalAnswered, _scoreManager.GetPercentage());
            if (reviewList != null) reviewList.Show(_reviews); // todas las preguntas de la tanda

            var profile = AuthManager.Instance.CurrentProfile;
            if (profile == null) return; // escena abierta sin iniciar sesion (solo en el editor)

            CloudSaveManager.Instance.RegisterNormalGameResult(
                profile,
                MiniGameSessionData.Category,
                MiniGameSessionData.Difficulty,
                _scoreManager.CorrectAnswers,
                _scoreManager.TotalAnswered,
                _scoreManager.PartialAnswers);

            var record = BuildRecord(completed: true);
            await SaveAsync(async () =>
            {
                await CloudSaveManager.Instance.SaveProfileAsync(profile);
                await CloudSaveManager.Instance.AppendGameRecordAsync(record);
            });
        }

        private async void EndRankedGame()
        {
            if (!BeginEnd()) return;

            float finalScore = _scoreManager.Points;
            ShowResultsHeader(Loc.Get("game.rankedHeader"));
            resultsText.text = Loc.Format("game.rankedResult", Points.Format(finalScore));
            // En ranked solo la ultima pregunta: la que termino la partida
            if (reviewList != null && _reviews.Count > 0)
                reviewList.Show(new[] { _reviews[_reviews.Count - 1] }, new[] { _reviews.Count });

            var profile = AuthManager.Instance.CurrentProfile;
            if (profile == null) return;

            if (finalScore > profile.rankedHighScore)
            {
                profile.rankedHighScore = finalScore;
                resultsText.text += "\n\n" + Loc.Get("game.newRecord");
            }

            var record = BuildRecord(completed: true);
            await SaveAsync(async () =>
            {
                await CloudSaveManager.Instance.SaveProfileAsync(profile);
                await LeaderboardManager.Instance.SubmitScoreAsync(finalScore);
                await CloudSaveManager.Instance.AppendGameRecordAsync(record);
            });
        }

        private void ShowResultsHeader(string text)
        {
            if (resultsHeaderText != null) resultsHeaderText.text = text;
            else resultsText.text = text + "\n\n"; // escena sin el titulo aparte
        }

        private bool BeginEnd()
        {
            if (_finished) return false;
            _finished = true;
            CancelInvoke();
            HideAllViews();
            timer.StopTimer();
            if (exitButton != null) exitButton.gameObject.SetActive(false);
            resultsPanel.SetActive(true);
            return true;
        }

        /// <summary>Guarda y, si falla, lo dice en el panel de resultados en vez de perderlo en silencio.</summary>
        private async Task SaveAsync(Func<Task> save)
        {
            try
            {
                await save();
            }
            catch (Exception e)
            {
                Debug.LogError($"[MiniGameManager] No se pudo guardar el resultado: {e}");
                if (resultsText != null)
                    resultsText.text += "\n\n" + Loc.Get("game.saveFailed");
            }
        }

        private void SetFeedback(string text, Color color)
        {
            feedbackText.text = text;
            feedbackText.color = color;
        }

        /// <summary>
        /// Volver al menu. A mitad de partida es abandonar: no cambia los porcentajes ni el ranking,
        /// pero si ya respondio alguna pregunta la partida queda en el historial como no terminada.
        /// </summary>
        public void OnExitButtonPressed()
        {
            if (!_finished && !_abandoned && _scoreManager.TotalAnswered > 0 && AuthManager.Instance.CurrentProfile != null)
            {
                _abandoned = true;
                _ = RecordAbandonedAsync(BuildRecord(completed: false));
            }
            SceneLoader.LoadMenu();
        }

        // CloudSaveManager sigue vivo despues de cambiar de escena: el guardado termina en el menu.
        private static async Task RecordAbandonedAsync(GameRecord record)
        {
            try
            {
                await CloudSaveManager.Instance.AppendGameRecordAsync(record);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MiniGameManager] No se pudo guardar la partida abandonada en el historial: {e.Message}");
            }
        }

        /// <summary>La partida tal como va, para el historial de Cloud Save.</summary>
        private GameRecord BuildRecord(bool completed)
        {
            float seconds = _startedAt < 0f ? 0f : Time.realtimeSinceStartup - _startedAt;
            return _isRanked
                ? GameRecord.Ranked(_scoreManager.CorrectAnswers, _scoreManager.TotalAnswered, seconds,
                    completed, CloudSaveManager.PlayerNow, _scoreManager.PartialAnswers)
                : GameRecord.Normal(MiniGameSessionData.Category, MiniGameSessionData.Difficulty,
                    _scoreManager.CorrectAnswers, _scoreManager.TotalAnswered, _pool.Count, seconds,
                    completed, CloudSaveManager.PlayerNow, _scoreManager.PartialAnswers);
        }

        /// <summary>Otra partida igual (misma categoria y dificultad, o ranked).</summary>
        public void OnRetryButtonPressed()
        {
            SceneLoader.LoadMiniGame();
        }
    }
}
