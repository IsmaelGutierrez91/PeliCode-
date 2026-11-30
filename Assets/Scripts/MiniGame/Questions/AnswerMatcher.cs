using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PeliCode.Data;

namespace PeliCode.MiniGame.Questions
{
    /// <summary>
    /// Compara la respuesta escrita en "completar codigo" con la esperada.
    ///  - Distingue mayusculas, como C#: "Int" o "WHILE" no son "int" ni "while".
    ///  - Ignora espacios al principio y al final, toma varios espacios seguidos como uno
    ///    ("else  if" es "else if") y no cuenta los espacios junto a simbolos
    ///    ("vidas-1" es "vidas - 1"; "elseif" sigue sin ser "else if").
    /// Evaluate ademas reconoce las respuestas casi correctas, que valen medio punto.
    /// </summary>
    public static class AnswerMatcher
    {
        private static readonly Regex Spaces = new Regex(@"\s+");
        private static readonly Regex SpaceNextToSymbol = new Regex(@" (?=[^\w])|(?<=[^\w]) ");

        public static bool Matches(string typed, string expected)
        {
            if (string.IsNullOrWhiteSpace(expected)) return false;
            return Normalize(typed) == Normalize(expected);
        }

        /// <summary>
        /// Correct: la esperada o una de alternativeAnswers.
        /// Partial: una de answerVariants, o una correcta escrita con otras mayusculas.
        /// </summary>
        public static AnswerResult Evaluate(string typed, QuestionData question)
        {
            if (string.IsNullOrWhiteSpace(typed) || question == null) return AnswerResult.Wrong;

            var correct = new List<string> { question.expectedAnswer };
            if (question.alternativeAnswers != null) correct.AddRange(question.alternativeAnswers);
            correct.RemoveAll(string.IsNullOrWhiteSpace);

            if (correct.Any(answer => Matches(typed, answer))) return AnswerResult.Correct;

            string lower = Normalize(typed).ToLowerInvariant();
            bool caseOnly = correct.Any(answer => Normalize(answer).ToLowerInvariant() == lower);
            bool variant = question.answerVariants != null &&
                           question.answerVariants.Any(answer => Matches(typed, answer));
            return caseOnly || variant ? AnswerResult.Partial : AnswerResult.Wrong;
        }

        private static string Normalize(string text)
        {
            string collapsed = Spaces.Replace((text ?? string.Empty).Trim(), " ");
            return SpaceNextToSymbol.Replace(collapsed, string.Empty);
        }
    }
}
