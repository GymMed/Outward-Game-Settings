using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OutwardGameSettings.Utility.Enemies.AI.Effects
{
    public class AIESpawnBullets : AIEffect
    {
        public override void PerformEffect(CharacterAI _owner, object[] _params)
        {
            base.PerformEffect(_owner, _params);
            if (!PhotonNetwork.isMasterClient)
                return;

            Character character = _owner?.Character;
            CharacterInventory inventory = character?.Inventory;
            if (inventory == null)
                return;

            const int bulletsId = 4400080;

            // Idempotent: bullets may be in pouch, bag, or other inventory containers.
            if (inventory.OwnsItem(bulletsId, 1))
                return;

            Item item = ResourcesPrefabManager.Instance.GenerateItem(bulletsId.ToString());
            if (item == null)
                return;

            inventory.GenerateItem(item, 5, false);
#if DEBUG
            OutwardGameSettings.LogMessage($"AIESpawnBullets@PerformEffect Bullets added to inventory uid='{character?.UID}'");
#endif
        }
    }
}
