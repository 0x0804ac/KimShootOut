using System;
using UnityEngine;
using ShootOut.Core;
using ShootOut.Core.Resources;
using GameSetting = ShootOut.Core.GameSetting;


internal interface IPenaltyRound
{
    bool GetCanShoot();
    bool GetCanDefend();
    bool GetAttackExpired();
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
        Clash,
        Knockback,
        PastKeeper,
        Result
    }

    private const int AttackDuration = 20;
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
    private readonly GoalClash clash = new GoalClash();
    private bool saved;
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

    public bool GetAttackExpired()
    {
        return GetCanShoot() && Time.timeAsDouble >= deadline;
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
        saved = false;
        deadline = Time.timeAsDouble + AttackDuration;
        hud.ShowTurn(setting.GetStageIndex() + 1, scores[0], scores[1], attacker + 1, keeper + 1, roster.GetLocalRole());
        hud.SetAttackTime(AttackDuration);
    }

    public override void Tick()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (phase == TurnPhase.Aiming)
        {
            hud.SetAttackTime(Mathf.Max(0, Mathf.CeilToInt((float)(deadline - Time.timeAsDouble))));
        }
        else if (phase == TurnPhase.RunUp || phase == TurnPhase.Swing)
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
        else if (phase == TurnPhase.Clash)
        {
            AdvanceClash();
        }
        else if (phase == TurnPhase.Knockback && clash.TickKnockback())
        {
            FinishShot(stadium.CrossedGoalLine(lastBallPosition, stadium.GetBallRigidbody().position));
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
        roster.GetKeeper().SetInputActive(false);
        roster.GetKeeper().GetView()?.SetMovement(Vector3.zero);
        hud.HideAttackTime();
        ShowStatus("Shot committed");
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

        attempt.BeginApproach(stadium, roster.GetKeeper());
        phase = TurnPhase.Defending;
        deadline = Time.timeAsDouble + DefenseDuration;
        PlayerController goalie = roster.GetKeeper();
        goalie.SetInputActive(true);
        bool local = goalie.GetIsLocal();
        hud.ShowDefense(local, DefenseDuration);
        if (attempt.GetCentral())
        {
            ShowStatus(local ? "Hold and release Space to set your approach speed. Stay ready to block." :
                "The goalkeeper is preparing to block.");
        }
        else
        {
            ShowStatus(local ? "Hold and release Space to set jump power. The keeper follows the shot." :
                "The goalkeeper is charging a jump.");
        }
    }

    private void AdvanceDefense()
    {
        double remaining = deadline - Time.timeAsDouble;
        attempt.SetChargeProgress(1f - (float)(remaining / DefenseDuration));
        if (remaining > 0d)
        {
            hud.SetDefenseTime(Mathf.CeilToInt((float)remaining));
            return;
        }

        phase = TurnPhase.SaveAttempt;
        var goalie = roster.GetKeeper();
        goalie.SetInputActive(false);
        hud.HideDefense();
        attempt.Begin(goalie, shotTarget, roster.GetDefensePower());
        cameraAction?.FrameSave(shotTarget);
        ShowStatus(GetEnergySummary());
    }

    private string GetEnergySummary()
    {
        int attack = Mathf.RoundToInt(shotPower * 100f);
        int defense = Mathf.RoundToInt(roster.GetDefensePower() * 100f);
        return $"Shot {attack}%    /    Defense {defense}%";
    }

    private void AdvanceSave()
    {
        switch (attempt.Tick(roster.GetKeeper()))
        {
            case SaveResult.Rebound:
                saved = true;
                FinishShot(false);
                break;
            case SaveResult.Clash:
                phase = TurnPhase.Clash;
                clash.Begin(roster, stadium, hud, cameraAction);
                break;
            case SaveResult.Miss:
                lastBallPosition = stadium.GetBallRigidbody().position;
                phase = TurnPhase.PastKeeper;
                deadline = Time.timeAsDouble + 2d;
                break;
        }
    }

    private void AdvanceClash()
    {
        SaveResult result = clash.Tick();
        if (result == SaveResult.Rebound)
        {
            attempt.Rebound();
            saved = true;
            FinishShot(false);
        }
        else if (result == SaveResult.Miss)
        {
            phase = TurnPhase.Knockback;
            lastBallPosition = stadium.GetBallRigidbody().position;
            ShowStatus("Breakthrough!");
        }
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
        string result = goal ? "Goal!" : saved ? "Saved!" : "No goal";
        ShowStatus(result + "     " + GetEnergySummary());
        phase = TurnPhase.Result;
        deadline = Time.timeAsDouble + 0.9d;
        roster.GetKeeper().GetView()?.BeginLanding(stadium.GetKeeperSpot().y);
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
            hud.HideClash();
            hud.HideAttackTime();
        }
        if (stadium != null && stadium.GetBallRigidbody() != null)
        {
            stadium.ResetBall();
        }
        roster.Shutdown();
    }
}
