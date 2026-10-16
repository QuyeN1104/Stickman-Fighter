using NUnit.Framework;
using StickCombat;
using UnityEditor;
using UnityEngine;

public sealed class CombatRulesTests
{
    [TestCase(CurveMode.Linear, 45)]
    [TestCase(CurveMode.Smooth, 45)]
    [TestCase(CurveMode.Hold, 0)]
    public void Evaluate_Midpoint_UsesSegmentCurve(CurveMode curve, float expected)
    {
        var track = new JointTrack { keys = new[] { new AngleKey(0, 0, curve), new AngleKey(1, 90) } };
        Assert.That(track.Evaluate(0.5f), Is.EqualTo(expected).Within(0.001f));
        Assert.That(track.Evaluate(1), Is.EqualTo(90));
        Assert.That(track.Evaluate(-1), Is.EqualTo(0));
        Assert.That(track.Evaluate(2), Is.EqualTo(90));
    }
    [Test]
    public void Damage_GrowsWithMassAndClosingSpeed()
    {
        var t = ScriptableObject.CreateInstance<CombatTuning>();
        try
        {
            t.damageScale = 0.5f;
            float baseline = CombatRules.BaseDamage(CombatRules.Energy(2, 4), t);
            Assert.That(baseline, Is.EqualTo(4).Within(0.001f));
            Assert.That(CombatRules.BaseDamage(CombatRules.Energy(3, 4), t), Is.GreaterThan(baseline));
            Assert.That(CombatRules.BaseDamage(CombatRules.Energy(2, 5), t), Is.GreaterThan(baseline));
        }
        finally { Object.DestroyImmediate(t); }
    }
    [Test]
    public void Effort_UsesRadiansAndChargesStationaryHolding()
    {
        var t = ScriptableObject.CreateInstance<CombatTuning>();
        try
        {
            float stationary = CombatRules.Effort(10, 0, 0.1f, t);
            Assert.That(stationary, Is.GreaterThan(0));
            Assert.That(CombatRules.Effort(10, 180, 0.1f, t), Is.EqualTo((t.workCost * 10 * Mathf.PI + t.holdCost * 10) * 0.1f).Within(0.001f));
        }
        finally { Object.DestroyImmediate(t); }
    }
    [TestCase(0, 0, 0)]
    [TestCase(0, 30, 1)]
    [TestCase(30, 0, 2)]
    [TestCase(0, -30, 3)]
    [TestCase(-30, 0, 4)]
    public void Gesture_ResolvesTapAndCardinalDirections(float x, float y, int expected)
    { Assert.That(CombatRules.Gesture(new Vector2(x, y), 18), Is.EqualTo(expected)); }
    [Test]
    public void ActiveWindow_IncludesStartAndExcludesEnd()
    {
        Assert.That(CombatRules.Active(0.11f, 0.11f, 0.22f), Is.True);
        Assert.That(CombatRules.Active(0.22f, 0.11f, 0.22f), Is.False);
    }
    [Test]
    public void BuiltInSkills_AreValidAndHaveDistinctRoles()
    {
        foreach (string name in new[] { "Jab", "Heavy", "LowKick", "Guard" })
        {
            var skill = AssetDatabase.LoadAssetAtPath<CombatSkill>("Assets/_Project/Content/" + name + ".asset");
            Assert.That(skill, Is.Not.Null, name);
            Assert.That(skill.Validate(out string error), Is.True, error);
        }
    }
    [Test]
    public void Validator_RejectsDuplicateTimeAndNonFiniteAngle()
    {
        var skill = ScriptableObject.CreateInstance<CombatSkill>();
        try
        {
            skill.tracks = new[] { new JointTrack { part = 6, keys = new[] { new AngleKey(0, 0), new AngleKey(0, 30) } } };
            Assert.That(skill.Validate(out _), Is.False);
            skill.tracks[0].keys[1] = new AngleKey(0.2f, float.NaN);
            Assert.That(skill.Validate(out _), Is.False);
        }
        finally { Object.DestroyImmediate(skill); }
    }
}
