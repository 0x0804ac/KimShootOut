using System;
using UnityEngine;
using ShootOut.Core;
using ShootOut.Core.Resources;
using GameSetting = ShootOut.Core.GameSetting;


internal interface IPenaltyRound
{
    bool GetCanShoot();
    bool GetCanDefend();
    bool GetBallInFlight();
    void Shoot(PlayerController shooter, Vector3 target, float power);
}

public sealed class Referee : GameSystem, IPenaltyRound
{
    private enum TurnPhase
    {
        Idle,
        Aiming,
        RunUp,
        Swing,
        InFlight,
        Defending,
        SaveAttempt,
        PastKeeper,
        Result
    }

    private const int DefenseDuration = 5;
    // The run-up takes ten frames and the planted swing two more at 30 fps.
    private const float RunUpDuration = 10f / 30f;
    private const float ContactDelay = 12f / 30f;

    [SerializeField] private Stadium stadium;
    [SerializeField] private CanvasUI hud;
    [SerializeField] private CameraAction cameraAction;
    [SerializeField] private MatchSetup setup;
    [SerializeField] private PlayerPool roster = new PlayerPool();

    private readonly int[] scores = new int[2];
    private GameSetting setting;
    private TurnPhase phase;
    private int turn;
    private int attacker;
    private int keeper;
    private Vector3 shotTarget;
    private float shotPower;
    private double runUpStartTime;
    private Vector3 lastBallPosition;
    private readonly SaveAttempt attempt = new SaveAttempt();
    private float initialDistance;
    private double deadline;

    public GameSetting GetSetting()
    {
        return setting;
    }

    public bool GetCanShoot()
    {
        return phase == TurnPhase.Aiming;
    }

    public bool GetCanDefend()
    {
        return phase == TurnPhase.Defending;
    }

    public bool GetBallInFlight()
    {
        return phase == TurnPhase.InFlight || phase == TurnPhase.PastKeeper;
    }

