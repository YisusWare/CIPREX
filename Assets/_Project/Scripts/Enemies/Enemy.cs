using System;
using Game.Audio;
using Game.Combat;
using Game.Core;
using Game.Pickups;
using Game.Player;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Base común de todos los enemigos (sección 14.1): vida, daño recibido (flash, empuje, aturdimiento,
    /// congelamiento), muerte (OnDeath) y la FSM. El comportamiento lo arma el EnemyBrain del mismo
    /// objeto con los estados de la biblioteca. Los estados especiales (Stunned, Frozen, Dead) son de
    /// aquí y al terminar vuelven al estado "alerta" del cerebro.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : MonoBehaviour, IDamageable
    {
        [SerializeField] EnemyData data;
        [Tooltip("Se voltea con localScale.x según hacia dónde mira.")]
        [SerializeField] Transform visual;
        [Tooltip("Marcar si el sprite está dibujado mirando a la derecha (los de Enemies.png miran a la izquierda).")]
        [SerializeField] bool artFacesRight;
        [SerializeField] DamageFlash flash;
        [Tooltip("Trigger en la capa EnemyHurtbox.")]
        [SerializeField] Collider2D hurtbox;
        [SerializeField] ContactDamage contactDamage;
        [Tooltip("Collider sólido (capa Ground) que se activa al congelarse: el jugador se puede parar encima.")]
        [SerializeField] Collider2D frozenSolid;
        [SerializeField] SpriteRenderer iceOverlay;
        [Tooltip("Capas sólidas para patrullar y para la línea de visión (Ground, AbilityObstacle).")]
        [SerializeField] LayerMask solidMask;

        [Header("Al morir (OnDeath)")]
        [Tooltip("Efecto visual al morir (no hace daño). Solo si el enemigo no tiene clips de muerte.")]
        [SerializeField] Explosion deathEffect;
        [Tooltip("Con animación de muerte: segundos que se queda en el último frame antes de parpadear.")]
        [SerializeField] float deathHold = 0.6f;
        [Tooltip("Con animación de muerte: segundos parpadeando antes de desaparecer.")]
        [SerializeField] float deathBlink = 0.6f;
        [Tooltip("Enemigo que aparece al morir (la cabeza del robo-dron). Opcional.")]
        [SerializeField] Enemy spawnOnDeath;
        [SerializeField] SfxData hitSfx;
        [SerializeField] SfxData deathSfx;

        Rigidbody2D rb;
        EnemyBrain brain;
        readonly StateMachine machine = new();
        EnemyStunnedState stunned;
        EnemyFrozenState frozen;
        EnemyDeadState dead;
        RigidbodyType2D originalBodyType;
        EnemyAnimator animator;
        float freezeMeter;
        float knockbackTimer;
        float turnTimer;
        int pendingFacing;

        public EnemyData Data => data;
        public Rigidbody2D Body => rb;
        public int Health { get; private set; }
        /// <summary>1 = derecha, -1 = izquierda.</summary>
        public int Facing { get; private set; } = -1;
        public bool IsDead => machine.Current == dead;
        public bool IsFrozen => machine.Current == frozen;
        public bool IsKnockedBack => knockbackTimer > 0f;
        public bool IsStunned => machine.Current == stunned;
        /// <summary>Dándose la vuelta con su clip Flip (no se mueve ni dispara).</summary>
        public bool IsTurning => turnTimer > 0f;
        public LayerMask SolidMask => solidMask;
        public IState CurrentState => machine.Current;
        public string StateName => machine.Current == null ? "-" : machine.Current.GetType().Name.Replace("Enemy", "").Replace("State", "");

        /// <summary>Centro del cuerpo (la hurtbox), para apuntar y para los efectos.</summary>
        public Vector2 Center => hurtbox != null ? (Vector2)hurtbox.bounds.center : (Vector2)transform.position;

        public event Action<Enemy> Died;
        /// <summary>Cualquier enemigo murió (drops de pickups, contadores).</summary>
        public static event Action<Enemy> AnyDied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyDied = null;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            originalBodyType = rb.bodyType;
            brain = GetComponent<EnemyBrain>();
            animator = GetComponent<EnemyAnimator>();
            Health = data != null ? data.maxHealth : 1;
            stunned = new EnemyStunnedState(this);
            frozen = new EnemyFrozenState(this);
            dead = new EnemyDeadState(this);
            if (contactDamage != null && data != null) contactDamage.Damage = data.contactDamage;
            SetFrozen(false);
            if (brain != null) brain.Setup(this);
        }

        void Start()
        {
            ApplyFacing();
            if (brain != null) machine.ChangeState(brain.DefaultState);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (knockbackTimer > 0f) knockbackTimer -= dt;
            if (turnTimer > 0f)
            {
                turnTimer -= dt;
                if (turnTimer <= 0f) Face(pendingFacing);
            }
            if (!IsFrozen && freezeMeter > 0f && data != null)
                freezeMeter = Mathf.Max(0f, freezeMeter - data.freezeDecayPerSecond * dt);
            machine.Tick(dt);
        }

        void FixedUpdate() => machine.FixedTick(Time.fixedDeltaTime);

        public void ChangeState(IState next) => machine.ChangeState(next);

        /// <summary>Vuelve al estado de alerta del cerebro (después de aturdirse o congelarse).</summary>
        public void ResumeBrain()
        {
            if (IsDead) return;
            machine.ChangeState(brain != null ? brain.AlertState : null);
        }

        // ------------------------------------------------------------------ Dirección y movimiento

        public void Face(int direction)
        {
            if (direction == 0) return;
            Facing = direction > 0 ? 1 : -1;
            ApplyFacing();
        }

        /// <summary>
        /// Se da la vuelta hacia esa dirección. Si tiene clip de giro (Flip), lo reproduce y cambia de
        /// dirección al terminar; si no, al instante.
        /// </summary>
        public void TurnTo(int direction)
        {
            if (direction == 0 || IsTurning) return;
            direction = direction > 0 ? 1 : -1;
            if (direction == Facing) return;
            float duration = animator != null ? animator.ClipLength(EnemyAnimator.Turn) : 0f;
            if (duration <= 0f)
            {
                Face(direction);
                return;
            }
            pendingFacing = direction;
            turnTimer = duration;
        }

        public void FaceTowards(Vector2 point)
        {
            float dx = point.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f) TurnTo(dx > 0f ? 1 : -1);
        }

        void ApplyFacing()
        {
            if (visual == null) return;
            var s = visual.localScale;
            s.x = Mathf.Abs(s.x) * Facing * (artFacesRight ? 1f : -1f);
            visual.localScale = s;
        }

        /// <summary>Velocidad horizontal (conserva la vertical: gravedad). No hace nada durante el empuje.</summary>
        public void SetVelocityX(float x)
        {
            if (IsKnockedBack) return;
            rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
        }

        public void SetVelocity(Vector2 v)
        {
            if (IsKnockedBack) return;
            rb.linearVelocity = v;
        }

        /// <summary>Se detiene (los que caen siguen cayendo).</summary>
        public void Stop()
        {
            if (IsKnockedBack) return;
            bool falls = rb.bodyType == RigidbodyType2D.Dynamic && rb.gravityScale > 0f;
            rb.linearVelocity = falls ? new Vector2(0f, rb.linearVelocity.y) : Vector2.zero;
        }

        // ------------------------------------------------------------------ Jugador

        /// <summary>El centro del jugador, si hay uno vivo.</summary>
        public static bool TryGetPlayer(out Vector2 target)
        {
            var p = PlayerController.Main;
            if (p == null || !(p.LifeState == PlayerLifeState.Alive || p.LifeState == PlayerLifeState.Hurt))
            {
                target = default;
                return false;
            }
            target = p.Motor.Body.position + Vector2.up * 0.9f;
            return true;
        }

        /// <summary>¿Hay línea de visión (sin paredes en medio) hasta el punto?</summary>
        public bool HasLineOfSight(Vector2 target) => Physics2D.Linecast(Center, target, solidMask).collider == null;

        // ------------------------------------------------------------------ Daño

        public void TakeDamage(DamageInfo info)
        {
            if (IsDead) return;

            Health -= info.instantKill ? Health : Mathf.Max(0, info.amount);
            if (flash != null) flash.Flash();
            SfxPlayer.Play(hitSfx, transform.position, cullOffscreen: true);
            if (Health <= 0)
            {
                Die(info);
                return;
            }

            // Congelamiento (10.1): el medidor sube con cada golpe y baja solo con el tiempo.
            if (info.freezeBuildup > 0f && data.canBeFrozen && !IsFrozen)
            {
                freezeMeter += info.freezeBuildup;
                if (freezeMeter >= data.freezeThreshold)
                {
                    freezeMeter = 0f;
                    machine.ChangeState(frozen);
                    return;
                }
            }
            if (IsFrozen) return;

            if (info.knockback > 0f)
            {
                float force = info.knockback * (1f - data.knockbackResistance);
                if (force > 0.01f)
                {
                    float dir = Mathf.Abs(info.direction.x) > 0.01f ? Mathf.Sign(info.direction.x) : -Facing;
                    rb.linearVelocity = new Vector2(dir * force, rb.linearVelocity.y);
                    knockbackTimer = data.knockbackDuration;
                }
            }

            if (info.stunDuration > 0f && data.canBeStunned)
            {
                stunned.SetDuration(info.stunDuration);
                machine.ChangeState(stunned);
            }
        }

        void Die(DamageInfo info)
        {
            // El centro antes de apagar la hurtbox (desactivada, sus bounds no sirven).
            Vector2 center = Center;
            float deathAnim = animator != null ? animator.PlayDeath() : 0f;
            dead.Configure(deathAnim, deathHold, deathBlink);
            machine.ChangeState(dead);
            SfxPlayer.Play(deathSfx, transform.position);
            if (deathAnim <= 0f && deathEffect != null)
            {
                var fx = Instantiate(deathEffect, center, Quaternion.identity);
                fx.Explode(center, 0f, 0, default, null); // solo visual
            }
            if (spawnOnDeath != null) Instantiate(spawnOnDeath, center, Quaternion.identity);
            if (!info.instantKill) Pickup.Spawn(data.RollDrop(), center); // no en fosos ni pinchos
            Died?.Invoke(this);
            AnyDied?.Invoke(this);
        }

        /// <summary>
        /// Lo usa EnemyDeadState: apaga la hurtbox y el daño por contacto. Con keepVisual (animación de
        /// muerte) el cuerpo se queda visible y, si camina, sigue apoyado en el suelo.
        /// </summary>
        internal void DisableBody(bool keepVisual)
        {
            if (hurtbox != null) hurtbox.enabled = false;
            if (contactDamage != null) contactDamage.enabled = false;
            knockbackTimer = 0f;
            turnTimer = 0f;
            if (keepVisual)
            {
                bool falls = rb.bodyType == RigidbodyType2D.Dynamic && rb.gravityScale > 0f;
                rb.linearVelocity = falls ? new Vector2(0f, rb.linearVelocity.y) : Vector2.zero;
                return;
            }
            if (visual != null) visual.gameObject.SetActive(false);
            rb.simulated = false;
        }

        /// <summary>Para el parpadeo de la muerte.</summary>
        internal void SetVisualVisible(bool visible)
        {
            if (visual != null) visual.gameObject.SetActive(visible);
        }

        /// <summary>Congelado (14.1): quieto, sin daño por contacto, con hielo encima y sólido para el jugador.</summary>
        internal void SetFrozen(bool value)
        {
            if (frozenSolid != null) frozenSolid.enabled = value;
            if (iceOverlay != null) iceOverlay.enabled = value;
            if (contactDamage != null) contactDamage.enabled = !value;
            if (value)
            {
                rb.linearVelocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
            else if (rb != null)
            {
                rb.bodyType = originalBodyType;
            }
        }

        // ------------------------------------------------------------------ Pruebas

        [ContextMenu("Probar: aturdir 1.5 s")]
        void DebugStun() => TakeDamage(new DamageInfo { stunDuration = 1.5f, direction = Vector2.right });

        [ContextMenu("Probar: congelar")]
        void DebugFreeze() => TakeDamage(new DamageInfo { freezeBuildup = data != null ? data.freezeThreshold : 99f });

        [ContextMenu("Probar: empujar")]
        void DebugKnockback() => TakeDamage(new DamageInfo { knockback = 6f, direction = new Vector2(-Facing, 0f) });
    }
}
