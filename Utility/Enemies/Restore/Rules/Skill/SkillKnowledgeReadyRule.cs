using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill
{
    /// <summary>SkillKnowledge container must exist to attach to.</summary>
    public sealed class SkillKnowledgeReadyRule : ISkillAttachRule
    {
        public bool IsSatisfied(SkillAttachContext context, out string reason)
        {
            reason = null;
            Character character = context?.Character;
            if (character?.Inventory?.SkillKnowledge != null)
                return true;

            reason = "character.Inventory.SkillKnowledge is null";
            return false;
        }
    }
}
