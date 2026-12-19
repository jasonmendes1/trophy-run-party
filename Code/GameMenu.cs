public sealed partial class BoardGameManager
{
    public bool MenuOpen { get; private set; }
    float? previousSpeed;

    public void ToggleGameMenu()
    {
        if(MenuOpen) { CloseGameMenu(); return; }
        if(Ceremony || Phase==TurnPhase.WaitingForPlayers) return;
        MenuOpen=true;
        if(!Networking.IsActive)
        {
            previousSpeed=Scene.TimeScale;
            Scene.TimeScale=0;
        }
    }

    void CloseGameMenu()
    {
        if(previousSpeed.HasValue) Scene.TimeScale=previousSpeed.Value;
        previousSpeed=null;
        MenuOpen=false;
    }

    public void ExitFromMenu()
    {
        CloseGameMenu();
        if(Networking.IsActive)
        {
            if(!Networking.IsHost || Phase==TurnPhase.WaitingForPlayers) Networking.Disconnect();
            return;
        }
        if(!Networking.IsHost) return;
        Challenge.Restore();
        Practice=false;
        DummySeat=Altar=-1;
        Mines=0;
        foreach(var player in Players) player.ResetMatch();
        Enter(TurnPhase.WaitingForPlayers);
    }
}
