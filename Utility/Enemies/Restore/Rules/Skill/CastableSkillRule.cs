using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill
{
    /// <summary>
    /// Cannot attach a skill that can't be actively cast. Cosmetic skills can't be used;
    /// passive skills can't be actively cast (they must not get an <c>AIEUseSkill</c> wiring,
    /// which would attempt to cast them and can crash). Policy via rule (OCP).
    /// </summary>
    public sealed class CastableSkillRule : ISkillAttachRule
    {
        public bool IsSatisfied(SkillAttachContext context, out string reason)
        {
            reason = null;
            global::Skill skill = context?.Skill;
            if (skill == null)
            {
                reason = "null skill";
                return false;
            }

            if (skill.IsCosmetic)
            {
                reason = $"skill {skill.ItemID} IsCosmetic=true cannot be attached";
                return false;
            }

            if (skill.IsPassive)
            {
                reason = $"skill {skill.ItemID} IsPassive=true cannot be actively cast";
                return false;
            }

            return true;
        }
    }
}
