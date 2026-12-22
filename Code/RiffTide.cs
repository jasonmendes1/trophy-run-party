using System;

public record struct RiffNote(float Time,int Mask,float Length);
public enum RiffGrade { None, Perfect, Good, Hold, Held, Dropped, Miss, OffBeat }
public record struct RiffState(int Next,int Keys,int Partial,int Combo,RiffGrade Grade,float At)
{
    public int Multiplier => Math.Min(4,1+Combo/8);
}

public sealed class RiffTide : MinigameBase
{
    public RiffTide(BoardGameManager match) : base(match) {}
    public override string Name => "Riff Tide";
    public override string Goal => "Hit the notes as they cross the rings!";
    public override string Controls => "1–5   ·   Press pairs together   ·   Hold long notes";
    public override int Duration => 35;
    public override int Score(int prompt,int input) => 0;

    // Eight steps per bar at 120 BPM. Adjacent digits form a chord, dashes extend a note.
    // Art/riff.mjs reads these same bars to render the backing track.
    static readonly string[] Bars = {
        "1 . 2 . 3 . 2 .", "1 . 3 4 5 - - .",
        "5 . 4 . 3 2 3 .", "2 . 1 . 13 . 13 .",
        "1 2 3 . 4 . 3 2", "1 - - . 3 4 5 .",
        "24 . 2 . 24 . 3 4", "5 - - . 4 3 2 .",
        "13 . 13 . 2 3 4 .", "35 . 5 4 3 - - .",
        "1 . 1 2 3 . 24 .", "2 3 4 5 4 3 2 .",
        "13 . 2 3 24 . 3 4", "35 . 5 4 3 2 1 .",
        "1 2 3 4 5 . 35 .", "24 . 13 . 1 - - -"
    };
    public static readonly RiffNote[] Notes=BuildChart();
    static RiffNote[] BuildChart()
    {
        var steps=string.Join(" ",Bars).Split(' ');
        var notes=new List<RiffNote>();
        for(int i=0;i<steps.Length;i++)
        {
            if(steps[i] is "." or "-") continue;
            int mask=0, end=i;
            foreach(char key in steps[i]) mask|=1<<(key-'1');
            while(end+1<steps.Length && steps[end+1]=="-") end++;
            notes.Add(new(2+i*.25f,mask,(end-i)*.25f));
        }
        return notes.ToArray();
    }

    const float Window=.12f;
    public static void Advance(PartyPlayerState player,float now,int keys)
    {
        var s=player.Riff;
        int pressed=keys & ~s.Keys;
        s.Keys=keys;
        void Judge(RiffGrade grade,int points)
        {
            s.Grade=grade;
            s.At=now;
            player.Points+=points*s.Multiplier;
            s.Combo=points==0 ? 0 : s.Combo+1;
            s.Next++;
            s.Partial=0;
        }
        while(s.Next<Notes.Length)
        {
            var n=Notes[s.Next];
            float offset=now-n.Time;
            if(s.Partial==n.Mask)
            {
                if(offset>=n.Length-.055f) Judge(RiffGrade.Held,175);
                else if((keys & n.Mask)!=n.Mask) Judge(RiffGrade.Dropped,0);
                else break;
            }
            else if(offset>Window) Judge(RiffGrade.Miss,0);
            else
            {
                if(pressed==0) break;
                if(offset < -Window || (pressed & ~n.Mask)!=0)
                {
                    s.Combo=0;
                    s.Grade=RiffGrade.OffBeat;
                    s.At=now;
                    break;
                }
                s.Partial=(s.Partial | pressed) & keys;
                if(s.Partial!=n.Mask) break;
                if(n.Length>0) { s.Grade=RiffGrade.Hold; s.At=now; }
                else
                {
                    bool perfect=Math.Abs(offset)<=.055f;
                    Judge(perfect?RiffGrade.Perfect:RiffGrade.Good,(perfect?100:60)*(n.Mask==(n.Mask & -n.Mask)?1:2));
                }
                break;
            }
        }
        if(player.Riff!=s) player.Riff=s;
    }
}

public sealed partial class BoardGameManager
{
    static readonly string[] Frets={"1","2","3","4","5"};
    internal int LocalFrets {get; private set;}
    void ReadFrets()
    {
        int keys=0;
        for(int i=0;i<5;i++)
            if(!MenuOpen && Input.Keyboard.Down(Frets[i])) keys|=1<<i;
        if(keys==LocalFrets) return;
        LocalFrets=keys;
        PlayFrets(Started,Elapsed,keys);
    }

    // Give remote input time to arrive before expiring notes. Never accept arbitrary scores.
    const float InputGrace=.18f;
    [Rpc.Host]
    public void PlayFrets(float start,float time,int keys)
    {
        if(Phase!=TurnPhase.ActiveMatch || Challenge.GameMode is not RiffTide ||
           start!=Started || keys is <0 or >31 || !float.IsFinite(time)) return;
        var player=Players.FirstOrDefault(p=>p.PlayerId==Rpc.Caller.Id);
        if(player==null) return;
        RiffTide.Advance(player,Math.Clamp(time,Elapsed-InputGrace,Elapsed),keys);
    }

    void TickRiff()
    {
        foreach(var player in Players)
            RiffTide.Advance(player,Elapsed-(player==LocalPlayer?0:InputGrace),player.Riff.Keys);
    }
}
