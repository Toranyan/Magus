using System.Collections.Generic;
using UnityEngine;
using magus.battle;
using magus.chara;
using magus.combat;

namespace magus.ui
{
    /// <summary>
    /// The HUD's pieces that live in the world (SPEC.md, HUD and Feel): the ring under the current
    /// target, the telegraph an attack paints on the ground during its windup, the enemy's glow in
    /// its element's color while winding up, and the player's ward bubble. Owned by the combat HUD,
    /// so the gameplay code never spawns visuals itself.
    /// </summary>
    public class CombatWorldVisuals : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");

        [SerializeField] private Material _targetRingMaterial;
        [SerializeField] private Material _telegraphMaterial;
        [SerializeField] private Material _wardMaterial;
        [SerializeField] private float _groundLift = 0.04f;

        private PlayerController _player;
        // World objects live under their own scene root: under the canvas they'd take its scale.
        private Transform _root;
        private Transform _targetRing;
        private Renderer _targetRingRenderer;
        private Transform _ward;
        private Renderer _wardRenderer;
        private float _wardPop;
        private bool _wardWasUp;
        private MaterialPropertyBlock _block;
        private readonly Dictionary<CombatUnit, Transform> _telegraphs = new Dictionary<CombatUnit, Transform>();
        private readonly Dictionary<CombatUnit, Renderer[]> _bodies = new Dictionary<CombatUnit, Renderer[]>();
        private readonly HashSet<CombatUnit> _glowing = new HashSet<CombatUnit>();
        private readonly List<CombatUnit> _scratch = new List<CombatUnit>();

