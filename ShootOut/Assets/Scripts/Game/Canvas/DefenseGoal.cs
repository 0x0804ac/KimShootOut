using UnityEngine;
using UnityEngine.UI;

// This goal diagram is always fully visible, even with the camera just behind the net.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DefenseGoal : MaskableGraphic
{
    private const float Width = 448f;
    private const float HeaderHeight = 42f;
    private static readonly Color Accent = new Color32(110, 255, 204, 255);
    private RectTransform panel;
    private Text heading;
    private Text clock;
    private Text energy;
    private float goalWidth;
    private Vector2 aim;
    private float radius;
    private float power;
    private bool locked;
    private bool charging;
    private int seconds;
    private bool local;

    internal static DefenseGoal Create(Text status, Stadium stadium)
    {
        float height = Width * stadium.GetGoalHeight() / stadium.GetGoalWidth();
        RectTransform panel = CreateRect("Save selection", status.transform.parent,
            new Vector2(Width + 32f, height + HeaderHeight + 20f), new Vector2(0f, 22f));
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        Image backdrop = panel.gameObject.AddComponent<Image>();
        backdrop.color = new Color32(12, 27, 44, 240);
        backdrop.raycastTarget = false;

        var field = CreateRect("Goal", panel, new Vector2(Width, height), new Vector2(0f, -12f));
        field.gameObject.AddComponent<RectMask2D>();
        var surface = CreateRect("Coverage", field, field.sizeDelta, Vector2.zero);
        DefenseGoal goal = surface.gameObject.AddComponent<DefenseGoal>();
        goal.panel = panel;
        goal.raycastTarget = false;
        goal.goalWidth = stadium.GetGoalWidth();
        float y = height * 0.5f + 8f;
        goal.heading = CreateLabel(panel, status.font, new Vector2(-132f, y), 184f, TextAnchor.MiddleLeft);
        goal.clock = CreateLabel(panel, status.font, new Vector2(0f, y), 80f, TextAnchor.MiddleCenter);
        goal.energy = CreateLabel(panel, status.font, new Vector2(132f, y), 184f, TextAnchor.MiddleRight);
        goal.energy.color = Accent;
        return goal;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static Text CreateLabel(Transform parent, Font font, Vector2 position, float width, TextAnchor alignment)
    {
        var rect = CreateRect("Label", parent, new Vector2(width, 32f), position);
        var label = rect.gameObject.AddComponent<Text>();
        label.raycastTarget = false;
        label.font = font;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = 18;
        label.alignment = alignment;
        return label;
    }

    internal void Show(bool isLocal, int time)
    {
        panel.gameObject.SetActive(true);
        local = isLocal;
        seconds = -1;
        SetSeconds(time);
        SetAim(Vector2.one * 0.5f, 0f, 0f, false, false);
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
        clock.color = value <= 5 ? new Color32(255, 190, 94, 255) : Color.white;
    }

    internal bool TryGetAim(Vector2 screenPoint, out Vector2 selection)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, null, out Vector2 point);
        Rect bounds = rectTransform.rect;
        selection = Rect.PointToNormalized(bounds, point);
        // The defender sees the attacker's left on their right.
        selection.x = 1f - selection.x;
        return bounds.Contains(point);
    }

    internal void SetAim(Vector2 selection, float range, float value, bool isLocked, bool isCharging)
    {
        if (aim == selection && radius == range && locked == isLocked && charging == isCharging && power == value)
        {
            return;
        }
        aim = selection;
        radius = range;
        power = value;
        locked = isLocked;
        charging = isCharging;
        heading.text = !local ? "BOT DEFENSE" : !locked ? "PICK A SPOT" :
            charging ? "RELEASE SPACE" : power > 0f ? "SAVE READY" : "HOLD SPACE";
        energy.text = "POWER  " + Mathf.RoundToInt(power * 100f) + "%";
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Vector2 lo = r.min;
        Vector2 hi = r.max;
        Color grid = new Color32(137, 202, 225, 65);
        Box(mesh, lo, hi, new Color32(25, 60, 80, 255));
        for (int i = 1; i < 6; i++)
        {
            float x = Mathf.Lerp(lo.x, hi.x, i / 6f);
            Box(mesh, new Vector2(x - 0.6f, lo.y), new Vector2(x + 0.6f, hi.y), grid);
        }
        for (int i = 1; i < 3; i++)
        {
            float y = Mathf.Lerp(lo.y, hi.y, i / 3f);
            Box(mesh, new Vector2(lo.x, y - 0.6f), new Vector2(hi.x, y + 0.6f), grid);
        }
        Box(mesh, lo, new Vector2(lo.x + 3f, hi.y), Color.white);
        Box(mesh, new Vector2(hi.x - 3f, lo.y), hi, Color.white);
        Box(mesh, new Vector2(lo.x, hi.y - 3f), hi, Color.white);
        Box(mesh, lo, new Vector2(hi.x, lo.y + 2f), grid);

        Vector2 center = Rect.NormalizedToPoint(r, new Vector2(1f - aim.x, aim.y));
        float size = radius * r.width / goalWidth;
        if (size > 0f)
        {
            Ring(mesh, center, 0f, size, new Color32(110, 255, 204, 55));
            Ring(mesh, center, size - 2.5f, size, Color.white);
            Ring(mesh, center, 0f, 3.5f, Color.white);
            if (locked)
            {
                Ring(mesh, center, 6f, 8f, Accent);
            }
        }
    }

    private static void Box(VertexHelper mesh, Vector2 lo, Vector2 hi, Color color)
    {
        Quad(mesh, lo, new Vector2(lo.x, hi.y), hi, new Vector2(hi.x, lo.y), color);
    }

    private static void Ring(VertexHelper mesh, Vector2 center, float inner, float outer, Color color)
    {
        const int segments = 64;
        Vector2 a = Vector2.right;
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * 2f * Mathf.PI / segments;
            Vector2 b = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Quad(mesh, center + a * inner, center + b * inner, center + b * outer, center + a * outer, color);
            a = b;
        }
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        int v = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddVert(d, color, Vector2.zero);
        mesh.AddTriangle(v, v + 1, v + 2);
        mesh.AddTriangle(v, v + 2, v + 3);
    }
}
