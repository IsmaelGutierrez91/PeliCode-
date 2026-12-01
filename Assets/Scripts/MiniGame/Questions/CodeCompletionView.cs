using System;
using PeliCode.Data;
using PeliCode.Localization;
using PeliCode.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PeliCode.MiniGame.Questions
{
    /// <summary>
    /// Vista de "Completar el codigo": muestra un TMP con el codeTemplate
    /// (ej: "int a = ____;" o "Console.WriteLine(a); // salida: ____") y un
    /// input field donde el jugador escribe la respuesta. Una respuesta casi correcta (otra
    /// mayuscula o una de answerVariants, ver AnswerMatcher.Evaluate) vale medio punto.
    /// </summary>
    public class CodeCompletionView : MonoBehaviour, IQuestionView
    {
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private TMP_Text codeTemplateText;
        [SerializeField] private TMP_InputField answerInput;
        [SerializeField] private Button submitButton;

        public event Action<AnswerResult> OnAnswered;
        public GameObject GameObject => gameObject;

        private string _expectedAnswer;
        private string _template;
        private QuestionData _question;
        private string _typed = string.Empty;

        public string PlayerAnswer => _typed;
        public string CorrectAnswer => _expectedAnswer ?? string.Empty;

        public float MistakeDelaySeconds => IQuestionView.DefaultMistakeDelay;

        public void Setup(QuestionData question)
        {
            _question = question;
            _typed = string.Empty;
            questionText.text = CodeText.Plain(question.QuestionTextFor(Loc.Current));
            _template = question.codeTemplate;
            codeTemplateText.text = CodeText.Format(_template);
            _expectedAnswer = question.expectedAnswer?.Trim();

            answerInput.text = string.Empty;
            answerInput.textComponent.color = UITheme.Text; // sin el rojo o verde de la pregunta anterior
            answerInput.interactable = true;
            submitButton.interactable = true;

            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(SubmitAnswer);

            // Enter responde; el campo queda listo para escribir sin hacer clic.
            answerInput.onSubmit.RemoveAllListeners();
            answerInput.onSubmit.AddListener(_ =>
            {
                if (submitButton.interactable && !string.IsNullOrWhiteSpace(answerInput.text)) SubmitAnswer();
            });
            if (Application.isPlaying)
            {
                answerInput.Select();
                answerInput.ActivateInputField();
            }
        }

        private void SubmitAnswer()
        {
            if (!submitButton.interactable) return;
            answerInput.interactable = false;
            submitButton.interactable = false;

            _typed = answerInput.text.Trim();
            var result = AnswerMatcher.Evaluate(answerInput.text, _question);
            if (result == AnswerResult.Correct) answerInput.textComponent.color = UITheme.Success;
            else if (result == AnswerResult.Partial) answerInput.textComponent.color = UITheme.Warning;

            OnAnswered?.Invoke(result);
        }

        public void Clear()
        {
            // Tambien al acabarse el tiempo: que no parezca que todavia se puede responder.
            answerInput.interactable = false;
            submitButton.interactable = false;
            submitButton.onClick.RemoveAllListeners();
        }

        /// <summary>
        /// Lo que escribio el jugador queda en rojo (amarillo si era casi correcto) y la respuesta
        /// correcta aparece en verde, dentro del codigo. Tambien va al mensaje de abajo
        /// ("La respuesta era: int").
        /// </summary>
        public string RevealAnswer()
        {
            if (!string.IsNullOrWhiteSpace(answerInput.text) && answerInput.textComponent.color != UITheme.Warning)
                answerInput.textComponent.color = UITheme.Error;
            codeTemplateText.text = CodeText.FormatFilled(_template, _expectedAnswer, UITheme.Success);
            return _expectedAnswer;
        }
    }
}
