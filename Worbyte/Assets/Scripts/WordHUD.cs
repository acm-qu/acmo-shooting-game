using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Draws the word game: target word on top, bits bar at the bottom, the letter preview above it,
// short messages, and the level complete screen.
public class WordHUD : MonoBehaviour
{
    [SerializeField] private WordGame game;

    [Header("Target word")]
    [SerializeField] private TMP_Text letterSlot; // copied once per letter of the word

    [Header("Bits bar")]
    [SerializeField] private Image[] bitSlots;
    [SerializeField] private TMP_Text[] bitTexts;
    [SerializeField] private GameObject fullGlow;

    [Header("Letter preview")]
    [SerializeField] private GameObject preview;
    [SerializeField] private TMP_Text previewText;
    [SerializeField] private Image previewFrame;

    [Header("Messages")]
    [SerializeField] private GameObject message;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image messageFrame;
    [SerializeField] private float messageTime = 1.2f;

    [Header("Level complete")]
    [SerializeField] private GameObject winPanel;

    static readonly Color Cyan = new Color(0.16f, 0.95f, 1f);
    static readonly Color Magenta = new Color(1f, 0.16f, 0.94f);
    static readonly Color Empty = new Color(0.47f, 0.52f, 0.6f);

    private TMP_Text[] letters;
    private Coroutine messageRoutine;
    private Coroutine flashRoutine;

    private void Start()
    {
        letters = new TMP_Text[game.Target.Length];
        letters[0] = letterSlot;
        for (int i = 1; i < letters.Length; i++) letters[i] = Instantiate(letterSlot, letterSlot.transform.parent);

        message.SetActive(false);
        winPanel.SetActive(false);

        game.OnChanged += Refresh;
        game.OnParsed += ShowParsed;
        game.OnWrongLetter += ShowWrong;
        game.OnCleared += ShowCleared;
        game.OnIgnored += ShowIgnored;
        game.OnWon += ShowWin;
        Refresh();
    }

    private void Refresh()
    {
        if (flashRoutine != null) StopCoroutine(flashRoutine);

        // letters still to find stay visible but dim, so the player knows the word
        for (int i = 0; i < letters.Length; i++)
            SetLetter(i, game.Target[i], i < game.LettersDone ? Cyan : Empty);

        for (int i = 0; i < bitSlots.Length; i++)
        {
            bool filled = i < game.Bits.Length;
            bitTexts[i].text = filled ? game.Bits[i].ToString() : "";
            bitSlots[i].color = game.IsFull ? Cyan : filled ? Color.white : Empty;
        }

        fullGlow.SetActive(game.IsFull);
        preview.SetActive(game.IsFull);
        if (game.IsFull)
        {
            previewText.text = Printable(game.Letter);
            previewText.color = previewFrame.color = game.IsLetterCorrect ? Cyan : Magenta;
        }
    }

    private void SetLetter(int index, char letter, Color color)
    {
        letters[index].text = $"[{Printable(letter)}]";
        letters[index].color = color;
    }

    // Some codes are not characters you can see, e.g. 00000000
    private static string Printable(char c) => c > ' ' && c <= '~' ? $"<noparse>{c}</noparse>" : "--";

    private void ShowParsed(char letter) => ShowMessage($"PARSED: {letter}", Cyan);
    private void ShowCleared() => ShowMessage("CLEARED", Magenta);
    private void ShowIgnored(string reason) => ShowMessage(reason, Color.white);

    private void ShowWrong(char letter)
    {
        ShowMessage("WRONG LETTER", Magenta);
        flashRoutine = StartCoroutine(FlashWrong(game.LettersDone, letter));
    }

    private IEnumerator FlashWrong(int index, char letter)
    {
        for (int i = 0; i < 4; i++)
        {
            SetLetter(index, letter, Magenta);
            yield return new WaitForSeconds(0.15f);
            SetLetter(index, letter, Empty);
            yield return new WaitForSeconds(0.1f);
        }
        SetLetter(index, game.Target[index], Empty);
    }

    private void ShowMessage(string text, Color color)
    {
        messageText.text = text;
        messageText.color = messageFrame.color = color;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine());
    }

    private IEnumerator MessageRoutine()
    {
        message.SetActive(true);
        yield return new WaitForSecondsRealtime(messageTime);
        message.SetActive(false);
    }

    private void ShowWin()
    {
        winPanel.SetActive(true);
        Time.timeScale = 0f; // freezes bugs and the spawner, same as game over
    }

    // Hooked to the Restart button's OnClick
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