        public void Bind(PlayerController player)
        {
            _player = player;
            _block ??= new MaterialPropertyBlock();
            if (_root == null)
            {
                _root = new GameObject("CombatWorldVisuals").transform;
            }
            if (_targetRing == null)
            {
                _targetRing = MakeQuad("TargetRing", _targetRingMaterial, out _targetRingRenderer);
            }
            if (_ward == null && _wardMaterial != null)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "WardBubble";
                Destroy(sphere.GetComponent<Collider>());
                _ward = sphere.transform;
                _ward.SetParent(_root, false);
                _wardRenderer = sphere.GetComponent<Renderer>();
                _wardRenderer.sharedMaterial = _wardMaterial;
                _wardRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sphere.SetActive(false);
            }
        }

        private Transform MakeQuad(string name, Material material, out Renderer renderer)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Destroy(quad.GetComponent<Collider>());
            renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            quad.transform.SetParent(_root, false);
            quad.SetActive(false);
            return quad.transform;
        }

        private void OnEnable()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(true);
            }
        }

        private void OnDestroy()
        {
            if (_root != null)
            {
                Destroy(_root.gameObject);
            }
        }

        private void OnDisable()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
            foreach (var unit in _glowing)
            {
                SetGlow(unit, Color.clear);
            }
            _glowing.Clear();
        }

        private void LateUpdate()
        {
            if (_player == null)
            {
                return;
            }
            UpdateTargetRing();
            UpdateWard();
            UpdateEnemies();
        }

        private void UpdateTargetRing()
        {
            var target = _player.CurrentTarget;
            bool show = target != null && target.IsAlive;
            _targetRing.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }
            float size = Footprint(target.transform) * 2.6f;
            _targetRing.position = Ground(target.transform.position);
            _targetRing.rotation = Quaternion.Euler(90f, Time.time * 40f, 0f);
            _targetRing.localScale = Vector3.one * size;
            var color = _player.IsTargetLocked ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            _block.Clear();
            _block.SetColor(BaseColorId, color);
            _targetRingRenderer.SetPropertyBlock(_block);
        }

        private void UpdateWard()
        {
            if (_ward == null)
            {
                return;
            }
            var ward = _player.Ward;
            bool up = ward != null && ward.IsActive;
            if (up && !_wardWasUp)
            {
                _wardPop = 1f;
            }
            _wardWasUp = up;
            _ward.gameObject.SetActive(up);
            if (!up)
            {
                return;
            }
            _wardPop = Mathf.Max(0f, _wardPop - Time.deltaTime * 6f);
            _ward.position = _player.transform.position + Vector3.up * 1f;
            _ward.localScale = Vector3.one * (2.8f * (1f + 0.25f * _wardPop));
            var color = UiTheme.Element(ward.Element);
            // Fades in its last quarter so you can see it ending.
            float left = ward.Duration > 0f ? ward.Remaining / ward.Duration : 0f;
            color.a = 0.3f * Mathf.Clamp01(left * 4f);
            _block.Clear();
            _block.SetColor(BaseColorId, color);
            _wardRenderer.SetPropertyBlock(_block);
        }

        private void UpdateEnemies()
        {
            foreach (var unit in CombatUnit.All)
            {
                if (unit == null || unit.Unit.TeamId == _player.Unit.TeamId)
                {
                    continue;
                }
                var intents = unit.Intents;
                bool alive = unit.Unit.IsAlive;
                bool windup = alive && intents != null && intents.Phase == IntentPhase.Windup;
                bool active = alive && intents != null && intents.Phase == IntentPhase.Active;
                var color = UiTheme.Element(unit.Element);

                // Glow while winding up, brighter as it nears the end.
                if (windup)
                {
                    float amount = 0.25f + 0.55f * intents.PhaseProgress;
                    SetGlow(unit, new Color(color.r, color.g, color.b, amount));
                    _glowing.Add(unit);
                }
                else if (_glowing.Remove(unit))
                {
                    SetGlow(unit, Color.clear);
                }

                // A telegraph for attacks that hit an area.
                var definition = (windup || active) ? intents.Current : null;
                if (definition != null && definition.Kind == IntentKind.Attack && definition.Form != AttackForm.Projectile)
                {
                    var tele = Telegraph(unit);
                    tele.gameObject.SetActive(true);
                    var forward = unit.transform.forward;
                    forward.y = 0f;
                    Vector3 center;
                    float radius;
                    switch (definition.Form)
                    {
                        case AttackForm.AreaAroundSelf:
                            center = unit.transform.position;
                            radius = definition.Radius;
                            break;
                        case AttackForm.Lunge:
                            center = unit.transform.position + forward.normalized * (windup ? definition.LungeDistance : 0f);
                            radius = definition.Radius;
                            break;
                        default:
                            center = unit.transform.position + forward.normalized * definition.Radius * 0.6f;
                            radius = definition.Radius * 0.75f;
                            break;
                    }
                    tele.position = Ground(center);
                    tele.rotation = Quaternion.Euler(90f, 0f, 0f);
                    tele.localScale = Vector3.one * radius * 2f;
                    color.a = active ? 0.95f : 0.35f + 0.45f * intents.PhaseProgress;
                    _block.Clear();
                    _block.SetColor(BaseColorId, color);
                    tele.GetComponent<Renderer>().SetPropertyBlock(_block);
                }
                else if (_telegraphs.TryGetValue(unit, out var t))
                {
                    t.gameObject.SetActive(false);
                }
            }

            // Telegraphs of enemies that are gone.
            _scratch.Clear();
            foreach (var pair in _telegraphs)
            {
                if (pair.Key == null || !pair.Key.isActiveAndEnabled)
                {
                    _scratch.Add(pair.Key);
                }
            }
            foreach (var unit in _scratch)
            {
                if (_telegraphs[unit] != null)
                {
                    Destroy(_telegraphs[unit].gameObject);
                }
                _telegraphs.Remove(unit);
                _bodies.Remove(unit);
                _glowing.Remove(unit);
            }
        }

        private Transform Telegraph(CombatUnit unit)
        {
            if (!_telegraphs.TryGetValue(unit, out var tele) || tele == null)
            {
                tele = MakeQuad("Telegraph", _telegraphMaterial, out _);
                _telegraphs[unit] = tele;
            }
            return tele;
        }

        private void SetGlow(CombatUnit unit, Color color)
        {
            if (unit == null)
            {
                return;
            }
            if (!_bodies.TryGetValue(unit, out var renderers))
            {
                renderers = unit.GetComponentsInChildren<Renderer>();
                _bodies[unit] = renderers;
            }
            foreach (var r in renderers)
            {
                if (r == null)
                {
                    continue;
                }
                r.GetPropertyBlock(_block);
                _block.SetColor(GlowColorId, color);
                r.SetPropertyBlock(_block);
            }
        }

        private Vector3 Ground(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 1.5f, Vector3.down, out var hit, 6f, ~LayerMask.GetMask("Character"), QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * _groundLift;
            }
            return position + Vector3.up * _groundLift;
        }

        private static float Footprint(Transform unit)
        {
            var collider = unit.GetComponent<Collider>();
            if (collider == null)
            {
                return 0.6f;
            }
            var size = collider.bounds.extents;
            return Mathf.Max(0.5f, Mathf.Max(size.x, size.z));
        }
    }
}
