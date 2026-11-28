using System;

namespace StickFighter
{
    internal sealed class LocalDuelSelection
    {
        private const int Columns = 3;
        private readonly int skinCount, moveCount;
        private readonly int[] cursors = new int[2];
        private readonly bool[] locked = new bool[2];
        private readonly int[,] choices = new int[2, 4];

        internal int Stage { get; private set; }
        internal bool PickingSkin => Stage == 0;
        internal bool Ready => Stage == choices.GetLength(1);
        internal int OptionCount => PickingSkin ? skinCount : moveCount;
        internal int Cursor(int player) => cursors[player];
        internal bool Locked(int player) => locked[player];
        internal int Skin(int player) => choices[player, 0];
        internal int Move(int player, int slot) => choices[player, slot + 1];

        internal LocalDuelSelection(int skinCount, int moveCount)
        {
            this.skinCount = skinCount;
            this.moveCount = moveCount;
            Reset();
        }

        internal void Reset()
        {
            Stage = 0;
            for (int player = 0; player < 2; player++)
            {
                for (int stage = 0; stage < choices.GetLength(1); stage++) choices[player, stage] = -1;
            }
            ResetCursors();
        }

        private void ResetCursors()
        {
            Array.Clear(locked, 0, locked.Length);
            cursors[0] = 0;
            cursors[1] = Math.Min(1, OptionCount - 1);
        }

        internal bool Browse(int player, int horizontal, int vertical)
        {
            if (Ready || locked[player] || horizontal == 0 && vertical == 0) return false;
            int current = cursors[player];
            int row = current / Columns;
            if (vertical != 0)
            {
                int rows = (OptionCount + Columns - 1) / Columns;
                row = (row + vertical + rows) % rows;
            }
            int rowSize = Math.Min(Columns, OptionCount - row * Columns);
            int col = Math.Min(current % Columns, rowSize - 1);
            int next = row * Columns + (col + horizontal + rowSize) % rowSize;
            cursors[player] = next;
            return next != current;
        }

        internal bool Confirm(int player)
        {
            if (Ready || locked[player]) return false;
            choices[player, Stage] = cursors[player];
            return locked[player] = true;
        }

        internal void Advance()
        {
            if (Ready || !locked[0] || !locked[1]) return;
            Stage++;
            if (!Ready) ResetCursors();
        }
    }
}
