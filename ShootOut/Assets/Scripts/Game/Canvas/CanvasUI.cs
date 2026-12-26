using UnityEngine;
using UnityEngine.UI;

public class CanvasUI : MonoBehaviour
{
    [SerializeField] private Image mouseCursor;
    [SerializeField] private Image chargeGuage;
    [SerializeField] private Text matchStatus;
    private string localPlayerPrefix;
    private DefenseGauge defenseGauge;
    private ClashGauge clashGauge;
    private Text attackTime;
    private int attackSeconds;

    internal void SetAttackTime(int seconds)
    {
        if (attackTime == null)
        {
            var panel = MatchWidgets.Rect("Attack clock", matchStatus.transform.parent, new Vector2(144f, 44f), new Vector2(-18f, -16f));
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            MatchWidgets.Background(panel, new Color32(12, 27, 44, 235));
            var label = MatchWidgets.Rect("Time", panel, panel.sizeDelta, Vector2.zero);
            attackTime = MatchWidgets.Label(label, matchStatus.font, 19, TextAnchor.MiddleCenter);
        }
        if (attackSeconds != seconds)
        {
            attackSeconds = seconds;
            attackTime.transform.parent.gameObject.SetActive(true);
            attackTime.color = seconds <= 5 ? new Color32(255, 175, 88, 255) : Color.white;
            attackTime.text = "SHOT   " + seconds + " s";
        }
    }

    internal void HideAttackTime()
    {
        if (attackTime != null)
        {
            attackTime.transform.parent.gameObject.SetActive(false);
            attackSeconds = -1;
        }
    }

    internal void ShowClash(PlayerRole localRole, float duration)
    {
        if (clashGauge == null)
        {
            clashGauge = new ClashGauge(matchStatus);
        }
        matchStatus.enabled = false;
        clashGauge.Show(localRole, duration);
    }

    internal void SetClash(float balance, float seconds, bool attack, bool defense)
    {
        clashGauge.Tick(balance, seconds, attack, defense);
    }

    internal bool GetClashButtonHit(Vector2 position)
    {
        return clashGauge != null && clashGauge.GetButtonHit(position);
    }

    internal void HideClash()
    {
        clashGauge?.Hide();
        matchStatus.enabled = true;
    }

    private void Awake()
    {
        var outline = matchStatus.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.05f, 0.12f, 0.85f);
    }

    public Image GetMouseCursor()
    {
        return mouseCursor;
    }

    public Image GetChargeGuage()
    {
        return chargeGuage;
    }

    internal void ShowAim(bool visible)
    {
        HideDefense();
        mouseCursor.enabled = visible;
        chargeGuage.enabled = visible;
        chargeGuage.fillAmount = 0f;
    }

    internal void SetCharge(float power)
    {
        chargeGuage.fillAmount = power;
    }

    internal void ShowDefense(bool local, int seconds)
    {
        if (defenseGauge == null)
        {
            defenseGauge = new DefenseGauge(matchStatus);
        }
        defenseGauge.Show(local, seconds);
    }

    internal void SetDefenseTime(int seconds)
    {
        defenseGauge.SetSeconds(seconds);
    }

    internal void SetDefensePower(float power, bool charging)
    {
        defenseGauge.SetPower(power, charging);
    }

    internal void HideDefense()
    {
        if (defenseGauge != null)
        {
            defenseGauge.Hide();
        }
    }

    internal void SetLocalPlayer(int number)
    {
        localPlayerPrefix = $"P{number}   ";
    }

    internal void ShowTurn(int stage, int red, int blue, int attacker, int keeper, PlayerRole localRole)
    {
        ShowAim(localRole == PlayerRole.Attacker);
        string prompt;
        switch (localRole)
        {
            case PlayerRole.Attacker:
                prompt = "Click to lock aim. Hold and release Space to kick, or wait for the clock.";
                break;
            case PlayerRole.Goalkeeper:
                prompt = "Move with A / D until the kick. Set power with Space in the keeper view.";
                break;
            default:
                prompt = "Waiting for the next turn.";
                break;
        }
        ShowStatus(stage, red, blue, attacker, keeper, prompt, localPlayerPrefix);
    }

    internal void ShowStatus(int stage, int red, int blue, int attacker, int keeper, string prompt, string prefix = "")
    {
        matchStatus.text = $"Stage {stage}     Red {red} - {blue} Blue\nP{attacker} takes the kick   /   P{keeper} in goal\n{prefix}{prompt}";
    }
}
