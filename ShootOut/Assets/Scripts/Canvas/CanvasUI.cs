using UnityEngine;
using UnityEngine.UI;

public class CanvasUI : MonoBehaviour
{
    [SerializeField] private Image mouseCursor;
    [SerializeField] private Image chargeGuage;
    [SerializeField] private Text matchStatus;
    private string localPlayerPrefix;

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
        mouseCursor.enabled = visible;
        chargeGuage.enabled = visible;
        chargeGuage.fillAmount = 0f;
    }

    internal void SetCharge(float power)
    {
        chargeGuage.fillAmount = power;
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
                prompt = "Move with A / D. Press Space while moving to dive.";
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
