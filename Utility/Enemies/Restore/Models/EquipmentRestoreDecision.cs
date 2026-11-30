namespace OutwardGameSettings.Utility.Enemies.Restore.Models
{
/// <summary>Result of an <see cref="IEquipmentRestoreGate"/> evaluation.</summary>
public readonly struct EquipmentRestoreDecision
{
    public readonly bool Allowed;
    public readonly string Reason;

    private EquipmentRestoreDecision(bool allowed, string reason)
    {
        Allowed = allowed;
        Reason = reason;
    }

    public static EquipmentRestoreDecision Allow() => new EquipmentRestoreDecision(true, null);
    public static EquipmentRestoreDecision Reject(string reason) => new EquipmentRestoreDecision(false, reason);
}
}
