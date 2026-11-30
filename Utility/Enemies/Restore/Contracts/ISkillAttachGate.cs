using OutwardGameSettings.Utility.Enemies.Restore.Models;
namespace OutwardGameSettings.Utility.Enemies.Restore.Contracts
{
/// <summary>Gate deciding if a skill may be attached.</summary>
public interface ISkillAttachGate
{
    SkillAttachDecision Evaluate(SkillAttachContext context);
}
}