    public override void Init(ResourceGroup resources)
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
        if (cameraAction != null)
        {
            cameraAction.DefenderReady += BeginDefense;
        }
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
        cameraAction?.ResetForTurn();
        stadium.ResetBall();
        attempt.Reset();
        roster.AssignRoles(attacker, keeper);
        phase = TurnPhase.Aiming;
        hud.ShowTurn(setting.GetStageIndex() + 1, scores[0], scores[1], attacker + 1, keeper + 1, roster.GetLocalRole());
    }

    public override void Tick()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (phase == TurnPhase.RunUp || phase == TurnPhase.Swing)
        {
            AdvanceKick();
        }
        else if (phase == TurnPhase.Defending)
        {
            AdvanceDefense();
        }
        else if (phase == TurnPhase.SaveAttempt)
        {
            AdvanceSave();
        }
        if (GetCanShoot() || GetCanDefend())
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
        shotTarget = target;
        shotPower = Mathf.Clamp01(power);
        shooter.SetInputActive(false);
        runUpStartTime = Time.timeAsDouble;
        phase = TurnPhase.RunUp;
        hud.ShowAim(false);
        shooter.GetView()?.BeginRunUp(stadium.GetBallRigidbody().position, target, stadium.GetBallRadius());
        cameraAction?.BeginRunUp(stadium, shooter.transform, roster.GetKeeper().transform);
    }

    private void AdvanceKick()
    {
        // Keep the shot on the match clock even if the player's Animator is disabled.
        float elapsed = (float)(Time.timeAsDouble - runUpStartTime);
        PlayerView view = roster.GetAttacker().GetView();
        if (phase == TurnPhase.RunUp)
        {
            float progress = Mathf.Clamp01(elapsed / RunUpDuration);
            view?.SetRunUpProgress(progress);
            cameraAction?.SetRunUpProgress(progress);
            if (elapsed < RunUpDuration)
            {
                return;
            }
            phase = TurnPhase.Swing;
        }

        if (elapsed < ContactDelay)
        {
            view?.SetSwingProgress(Mathf.InverseLerp(RunUpDuration, ContactDelay, elapsed));
            return;
        }

        lastBallPosition = stadium.GetBallRigidbody().position;
        stadium.Kick(shotTarget, shotPower);
        phase = TurnPhase.InFlight;
        initialDistance = Vector3.Dot(lastBallPosition - shotTarget, stadium.GetIntoField());
        deadline = Time.timeAsDouble + 2d;
        view?.PlayFollowThrough();
        cameraAction?.BeginFlight(lastBallPosition);
    }

    private void BeginDefense()
    {
        if (phase != TurnPhase.InFlight)
        {
            return;
        }

        attempt.Hold(stadium.GetBallRigidbody());
        phase = TurnPhase.Defending;
        deadline = Time.timeAsDouble + DefenseDuration;
        PlayerController goalie = roster.GetKeeper();
        goalie.SetInputActive(true);
        bool local = goalie.GetIsLocal();
        hud.ShowDefense(stadium, local, DefenseDuration);
        ShowStatus(local ? "Click a spot in the goal. Hold and release Space to set your reach." :
            "The goalkeeper is choosing a save.");
    }

    private void AdvanceDefense()
    {
        double remaining = deadline - Time.timeAsDouble;
        if (remaining > 0d)
        {
            hud.SetDefenseTime(Mathf.CeilToInt((float)remaining));
            return;
        }

        phase = TurnPhase.SaveAttempt;
        var goalie = roster.GetKeeper();
        goalie.SetInputActive(false);
        hud.HideDefense();
        DefenderController defense = roster.GetDefense();
        attempt.Begin(stadium, goalie, defense, shotTarget, shotPower);
        cameraAction?.FrameSave(attempt.GetSaved() ? shotTarget : defense.GetTarget(), shotTarget);
        ShowStatus(GetEnergySummary());
    }

    private string GetEnergySummary()
    {
        int attack = Mathf.RoundToInt(shotPower * 100f);
        int defense = Mathf.RoundToInt(roster.GetDefense().GetPower() * 100f);
        return $"Shot {attack}%    /    Defense {defense}%";
    }

    private void AdvanceSave()
    {
        if (!attempt.Tick(roster.GetKeeper()))
        {
            return;
        }
        if (attempt.GetSaved())
        {
            FinishShot(false);
            return;
        }
        lastBallPosition = stadium.GetBallRigidbody().position;
        phase = TurnPhase.PastKeeper;
        deadline = Time.timeAsDouble + 2d;
    }

    private void ShowStatus(string message)
    {
        hud.ShowStatus(setting.GetStageIndex() + 1, scores[0], scores[1], attacker + 1, keeper + 1, message);
    }

    private void FinishShot(bool goal)
    {
        if (goal)
        {
            scores[attacker / roster.GetTeamSize()]++;
        }
        string result = goal ? "Goal!" : attempt.GetSaved() ? "Saved!" : "No goal";
        ShowStatus(result + "     " + GetEnergySummary());
        phase = TurnPhase.Result;
        deadline = Time.timeAsDouble + 0.9d;
        roster.EndTurn();
        cameraAction?.EndShot();
    }

    public override void FixedTick()
    {
        if (GetBallInFlight())
        {
            Vector3 position = stadium.GetBallRigidbody().position;
            if (phase == TurnPhase.InFlight && (cameraAction == null || !cameraAction.GetIsTrackingShot()))
            {
                // A match without a camera still gives the keeper the same input window.
                Vector3 goal = stadium.GetGoalPoint(Vector2.one * 0.5f);
                float remaining = Vector3.Dot(position - goal, stadium.GetIntoField());
                if (remaining <= initialDistance * 0.25f)
                {
                    BeginDefense();
                    return;
                }
            }
            bool goalScored = stadium.CrossedGoalLine(lastBallPosition, position);
            lastBallPosition = position;
            if (goalScored || Time.timeAsDouble >= deadline)
            {
                FinishShot(goalScored);
            }
        }
        else if (phase == TurnPhase.Result && Time.timeAsDouble >= deadline)
        {
            turn = (turn + 1) % roster.GetCount();
            BeginTurn();
        }
    }

    public override void Shutdown()
    {
        phase = TurnPhase.Idle;
        if (cameraAction != null)
        {
            cameraAction.DefenderReady -= BeginDefense;
            cameraAction.ResetForTurn();
        }
        attempt.Reset();
        if (hud != null)
        {
            hud.HideDefense();
        }
        if (stadium != null && stadium.GetBallRigidbody() != null)
        {
            stadium.ResetBall();
        }
        roster.Shutdown();
    }
}
