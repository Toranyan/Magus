using NUnit.Framework;

namespace magus.combat
{
    public class MeterTests
    {
        [Test]
        public void Resonance_caps_at_max()
        {
            var meter = new ResonanceMeter(3);
            meter.Add(2);
            meter.Add(2);
            Assert.AreEqual(3, meter.Pips);
            Assert.IsTrue(meter.IsFull);
        }

        [Test]
        public void Empower_needs_full_pips_and_spends_them_all()
        {
            var meter = new ResonanceMeter(3);
            meter.Add(2);
            Assert.IsFalse(meter.TryConsumeForEmpower());
            Assert.AreEqual(2, meter.Pips);
            meter.Add(1);
            Assert.IsTrue(meter.TryConsumeForEmpower());
            Assert.AreEqual(0, meter.Pips);
        }

        [Test]
        public void Resonance_change_event_fires_only_on_change()
        {
            var meter = new ResonanceMeter(3);
            int calls = 0;
            meter.Changed += _ => calls++;
            meter.Add(3);
            meter.Add(1);
            meter.Add(0);
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Poise_breaks_at_zero_and_refills()
        {
            var poise = new PoiseMeter(3);
            Assert.IsFalse(poise.Damage(1));
            Assert.AreEqual(2, poise.Pips);
            Assert.IsTrue(poise.Damage(2));
            Assert.AreEqual(3, poise.Pips);
        }

        [Test]
        public void Poise_overflow_still_breaks_once()
        {
            var poise = new PoiseMeter(2);
            Assert.IsTrue(poise.Damage(3));
            Assert.AreEqual(2, poise.Pips);
        }

        [Test]
        public void A_cast_refunds_once()
        {
            var cast = new CastRecord();
            Assert.IsTrue(cast.TryClaimRefund());
            Assert.IsFalse(cast.TryClaimRefund());
        }

        [Test]
        public void A_cast_gives_counter_resonance_once_and_rupture_resonance_once()
        {
            var cast = new CastRecord();
            Assert.AreEqual(2, cast.ClaimCounterResonance(2));
            Assert.AreEqual(0, cast.ClaimCounterResonance(2));
            Assert.AreEqual(1, cast.ClaimRuptureResonance(1));
            Assert.AreEqual(0, cast.ClaimRuptureResonance(1));
        }

        [Test]
        public void Claiming_zero_does_not_use_up_the_claim()
        {
            var cast = new CastRecord();
            Assert.AreEqual(0, cast.ClaimCounterResonance(0));
            Assert.AreEqual(1, cast.ClaimCounterResonance(1));
        }
    }
}
