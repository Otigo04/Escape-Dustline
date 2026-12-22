using UnityEngine;

namespace Dustline.Raid
{
    // The letters of a split-flap board: every cell turns one flap per step, always forwards through the alphabet, until
    // it shows what it should.
    public sealed class FlapGrid
    {
        public const string Alphabet = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:.-";

        readonly int[] shown, wanted;

        public int Rows { get; }
        public int Columns { get; }
        public bool Moving { get; private set; }

        public FlapGrid(int rows, int columns)
        {
            Rows = rows;
            Columns = columns;
            shown = new int[rows * columns];
            wanted = new int[rows * columns];
        }

        public char At(int row, int column) => Alphabet[shown[row * Columns + column]];

        // Writes into a field of a row: cut or filled up with blanks. Letters the board does not have stay blank.
        public void Write(int row, int from, int length, string text)
        {
            for (int i = 0; i < length; i++)
            {
                int letter = text != null && i < text.Length ? Mathf.Max(0, Alphabet.IndexOf(char.ToUpperInvariant(text[i]))) : 0;
                int cell = row * Columns + from + i;
                wanted[cell] = letter;
                Moving |= shown[cell] != letter;
            }
        }

        // One flap further. Returns how many cells turned.
        public int Step()
        {
            int turned = 0;
            Moving = false;
            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i] == wanted[i])
                    continue;
                shown[i] = (shown[i] + 1) % Alphabet.Length;
                turned++;
                Moving |= shown[i] != wanted[i];
            }
            return turned;
        }

        // Straight to the end, nobody is looking.
        public void Snap()
        {
            wanted.CopyTo(shown, 0);
            Moving = false;
        }
    }
}
