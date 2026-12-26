using UnityEngine;

// The keeper has already reached the block pose. Hold contact while the camera turns.
internal sealed class GoalClash
{
    private const float Settle = 0.46f;
    private const float Duration = 4f;
    private const float FlyBackTime = 0.64f;
    private const int LeadToWin = 10;

    private PlayerPool roster;
    private CanvasUI hud;
    private CameraAction camera;
    private Rigidbody ball;
    private PlayerController keeper;
    private Vector3 intoField;
    private Vector3 ballStart;
    private Vector3 keeperStart;
    private Vector3 brace;
    private Vector3 push;
    private double started;
    private int lead;
    private bool accepting;
    private float pulse;

    internal void Begin(PlayerPool players, Stadium stadium, CanvasUI canvas, CameraAction action)
    {
        roster = players;
        hud = canvas;
        camera = action;
        keeper = roster.GetKeeper();
        ball = stadium.GetBallRigidbody();
        intoField = stadium.GetIntoField();
        ballStart = ball.position;
        brace = keeper.transform.position;
        lead = 0;
        pulse = 0f;
        accepting = false;
        started = Time.timeAsDouble;
        camera?.BeginClash(ballStart);
        hud.ShowClash(roster.GetLocalRole(), Duration);
    }

    internal SaveResult Tick()
    {
        float time = (float)(Time.timeAsDouble - started);
        if (time < Settle)
        {
            keeper.GetView()?.SetClashPose(ballStart, Mathf.SmoothStep(0f, 7f, time / Settle));
            return SaveResult.Moving;
        }
        if (!accepting)
        {
            roster.SetClashInput(true);
            accepting = true;
        }

        float elapsed = time - Settle;
        bool attack = roster.GetAttacker().ReadClashTap(elapsed);
        bool block = keeper.ReadClashTap(elapsed);
        lead += (attack ? 1 : 0) - (block ? 1 : 0);
        pulse = attack || block ? 1f : Mathf.Max(0f, pulse - Time.deltaTime * 7f);
        float balance = (float)lead / LeadToWin;
        float tension = 0.016f * Mathf.Sin(elapsed * 29f) + 0.012f * pulse;
        Vector3 offset = -intoField * (balance * 0.22f + tension);
        SetPair(keeper, brace + offset, ballStart + offset, 7f - balance * 12f);
        camera?.SetClashPressure(balance, pulse);
        hud.SetClash(balance, Mathf.Max(0f, Duration - elapsed), attack, block);

        // Ties go to sudden death. A motionless tie is a held ball after one extra second.
        if (Mathf.Abs(lead) < LeadToWin && (elapsed < Duration || (lead == 0 && elapsed < Duration + 1f)))
        {
            return SaveResult.Moving;
        }
        roster.SetClashInput(false);
        hud.HideClash();
        if (lead <= 0)
        {
            return SaveResult.Rebound;
        }

        started = Time.timeAsDouble;
        keeperStart = keeper.transform.position;
        ballStart = ball.position;
        push = -intoField * 2.08f;
        camera?.BeginKnockback();
        return SaveResult.Miss;
    }

    internal bool TickKnockback()
    {
        float t = Mathf.Clamp01((float)(Time.timeAsDouble - started) / FlyBackTime);
        float travel = t * (2f - t);
        Vector3 offset = push * travel + Vector3.up * (0.30f * 4f * t * (1f - t));
        SetPair(keeper, keeperStart + offset, ballStart + offset, -36f * travel);
        return t >= 1f;
    }

    private void SetPair(PlayerController player, Vector3 position, Vector3 point, float lean)
    {
        player.transform.position = position;
        ball.position = point;
        ball.transform.position = point;
        player.GetView()?.SetClashPose(point, lean);
    }
}
