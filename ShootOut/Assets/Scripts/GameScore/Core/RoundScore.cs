using System;

namespace ShootOut.GameScore
{
    [Serializable]
    public sealed class RoundScore
    {
        private readonly int roundNumber;
        private EShotResult homeResult;
        private EShotResult awayResult;

        internal RoundScore(int roundNumber)
        {
            if (roundNumber <= 0)
            {
                throw new ArgumentOutOfRangeException("Invalid round number:", nameof(roundNumber));
            }

            this.roundNumber = roundNumber;
            homeResult = EShotResult.Pending;
            awayResult = EShotResult.Pending;
        }

        public int GetRoundNumber()
        {
            return roundNumber;
        }

        public EShotResult GetHomeResult()
        {
            return homeResult;
        }

        public EShotResult GetAwayResult()
        {
            return awayResult;
        }

        public EShotResult GetResult(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    return homeResult;
                case ETeam.Away:
                    return awayResult;
                default:
                    throw new ArgumentOutOfRangeException(nameof(team));
            }
        }

        public bool IsCompletedRound()
        {
            return homeResult.IsCompleted() && awayResult.IsCompleted();
        }

        internal bool TryRecord(ETeam team, EShotResult result, out bool shotFinished, out bool scored)
        {
            shotFinished = false;
            scored = false;

            if (!team.IsValid())
            {
                return false;
            }

            EShotResult currentResult = GetResult(team);
            if (!currentResult.CanRecord(result))
            {
                return false;
            }

            setResult(team, result);
            shotFinished = result.IsCompleted();
            scored = result == EShotResult.Goal;
            return true;
        }

        private void setResult(ETeam team, EShotResult result)
        {
            switch (team)
            {
                case ETeam.Home:
                    homeResult = result;
                    return;
                case ETeam.Away:
                    awayResult = result;
                    return;
                default:
                    return;
            }
        }
    }
}
