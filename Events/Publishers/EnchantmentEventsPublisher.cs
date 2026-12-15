using OutwardModsCommunicator.EventBus;

namespace OutwardGameSettings.Events.Publishers
{
    public static class EnchantmentEventsPublisher
    {
        public const string EnchantmentMenuTryEnchant = "EnchantmentMenu@TryEnchant";
        public const string EnchantmentTableDoneEnchantingFail = "EnchantmentTable@DoneEnchanting_Fail";
        public const string EnchantmentTableDoneEnchantingSuccess = "EnchantmentTable@DoneEnchanting_Success";
        public const string CharacterOnReceiveHitLearnedSkill = "Character@OnReceiveHit_LearnedSkill";

        public static void Register()
        {
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnchantmentMenuTryEnchant, "Event is firied before enchanting and before checking if prerequisites a valid", ("menu", typeof(EnchantmentMenu), "The enchantment menu instance that invoked the TryEnchant method."));
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnchantmentTableDoneEnchantingFail, "Event is firied after enchantment failiure.", ("table", typeof(EnchantmentTable)));
            EventBus.RegisterEvent(OutwardGameSettings.GUID, EnchantmentTableDoneEnchantingSuccess, "Event is firied after enchantment success.", ("table", typeof(EnchantmentTable)));
            EventBus.RegisterEvent(OutwardGameSettings.GUID, CharacterOnReceiveHitLearnedSkill, "Event is fired after killing enemy and learning skill.", ("skillId", typeof(int), "Provides int skill id."));
        }

        public static void SendTryEnchant(EnchantmentMenu enchantmentMenu)
        {
            EventPublishHelper.Publish(EnchantmentMenuTryEnchant, ("menu", enchantmentMenu));
        }

        public static void SendFailEnchanting(EnchantmentTable enchantmentTable)
        {
            EventPublishHelper.Publish(EnchantmentTableDoneEnchantingFail, ("table", enchantmentTable));
        }

        public static void SendSuccessEnchanting(EnchantmentTable enchantmentTable)
        {
            EventPublishHelper.Publish(EnchantmentTableDoneEnchantingSuccess, ("table", enchantmentTable));
        }

        public static void SendLearnedSkillOnKill(int skillId)
        {
            EventPublishHelper.Publish(CharacterOnReceiveHitLearnedSkill, ("skillId", skillId));
        }
    }
}
