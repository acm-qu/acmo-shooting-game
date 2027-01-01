using System;
using UnityEngine;

// The rules of the word game: bits fill a bar of 8.
public class WordGame : MonoBehaviour
{
    public const int BitCount = 8;

    public string Bits { get; private set; } = "";
    public bool IsFull => Bits.Length == BitCount;

    public event Action OnChanged;
    public event Action<string> OnIgnored;   // the kill did nothing, and why

    private void OnEnable() => BugDeath.OnKilled += HandleKill;
    private void OnDisable() => BugDeath.OnKilled -= HandleKill;

    private void HandleKill(BugKind kind)
    {
        switch (kind)
        {
            case BugKind.Zero: AddBit('0'); break;
            case BugKind.One: AddBit('1'); break;
        }
    }

    private void AddBit(char bit)
    {
        if (IsFull)
        {
            OnIgnored?.Invoke("BITS FULL");
            return;
        }
        Bits += bit;
        OnChanged?.Invoke();
    }
}
