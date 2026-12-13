using NexusEternal.Core.Economy;
using NexusEternal.Enemies;
using NexusEternal.World;
using UnityEngine;

namespace NexusEternal.Player
{
    public enum InteractionKind { None, Attack, Harvest }

    /// <summary>
    /// Saldırı ve toplama. Tek "aksiyon" butonu yakındaki düşmana saldırır, düşman yoksa
    /// kaynağı toplar. Otomatik mod (idle savaş) joystick boşken en yakın hedefe yürür.
    /// </summary>
    public sealed class PlayerCombat : MonoBehaviour
    {
        public const float MeleeRange = 2.4f;
        public const float HarvestRange = 2.2f;
        public const float AutoSearchRange = 16f;
        private const float HarvestInterval = 0.45f;

        private GameManager _gm;
        private PlayerController _pc;
        private float _nextAction;

        public bool AutoMode { get; private set; }
        public InteractionKind CurrentInteraction { get; private set; }
        public float ActionCooldown01 { get; private set; }

        public void Init(GameManager gm, PlayerController pc)
        {
            _gm = gm;
            _pc = pc;
        }

        public void SetAutoMode(bool on)
        {
            AutoMode = on;
            if (!on) _pc.AutoMoveDirection = null;
            GameEvents.RaiseToast(on ? "Otomatik savaş AÇIK" : "Otomatik savaş KAPALI", on ? Palette.NeonCyan : Palette.TextDim);
        }

        public void SetAutoModeSilently(bool on)
        {
            AutoMode = on;
            if (!on && _pc != null) _pc.AutoMoveDirection = null;
        }

        private void Update()
        {
            if (_gm == null || _pc == null) return;
            var input = _pc.Input;

            if (input.AutoToggleRequested) { input.AutoToggleRequested = false; SetAutoMode(!AutoMode); }
            if (input.EatRequested) { input.EatRequested = false; _gm.TryEat(); }

            if (_pc.Frozen || _gm.Session.Survival.IsDead)
            {
                _pc.AutoMoveDirection = null;
                _pc.FaceTarget = null;
                CurrentInteraction = InteractionKind.None;
                return;
            }

            Vector3 pos = transform.position;
            Enemy enemy = _gm.Enemies.FindNearest(pos, MeleeRange);
            ResourceNode node = enemy == null ? FindNearestNode(pos, HarvestRange) : null;
            CurrentInteraction = enemy != null ? InteractionKind.Attack : (node != null ? InteractionKind.Harvest : InteractionKind.None);
            _pc.FaceTarget = enemy != null ? enemy.transform.position : (Vector3?)null;

            bool stickIdle = input.Move.sqrMagnitude < 0.0001f;
            bool autoAct = false;
            _pc.AutoMoveDirection = null;
            if (AutoMode && stickIdle)
            {
                if (CurrentInteraction != InteractionKind.None)
                {
                    autoAct = true;
                }
                else
                {
                    // Önce tehdit, sonra kaynak.
                    Vector3? goal = null;
                    var far = _gm.Enemies.FindNearest(pos, AutoSearchRange);
                    if (far != null) goal = far.transform.position;
                    else
                    {
                        var farNode = FindNearestNode(pos, AutoSearchRange);
                        if (farNode != null) goal = farNode.transform.position;
                    }
                    if (goal.HasValue)
                    {
                        var d = goal.Value - pos;
                        d.y = 0f;
                        _pc.AutoMoveDirection = d;
                    }
                }
            }

            float interval = CurrentInteraction == InteractionKind.Harvest ? HarvestInterval : _gm.Session.Stats.AttackInterval;
            ActionCooldown01 = Mathf.Clamp01((_nextAction - Time.time) / Mathf.Max(0.01f, interval));

            if ((input.ActionHeld || autoAct) && Time.time >= _nextAction)
            {
                if (enemy != null) Attack(enemy);
                else if (node != null) Harvest(node);
                else if (input.ActionHeld) { _pc.PlaySwing(); _nextAction = Time.time + 0.35f; }
            }
        }

        private void Attack(Enemy enemy)
        {
            var stats = _gm.Session.Stats;
            float dmg = stats.Attack * Random.Range(0.9f, 1.1f);
            bool crit = Random.value < stats.CritChance;
            if (crit) dmg *= stats.CritMultiplier;
            _pc.PlaySwing();
            Vector3 at = enemy.transform.position + Vector3.up * 1.6f;
            _gm.Enemies.Damage(enemy, dmg);
            GameEvents.RaiseFloatingText(at, crit ? $"KRİTİK {Mathf.RoundToInt(dmg)}" : Mathf.RoundToInt(dmg).ToString(),
                crit ? Palette.Gold : Color.white, crit ? 1.4f : 1f);
            _nextAction = Time.time + stats.AttackInterval;
        }

        private void Harvest(ResourceNode node)
        {
            var type = node.Resource;
            Vector3 at = node.transform.position + Vector3.up * 1.4f;
            long baseAmount = node.Hit();
            if (baseAmount <= 0) return;
            long got = _gm.Session.RewardHarvest(type, baseAmount);
            _pc.FaceTarget = node.transform.position;
            _pc.PlaySwing();
            GameEvents.RaiseFloatingText(at, $"+{got} {ResourceTypes.DisplayName(type)}", Palette.ForResource(type), 0.9f);
            _nextAction = Time.time + HarvestInterval;
        }

        private static ResourceNode FindNearestNode(Vector3 pos, float range)
        {
            ResourceNode best = null;
            float bestD = float.MaxValue;
            var list = ResourceNode.Active;
            for (int i = 0; i < list.Count; i++)
            {
                var n = list[i];
                if (n.IsDepleted) continue;
                var d = n.transform.position - pos;
                d.y = 0f;
                float edge = d.magnitude - n.Radius * n.transform.localScale.x;
                if (edge < range && edge < bestD) { bestD = edge; best = n; }
            }
            return best;
        }
    }
}
