using UnityEngine;
using UnityEngine.UI;

public class CanvasUI : MonoBehaviour
{
    [SerializeField] private Image mouseCursor;
    [SerializeField] private Image chargeGuage;
    [SerializeField] private Text matchStatus;
    private string localPlayerPrefix;
    private DefenseGoal defenseGoal;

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

    internal void ShowDefense(Stadium stadium, bool local, int seconds)
    {
        if (defenseGoal == null)
        {
            defenseGoal = DefenseGoal.Create(matchStatus, stadium);
        }
        defenseGoal.Show(local, seconds);
    }

    internal void SetDefenseTime(int seconds)
    {
        defenseGoal.SetSeconds(seconds);
    }

    internal void SetDefenseAim(Vector2 aim, float radius, float power, bool locked, bool charging)
    {
        defenseGoal.SetAim(aim, radius, power, locked, charging);
    }

    internal bool TryGetDefenseAim(Vector2 screenPoint, out Vector2 aim)
    {
        return defenseGoal.TryGetAim(screenPoint, out aim);
    }

    internal void HideDefense()
    {
        if (defenseGoal != null)
        {
            defenseGoal.Hide();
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
                prompt = "Aim with the mouse. Click to lock, then hold and release Space to kick.";
                break;
            case PlayerRole.Goalkeeper:
                prompt = "Wait for the goalkeeper view to choose your save.";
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
