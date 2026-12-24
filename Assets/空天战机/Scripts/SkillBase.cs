using System;
using UnityEngine;

namespace KongTian
{
    /// <summary>每件武器持有独立技能实例。持续效果结束后才计算冷却。</summary>
    public abstract class SkillBase
    {
        public abstract string Name { get; }
        public virtual string Description => Name;
        public abstract float Cooldown { get; }
        public virtual float Duration => 0f;
        public float ActiveLeft { get; private set; }
        public float CooldownLeft { get; private set; }
        public bool Active => ActiveLeft > 0;
        public bool Ready => !Active && CooldownLeft <= 0;

        public bool TryActivate(PlayerController owner)
        {
            if (!Ready) return false;
            ActiveLeft = Duration;
            if (!Active) CooldownLeft = Cooldown;
            OnActivate(owner);
            return true;
        }

        protected abstract void OnActivate(PlayerController owner);

        public void Tick(float dt)
        {
            if (Active)
            {
                float elapsed = Math.Min(dt, ActiveLeft);
                ActiveLeft -= elapsed;
                dt -= elapsed;
                if (!Active) CooldownLeft = Cooldown;
            }
            CooldownLeft = Math.Max(0f, CooldownLeft - dt);
        }

        public void Reset() => ActiveLeft = CooldownLeft = 0f;
    }

    public sealed class OverloadSkill : SkillBase
    {
        public override string Name => "过载";
        public override string Description => $"过载双发 {Duration:0.#} 秒 · 射速 ×{GameTuning.Instance?.overloadFireRate ?? 1.6f:0.##}";
        public override float Duration => GameTuning.Instance?.overloadDuration ?? 5f;
        public override float Cooldown => GameTuning.Instance?.overloadCooldown ?? 12f;
        public float FireRate => Active ? GameTuning.Instance?.overloadFireRate ?? 1.6f : 1f;
        protected override void OnActivate(PlayerController owner)
        {
            FxManager.SpawnHit(owner.transform.position, Color.cyan, 16);
        }
    }

    public class MissileSkill : SkillBase
    {
        public override string Name => "爆破导弹";
        public override string Description => "向前发射一枚范围导弹";
        public override float Cooldown => GameTuning.Instance?.missileCooldown ?? 7f;
        protected override void OnActivate(PlayerController owner) => Launch(owner, 0, 1f, 1f);

        protected static void Launch(PlayerController owner, float angle, float power, float size)
        {
            var t = GameTuning.Instance;
            Vector2 forward = Quaternion.Euler(0, 0, angle) * owner.transform.up;
            owner.SpawnShot(forward, 0f, Mathf.Max(1, Mathf.RoundToInt((t?.missileDamage ?? 65) * power)))
                .ArmMissile((t?.missileRadius ?? 2.2f) * size, t?.missileSpeed ?? 16f, t?.missileRange ?? 10f);
        }
    }

    public sealed class SalvoSkill : MissileSkill
    {
        public override string Name => "扇形齐射";
        public override string Description => "扇形发射三枚小导弹";
        public override float Cooldown => GameTuning.Instance?.salvoCooldown ?? 10f;
        protected override void OnActivate(PlayerController owner)
        {
            for (int i = -1; i <= 1; i++) Launch(owner, i * 17f, .55f, .75f);
        }
    }
}
