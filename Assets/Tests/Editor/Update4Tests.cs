using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PeliCode.CloudServices;
using PeliCode.Data;
using PeliCode.Localization;
using PeliCode.Menu;
using PeliCode.MiniGame;
using PeliCode.MiniGame.Questions;
using PeliCode.UI;
using UnityEngine;

namespace PeliCode.Tests
{
    /// <summary>Ajustes del cuarto documento de Ismael: medio punto, ordenes, ranked, menu y banco.</summary>
    public class Update4Tests
    {
        private static QuestionData Complete(string expected, List<string> alternatives = null, List<string> variants = null) =>
            new QuestionData
            {
                type = QuestionType.CompletarCodigo,
                expectedAnswer = expected,
                alternativeAnswers = alternatives,
                answerVariants = variants
            };

        // ---------------------------------------------------------------- completar el codigo

        [TestCase("Debug.Log", AnswerResult.Correct)]
        [TestCase("  Debug.Log ", AnswerResult.Correct)]
        [TestCase("debug.log", AnswerResult.Partial)]   // solo cambian las mayusculas: medio punto
        [TestCase("DEBUG.LOG", AnswerResult.Partial)]
        [TestCase("Debug.Print", AnswerResult.Wrong)]
        [TestCase("", AnswerResult.Wrong)]
        public void CapitalizationMistakesAreWorthHalf(string typed, AnswerResult expected)
        {
            Assert.AreEqual(expected, AnswerMatcher.Evaluate(typed, Complete("Debug.Log")));
        }

        [Test]
        public void AlternativesAreCorrectAndVariantsHalf()
        {
            var q = Complete("i++", new List<string> { "i += 1" }, new List<string> { "i++;" });
            Assert.AreEqual(AnswerResult.Correct, AnswerMatcher.Evaluate("i++", q));
            Assert.AreEqual(AnswerResult.Correct, AnswerMatcher.Evaluate("i+=1", q)); // sin espacios junto a simbolos
            Assert.AreEqual(AnswerResult.Partial, AnswerMatcher.Evaluate("i++;", q));
            Assert.AreEqual(AnswerResult.Wrong, AnswerMatcher.Evaluate("i--", q));
        }

        [TestCase("vidas-1", "vidas - 1", true)]
        [TestCase("Debug.Log( x )", "Debug.Log(x)", true)]
        [TestCase("elseif", "else if", false)] // entre palabras el espacio si cuenta
        public void SpacesNextToSymbolsDoNotCount(string typed, string expected, bool ok)
        {
            Assert.AreEqual(ok, AnswerMatcher.Matches(typed, expected));
        }

        // ---------------------------------------------------------------- ordenar el codigo

        private static QuestionData Drag(List<string> blocks, List<int> order, List<List<int>> groups = null) => new QuestionData
        {
            type = QuestionType.ArrastrarCodigo, codeBlocks = blocks, correctOrder = order, interchangeableGroups = groups
        };

        [Test]
        public void IndependentDeclarationsCanSwap()
        {
            // A + B == B + A: las dos declaraciones pueden ir en cualquier orden, pero antes de usarlas
            var q = Drag(new List<string> { "int a = 2;", "int b = 3;", "Debug.Log(a + b);" },
                new List<int> { 0, 1, 2 }, new List<List<int>> { new List<int> { 0, 1 } });
            Assert.IsTrue(DragOrder.IsCorrect(q, new[] { 0, 1, 2 }));
            Assert.IsTrue(DragOrder.IsCorrect(q, new[] { 1, 0, 2 }));
            Assert.IsFalse(DragOrder.IsCorrect(q, new[] { 0, 2, 1 }));
            Assert.IsFalse(DragOrder.IsCorrect(q, new[] { 2, 0, 1 }));
        }

        [Test]
        public void IdenticalLinesCanSwap()
        {
            var q = Drag(new List<string> { "if (vidas > 0)", "{", "Debug.Log(\"Vivo\");", "}", "{", "}" },
                new List<int> { 0, 1, 2, 3, 4, 5 });
            Assert.IsTrue(DragOrder.IsCorrect(q, new[] { 0, 4, 2, 5, 1, 3 }));
            Assert.IsFalse(DragOrder.IsCorrect(q, new[] { 0, 3, 2, 1, 4, 5 })); // "}" donde va "{"
        }

        [Test]
        public void AnEmptySlotIsNeverCorrect()
        {
            var q = Drag(new List<string> { "a", "b" }, new List<int> { 0, 1 });
            Assert.IsFalse(DragOrder.IsCorrect(q, new[] { 0, -1 }));
            Assert.IsTrue(DragOrder.IsRightAt(q, 0, 0));
            Assert.IsFalse(DragOrder.IsRightAt(q, 1, -1));
        }

        // ---------------------------------------------------------------- puntos y ranked

