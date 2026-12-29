using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Aturdido (10.1): quieto y sin atacar; al terminar vuelve al estado de alerta.</summary>
    public class EnemyStunnedState : EnemyState
    {
        float duration;

        public EnemyStunnedState(Enemy enemy) : base(enemy) { }

        public void SetDuration(float seconds) => duration = seconds;

        protected override void OnTick(float dt)
        {
            if (Elapsed >= duration) enemy.ResumeBrain();
        }

        public override void FixedTick(float dt) => enemy.Stop();
    }

    /// <summary>
    /// Congelado (14.1): no se mueve ni ataca, se ve hielo encima y sirve de plataforma.
    /// Al descongelarse vuelve al estado de alerta.
    /// </summary>
    public class EnemyFrozenState : EnemyState
    {
        public EnemyFrozenState(Enemy enemy) : base(enemy) { }

        public override void Enter()
        {
            base.Enter();
            enemy.SetFrozen(true);
        }

        public override void Exit() => enemy.SetFrozen(false);

        protected override void OnTick(float dt)
        {
            if (Elapsed >= enemy.Data.freezeDuration) enemy.ResumeBrain();
        }
    }

    /// <summary>
    /// Muerto. Sin animación de muerte: desaparece al instante (con la explosión). Con animación: la
    /// reproduce, se queda en el último frame, parpadea y desaparece.
    /// </summary>
    public class EnemyDeadState : EnemyState
    {
        const float BlinkInterval = 0.06f;
        float animLength, hold, blink;

        public EnemyDeadState(Enemy enemy) : base(enemy) { }

        public void Configure(float animationLength, float holdTime, float blinkTime)
        {
            animLength = animationLength;
            hold = holdTime;
            blink = blinkTime;
        }

        public override void Enter()
        {
            base.Enter();
            bool animated = animLength > 0f;
            enemy.DisableBody(keepVisual: animated);
            if (!animated) Object.Destroy(enemy.gameObject, 0.1f);
        }

        protected override void OnTick(float dt)
        {
            if (animLength <= 0f) return;
            float blinkStart = animLength + hold;
            if (Elapsed < blinkStart) return;
            if (Elapsed >= blinkStart + blink)
            {
                Object.Destroy(enemy.gameObject);
                return;
            }
            enemy.SetVisualVisible(Mathf.FloorToInt((Elapsed - blinkStart) / BlinkInterval) % 2 == 0);
        }

        public override void FixedTick(float dt) => enemy.Stop();
    }
}
