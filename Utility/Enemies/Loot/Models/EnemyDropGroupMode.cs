namespace OutwardGameSettings.Utility.Enemies.Loot.Models
{
    public enum EnemyDropGroupMode
    {
        /// <summary>All items in the group are dropped.</summary>
        GuaranteedAll = 0,
        /// <summary>Exactly one item from the group is selected (equal or weighted), no empty roll unless configured.</summary>
        PickOneGuaranteed = 1,
        /// <summary>Random rolls with per-item chance/weight and optional no-drop weight.</summary>
        RandomChance = 2
    }
}
