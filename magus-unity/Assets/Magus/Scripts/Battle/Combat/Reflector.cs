using Cysharp.Threading.Tasks;
using UnityEngine;

namespace magus.battle
{
    /// <summary>Bubble's punish: a countered projectile is sent back at its owner for its own
    /// damage (SPEC.md, Spells). A new projectile, owned by the warding unit.</summary>
    public static class Reflector
    {
        public static void SendBack(IntentHitPayload intent, Unit warder, CombatUnit attacker)
        {
            SendBackAsync(intent, warder, attacker).Forget();
        }

        private static async UniTaskVoid SendBackAsync(IntentHitPayload intent, Unit warder, CombatUnit attacker)
        {
            var manager = BattleController.Instance != null ? BattleController.Instance.ProjectileManager : null;
            if (manager == null || attacker == null)
            {
                return;
            }
            var proj = await manager.CreateProjectile(intent.ProjectileId, warder);
            proj.transform.SetParent(null);
            var from = warder.transform.position + Vector3.up;
            proj.transform.position = from;
            var dir = attacker.transform.position + Vector3.up - from;
            dir.y = 0f;
            if (proj.DamageDealer != null)
            {
                proj.DamageDealer.SpellPayload = null;
                proj.DamageDealer.IntentPayload = null;
                proj.DamageDealer.Damage = intent.Damage;
            }
            proj.Setup(dir.normalized * Mathf.Max(intent.ProjectileSpeed, 12f));
        }
    }
}
