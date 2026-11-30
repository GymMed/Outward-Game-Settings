namespace OutwardGameSettings.Utility.Enemies.Restore.Models
{
/// <summary>Context for evaluating whether a skill may be attached to an AI character.</summary>
public sealed class SkillAttachContext
{
    public Character Character;
    public int SkillItemId;

    /// <summary>Generated skill; null if generation failed.</summary>
    public Skill Skill;

    /// <summary>True if a separate caller already determined it's not learned yet.</summary>
    public bool NotAlreadyLearned = true;
}
}
