using NUnit.Framework;

namespace magus.combat
{
    public class WardJudgeTests
    {
        private CombatTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _tuning = SpecTuning.Create();
        }

        [Test]
        public void No_ward_negates_nothing()
        {
            var r = WardJudge.Judge(new WardedHit { WardActive = false, FromAttackIntent = true }, _tuning);
            Assert.IsFalse(r.Negated);
            Assert.IsFalse(r.IsCounter);
        }

        [Test]
        public void A_ward_counters_an_attack_intent()
        {
            var r = WardJudge.Judge(new WardedHit { WardActive = true, WardElement = Element.Water, FromAttackIntent = true, AttackerElement = Element.Earth }, _tuning);
            Assert.IsTrue(r.Negated);
            Assert.IsTrue(r.IsCounter);
            Assert.IsFalse(r.IsPerfect);
            Assert.AreEqual(1.5f, r.StaggerSeconds);
            Assert.AreEqual(1, r.CounterResonance);
            Assert.IsTrue(r.RefundsCooldown);
        }

        [Test]
        public void A_water_ward_against_a_fire_attack_is_perfect()
        {
            var r = WardJudge.Judge(new WardedHit { WardActive = true, WardElement = Element.Water, FromAttackIntent = true, AttackerElement = Element.Fire }, _tuning);
            Assert.IsTrue(r.IsPerfect);
            Assert.AreEqual(3f, r.StaggerSeconds);
            Assert.AreEqual(2, r.CounterResonance);
        }

        [Test]
        public void A_ward_negates_other_hits_without_countering()
        {
            var r = WardJudge.Judge(new WardedHit { WardActive = true, WardElement = Element.Water, FromAttackIntent = false, AttackerElement = Element.Fire }, _tuning);
            Assert.IsTrue(r.Negated);
            Assert.IsFalse(r.IsCounter);
            Assert.IsFalse(r.RefundsCooldown);
            Assert.AreEqual(0, r.CounterResonance);
        }

        [Test]
        public void An_empowered_ward_is_perfect()
        {
            var r = WardJudge.Judge(new WardedHit { WardActive = true, WardElement = Element.Earth, WardEmpowered = true, FromAttackIntent = true, AttackerElement = Element.Fire }, _tuning);
            Assert.IsTrue(r.IsPerfect);
        }

        [Test]
        public void A_ward_against_a_poise_attacker_takes_pips()
        {
            var r = WardJudge.Judge(new WardedHit { WardActive = true, WardElement = Element.Water, FromAttackIntent = true, AttackerElement = Element.Fire, AttackerHasPoise = true }, _tuning);
            Assert.AreEqual(0f, r.StaggerSeconds);
            Assert.AreEqual(2, r.PoiseDamage);
        }
    }
}
