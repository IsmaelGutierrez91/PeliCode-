using System.Text;
using PeliCode.Data;
using PeliCode.Localization;
using PeliCode.UI;
using UnityEngine;

namespace PeliCode.MiniGame
{
    /// <summary>
    /// Una pregunta respondida, para el resumen del final de la partida: la pregunta, lo que
    /// respondio el jugador, la respuesta correcta (si se equivoco o fue casi correcta) y la
    /// explicacion.
    /// </summary>
    public class QuestionReview
    {
        public QuestionData question;
        public AnswerResult result;
        public bool timedOut;
        public string playerAnswer;
        public string correctAnswer;

        /// <summary>El bloque de texto (con formato de TextMeshPro) de esta pregunta en el resumen.</summary>
        public string Format(int number, Language language)
        {
            bool code = question.type != QuestionType.SeleccionMultiple;
            var sb = new StringBuilder();
            sb.Append("<b>").Append(number).Append(". ").Append(CodeText.Plain(question.QuestionTextFor(language))).Append("</b>\n");

            string resultKey = timedOut ? "review.timeUp" : "review." + result;
            sb.Append(Colored(Loc.Get(resultKey), ResultColor())).Append('\n');

            sb.Append(Loc.Get("review.yourAnswer")).Append(' ');
            sb.Append(string.IsNullOrWhiteSpace(playerAnswer)
                ? Colored(Loc.Get("review.noAnswer"), UITheme.TextMuted)
                : Answer(playerAnswer, code, ResultColor()));
            sb.Append('\n');

            if (result != AnswerResult.Correct && !string.IsNullOrWhiteSpace(correctAnswer))
                sb.Append(Loc.Get("review.correctAnswer")).Append(' ').Append(Answer(correctAnswer, code, UITheme.Success)).Append('\n');

            string explanation = question.ExplanationFor(language);
            if (!string.IsNullOrWhiteSpace(explanation))
                sb.Append(Colored(CodeText.Plain(explanation), UITheme.TextMuted));
            return sb.ToString().TrimEnd('\n');
        }

        private Color ResultColor() => result switch
        {
            AnswerResult.Correct => UITheme.Success,
            AnswerResult.Partial => UITheme.Warning,
            _ => UITheme.Error
        };

        // El codigo de varias lineas (ordenar el codigo) empieza en su propia linea.
        private static string Answer(string text, bool code, Color color)
        {
            string body = code ? CodeText.Format(text) : CodeText.Plain(text);
            return (text.Contains("\n") ? "\n" : string.Empty) + Colored(body, color);
        }

        private static string Colored(string text, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
