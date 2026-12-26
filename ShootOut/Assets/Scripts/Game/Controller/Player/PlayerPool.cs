using System;
using UnityEngine;
using GameSetting = ShootOut.Core.GameSetting;

[Serializable]
public sealed class PlayerPool
{
    [Tooltip("Red team first, then blue team.")]
    [SerializeField] private PlayerController[] players = new PlayerController[GameSetting.MaxPlayers];

    private Stadium stadium;
    private ITypeController attackerHandler;
    private DefenderController defenderHandler;

    private PlayerController attacker;
    private PlayerController keeper;

    internal int GetCount()
    {
        return players.Length;
    }

    internal int GetTeamSize()
    {
        return players.Length / 2;
    }

    internal PlayerRole GetLocalRole()
    {
        if (attacker.GetIsLocal())
        {
            return PlayerRole.Attacker;
        }
        if (keeper.GetIsLocal())
        {
            return PlayerRole.Goalkeeper;
        }
        return PlayerRole.Waiting;
    }

    internal PlayerController GetAttacker()
    {
        return attacker;
    }

    internal PlayerController GetKeeper()
    {
        return keeper;
    }

    internal float GetDefensePower()
    {
        return defenderHandler.GetPower();
    }

    internal void Init(IPenaltyRound round, Stadium stadium, CanvasUI hud, MatchSetup setup)
    {
        ValidateRoster();
        this.stadium = stadium;
        attackerHandler = new AttackerController(round, stadium);
        defenderHandler = new DefenderController(round, stadium, hud);

        int teamSize = GetTeamSize();
        for (int i = 0; i < players.Length; i++)
        {
            setup.InitPlayer(players[i], i, i / teamSize, stadium, hud);
        }
    }

    private void ValidateRoster()
    {
        if (players == null || players.Length < 2 || players.Length > GameSetting.MaxPlayers || players.Length % 2 != 0)
        {
            throw new InvalidOperationException("Assign two equal teams of up to three players.");
        }
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == null || Array.IndexOf(players, players[i], 0, i) >= 0)
            {
                throw new InvalidOperationException("Each roster slot needs a distinct player.");
            }
        }
    }

    internal void AssignRoles(int attackerIndex, int keeperIndex)
    {
        ReleaseRoles();
        attackerHandler.Reset();
        defenderHandler.Reset();
        attacker = players[attackerIndex];
        keeper = players[keeperIndex];

        int teamSize = GetTeamSize();
        Vector3 intoField = stadium.GetIntoField();
        int nextWaitingSeat = 0;
        for (int i = 0; i < players.Length; i++)
        {
            if (i == teamSize)
            {
                nextWaitingSeat = 0;
            }
            PlayerController player = players[i];
            if (i == attackerIndex)
            {
                player.SetRole(PlayerRole.Attacker, attackerHandler, stadium.GetKickerSpot(), -intoField);
            }
            else if (i == keeperIndex)
            {
                player.SetRole(PlayerRole.Goalkeeper, defenderHandler, stadium.GetKeeperSpot(), intoField);
            }
            else
            {
                Vector3 position = stadium.GetWaitingSpot(i / teamSize, nextWaitingSeat);
                player.SetRole(PlayerRole.Waiting, null, position, -intoField, (float)i / players.Length);
                nextWaitingSeat++;
            }
        }
    }

    internal void Tick()
    {
        attacker.Tick();
        keeper.Tick();
    }

    internal void SetClashInput(bool active)
    {
        attacker.SetInputActive(active);
        keeper.SetInputActive(active);
    }

    internal void EndTurn()
    {
        attacker.GetView()?.EndTurn();
        keeper.GetView()?.EndTurn();
    }

    private void ReleaseRoles()
    {
        if (attacker != null)
        {
            attacker.ReleaseRole();
        }
        if (keeper != null)
        {
            keeper.ReleaseRole();
        }
        attacker = null;
        keeper = null;
    }

    internal void Shutdown()
    {
        ReleaseRoles();
        if (players != null)
        {
            foreach (PlayerController player in players)
            {
                if (player != null)
                {
                    player.Shutdown();
                }
            }
        }
        attackerHandler = null;
        defenderHandler = null;
        stadium = null;
    }
}
