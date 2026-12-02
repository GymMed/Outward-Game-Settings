namespace OutwardGameSettings.Utility.Enemies.Loot.Models
{
    public sealed class WeaponDropContext
    {
        public Character.Factions Faction { get; set; }
        public int WeaponItemId { get; set; }
        public int? DefaultWeaponItemId { get; set; }
        public bool IsRandomizedWeapon { get; set; }
        public int PartyGoldWorth { get; set; }
    }
}
