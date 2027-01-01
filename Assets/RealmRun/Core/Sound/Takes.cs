using System;

namespace RealmRun
{
    /// <summary>Goes through all the takes of a cue in a shuffled order before any comes round again, and never the same one twice running.</summary>
    sealed class Takes
    {
        readonly int[] order;
        int turn;

        /// <summary>When it was last heard, by the clock of whoever plays it.</summary>
        public double Last = -99;

        public Takes(int many)
        {
            order = new int[many];
            for (int i = 0; i < many; i++)
                order[i] = i;
            turn = many;
        }

        public int Next(Random dice)
        {
            if (turn >= order.Length)
            {
                int was = order[order.Length - 1];
                for (int i = order.Length - 1; i > 0; i--)
                {
                    int k = dice.Next(i + 1);
                    (order[i], order[k]) = (order[k], order[i]);
                }
                if (order.Length > 1 && order[0] == was)
                    (order[0], order[order.Length - 1]) = (order[order.Length - 1], order[0]);
                turn = 0;
            }
            return order[turn++];
        }
    }
}
