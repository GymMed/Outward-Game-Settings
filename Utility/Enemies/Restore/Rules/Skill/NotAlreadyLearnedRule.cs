using OutwardGameSettings.Utility.Logging;

using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill
{
    /// <summary>Not already learned (distinct skip, not an error condition).</summary>
    public sealed class NotAlreadyLearnedRule : ISkillAttachRule
    {
        public bool IsSatisfied(SkillAttachContext context, out string reason)
        {
            reason = null;
            if (context == null || context.Skill == null)
                return true;

            try
            {
                CharacterSkillKnowledge knowledge = context.Character?.Inventory?.SkillKnowledge;
                if (knowledge != null && knowledge.IsItemLearned(context.SkillItemId))
                {
                    reason = "already learned";
                    return false;
                }
            }
            catch (System.Exception ex)
            {
                LogService.LogException(ex, $"IsItemLearned threw for skill={context.SkillItemId}");
                reason = "IsItemLearned threw";
                return false;
            }

            return true;
        }
    }
}
