namespace PeliCode.MiniGame
{
    /// <summary>
    /// Lleva la cuenta de aciertos/preguntas respondidas durante una partida.
    /// Un acierto vale 1 punto y una respuesta casi correcta (Partial) medio punto.
    /// Se reinstancia (o resetea) al empezar cada partida en MiniGameManager.
    /// </summary>
    public class ScoreManager
    {
        public int TotalAnswered { get; private set; }
        public int CorrectAnswers { get; private set; }
        public int PartialAnswers { get; private set; }

        /// <summary>Aciertos + medio punto por cada respuesta casi correcta.</summary>
        public float Points => CorrectAnswers + PartialAnswers * MiniGame.Points.Half;

        public void RegisterAnswer(bool wasCorrect) =>
            RegisterAnswer(wasCorrect ? AnswerResult.Correct : AnswerResult.Wrong);

        public void RegisterAnswer(AnswerResult result)
        {
            TotalAnswered++;
            if (result == AnswerResult.Correct) CorrectAnswers++;
            else if (result == AnswerResult.Partial) PartialAnswers++;
        }

        public float GetPercentage() =>
            TotalAnswered == 0 ? 0f : (Points / TotalAnswered) * 100f;

        public void Reset()
        {
            TotalAnswered = 0;
            CorrectAnswers = 0;
            PartialAnswers = 0;
        }
    }
}
