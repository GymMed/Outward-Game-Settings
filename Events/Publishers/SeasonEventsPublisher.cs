using OutwardModsCommunicator.EventBus;

namespace OutwardGameSettings.Events.Publishers
{
    public static class SeasonEventsPublisher
    {
        public const string CustomSeasonStartBegin = "SeasonsManager@CustomSeason_Begin";
        public const string CustomSeasonStartEnd = "SeasonsManager@CustomSeason_End";

        public const string FoggySpiritsFogTransitionBegin = "FoggySpirits@FogTransition_Begin";
        public const string FoggySpiritsFogTransitionEnd = "FoggySpirits@FogTransition_End";

        public static void Register()
        {
            EventBus.RegisterEvent(OutwardGameSettings.GUID, CustomSeasonStartBegin, "Event is fired before a custom season becomes active.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, CustomSeasonStartEnd, "Event is fired after a custom season becomes active.");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, FoggySpiritsFogTransitionBegin, "Event is fired before a Foggy Spirits fog transition starts (thickening or thinning).");
            EventBus.RegisterEvent(OutwardGameSettings.GUID, FoggySpiritsFogTransitionEnd, "Event is fired after a Foggy Spirits fog transition completes.");
        }

        public static void SendCustomSeasonStartBegin(int seasonAreaId, int previousSeasonIndex, string previousSeasonName, string previousCustomSeasonName, int newSeasonIndex, string newSeasonName, string newCustomSeasonName, string reason)
        {
            EventPublishHelper.Publish(CustomSeasonStartBegin,
                ("seasonAreaId", seasonAreaId),
                ("previousSeasonIndex", previousSeasonIndex),
                ("previousSeasonName", previousSeasonName),
                ("previousCustomSeasonName", previousCustomSeasonName),
                ("newSeasonIndex", newSeasonIndex),
                ("newSeasonName", newSeasonName),
                ("newCustomSeasonName", newCustomSeasonName),
                ("reason", reason));
        }

        public static void SendCustomSeasonStartEnd(int seasonAreaId, int previousSeasonIndex, string previousSeasonName, string previousCustomSeasonName, int newSeasonIndex, string newSeasonName, string newCustomSeasonName, string reason)
        {
            EventPublishHelper.Publish(CustomSeasonStartEnd,
                ("seasonAreaId", seasonAreaId),
                ("previousSeasonIndex", previousSeasonIndex),
                ("previousSeasonName", previousSeasonName),
                ("previousCustomSeasonName", previousCustomSeasonName),
                ("newSeasonIndex", newSeasonIndex),
                ("newSeasonName", newSeasonName),
                ("newCustomSeasonName", newCustomSeasonName),
                ("reason", reason));
        }

        public static void SendFoggySpiritsFogTransitionBegin(float fromFog, float toFog, float durationSeconds, string reason, int direction, int steps)
        {
            EventPublishHelper.Publish(FoggySpiritsFogTransitionBegin,
                ("fromFog", fromFog),
                ("toFog", toFog),
                ("durationSeconds", durationSeconds),
                ("reason", reason),
                ("direction", direction),
                ("isThickening", direction > 0),
                ("isThinning", direction < 0),
                ("steps", steps));
        }

        public static void SendFoggySpiritsFogTransitionEnd(float fromFog, float toFog, float durationSeconds, string reason, int direction, bool interrupted)
        {
            EventPublishHelper.Publish(FoggySpiritsFogTransitionEnd,
                ("fromFog", fromFog),
                ("toFog", toFog),
                ("durationSeconds", durationSeconds),
                ("reason", reason),
                ("direction", direction),
                ("isThickening", direction > 0),
                ("isThinning", direction < 0),
                ("interrupted", interrupted));
        }
    }
}
