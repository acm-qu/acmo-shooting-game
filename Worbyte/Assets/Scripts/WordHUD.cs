using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Draws the word game: bits bar at the bottom and short messages.
public class WordHUD : MonoBehaviour
{
    [SerializeField] private WordGame game;

    [Header("Bits bar")]
    [SerializeField] private Image[] bitSlots;
    [SerializeField] private TMP_Text[] bitTexts;
    [SerializeField] private GameObject fullGlow;

    [Header("Messages")]
    [SerializeField] private GameObject message;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image messageFrame;
    [SerializeField] private float messageTime = 1.2f;

    static readonly Color Cyan = new Color(0.16f, 0.95f, 1f);
    static readonly Color Empty = new Color(0.47f, 0.52f, 0.6f);

    private Coroutine messageRoutine;

    private void Start()
    {
        message.SetActive(false);

        game.OnChanged += Refresh;
        game.OnIgnored += ShowIgnored;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < bitSlots.Length; i++)
        {
            bool filled = i < game.Bits.Length;
            bitTexts[i].text = filled ? game.Bits[i].ToString() : "";
            bitSlots[i].color = game.IsFull ? Cyan : filled ? Color.white : Empty;
        }

        fullGlow.SetActive(game.IsFull);
    }

    private void ShowIgnored(string reason) => ShowMessage(reason, Color.white);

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
}
