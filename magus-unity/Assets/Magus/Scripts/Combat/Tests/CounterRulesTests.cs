using NUnit.Framework;

namespace magus.combat
{
    public class CounterRulesTests
    {
        [TestCase(SpellKind.Defense, IntentKind.Attack, true)]
        [TestCase(SpellKind.Support, IntentKind.Guard, true)]
        [TestCase(SpellKind.Offense, IntentKind.Channel, true)]
        [TestCase(SpellKind.Offense, IntentKind.Attack, false)]
        [TestCase(SpellKind.Support, IntentKind.Attack, false)]
        [TestCase(SpellKind.Defense, IntentKind.Guard, false)]
        [TestCase(SpellKind.Offense, IntentKind.Guard, false)]
        [TestCase(SpellKind.Defense, IntentKind.Channel, false)]
        [TestCase(SpellKind.Support, IntentKind.Channel, false)]
        [TestCase(SpellKind.Offense, IntentKind.None, false)]
        [TestCase(SpellKind.Defense, IntentKind.None, false)]
        [TestCase(SpellKind.Support, IntentKind.None, false)]
        public void Shield_blocks_sword_spiral_unwinds_shield_sword_cuts_spiral(SpellKind kind, IntentKind intent, bool beats)
        {
            Assert.AreEqual(beats, CounterRules.Beats(kind, intent));
        }

        [TestCase(Element.Fire, Element.Water)]
        [TestCase(Element.Wind, Element.Earth)]
        [TestCase(Element.Light, Element.Dark)]
        public void Elements_oppose_in_pairs(Element a, Element b)
        {
            Assert.IsTrue(Elements.Opposes(a, b));
            Assert.IsTrue(Elements.Opposes(b, a));
            Assert.AreEqual(b, Elements.Opposite(a));
        }

        [TestCase(Element.Fire, Element.Earth)]
        [TestCase(Element.Fire, Element.Fire)]
        [TestCase(Element.Water, Element.Wind)]
        public void Other_pairs_do_not_oppose(Element a, Element b)
        {
            Assert.IsFalse(Elements.Opposes(a, b));
        }

        [TestCase(IntentKind.Guard, IntentPhase.Windup, true)]
        [TestCase(IntentKind.Guard, IntentPhase.Active, true)]
        [TestCase(IntentKind.Guard, IntentPhase.Recovery, false)]
        [TestCase(IntentKind.Channel, IntentPhase.Windup, true)]
        [TestCase(IntentKind.Channel, IntentPhase.Active, true)]
        [TestCase(IntentKind.Channel, IntentPhase.Recovery, false)]
        [TestCase(IntentKind.Attack, IntentPhase.Windup, false)]
        [TestCase(IntentKind.Attack, IntentPhase.Active, false)]
        public void Guards_and_channels_are_countered_by_hits_in_windup_and_active(IntentKind intent, IntentPhase phase, bool counterable)
        {
            Assert.AreEqual(counterable, CounterRules.CounterableByHit(intent, phase));
        }

        [Test]
        public void Rupture_names()
        {
            Assert.AreEqual("Steam", Elements.RuptureName(Element.Fire));
            Assert.AreEqual("Steam", Elements.RuptureName(Element.Water));
            Assert.AreEqual("Shatter", Elements.RuptureName(Element.Earth));
            Assert.AreEqual("Shatter", Elements.RuptureName(Element.Wind));
        }
    }
}
