using System;

public record struct PlayerScore(int Seat, int Points, int Place, int Coins);

public interface IMinigame
{
    string Name { get; }
    string Goal { get; }
    string Controls { get; }
    int Duration { get; }
    int Score(int prompt, int input);
    List<PlayerScore> GetPlacements();
}

public abstract class MinigameBase : IMinigame
{
    protected readonly BoardGameManager match;
    protected MinigameBase(BoardGameManager match) => this.match=match;
    public abstract string Name { get; }
    public abstract string Goal { get; }
    public abstract string Controls { get; }
    public virtual int Duration => 30;
    public abstract int Score(int prompt, int input);

    public virtual List<PlayerScore> GetPlacements()
    {
        var ranked=match.Players.OrderByDescending(p=>p.Points).ThenBy(p=>p.Seat).ToList();
        return ranked.Select(p=>{
            int place=1+ranked.Count(other=>other.Points>p.Points);
            int coins=p.Points==0 ? 0 : place switch { 1=>20, 2=>12, 3=>6, _=>3 };
            return new PlayerScore(p.Seat,p.Points,place,coins);
        }).ToList();
    }
}

public sealed class SignalRush : MinigameBase
{
    public static readonly (string Key, string ArrowKey, string Prompt)[] Directions =
    {
        ("a", "left", "← LEFT"), ("d", "right", "RIGHT →"),
        ("w", "up", "↑ UP"), ("s", "down", "↓ DOWN")
    };
    public SignalRush(BoardGameManager match) : base(match) {}
    public override string Name => "Signal Rush";
    public override string Goal => "Match the arrows";
    public override string Controls => "WASD  ·  Arrow keys";
    public override int Score(int prompt,int input) => input==prompt ? 1 : -1;
}

public sealed class FuseWatch : MinigameBase
{
    public FuseWatch(BoardGameManager match) : base(match) {}
    public override string Name => "Fuse Watch";
    public override string Goal => "Grab coins first";
    public int FirstValue => Math.Max(1,match.Players.Count()-1);
    public override string Controls => match.Players.Count()==1 ? "Space for coins  ·  Skip mines"
        : $"Space for coins  ·  First +{FirstValue}, last +0  ·  Mines −1";

    // Only validated grabs consume a place, in host arrival order.
    int nextValue;
    public void BeginBeat() => nextValue=FirstValue;
    public override int Score(int prompt,int input)
    {
        if(input!=1 || prompt!=1) return -1;
        int value=nextValue;
        nextValue=Math.Max(0,nextValue-1);
        return value;
    }
}
