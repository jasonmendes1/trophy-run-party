public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public int AwardIndex { get; private set; }
    public bool Ceremony => Phase is TurnPhase.Bonus or TurnPhase.Finished;
    public string AwardName => AwardIndex switch { 0=>"Coin Hoarder", 1=>"Minigame Champion", _=>"Unlucky Magnet" };
    public IEnumerable<PartyPlayerState> Standings => Players.OrderByDescending(p=>p.Trophies)
        .ThenByDescending(p=>p.Coins).ThenByDescending(p=>p.MinigameWins).ThenBy(p=>p.Seat);
    public int Rank(PartyPlayerState p) => 1+Players.Count(x=>x.Trophies>p.Trophies ||
        (x.Trophies==p.Trophies && (x.Coins>p.Coins || (x.Coins==p.Coins && x.MinigameWins>p.MinigameWins))));

    int Metric(PartyPlayerState p) => AwardIndex switch { 0=>p.Coins, 1=>p.MinigameWins, _=>p.DamageTaken };
    [Sync(SyncFlags.FromHost)] public int BonusWinners { get; private set; }
    public bool WonBonus(PartyPlayerState p) => (BonusWinners & (1<<p.Seat))!=0;
    void RevealBonus(int index)
    {
        for(;index<3;index++)
        {
            AwardIndex=index;
            int best=Players.Max(Metric);
            if(best<=0) continue;
            var winners=Players.Where(p=>Metric(p)==best).ToArray();
            BonusWinners=0;
            foreach(var p in winners)
            {
                BonusWinners|=1<<p.Seat;
                p.Trophies++;
            }
            string units=index switch { 0=>"coins", 1=>best==1?"win":"wins", _=>"damage taken" };
            Result=string.Join("  •  ",winners.Select(p=>p.DisplayName))+$"   ·   {best} {units}";
            Enter(TurnPhase.Bonus);
            PlayCue("credit");
            return;
        }
        Enter(TurnPhase.Finished);
    }
}
