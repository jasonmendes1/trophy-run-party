using System;

public sealed partial class BoardGameManager
{
    [Sync(SyncFlags.FromHost)] public int Pot { get; private set; }
    [Sync(SyncFlags.FromHost)] public int Contestants { get; private set; }
    public IEnumerable<PartyPlayerState> Fighters => Players.Where(p=>(Contestants & (1<<p.Seat))!=0);
    public bool Fighting => LocalPlayer!=null && Fighters.Contains(LocalPlayer);
    public const int Signals=5;
    public const float SignalTime=1.5f;
    public int Stake(PartyPlayerState rival) => Math.Min(5,Math.Min(CurrentPlayer.Coins,rival.Coins));

    [Rpc.Host]
    public void Duel(int seat)
    {
        if(Phase!=TurnPhase.PickDuel || CurrentPlayer?.PlayerId!=Rpc.Caller.Id) return;
        var rival=Players.FirstOrDefault(p=>p.Seat==seat && p!=CurrentPlayer);
        if(seat==-1) { Advance(CurrentPlayer); return; }
        if(rival!=null && Stake(rival)>0) StartBattle(rival);
    }

    void StartBattle(PartyPlayerState rival)
    {
        var fighters=Players.Where(p=>rival==null || p==CurrentPlayer || p==rival).ToArray();
        if(fighters.Length<2 || fighters.All(p=>p.Coins==0))
        {
            Result="No contest • Need rivals and coins";
            Enter(TurnPhase.ResolvingTile);
            return;
        }
        int stake=rival==null ? 5 : Stake(rival);
        Contestants=Pot=Beat=0;
        foreach(var p in fighters)
        {
            Contestants |= 1<<p.Seat;
            int ante=Math.Min(p.Coins,stake);
            Pot+=ante;
            p.Coins-=ante;
            p.ResetChallenge();
        }
        Enter(TurnPhase.Battle);
        PlayCue("whistle");
    }

    [Rpc.Host]
    public void HitSignal(int beat,int input)
    {
        if(Phase!=TurnPhase.Battle || beat!=Beat || Beat==0 || input is <0 or >1 || Elapsed>=SignalTime) return;
        var p=Fighters.FirstOrDefault(x=>x.PlayerId==Rpc.Caller.Id);
        if(p==null || p.AnsweredBeat==Beat) return;
        p.AnsweredBeat=Beat;
        p.LastDelta=input==Signal ? 1 : 0;
        p.Points+=p.LastDelta;
    }

    void TickBattle()
    {
        if(Fighters.Count()>1)
        {
            if(Elapsed<(Beat==0 ? 2.5f : SignalTime)) return;
            if(Beat<Signals)
            {
                NextSignal();
                Started=Time.Now;
                return;
            }
        }
        var winners=Fighters.OrderByDescending(p=>p.Points).ToArray();
        if(winners.Length==0) { Bank+=Pot; Result="Unclaimed pot moved to bank"; }
        else
        {
            int best=winners[0].Points;
            winners=winners.TakeWhile(p=>p.Points==best).ToArray();
            foreach(var p in winners) p.Coins+=Pot/winners.Length;
            Bank+=Pot%winners.Length;
            if(winners.Length==1) winners[0].MinigameWins++;
            Result=winners.Length==1 ? $"{winners[0].DisplayName} wins {Pot} coins"
                : $"Tie • {Pot/winners.Length} coins each • {Pot%winners.Length} to bank";
        }
        Pot=Contestants=0;
        PlayCue("payout");
        Enter(TurnPhase.ResolvingTile);
    }
}
