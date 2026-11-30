using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Contracts
{
/// <summary>Gate deciding if a saved equipment entry may be restored.</summary>
public interface IEquipmentRestoreGate
{
    EquipmentRestoreDecision Evaluate(EquipmentRestoreContext context);
}
}
