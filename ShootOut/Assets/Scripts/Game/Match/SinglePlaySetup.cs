using System;
using UnityEngine;
using GameSetting = ShootOut.Core.GameSetting;

public sealed class SinglePlaySetup : MatchSetup
{
    [SerializeField] private Camera localCamera;

    public override GameSetting TakeSetting()
    {
        return GameSetting.TakeSinglePlay();
    }

    public override void InitPlayer(PlayerController player, int seat, int team, Stadium stadium, CanvasUI hud)
    {
        if (seat == 0)
        {
            if (localCamera == null)
            {
                throw new InvalidOperationException("Assign the first player's camera in the single-play setup.");
            }
            player.InitLocal(team, localCamera, stadium, hud);
            hud.SetLocalPlayer(seat + 1);
        }
        else
        {
            player.Init(team, new BotPlayerInput(stadium));
        }
    }
}
