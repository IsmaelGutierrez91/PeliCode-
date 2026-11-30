using System.Collections.Generic;
using System.Linq;
using PeliCode.Data;

namespace PeliCode.MiniGame.Questions
{
    /// <summary>
    /// Revisa el orden de "ordenar el codigo". Hay mas de una respuesta correcta cuando:
    ///  - dos bloques tienen el mismo texto (dos "}"): da igual cual va en cada casilla;
    ///  - los bloques son de un mismo grupo de interchangeableGroups: pueden ir en cualquier
    ///    orden entre ellos, siempre que ocupen las casillas del grupo.
    /// </summary>
    public static class DragOrder
    {
        /// <param name="placed">Indice de codeBlocks en cada casilla, -1 si esta vacia.</param>
        public static bool IsCorrect(QuestionData question, IList<int> placed)
        {
            if (question?.correctOrder == null || placed == null) return false;
            if (placed.Count != question.correctOrder.Count) return false;
            if (placed.Any(i => i < 0 || i >= question.codeBlocks.Count)) return false;
            if (placed.Distinct().Count() != placed.Count) return false;

            for (int i = 0; i < placed.Count; i++)
                if (Token(question, placed[i]) != Token(question, question.correctOrder[i]))
                    return false;
            return true;
        }

        /// <summary>Que se compara en cada casilla: el grupo del bloque, o si no tiene, su texto.</summary>
        private static string Token(QuestionData question, int block)
        {
            var groups = question.interchangeableGroups;
            if (groups != null)
                for (int g = 0; g < groups.Count; g++)
                    if (groups[g] != null && groups[g].Contains(block))
                        return "\u0000grupo" + g;
            return question.codeBlocks[block].Trim();
        }

        /// <summary>
        /// Para cada casilla, si el bloque puesto vale ahi (mismo texto o mismo grupo que el
        /// correcto). Sirve para marcar en verde o rojo al fallar.
        /// </summary>
        public static bool IsRightAt(QuestionData question, int slot, int block)
        {
            if (question?.correctOrder == null || slot < 0 || slot >= question.correctOrder.Count) return false;
            if (block < 0 || block >= question.codeBlocks.Count) return false;
            return Token(question, block) == Token(question, question.correctOrder[slot]);
        }
    }
}
