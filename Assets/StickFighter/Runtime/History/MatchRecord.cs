using System;

namespace StickFighter
{
    [Serializable]
    public sealed class MatchRecord
    {
        public string id;
        public long timestamp;
        public string dateString;
        public string mode;
        public string opponent;
        public string outcome;
        public float durationSeconds;
        public int playerHpPercent;
        public int opponentHpPercent;
        public int maxCombo;
        public int damageDealt;
        public int guardBlocks;
        public int coinsEarned;

        public MatchRecord() { }

        public MatchRecord(string id, string mode, string opponent, string outcome, float durationSeconds,
            int playerHpPercent, int opponentHpPercent, int maxCombo, int damageDealt, int guardBlocks, int coinsEarned)
        {
            this.id = id ?? ("M" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            this.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            this.dateString = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            this.mode = mode ?? "VS COMPUTER";
            this.opponent = opponent ?? "Bot";
            this.outcome = outcome ?? "VICTORY";
            this.durationSeconds = durationSeconds;
            this.playerHpPercent = playerHpPercent;
            this.opponentHpPercent = opponentHpPercent;
            this.maxCombo = maxCombo;
            this.damageDealt = damageDealt;
            this.guardBlocks = guardBlocks;
            this.coinsEarned = coinsEarned;
        }
    }
}
