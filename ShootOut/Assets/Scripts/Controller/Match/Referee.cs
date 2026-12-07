using System;
using UnityEngine;
using GameSetting = Utils.GameSetting;


internal interface IPenaltyRound
{
    bool GetCanShoot();
    bool GetBallInFlight();
    void Shoot(PlayerController shooter, Vector3 target, float power);
}

public sealed class Referee : GameSystem, IPenaltyRound
{
    private enum TurnPhase
    {
        Idle,
        Aiming,
        InFlight,
        Result
    }

    [SerializeField] private Stadium stadium;
    [SerializeField] private CanvasUI hud;
    [SerializeField] private MatchSetup setup;
    [SerializeField] private PlayerPool roster = new PlayerPool();

    private readonly int[] scores = new int[2];
    private GameSetting setting;
    private TurnPhase phase;
    private int turn;
    private int attacker;
    private int keeper;
    private Vector3 lastBallPosition;
    private float deadline;

    public GameSetting GetSetting()
    {
        return setting;
    }

    public bool GetCanShoot()
    {
        return phase == TurnPhase.Aiming;
    }

    public bool GetBallInFlight()
    {
        return phase == TurnPhase.InFlight;
    }

    public override void Init(ResourceManager resources)
    {
        if (phase != TurnPhase.Idle)
        {
            return;
        }
        if (setup == null || stadium == null || hud == null || stadium.Init() != EResult.SUCCESS)
        {
            throw new InvalidOperationException("The referee needs a match setup, an initialized stadium and a HUD.");
        }
        roster.Init(this, stadium, hud, setup);
        setting = setup.TakeSetting();
        turn = 0;
        Array.Clear(scores, 0, scores.Length);
        BeginTurn();
    }

    private void BeginTurn()
    {
        int team = turn % 2;
        int seat = turn / 2;
        int teamSize = roster.GetTeamSize();
        attacker = team * teamSize + seat;
        keeper = (1 - team) * teamSize + seat;
        stadium.ResetBall();
        roster.AssignRoles(attacker, keeper);
        phase = TurnPhase.Aiming;
        hud.ShowTurn(setting.GetStageIndex() + 1, scores[0], scores[1], attacker + 1, keeper + 1, roster.GetLocalRole());
    }

    public override void Tick()
    {
        if (phase != TurnPhase.Idle)
        {
            roster.Tick();
        }
    }

    public void Shoot(PlayerController shooter, Vector3 target, float power)
    {
        if (!GetCanShoot() || shooter != roster.GetAttacker())
        {
            return;
        }
        lastBallPosition = stadium.GetBallRigidbody().position;
        stadium.Kick(target, power);
        phase = TurnPhase.InFlight;
        deadline = Time.time + 2f;
        hud.ShowAim(false);
    }

    public override void FixedTick()
    {
        if (phase == TurnPhase.InFlight)
        {
            Vector3 position = stadium.GetBallRigidbody().position;
            bool goal = stadium.CrossedGoalLine(lastBallPosition, position);
            lastBallPosition = position;
            if (goal || Time.time >= deadline)
            {
                if (goal)
                {
                    scores[attacker / roster.GetTeamSize()]++;
                }
                hud.ShowStatus(setting.GetStageIndex() + 1, scores[0], scores[1], attacker + 1, keeper + 1,
                    goal ? "Goal!" : "No goal");
                phase = TurnPhase.Result;
                deadline = Time.time + 0.9f;
            }
        }
        else if (phase == TurnPhase.Result && Time.time >= deadline)
        {
            turn = (turn + 1) % roster.GetCount();
            BeginTurn();
        }
    }

    public override void Shutdown()
    {
        phase = TurnPhase.Idle;
        roster.Shutdown();
    }
}
