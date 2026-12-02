using OutwardGameSettings.Utility.Enemies.Defense.Stats;

namespace OutwardGameSettings.Utility.Enemies.Data
{
    public struct SkeletonTypeData
    {
        public int Health;
        public int HelmetId;
        public int ChestId;
        public int BootsId;
        public EnemyDefensiveStats DefensiveStats;

        public SkeletonTypeData(
            int health = 100,
            int helmetId = 3200031,
            int chestId = 3200030,
            int bootsId = 3200032,
            EnemyDefensiveStats defensiveStats = null)
        {
            Health = health;
            HelmetId = helmetId;
            ChestId = chestId;
            BootsId = bootsId;
            DefensiveStats = defensiveStats;
        }
    }
}
