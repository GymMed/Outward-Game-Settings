namespace OutwardGameSettings.Utility.Enemies.Restore.Models
{
/// <summary>Context for evaluating whether a saved equipment entry may be restored.</summary>
public sealed class EquipmentRestoreContext
{
    public EquipmentSlot.EquipmentSlotIDs Slot;
    public int ItemId;
    public string RecordUid;

    /// <summary>Owning character; may be null at template time.</summary>
    public Character Character;

    /// <summary>Generated instance to equip; may be null when only a prefab is available.</summary>
    public global::Equipment Equipment;

    /// <summary>Prefab looked up by id; may be null if unavailable.</summary>
    public Item Prefab;
}
}
