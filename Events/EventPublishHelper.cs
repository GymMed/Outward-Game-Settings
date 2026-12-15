using OutwardModsCommunicator.EventBus;

namespace OutwardGameSettings.Events
{
    internal static class EventPublishHelper
    {
        public static void Publish(string eventName, params (string key, object value)[] values)
        {
            var payload = new EventPayload();
            if (values != null)
            {
                for (int i = 0; i < values.Length; i++)
                    payload[values[i].key] = values[i].value;
            }

            EventBus.Publish(OutwardGameSettings.GUID, eventName, payload);
        }
    }
}