        [Test]
        public void HalfPointsAddUp()
        {
            var score = new ScoreManager();
            score.RegisterAnswer(AnswerResult.Correct);
            score.RegisterAnswer(AnswerResult.Partial);
            score.RegisterAnswer(AnswerResult.Wrong);
            score.RegisterAnswer(AnswerResult.Correct);
            Assert.AreEqual(2.5f, score.Points, 0.0001f);
            Assert.AreEqual(1, score.PartialAnswers);
            Assert.AreEqual(62.5f, score.GetPercentage(), 0.0001f);
            Assert.AreEqual("2.5", Points.Format(score.Points));
            Assert.AreEqual("7", Points.Format(7f));
        }

        [Test]
        public void RankedAllowsThreeHalfPoints()
        {
            Assert.AreEqual("○○○", RankedRules.Marks(0));
            Assert.AreEqual("●○○", RankedRules.Marks(1));
            Assert.AreEqual("●●●", RankedRules.Marks(3));
            for (int used = 0; used < RankedRules.MaxHalfPoints; used++)
                Assert.AreEqual(AnswerResult.Partial, RankedRules.Apply(AnswerResult.Partial, used));
            // Con los tres usados, otro medio punto cuenta como error y termina la partida
            var fourth = RankedRules.Apply(AnswerResult.Partial, RankedRules.MaxHalfPoints);
            Assert.AreEqual(AnswerResult.Wrong, fourth);
            Assert.IsTrue(RankedRules.EndsTheGame(fourth));
            Assert.IsFalse(RankedRules.EndsTheGame(AnswerResult.Correct));
        }

        [Test]
        public void TheRulesTextHasTheNumbers()
        {
            string rules = RankedRulesPopup.RulesText(60);
            StringAssert.Contains("60", rules);
            StringAssert.Contains("○○○", rules);
            StringAssert.Contains("●●●", rules);
        }

        [Test]
        public void HalfPointsCountInTheWeeklyPercentage()
        {
            var p = PlayerProfileData.CreateNew("Ana", "ana@mail.com");
            var today = new DateTime(2026, 11, 30, 12, 0, 0);
            ProfileRules.RegisterNormalGameResult(p, MiniGameCategory.Condicionales, Difficulty.Facil, 4, 5, today, 1);
            var stat = p.minigameStats[MiniGameCategory.Condicionales.ToString()];
            Assert.AreEqual(90f, stat.easyPercentage, 0.001f); // (4 + 0.5) / 5
            Assert.AreEqual(1, stat.easyPartial);

            var record = GameRecord.Ranked(6, 8, 100f, true, today, 1);
            Assert.AreEqual(6.5f, record.points, 0.0001f);
            Assert.AreEqual(1, record.partial);
        }

        [Test]
        public void TheTimerShowsOnlyTheNumber()
        {
            Assert.AreEqual("60", TimerController.Label(60f));
            Assert.AreEqual("43", TimerController.Label(42.3f));
            Assert.AreEqual("0", TimerController.Label(-1f));
        }

        // ---------------------------------------------------------------- resumen final

        [Test]
        public void TheReviewShowsTheRightAnswerOnlyWhenNeeded()
        {
            var q = Complete("Debug.Log");
            q.questionText = "Completa para mostrar el puntaje.";
            q.explanation = "Debug.Log muestra un mensaje en la consola.";

            var wrong = new QuestionReview { question = q, result = AnswerResult.Wrong, playerAnswer = "print", correctAnswer = "Debug.Log" };
            string text = wrong.Format(3, Language.Spanish);
            StringAssert.StartsWith("<b>3. ", text);
            StringAssert.Contains("print", text);
            StringAssert.Contains(Loc.Get("review.correctAnswer"), text);
            StringAssert.Contains("Debug.Log muestra", text);

            var right = new QuestionReview { question = q, result = AnswerResult.Correct, playerAnswer = "Debug.Log", correctAnswer = "Debug.Log" };
            StringAssert.DoesNotContain(Loc.Get("review.correctAnswer"), right.Format(1, Language.Spanish));

            var partial = new QuestionReview { question = q, result = AnswerResult.Partial, playerAnswer = "debug.log", correctAnswer = "Debug.Log" };
            StringAssert.Contains(Loc.Get("review.correctAnswer"), partial.Format(1, Language.Spanish));
        }

        // ---------------------------------------------------------------- menu

        [Test]
        public void TheDifficultyArrowsLoop()
        {
            Assert.AreEqual(Difficulty.Medio, DifficultyCycle.Next(Difficulty.Facil));
            Assert.AreEqual(Difficulty.Dificil, DifficultyCycle.Next(Difficulty.Medio));
            Assert.AreEqual(Difficulty.Facil, DifficultyCycle.Next(Difficulty.Dificil));
            Assert.AreEqual(Difficulty.Dificil, DifficultyCycle.Previous(Difficulty.Facil));
        }

