using OutwardGameSettings.Utility.Logging;
using OutwardGameSettings.Utility.Enemies.Restore.Contracts;
using OutwardGameSettings.Utility.Enemies.Restore.Models;
using OutwardGameSettings.Utility.Enemies.Restore.Rules.Skill;
using System.Collections.Generic;

namespace OutwardGameSettings.Utility.Enemies.Restore.Gates
{
    /// <summary>
    /// Composite skill-attach gate (OCP): ordered <see cref="ISkillAttachRule"/>s; first
    /// rejection wins. On rejection callers log an error and skip. Default instance; third
    /// parties can add rules or replace the gate (e.g. a 3rd-party workaround mod).
    /// </summary>
    public sealed class SkillAttachGate : ISkillAttachGate
    {
        private readonly List<ISkillAttachRule> _rules;

        public SkillAttachGate(IEnumerable<ISkillAttachRule> rules = null)
        {
            _rules = new List<ISkillAttachRule>(rules ?? DefaultRules());
        }

        public static IEnumerable<ISkillAttachRule> DefaultRules()
        {
            yield return new SkillIdValidRule();
            yield return new SkillTypeRule();
            yield return new SkillKnowledgeReadyRule();
            yield return new NotAlreadyLearnedRule();
            yield return new AIAttachableRule();
            yield return new CastableSkillRule();
        }

        public IReadOnlyList<ISkillAttachRule> Rules => _rules;

        public void AddRule(ISkillAttachRule rule)
        {
            if (rule != null) _rules.Add(rule);
        }

        public SkillAttachDecision Evaluate(SkillAttachContext context)
        {
            if (context == null)
                return SkillAttachDecision.Reject("null context");

            foreach (ISkillAttachRule rule in _rules)
            {
                bool ok;
                string reason;
                try
                {
                    ok = rule.IsSatisfied(context, out reason);
                }
                catch (System.Exception ex)
                {
                    // A rule must never crash attachment; report and reject.
                    LogService.LogException(ex, $"Skill attach rule {rule.GetType().Name} threw");
                    return SkillAttachDecision.Reject($"rule {rule.GetType().Name} threw: {ex.Message}");
                }

                if (!ok)
                    return SkillAttachDecision.Reject($"{rule.GetType().Name}: {reason}");
            }

            return SkillAttachDecision.Allow();
        }
    }
}
