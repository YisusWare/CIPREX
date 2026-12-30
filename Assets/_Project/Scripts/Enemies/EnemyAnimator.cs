using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Un clip de enemigo: frames de una tira, velocidad y si hace loop.</summary>
    [Serializable]
    public class EnemyClip
    {
        public string name;
        public Sprite[] frames;
        public float fps = 10f;
        public bool loop = true;

        public float Length => frames != null && frames.Length > 0 && fps > 0f ? frames.Length / fps : 0f;
    }

    /// <summary>
    /// Animación de enemigos por sprites (sin Animator): elige el clip según lo que hace el enemigo.
    /// Al morir reproduce uno de sus clips de muerte al azar (Death, Death2, Death3…) y se queda en el último frame.
    /// Prioridad en vida: girarse (Flip) → aturdido (Stunned) → disparar (Shoot; entre disparos se queda en su
    /// último frame mientras apunta) → moverse (Walk o Fly) → quieto (Idle). Si falta un clip, usa el
    /// siguiente de la lista o, al final, el sprite fijo del enemigo. Congelado se queda en el frame actual.
    /// Los clips los llena el setup con las tiras de Art/Enemies/&lt;Enemigo&gt;/&lt;Enemigo&gt;_&lt;Clip&gt;.png.
    ///
    /// Clips por dirección (torreta): &lt;Dir&gt;_Shoot y &lt;Dir&gt;_Death (con Dir = Horizontal, DiagUp, Diag o
    /// DiagDown, Up, Down) se eligen según EnemyWeapon.AimDirection. Si no tiene Idle, quieto muestra el primer
    /// frame del disparo en la última dirección; al morir usa la muerte de esa dirección.
    /// </summary>
    public class EnemyAnimator : MonoBehaviour
    {
        public const string Idle = "Idle", Walk = "Walk", Fly = "Fly", Shoot = "Shoot", Turn = "Flip", Stunned = "Stunned";
        /// <summary>Prefijo de los clips de muerte: Death, Death2, Death3… (se elige uno al azar).</summary>
        public const string Death = "Death";
        /// <summary>Prefijos de los clips por dirección.</summary>
        public const string AimHorizontal = "Horizontal", AimDiagUp = "DiagUp", AimDiagDown = "Diag", AimUp = "Up", AimDown = "Down";

        [SerializeField] Enemy enemy;
        [SerializeField] SpriteRenderer target;
        [SerializeField] EnemyWeapon weapon;
        [SerializeField] List<EnemyClip> clips = new();
        [Tooltip("Velocidad (u/s) a partir de la cual se considera que se mueve.")]
        [SerializeField] float moveThreshold = 0.05f;
        [Tooltip("El clip de disparo se reinicia una vez por ráfaga y no con cada bala (torreta de dos cañones).")]
        [SerializeField] bool restartShootPerBurst;

        readonly Dictionary<string, EnemyClip> byName = new();
        readonly List<EnemyClip> deathClips = new();
        // Muertes por dirección ("" = sin dirección).
        readonly Dictionary<string, List<EnemyClip>> deathByAim = new();
        string aimKey = AimHorizontal;
        bool holdFirstFrame;
        bool dying;
        Sprite fallback;
        EnemyClip current;
        float time;
        bool restartShoot;

        void Awake()
        {
            if (enemy == null) enemy = GetComponent<Enemy>();
            if (target != null) fallback = target.sprite;
            foreach (var c in clips)
                if (c != null && !string.IsNullOrEmpty(c.name) && c.frames != null && c.frames.Length > 0)
                {
                    byName[c.name] = c;
                    string prefix = null;
                    if (c.name.StartsWith(Death)) prefix = "";
                    else
                    {
                        int k = c.name.IndexOf("_" + Death, StringComparison.Ordinal);
                        if (k > 0) prefix = NormalizeAim(c.name.Substring(0, k));
                    }
                    if (prefix == null) continue;
                    deathClips.Add(c);
                    if (!deathByAim.TryGetValue(prefix, out var list)) deathByAim[prefix] = list = new List<EnemyClip>();
                    list.Add(c);
                }
        }

        void OnEnable()
        {
            if (weapon == null) return;
            if (restartShootPerBurst) weapon.BurstStarted += OnFired;
            else weapon.Fired += OnFired;
        }

        void OnDisable()
        {
            if (weapon == null) return;
            weapon.BurstStarted -= OnFired;
            weapon.Fired -= OnFired;
        }

        void OnFired() => restartShoot = true;

        public bool Has(string clipName) => byName.ContainsKey(clipName);
        public bool HasDeath => deathClips.Count > 0;

        /// <summary>Reproduce un clip de muerte al azar. Devuelve su duración (0 si no tiene).</summary>
        public float PlayDeath()
        {
            if (deathClips.Count == 0 || target == null) return 0f;
            // La muerte de la dirección en la que apuntaba; si no hay, las generales; si no, cualquiera.
            if (!deathByAim.TryGetValue(aimKey, out var pool) && !deathByAim.TryGetValue("", out pool))
                pool = deathClips;
            current = pool[UnityEngine.Random.Range(0, pool.Count)];
            holdFirstFrame = false;
            time = 0f;
            dying = true;
            target.sprite = current.frames[0];
            return current.Length;
        }

        /// <summary>Duración del clip, o 0 si no existe (el giro sin clip es instantáneo).</summary>
        public float ClipLength(string clipName) => byName.TryGetValue(clipName, out var c) ? c.Length : 0f;

        void LateUpdate()
        {
            if (enemy == null || target == null) return;
            if (dying)
            {
                time += Time.deltaTime;
                int f = Mathf.Min(Mathf.FloorToInt(time * current.fps), current.frames.Length - 1);
                target.sprite = current.frames[f];
                return;
            }
            if (enemy.IsDead || enemy.IsFrozen) return;

            if (weapon != null && weapon.IsArmed) aimKey = AimKeyFor(weapon.AimDirection);

            var next = Choose();
            bool restart = next != null && IsShoot(next) && restartShoot && !holdFirstFrame;
            restartShoot = false;
            if (next != current || restart)
            {
                // Al empezar a apuntar se ve directo la pose final del disparo; cada disparo la reinicia.
                time = next != null && IsShoot(next) && !restart && next != current ? next.Length : 0f;
                current = next;
            }
            else
            {
                time += Time.deltaTime;
            }

            if (current == null)
            {
                if (fallback != null) target.sprite = fallback;
                return;
            }
            if (holdFirstFrame)
            {
                target.sprite = current.frames[0];
                return;
            }
            int i = Mathf.FloorToInt(time * current.fps);
            i = current.loop ? i % current.frames.Length : Mathf.Min(i, current.frames.Length - 1);
            target.sprite = current.frames[i];
        }

        static bool IsShoot(EnemyClip c) => c != null && (c.name == Shoot || c.name.EndsWith("_" + Shoot));

        static string NormalizeAim(string key) => key == "DiagDown" ? AimDiagDown : key;

        /// <summary>Dirección de apuntado → prefijo de clip (el lado lo da el volteo del sprite).</summary>
        static string AimKeyFor(Vector2 aim)
        {
            if (Mathf.Abs(aim.y) < 0.2f) return AimHorizontal;
            if (Mathf.Abs(aim.x) < 0.2f) return aim.y > 0f ? AimUp : AimDown;
            return aim.y > 0f ? AimDiagUp : AimDiagDown;
        }

        /// <summary>El clip de disparo de la dirección actual, o el general.</summary>
        EnemyClip ShootClip()
        {
            if (byName.TryGetValue(aimKey + "_" + Shoot, out var c)) return c;
            if (aimKey == AimDiagDown && byName.TryGetValue("DiagDown_" + Shoot, out c)) return c;
            return byName.TryGetValue(Shoot, out c) ? c : null;
        }

        EnemyClip Choose()
        {
            holdFirstFrame = false;
            if (enemy.IsTurning && byName.TryGetValue(Turn, out var turn)) return turn;
            if (enemy.IsStunned && byName.TryGetValue(Stunned, out var stunned)) return stunned;
            bool aiming = weapon != null && weapon.IsArmed;
            var shoot = ShootClip();
            if ((aiming || restartShoot) && shoot != null) return shoot;
            if (IsShoot(current) && !current.loop && time < current.Length) return current;

            bool moving = enemy.Body.linearVelocity.sqrMagnitude > moveThreshold * moveThreshold;
            if (moving)
            {
                if (byName.TryGetValue(Walk, out var walk)) return walk;
                if (byName.TryGetValue(Fly, out var fly)) return fly;
            }
            if (byName.TryGetValue(Idle, out var idle)) return idle;
            if (byName.TryGetValue(Fly, out var hover)) return hover;
            // Sin Idle (torreta): quieto en la pose de la última dirección, primer frame del disparo.
            if (shoot != null && shoot.name != Shoot) holdFirstFrame = true;
            return holdFirstFrame ? shoot : null;
        }
    }
}
