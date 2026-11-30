using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill
{
    /// <summary>Skill item id must be positive.</summary>
    public sealed class SkillIdValidRule : ISkillAttachRule
    {
        public bool IsSatisfied(SkillAttachContext context, out string reason)
        {
            reason = null;
            if (context == null)
            {
                reason = "null context";
                return false;
            }

            if (context.SkillItemId > 0)
                return true;

            reason = $"invalid skill item id {context.SkillItemId}";
            return false;
        }
    }
}
