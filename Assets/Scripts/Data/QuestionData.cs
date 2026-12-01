using System;
using System.Collections.Generic;
using PeliCode.Localization;

namespace PeliCode.Data
{
    /// <summary>
    /// Tipos de minijuego soportados. Cada pregunta declara a cual pertenece
    /// para que el MiniGameManager instancie la vista correcta.
    /// </summary>
    public enum QuestionType
    {
        SeleccionMultiple,      // 4 botones de respuesta
        CompletarCodigo,        // input field, el usuario escribe la respuesta
        ArrastrarCodigo,        // arrastrar bloques para ordenar el codigo
        DetectarError           // seleccionar el bloque de codigo con el error
    }

    /// <summary>
    /// Modelo unico de pregunta. No todos los campos se usan en todos los
    /// QuestionType; ver comentarios por campo. Se guarda en Unity Cloud Save
    /// como "Custom Data" (no ligado a un jugador), indexado por categoria+dificultad.
    ///
    /// Idiomas: los campos base estan en espanol. Los terminados en "En" son la version
    /// en ingles y son opcionales: si faltan, el juego en ingles muestra el espanol.
    /// El codigo (codeTemplate, codeBlocks, codeSnippetsOptions, expectedAnswer) es el
    /// mismo en los dos idiomas.
    /// </summary>
    [Serializable]
    public class QuestionData
    {
        public string id;
        public MiniGameCategory category;
        public Difficulty difficulty;
        public QuestionType type;

        public string questionText;
        public string questionTextEn;

        // Opcional: por que la respuesta es esa. Se muestra cuando el jugador se equivoca.
        public string explanation;
        public string explanationEn;

        // --- SeleccionMultiple ---
        // En vez de guardar las 4 opciones fijas, se guarda 1 respuesta correcta y
        // un pool de 8 respuestas incorrectas (todas distintas entre si). En cada
        // partida, MultipleChoiceView arma los 4 botones tomando la correcta + 3
        // incorrectas al azar de ese pool, y baraja el orden de los 4 botones.
        // Esto evita que el jugador memorice la posicion o el set fijo de opciones.
        public string correctAnswer;
        public List<string> incorrectAnswerPool; // minimo 8 respuestas, sin repetidos
        public string correctAnswerEn;               // opcional; si esta, se usa con incorrectAnswerPoolEn
        public List<string> incorrectAnswerPoolEn;

        // --- CompletarCodigo ---
        public string codeTemplate;          // codigo con "____" donde el usuario escribe
        public string expectedAnswer;        // respuesta esperada; distingue mayusculas como C# (ver AnswerMatcher)
        public List<string> alternativeAnswers; // opcional: otras respuestas igual de correctas (punto completo)
        public List<string> answerVariants;     // opcional: respuestas casi correctas (medio punto), ej. un descuido de escritura

        // --- ArrastrarCodigo ---
        public List<string> codeBlocks;      // bloques desordenados a mostrar
        public List<int> correctOrder;       // orden correcto por indice de codeBlocks
        // Opcional: grupos de indices de codeBlocks que pueden ir en cualquier orden entre ellos,
        // ocupando las mismas casillas (ej. dos declaraciones independientes: A + B == B + A).
        // Las lineas con el mismo texto (como dos "}") ya se pueden intercambiar sin esto.
        public List<List<int>> interchangeableGroups;

        // --- DetectarError ---
        public List<string> codeSnippetsOptions; // varios bloques de codigo (botones)
        public int buggyIndex;                    // indice del bloque que contiene el error

        public string QuestionTextFor(Language language) =>
            language == Language.English && !string.IsNullOrWhiteSpace(questionTextEn) ? questionTextEn : questionText;

        public string ExplanationFor(Language language) =>
            language == Language.English && !string.IsNullOrWhiteSpace(explanationEn) ? explanationEn : explanation;

        /// <summary>
        /// Respuesta correcta y pool de incorrectas en el idioma pedido. Van juntas: si la
        /// version en ingles esta incompleta se usan las dos en espanol, para no mezclar.
        /// </summary>
        public (string correct, List<string> incorrect) ChoicesFor(Language language)
        {
            bool english = language == Language.English
                           && !string.IsNullOrWhiteSpace(correctAnswerEn)
                           && incorrectAnswerPoolEn != null && incorrectAnswerPoolEn.Count > 0;
            return english ? (correctAnswerEn, incorrectAnswerPoolEn) : (correctAnswer, incorrectAnswerPool);
        }
    }

    /// <summary>
    /// Wrapper para deserializar una coleccion de preguntas desde Cloud Save.
    /// </summary>
    [Serializable]
    public class QuestionSet
    {
        public List<QuestionData> questions = new List<QuestionData>();
    }
}
