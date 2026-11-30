using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Contracts
{
/// <summary>Single skill-attach rule (SRP, OCP).</summary>
public interface ISkillAttachRule
{
    bool IsSatisfied(SkillAttachContext context, out string reason);
}
}
