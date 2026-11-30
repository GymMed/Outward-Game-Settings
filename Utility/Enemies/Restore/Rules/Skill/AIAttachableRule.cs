using OutwardGameSettings.Utility.Logging;

using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill
{
    /// <summary>
    /// AI-wiring gate: character must have <c>CharacterAI</c> + <c>AIStatesRoot</c> + <c>AISCombat</c>
    /// (otherwise <c>AttachSkillToAI</c> would NRE / can't wire a castable skill).
    /// </summary>
    public sealed class AIAttachableRule : ISkillAttachRule
    {
        public bool IsSatisfied(SkillAttachContext context, out string reason)
        {
            reason = null;
            Character character = context?.Character;
            if (character == null)
            {
                reason = "null character";
                return false;
            }

            CharacterAI characterAI;
            try { characterAI = character.GetComponentInChildren<CharacterAI>(); }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "GetComponentInChildren<CharacterAI> threw");
                reason = "CharacterAI lookup threw";
                return false;
            }

            if (characterAI == null)
            {
                reason = "missing CharacterAI";
                return false;
            }

            if (characterAI.AIStatesRoot == null)
            {
                reason = "missing AIStatesRoot";
                return false;
            }

            AISCombat combat;
            try { combat = characterAI.AIStatesRoot.GetComponentInChildren<AISCombat>(true); }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, "GetComponentInChildren<AISCombat> threw");
                reason = "AISCombat lookup threw";
                return false;
            }

            if (combat == null)
            {
                reason = "missing AISCombat";
                return false;
            }

            return true;
        }
    }
}
