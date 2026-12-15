using OutwardGameSettings.Events.Publishers;

namespace OutwardGameSettings.Events
{
    public static class EventBusRegister
    {
        public static void RegisterEvents()
        {
            EnchantmentEventsPublisher.Register();
            EnemyWaveEventsPublisher.Register();
            SeasonEventsPublisher.Register();
        }
    }
}
