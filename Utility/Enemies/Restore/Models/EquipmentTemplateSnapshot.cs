using SideLoader;

namespace OutwardGameSettings.Utility.Enemies.Restore.Models
{
    /// <summary>
    /// Snapshot of preconfigured <see cref="SL_Character"/> equipment fields so restoration
    /// can MERGE saved entries without stripping original template state to null, and roll back
    /// on failure. Original model/visuals are never destroyed.
    /// </summary>
    public sealed class EquipmentTemplateSnapshot
    {
        public int? WeaponId;
        public int? ShieldId;
        public int? HelmetId;
        public int? ChestId;
        public int? BootsId;
        public int? BackpackId;

        public static EquipmentTemplateSnapshot Capture(SL_Character template)
        {
            if (template == null)
                return new EquipmentTemplateSnapshot();

            return new EquipmentTemplateSnapshot
            {
                WeaponId = template.Weapon_ID,
                ShieldId = template.Shield_ID,
                HelmetId = template.Helmet_ID,
                ChestId = template.Chest_ID,
                BootsId = template.Boots_ID,
                BackpackId = template.Backpack_ID
            };
        }

        public void Restore(SL_Character template)
        {
            if (template == null)
                return;

            template.Weapon_ID = WeaponId;
            template.Shield_ID = ShieldId;
            template.Helmet_ID = HelmetId;
            template.Chest_ID = ChestId;
            template.Boots_ID = BootsId;
            template.Backpack_ID = BackpackId;
        }
    }
}
