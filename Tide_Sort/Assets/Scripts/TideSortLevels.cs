using System.Collections.Generic;

// Handmade levels. Each string is one tide pool, listed bottom -> top.
// Letters are creature kinds (see TideSortGame.Kinds). "" = empty pool.
public static class TideSortLevels
{
    public const int Capacity = 4;

    public static readonly List<string[]> All = new List<string[]>
    {
        // Level 1: 2 kinds, 1 empty pool (shortest solution: 6 moves)
        new[] { "AABB", "BBAA", "" },

        // Level 2: 2 kinds, 1 empty pool (10 moves)
        new[] { "ABAB", "BABA", "" },

        // Level 3: 3 kinds, 2 empty pools (11 moves)
        new[] { "ABCA", "CBAB", "BCAC", "", "" },

        // Level 4: 4 kinds, 2 empty pools (15 moves)
        new[] { "ABCD", "DCBA", "BADC", "CDAB", "", "" },
    };
}
