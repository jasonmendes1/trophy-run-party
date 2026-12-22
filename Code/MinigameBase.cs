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
    public override string Goal => "First correct answer wins a point and a coin";
    public override string Controls => "WASD  ·  Arrow keys";
    public override int Score(int prompt,int input) => input==prompt ? 1 : 0;
    public override List<PlayerScore> GetPlacements() =>
        base.GetPlacements().Select(score=>score with { Coins=score.Points }).ToList();
}

public sealed class FuseWatch : MinigameBase
{
    public FuseWatch(BoardGameManager match) : base(match) {}
    public override string Name => "Fuse Watch";
    public override string Goal => "Grab coins first";
    public override string Controls => "Space • First grab wins the coin • Mines −1";
    public override int Score(int prompt,int input) => input==1 && prompt==1 ? 1 : -1;
}
