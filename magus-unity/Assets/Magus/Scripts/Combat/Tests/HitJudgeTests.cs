using NUnit.Framework;

namespace magus.combat
{
    public class HitJudgeTests
    {
        private CombatTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _tuning = SpecTuning.Create();
        }

        private static SpellHit Spell(SpellKind kind, Element element, float damage = 10f, bool prepared = true, bool empowered = false, bool status = false)
        {
            return new SpellHit { Kind = kind, Element = element, Damage = damage, IsPrepared = prepared, IsEmpowered = empowered, AppliesStatus = status };
        }

        private static TargetState Enemy(Element element, IntentKind intent = IntentKind.None, IntentPhase phase = IntentPhase.Idle)
        {
            return new TargetState { Element = element, Intent = intent, Phase = phase, Statuses = ElementSet.Empty };
        }

        [Test]
        public void Support_into_a_guard_counters_breaks_it_staggers_refunds_and_gives_one_resonance()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Support, Element.Water, 3f), Enemy(Element.Earth, IntentKind.Guard, IntentPhase.Active), _tuning);
            Assert.IsTrue(r.IsCounter);
            Assert.IsFalse(r.IsPerfect);
            Assert.AreEqual(IntentKind.Guard, r.CounteredIntent);
            Assert.AreEqual(1.5f, r.StaggerSeconds);
            Assert.IsTrue(r.RefundsCooldown);
            Assert.AreEqual(1, r.CounterResonance);
            Assert.AreEqual(3f, r.Damage, "the breaking hit is not reduced by the guard");
        }

        [Test]
        public void Offense_into_a_channel_in_windup_counters()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Wind), Enemy(Element.Water, IntentKind.Channel, IntentPhase.Windup), _tuning);
            Assert.IsTrue(r.IsCounter);
            Assert.AreEqual(IntentKind.Channel, r.CounteredIntent);
        }

        [Test]
        public void Opposing_element_makes_it_perfect_three_seconds_two_resonance()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire), Enemy(Element.Water, IntentKind.Channel, IntentPhase.Active), _tuning);
            Assert.IsTrue(r.IsPerfect);
            Assert.AreEqual(3f, r.StaggerSeconds);
            Assert.AreEqual(2, r.CounterResonance);
        }

        [Test]
        public void Empowered_counter_is_always_perfect()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Support, Element.Water, empowered: true), Enemy(Element.Earth, IntentKind.Guard, IntentPhase.Active), _tuning);
            Assert.IsTrue(r.IsPerfect);
        }

        [Test]
        public void Offense_into_a_guard_does_twenty_percent_and_does_not_counter()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, 10f), Enemy(Element.Earth, IntentKind.Guard, IntentPhase.Active), _tuning);
            Assert.IsFalse(r.IsCounter);
            Assert.AreEqual(2f, r.Damage, 0.0001f);
            Assert.AreEqual(0f, r.StaggerSeconds);
            Assert.IsFalse(r.RefundsCooldown);
        }

        [Test]
        public void Guard_in_windup_does_not_reduce_damage_yet()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, 10f), Enemy(Element.Earth, IntentKind.Guard, IntentPhase.Windup), _tuning);
            Assert.AreEqual(10f, r.Damage);
        }

        [Test]
        public void Support_into_a_channel_applies_its_status_but_does_not_interrupt()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Support, Element.Water, status: true), Enemy(Element.Earth, IntentKind.Channel, IntentPhase.Active), _tuning);
            Assert.IsFalse(r.IsCounter);
            Assert.IsTrue(r.AppliesStatus);
            Assert.AreEqual(Element.Water, r.StatusApplied);
        }

        [Test]
        public void The_mote_never_counters()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, prepared: false), Enemy(Element.Water, IntentKind.Channel, IntentPhase.Active), _tuning);
            Assert.IsFalse(r.IsCounter);
        }

        [Test]
        public void Nothing_is_countered_in_recovery()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Support, Element.Water), Enemy(Element.Earth, IntentKind.Guard, IntentPhase.Recovery), _tuning);
            Assert.IsFalse(r.IsCounter);
        }

        [Test]
        public void A_hit_on_an_attack_intent_is_not_a_counter_even_with_defense()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Defense, Element.Water), Enemy(Element.Fire, IntentKind.Attack, IntentPhase.Windup), _tuning);
            Assert.IsFalse(r.IsCounter);
        }

        [Test]
        public void Staggered_targets_take_fifty_percent_more()
        {
            var target = Enemy(Element.Earth);
            target.IsStaggered = true;
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, 10f), target, _tuning);
            Assert.AreEqual(15f, r.Damage, 0.0001f);
        }

        [Test]
        public void Empowered_doubles_damage()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, 10f, empowered: true), Enemy(Element.Earth), _tuning);
            Assert.AreEqual(20f, r.Damage, 0.0001f);
        }

        [Test]
        public void Rupture_when_the_target_carries_the_opposing_status()
        {
            var target = Enemy(Element.Earth);
            target.Statuses = ElementSet.Of(Element.Water);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, status: true), target, _tuning);
            Assert.IsTrue(r.IsRupture);
            Assert.AreEqual(Element.Water, r.RupturedStatus);
            Assert.AreEqual(20f, r.RuptureDamage);
            Assert.AreEqual(10f, r.RuptureSplashDamage);
            Assert.AreEqual(3f, r.RuptureSplashRadius);
            Assert.AreEqual(1.5f, r.StaggerSeconds);
            Assert.AreEqual(1, r.RuptureResonance);
        }

        [Test]
        public void The_rupturing_hit_applies_no_status_of_its_own()
        {
            var target = Enemy(Element.Earth);
            target.Statuses = ElementSet.Of(Element.Water);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, status: true), target, _tuning);
            Assert.IsFalse(r.AppliesStatus);
        }

        [Test]
        public void A_non_opposing_status_does_not_rupture()
        {
            var target = Enemy(Element.Earth);
            target.Statuses = ElementSet.Of(Element.Fire);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, status: true), target, _tuning);
            Assert.IsFalse(r.IsRupture);
            Assert.IsTrue(r.AppliesStatus);
        }

        [Test]
        public void The_mote_never_ruptures()
        {
            var target = Enemy(Element.Earth);
            target.Statuses = ElementSet.Of(Element.Water);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, prepared: false), target, _tuning);
            Assert.IsFalse(r.IsRupture);
        }

        [Test]
        public void An_enemy_ignores_its_own_elements_status()
        {
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire, status: true), Enemy(Element.Fire), _tuning);
            Assert.IsFalse(r.AppliesStatus);
        }

        [Test]
        public void Counter_and_rupture_together_give_both_resonances()
        {
            // A Wet Earth enemy channeling, cut by Fire: a counter (not Perfect) and Steam.
            var target = Enemy(Element.Earth, IntentKind.Channel, IntentPhase.Active);
            target.Statuses = ElementSet.Of(Element.Water);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire), target, _tuning);
            Assert.IsTrue(r.IsCounter);
            Assert.IsTrue(r.IsRupture);
            Assert.AreEqual(1, r.CounterResonance);
            Assert.AreEqual(1, r.RuptureResonance);
            Assert.AreEqual(1.5f, r.StaggerSeconds);
        }

        [Test]
        public void Perfect_takes_the_longer_stagger_over_a_rupture()
        {
            // Not reachable in play (a Perfect needs the enemy's own element as the ruptured
            // status, which it can't carry), but the rule is: the longer Stagger wins.
            var target = Enemy(Element.Water, IntentKind.Channel, IntentPhase.Active);
            target.Statuses = ElementSet.Of(Element.Water);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire), target, _tuning);
            Assert.AreEqual(3f, r.StaggerSeconds);
        }

        [Test]
        public void Poise_targets_lose_pips_instead_of_staggering()
        {
            var target = Enemy(Element.Earth, IntentKind.Guard, IntentPhase.Active);
            target.HasPoise = true;
            var r = HitJudge.Judge(Spell(SpellKind.Support, Element.Wind), target, _tuning);
            Assert.IsTrue(r.IsCounter);
            Assert.AreEqual(0f, r.StaggerSeconds);
            Assert.AreEqual(2, r.PoiseDamage, "Wind opposes Earth: Perfect takes two");
        }

        [Test]
        public void Poise_counter_and_rupture_add_up()
        {
            var target = Enemy(Element.Earth, IntentKind.Channel, IntentPhase.Active);
            target.HasPoise = true;
            target.Statuses = ElementSet.Of(Element.Water);
            var r = HitJudge.Judge(Spell(SpellKind.Offense, Element.Fire), target, _tuning);
            Assert.AreEqual(2, r.PoiseDamage);
        }
    }
}
