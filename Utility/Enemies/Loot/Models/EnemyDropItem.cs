using OutwardGameSettings.Utility.Enemies.Loot.Interfaces;

namespace OutwardGameSettings.Utility.Enemies.Loot.Models
{
    public sealed class EnemyDropItem : IEnemyDropItem
    {
        public int ItemId { get; }
        public int MinQty { get; }
        public int MaxQty { get; }
        /// <summary>Chance/weight for random groups. Ignored for GuaranteedAll.</summary>
        public float Chance { get; }

        public EnemyDropItem(int itemId, int minQty = 1, int maxQty = 1, float chance = -1f)
        {
            ItemId = itemId;
            MinQty = minQty < 1 ? 1 : minQty;
            MaxQty = maxQty < MinQty ? MinQty : maxQty;
            Chance = chance;
        }

        public IEnemyDropItem Clone()
        {
            return new EnemyDropItem(ItemId, MinQty, MaxQty, Chance);
        }
    }
}
