namespace OutwardGameSettings.Utility.Enemies.Restore.Models
{
/// <summary>Result of an <see cref="ISkillAttachGate"/> evaluation.</summary>
public readonly struct SkillAttachDecision
{
    public readonly bool CanAttach;
    public readonly string Reason;

    private SkillAttachDecision(bool canAttach, string reason)
    {
        CanAttach = canAttach;
        Reason = reason;
    }

    public static SkillAttachDecision Allow() => new SkillAttachDecision(true, null);
    public static SkillAttachDecision Reject(string reason) => new SkillAttachDecision(false, reason);
}
}
