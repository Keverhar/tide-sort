using System.Collections.Generic;
using UnityEngine;

// One container ("tide pool"). Holds a stack of creature kinds, bottom -> top.
public class TidePool : MonoBehaviour
{
    public readonly List<int> Items = new List<int>();
    public int Capacity = TideSortLevels.Capacity;

    public bool IsEmpty => Items.Count == 0;
    public bool IsFull => Items.Count >= Capacity;
    public int Top => Items.Count > 0 ? Items[Items.Count - 1] : -1;

    // Rule: a creature can move onto an empty pool, or onto the same kind, if there is room.
    public bool CanAccept(int kind) => !IsFull && (IsEmpty || Top == kind);

    // Solved = empty, or full of a single kind.
    public bool IsSolved()
    {
        if (IsEmpty) return true;
        if (Items.Count != Capacity) return false;
        for (int i = 1; i < Items.Count; i++) if (Items[i] != Items[0]) return false;
        return true;
    }
}
