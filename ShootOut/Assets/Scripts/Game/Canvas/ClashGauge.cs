using UnityEngine;
using UnityEngine.UI;
using static MatchWidgets;

internal sealed class ClashGauge
{
    private const float HalfWidth = 292f;
    private static readonly Color Ink = new Color32(12, 20, 36, 246);
    private static readonly Color Strike = new Color32(255, 92, 66, 255);
    private static readonly Color Guard = new Color32(29, 213, 225, 255);
    private readonly RectTransform panel;
    private readonly RectTransform bar;
    private readonly RectTransform marker;
    private readonly RectTransform button;
    private readonly Text attack;
    private readonly Text defense;
    private readonly Text timer;
    private readonly Text prompt;
    private readonly Text hint;
    private PlayerRole role;
    private int attackHits;
    private int blockHits;
    private int tenths;
    private float press;

    internal ClashGauge(Text status)
    {
        Font font = status.font;
        panel = Rect("Clash meter", status.transform.parent, new Vector2(624f, 92f), new Vector2(0f, -26f));
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
        Background(panel, Ink);
        attack = Label(Rect("Strike", panel, new Vector2(231f, 36f), new Vector2(-176f, 16f)), font, 20, TextAnchor.MiddleLeft);
        defense = Label(Rect("Guard", panel, new Vector2(231f, 36f), new Vector2(176f, 16f)), font, 20, TextAnchor.MiddleRight);
        timer = Label(Rect("Time", panel, new Vector2(120f, 40f), new Vector2(0f, 16f)), font, 26, TextAnchor.MiddleCenter);
        attack.color = Strike;
        defense.color = Guard;
        var track = Rect("Balance", panel, new Vector2(2f * HalfWidth, 15f), new Vector2(0f, -19f));
        Background(track, Guard);
        bar = Rect("Attack pressure", track, track.sizeDelta, Vector2.zero);
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0f, 0.5f);
        Background(bar, Strike);
        Background(Rect("Midpoint", track, new Vector2(3f, 23f), Vector2.zero), Ink);
        marker = Rect("Lead", track, new Vector2(20f, 20f), Vector2.zero);
        marker.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Background(marker, Color.white);
        Background(Rect("Center", marker, new Vector2(10f, 10f), Vector2.zero), Ink);

        button = Rect("Clash button", status.transform.parent, new Vector2(272f, 84f), new Vector2(0f, 36f));
        button.anchorMin = button.anchorMax = button.pivot = new Vector2(0.5f, 0f);
        Background(button, Ink);
        prompt = Label(Rect("Tap", button, new Vector2(256f, 44f), new Vector2(0f, 12f)), font, 26, TextAnchor.MiddleCenter);
        hint = Label(Rect("Action", button, new Vector2(256f, 24f), new Vector2(0f, -17f)), font, 15, TextAnchor.MiddleCenter);
    }

    internal void Show(PlayerRole localRole, float seconds)
    {
        panel.gameObject.SetActive(true);
        button.gameObject.SetActive(true);
        role = localRole;
        tenths = -1;
        attackHits = 0;
        blockHits = 0;
        press = 0f;
        prompt.color = Color.white;
        prompt.text = "CLASH";
        hint.text = role == PlayerRole.Waiting ? "BOT  VS  BOT" : "GET READY";
        hint.color = role == PlayerRole.Attacker ? Strike : role == PlayerRole.Goalkeeper ? Guard : Color.white;
        RefreshScores();
        ShowBalance(0f, seconds);
        button.localScale = Vector3.one;
    }

    internal bool GetButtonHit(Vector2 position)
    {
        return button.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(button, position);
    }

    internal void Tick(float balance, float seconds, bool strike, bool guard)
    {
        if (strike || guard)
        {
            attackHits += strike ? 1 : 0;
            blockHits += guard ? 1 : 0;
            RefreshScores();
        }
        if (role != PlayerRole.Waiting)
        {
            prompt.text = "TAP   SPACE";
            hint.text = role == PlayerRole.Attacker ? "OR CLICK TO BREAK" : "OR CLICK TO HOLD";
            bool tapped = role == PlayerRole.Attacker ? strike : guard;
            press = tapped ? 1f : Mathf.Max(0f, press - Time.deltaTime * 9f);
            button.localScale = Vector3.one * (1f - press * 0.08f);
            prompt.color = Color.Lerp(Color.white, hint.color, press);
        }
        ShowBalance(balance, seconds);
    }

    private void RefreshScores()
    {
        attack.text = (role == PlayerRole.Attacker ? "YOU   /   " : "") + "STRIKE    " + attackHits;
        defense.text = blockHits + "    GUARD" + (role == PlayerRole.Goalkeeper ? "   /   YOU" : "");
    }

    private void ShowBalance(float balance, float seconds)
    {
        float offset = HalfWidth * balance;
        bar.sizeDelta = new Vector2(HalfWidth + offset, 15f);
        marker.anchoredPosition = new Vector2(offset, 0f);
        int next = Mathf.CeilToInt(seconds * 10f);
        if (next != tenths)
        {
            tenths = next;
            timer.text = next == 0 ? "OT" : (next / 10f).ToString("0.0");
        }
    }

    internal void Hide()
    {
        panel.gameObject.SetActive(false);
        button.gameObject.SetActive(false);
    }
}
