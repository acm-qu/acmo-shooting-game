using System;
using UnityEngine;

// The rules of the word game: bits fill a bar of 8, a Parse bug turns them into a letter,
// a Clear bug empties them, and spelling the target word wins the level.
public class WordGame : MonoBehaviour
{
    public const int BitCount = 8;

    [SerializeField] private string target = "ACM";

    public string Target => target;
    public string Bits { get; private set; } = "";
    public int LettersDone { get; private set; }
    public bool IsFull => Bits.Length == BitCount;
    public bool IsWon => LettersDone == target.Length;

    // The character the bits stand for in ASCII, e.g. 01000001 = 65 = 'A'
    public char Letter => (char)Convert.ToInt32(Bits, 2);
    public bool IsLetterCorrect => IsFull && !IsWon && Letter == target[LettersDone];

    public event Action OnChanged;
    public event Action<char> OnParsed;      // a correct letter
    public event Action<char> OnWrongLetter;
    public event Action OnCleared;
    public event Action<string> OnIgnored;   // the kill did nothing, and why
    public event Action OnWon;

    private void OnEnable() => BugDeath.OnKilled += HandleKill;
    private void OnDisable() => BugDeath.OnKilled -= HandleKill;

    private void HandleKill(BugKind kind)
    {
        if (IsWon) return;

        switch (kind)
        {
            case BugKind.Zero: AddBit('0'); break;
            case BugKind.One: AddBit('1'); break;
            case BugKind.Parse: Parse(); break;
            case BugKind.Clear: Clear(); break;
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

    private void Parse()
    {
        if (!IsFull)
        {
            OnIgnored?.Invoke("NEED 8 BITS");
            return;
        }

        char letter = Letter;
        bool correct = IsLetterCorrect;
        Bits = "";
        if (correct) LettersDone++;
        OnChanged?.Invoke();

        if (correct) OnParsed?.Invoke(letter);
        else OnWrongLetter?.Invoke(letter);
        if (IsWon) OnWon?.Invoke();
    }

    private void Clear()
    {
        Bits = "";
        OnChanged?.Invoke();
        OnCleared?.Invoke();
    }
}
