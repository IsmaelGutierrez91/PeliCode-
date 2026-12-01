using System;
using System.Collections.Generic;

namespace PeliCode.Data
{
    /// <summary>
    /// Estructura del perfil del jugador tal como se guarda/lee de Unity Cloud Save
    /// (Player Data). Se serializa a JSON automaticamente por el SDK.
    /// Clave en Cloud Save: "player_profile"
    /// </summary>
    [Serializable]
    public class PlayerProfileData
    {
        public string userName;
        public string email;

        public int currentStreak;
        public int highestStreak;
        public float rankedHighScore; // puntos: un acierto vale 1 y uno casi correcto 0.5

        // Ultimo dia (fecha local del jugador, formato "yyyy-MM-dd") en que el usuario inicio
        // sesion, usado para calcular la racha de dias. El nombre del campo se mantiene por los
        // perfiles ya guardados en Cloud Save, aunque ya no es la fecha UTC.
        public string lastLoginDateUtc;

        // Estadisticas por minijuego (5 categorias). Clave = MiniGameCategory.ToString()
        public Dictionary<string, MiniGameStat> minigameStats = new Dictionary<string, MiniGameStat>();

        public static PlayerProfileData CreateNew(string userName, string email)
        {
            var profile = new PlayerProfileData
            {
                userName = userName,
                email = email,
                currentStreak = 1,
                highestStreak = 1,
                rankedHighScore = 0,
                lastLoginDateUtc = DateTime.Now.Date.ToString(ProfileRules.DateFormat, System.Globalization.CultureInfo.InvariantCulture)
            };

            foreach (MiniGameCategory category in Enum.GetValues(typeof(MiniGameCategory)))
            {
                profile.minigameStats[category.ToString()] = new MiniGameStat();
            }

            return profile;
        }
    }

    /// <summary>
    /// Porcentaje de aciertos por dificultad para una categoria de minijuego, acumulado con
    /// todas las partidas de la semana: puntos / respondidas de esas partidas (un acierto vale 1 y
    /// una respuesta casi correcta 0.5). Ejemplo: una
    /// partida al 100 % y otra al 0 % (con las mismas preguntas) dan 50 %.
    /// Se resetea semanalmente (ver CloudSaveManager.ResetWeeklyStatsIfNeeded).
    /// </summary>
    [Serializable]
    public class MiniGameStat
    {
        public float easyPercentage;
        public float mediumPercentage;
        public float hardPercentage;

        // Lo que suma el porcentaje de la semana: partidas, aciertos, respuestas casi correctas
        // (medio punto) y preguntas respondidas. Tambien se ven en el Dashboard, junto al porcentaje.
        public int easyGames;
        public int easyCorrect;
        public int easyPartial;
        public int easyAnswered;
        public int mediumGames;
        public int mediumCorrect;
        public int mediumPartial;
        public int mediumAnswered;
        public int hardGames;
        public int hardCorrect;
        public int hardPartial;
        public int hardAnswered;

        // Semana ISO (yyyy-Www) de la ultima actualizacion, para saber cuando resetear.
        public string weekStamp = string.Empty;
    }

    public enum MiniGameCategory
    {
        VariablesTiposOperadores,
        Condicionales,
        SwitchEstados,
        ColeccionesArraysListas,
        BucleWhileDoWhile
    }

    public enum Difficulty
    {
        Facil,
        Medio,
        Dificil
    }

    /// <summary>Las flechas del selector de dificultad: Facil -> Medio -> Dificil -> Facil (en bucle).</summary>
    public static class DifficultyCycle
    {
        private const int Count = 3;

        public static Difficulty Next(Difficulty difficulty) => (Difficulty)(((int)difficulty + 1) % Count);

        public static Difficulty Previous(Difficulty difficulty) => (Difficulty)(((int)difficulty + Count - 1) % Count);
    }
}
