using UnityEngine;
using GameSetting = ShootOut.Core.GameSetting;

public abstract class MatchSetup : MonoBehaviour
{
    public abstract GameSetting TakeSetting();
    public abstract void InitPlayer(PlayerController player, int seat, int team, Stadium stadium, CanvasUI hud);
}