        [Test]
        public void EachDifficultyHasItsColor()
        {
            Assert.AreEqual("1E8EC4", ColorUtility.ToHtmlStringRGB(UITheme.ForDifficulty(Difficulty.Facil)));
            Assert.AreEqual("7C5CD6", ColorUtility.ToHtmlStringRGB(UITheme.ForDifficulty(Difficulty.Medio)));
            Assert.AreEqual("D64555", ColorUtility.ToHtmlStringRGB(UITheme.ForDifficulty(Difficulty.Dificil)));
        }

        [Test]
        public void TheProfileGridHasACellForEachCategoryAndDifficulty()
        {
            var cells = new HashSet<int>();
            foreach (MiniGameCategory c in Enum.GetValues(typeof(MiniGameCategory)))
                foreach (Difficulty d in Enum.GetValues(typeof(Difficulty)))
                    cells.Add(ProfilePanelUI.CellIndex(c, d));
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 15), cells);
        }

        // ---------------------------------------------------------------- escenas (se lee el YAML, sin abrirlas)

        private static string Scene(string name) => File.ReadAllText(Path.Combine(Application.dataPath, "Scenes", name + ".unity"));

        /// <summary>Posicion de un objeto entre los hijos de su padre, leyendo el YAML de la escena.</summary>
        private static int SiblingIndex(string yaml, string objectName)
        {
            var go = Regex.Match(yaml, @"--- !u!1 &(\d+)\r?\nGameObject:(?:(?!\n---)[\s\S])*?m_Name: " + Regex.Escape(objectName) + @"\r?\n");
            Assert.IsTrue(go.Success, $"No esta {objectName}");
            string rect = Regex.Match(go.Value, @"component: \{fileID: (\d+)\}").Groups[1].Value;
            var children = Regex.Match(yaml, @"m_Children:\r?\n((?:  - \{fileID: \d+\}\r?\n)*?  - \{fileID: " + rect + @"\}\r?\n(?:  - \{fileID: \d+\}\r?\n)*)");
            Assert.IsTrue(children.Success, $"{objectName} no tiene padre");
            return Regex.Matches(children.Groups[1].Value, @"fileID: (\d+)").Cast<Match>().Select(m => m.Groups[1].Value).ToList().IndexOf(rect);
        }

        [Test]
        public void TheLoginTitleIsInFrontOfThePanelBackground()
        {
            // Panel_Login tiene un fondo opaco: el titulo tiene que dibujarse despues (encima)
            string login = Scene("Login");
            Assert.Greater(SiblingIndex(login, "Text_Title"), SiblingIndex(login, "Panel_Login"));
            Assert.Less(SiblingIndex(login, "Text_Title"), SiblingIndex(login, "Panel_CreateAcount"));
        }

        [Test]
        public void TheScenesHaveTheNewControls()
        {
            string menu = Scene("Menu");
            foreach (var name in new[] { "Selector_Dificultad", "Button_DificultadAnterior", "Button_DificultadSiguiente", "Button_Reglas", "Button_Recargar", "Porcentajes" })
                StringAssert.Contains("m_Name: " + name, menu);
            StringAssert.DoesNotContain("key: minigames.difficulty", menu); // ya no esta "Dificultad:"

            string game = Scene("MiniGame");
            foreach (var name in new[] { "Text_MediosPuntos", "Text_Titulo", "Resumen" })
                StringAssert.Contains("m_Name: " + name, game);
        }

        // ---------------------------------------------------------------- banco de preguntas

        private static IEnumerable<QuestionData> Bank() =>
            from MiniGameCategory c in Enum.GetValues(typeof(MiniGameCategory))
            from Difficulty d in Enum.GetValues(typeof(Difficulty))
            from q in QuestionsRepository.LoadLocalBank(c, d)
            select q;

        [Test]
        public void EveryQuestionExplainsItsAnswerInBothLanguages()
        {
            var missing = Bank().Where(q => string.IsNullOrWhiteSpace(q.explanation) || string.IsNullOrWhiteSpace(q.explanationEn))
                .Select(q => q.id).ToList();
            CollectionAssert.IsEmpty(missing);
        }

        [Test]
        public void TheBankIsAboutUnity()
        {
            // Nada de Console.WriteLine: en Unity se usa Debug.Log
            var console = Bank().Where(q => Regex.IsMatch(JsonUtility.ToJson(q), "Console[.]Write")).Select(q => q.id).ToList();
            CollectionAssert.IsEmpty(console);
            Assert.Greater(Bank().Count(q => JsonUtility.ToJson(q).Contains("Debug.Log")), 0);
        }

        [Test]
        public void EveryCompleteTheCodeHasOneGap()
        {
            var bad = Bank().Where(q => q.type == QuestionType.CompletarCodigo &&
                                        Regex.Matches(q.codeTemplate ?? string.Empty, "____").Count != 1)
                .Select(q => q.id).ToList();
            CollectionAssert.IsEmpty(bad);
        }
    }
}
