namespace SignQuest.Game
{
    /// <summary>The practice station: a 5-turn round over the book (raises "station:done" when finished).</summary>
    public sealed class StationSpot : Interactable
    {
        protected override string Source => "station";

        protected override void Run(GameContext ctx, GameFlows flows) => flows.Practice.OpenStation(null);
    }
}
