using UnityEngine;

namespace KongTian
{
    public abstract class WeaponBase
    {
        public abstract string Name { get; }
        public abstract string Description { get; }
        public SkillBase Q { get; }
        public SkillBase E { get; }
        private float _fireLeft;

        protected WeaponBase(SkillBase q, SkillBase e)
        {
            Q = q;
            E = e;
        }

        public void Reset()
        {
            _fireLeft = 0;
            Q.Reset();
            E.Reset();
        }

        public void Tick(PlayerController owner, float dt, bool pressQ, bool pressE)
        {
            Q.Tick(dt);
            E.Tick(dt);
            if (pressQ && Q.TryActivate(owner)) AudioManager.Play(AudioManager.Sfx.Shoot);
            if (pressE && E.TryActivate(owner)) _fireLeft = 0;
            _fireLeft -= dt;
            if (_fireLeft > 0) return;
            _fireLeft = Mathf.Max(.01f, Fire(owner));
            AudioManager.Play(AudioManager.Sfx.Shoot);
        }

        // 返回到下一次自动射击的间隔（秒）。
        protected abstract float Fire(PlayerController owner);
    }

    public class Cannon : WeaponBase
    {
        public override string Name => "速射机炮";
        public override string Description => "快速单发";
        private readonly OverloadSkill _overload;
        protected virtual float Interval => GameConfig.PlayerFireInterval;
        protected virtual int Damage => GameConfig.PlayerBulletDamage;

        public Cannon() : this(new MissileSkill(), new OverloadSkill()) { }
        protected Cannon(SkillBase q, OverloadSkill overload) : base(q, overload) => _overload = overload;

        protected override float Fire(PlayerController owner)
        {
            Vector2 forward = owner.transform.up;
            if (_overload.Active)
            {
                owner.SpawnShot(forward, -.19f, Damage);
                owner.SpawnShot(forward, .19f, Damage);
            }
            else owner.SpawnShot(forward, 0, Damage);
            return Interval / _overload.FireRate;
        }
    }

    public sealed class HeavyCannon : Cannon
    {
        public override string Name => "重型机炮";
        public override string Description => "低速重击";
        protected override float Interval => base.Interval * 2f;
        protected override int Damage => base.Damage * 2;
        public HeavyCannon() : base(new SalvoSkill(), new OverloadSkill()) { }
    }
}
