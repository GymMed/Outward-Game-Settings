using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Contracts
{
/// <summary>Single restoration rule (SRP, OCP).</summary>
public interface IEquipmentRestoreRule
{
    bool IsSatisfied(EquipmentRestoreContext context, out string reason);
}
}
