namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface IEnemyDropItem
    {
        int ItemId { get; }
        int MinQty { get; }
        int MaxQty { get; }
        float Chance { get; }

        IEnemyDropItem Clone();
    }
}
