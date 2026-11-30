using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill
{
    /// <summary>Generated item must actually BE a <see cref="Skill"/> ("certain type").</summary>
    public sealed class SkillTypeRule : ISkillAttachRule
    {
        public bool IsSatisfied(SkillAttachContext context, out string reason)
        {
            reason = null;
            if (context?.Skill != null)
                return true;

            reason = $"item {context?.SkillItemId} is not a Skill";
            return false;
        }
    }
}
