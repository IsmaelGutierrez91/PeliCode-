namespace PeliCode.MiniGame
{
    /// <summary>
    /// Reglas del modo ranked (cuarto documento):
    ///  - un acierto suma 1 punto; un error (o que se acabe el tiempo) termina la partida;
    ///  - una respuesta casi correcta suma medio punto, hasta 3 veces por partida (○○○ -> ●●●);
    ///    la cuarta cuenta como error y termina la partida.
    /// </summary>
    public static class RankedRules
    {
        public const int MaxHalfPoints = 3;
        public const char FreeMark = '○';
        public const char UsedMark = '●';

        /// <summary>
        /// Como cuenta una respuesta en ranked, segun cuantos medios puntos ya se usaron:
        /// un casi correcto con los tres usados pasa a ser un error.
        /// </summary>
        public static AnswerResult Apply(AnswerResult result, int halfPointsUsed) =>
            result == AnswerResult.Partial && halfPointsUsed >= MaxHalfPoints ? AnswerResult.Wrong : result;

        public static bool EndsTheGame(AnswerResult counted) => counted == AnswerResult.Wrong;

        /// <summary>"●○○": los medios puntos usados y los que quedan.</summary>
        public static string Marks(int halfPointsUsed)
        {
            int used = System.Math.Max(0, System.Math.Min(MaxHalfPoints, halfPointsUsed));
            return new string(UsedMark, used) + new string(FreeMark, MaxHalfPoints - used);
        }
    }
}
