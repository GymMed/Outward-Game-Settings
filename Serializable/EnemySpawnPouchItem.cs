using System;

namespace OutwardGameSettings.Serializable
{
    [Serializable]
    public class EnemySpawnPouchItem
    {
        public int ItemId;
        public int Quantity = 1;

        public EnemySpawnPouchItem Clone()
        {
            return new EnemySpawnPouchItem
            {
                ItemId = ItemId,
                Quantity = Quantity
            };
        }
    }
}
