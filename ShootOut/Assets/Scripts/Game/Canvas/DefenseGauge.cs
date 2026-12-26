using UnityEngine;
using UnityEngine.UI;

internal sealed class DefenseGauge
{
    private const float BarWidth = 360f;
    private static readonly Color Accent = new Color32(110, 255, 204, 255);

    private readonly RectTransform panel;
    private readonly RectTransform fill;
    private readonly Text heading;
    private readonly Text clock;
    private readonly Text energy;
    private bool local;
    private int seconds;
    private int percent;

    internal DefenseGauge(Text status)
    {
        panel = MatchWidgets.Rect("Keeper power", status.transform.parent, new Vector2(392f, 76f), new Vector2(0f, 28f));
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        MatchWidgets.Background(panel, new Color32(12, 27, 44, 240));
        heading = CreateLabel(status.font, -108f, TextAnchor.MiddleLeft);
        clock = CreateLabel(status.font, 0f, TextAnchor.MiddleCenter);
        energy = CreateLabel(status.font, 108f, TextAnchor.MiddleRight);
        energy.color = Accent;

        RectTransform track = MatchWidgets.Rect("Track", panel, new Vector2(BarWidth, 12f), new Vector2(0f, -16f));
        MatchWidgets.Background(track, new Color32(51, 78, 99, 255));
        fill = MatchWidgets.Rect("Power", track, track.sizeDelta, Vector2.zero);
        fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, 0.5f);
        MatchWidgets.Background(fill, Accent);
    }

    private Text CreateLabel(Font font, float x, TextAnchor alignment)
    {
        var rect = MatchWidgets.Rect("Label", panel, new Vector2(144f, 32f), new Vector2(x, 13f));
        return MatchWidgets.Label(rect, font, 17, alignment);
    }

    internal void Show(bool isLocal, int time)
    {
        panel.gameObject.SetActive(true);
        local = isLocal;
        seconds = -1;
        percent = -1;
        SetSeconds(time);
        SetPower(0f, false);
    }

    internal void Hide()
    {
        panel.gameObject.SetActive(false);
    }

    internal void SetSeconds(int value)
    {
        if (seconds == value)
        {
            return;
        }
        seconds = value;
        clock.text = value + " s";
        clock.color = value <= 2 ? new Color32(255, 190, 94, 255) : Color.white;
    }

    internal void SetPower(float value, bool charging)
    {
        heading.text = !local ? "BOT DEFENSE" : charging ? "RELEASE SPACE" :
            value > 0f ? "POWER SET" : "HOLD SPACE";
        int next = Mathf.RoundToInt(value * 100f);
        if (percent != next)
        {
            percent = next;
            energy.text = "POWER  " + percent + "%";
        }
        fill.sizeDelta = new Vector2(BarWidth * value, 12f);
    }
}
