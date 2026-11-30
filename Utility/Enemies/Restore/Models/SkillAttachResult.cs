namespace OutwardGameSettings.Utility.Enemies.Restore.Models
{
/// <summary>Outcome of <c>EnemySkillsManager.SetSkill</c>.</summary>
public readonly struct SkillAttachResult
{
    public readonly bool Attached;
    public readonly string Reason;

    private SkillAttachResult(bool attached, string reason)
    {
        Attached = attached;
        Reason = reason;
    }

    public static SkillAttachResult Ok() => new SkillAttachResult(true, null);
    public static SkillAttachResult Fail(string reason) => new SkillAttachResult(false, reason);
    public static SkillAttachResult Skipped(string reason) => new SkillAttachResult(false, reason);
}
}
