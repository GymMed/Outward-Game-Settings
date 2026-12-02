using OutwardGameSettings.Utility.Enemies.Loot.Models;

namespace OutwardGameSettings.Utility.Enemies.Loot.Interfaces
{
    public interface IWeaponDropPolicy
    {
        bool ShouldDropWeapon(WeaponDropContext context);
    }
}
