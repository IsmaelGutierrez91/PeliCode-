using System.Globalization;

namespace PeliCode.MiniGame
{
    /// <summary>
    /// Como resulto una respuesta. Partial es "casi": en completar el codigo, una respuesta con
    /// un error pequeno de escritura (otra mayuscula o una de las answerVariants de la pregunta).
    /// Vale medio punto.
    /// </summary>
    public enum AnswerResult
    {
        Wrong,
        Partial,
        Correct
    }

    public static class Points
    {
        public const float Full = 1f;
        public const float Half = 0.5f;

        public static float For(AnswerResult result) => result switch
        {
            AnswerResult.Correct => Full,
            AnswerResult.Partial => Half,
            _ => 0f
        };

        /// <summary>"7" o "7.5": sin decimales si no hacen falta, siempre con punto.</summary>
        public static string Format(float points) =>
            points.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
