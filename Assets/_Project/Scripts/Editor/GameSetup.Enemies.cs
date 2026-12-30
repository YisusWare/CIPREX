using System;
using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Hito 5: primeros enemigos (sección 14.1) — soldado, torreta y robot volador.
    /// Los sprites se recortan de Enemies.png (raíz del proyecto) la primera vez; después se pueden
    /// reemplazar por el arte final en Art/Enemies con el mismo nombre.
    /// Los prefabs y los datos se crean solo si no existen (para no pisar valores ajustados); las
    /// referencias (sprites, datos, efectos, sonidos) se reasignan siempre.
    /// </summary>
    public static partial class GameSetup
    {
        const string ConceptSheetPath = "Enemies.png"; // en la raíz del proyecto, fuera de Assets
        const string EnemyDataDir = Root + "/Data/Enemies";
        const string EnemyWeaponDir = EnemyDataDir + "/Weapons";

        const string SoldierSpritePath = EnemiesArtDir + "/Enemy_Soldier.png";
        const string TurretSpritePath = EnemiesArtDir + "/Enemy_Turret.png";
        const string FlyerSpritePath = EnemiesArtDir + "/Enemy_FlyingRobot.png";
        const string IceSpritePath = EnemiesArtDir + "/Enemy_Ice.png";
        const string EnemyBulletSpritePath = ProjectilesArtDir + "/Bullet_Enemy.png";

        const string EnemyBulletPrefabPath = ProjectilePrefabDir + "/Bullet_Enemy.prefab";
        const string SoldierPrefabPath = EnemyPrefabDir + "/Enemy_Soldier.prefab";
        const string TurretPrefabPath = EnemyPrefabDir + "/Enemy_Turret.prefab";
        const string FlyerPrefabPath = EnemyPrefabDir + "/Enemy_FlyingRobot.prefab";

        const string SoldierDataPath = EnemyDataDir + "/Soldier.asset";
        const string TurretDataPath = EnemyDataDir + "/Turret.asset";
        const string FlyerDataPath = EnemyDataDir + "/FlyingRobot.asset";
        const string RifleDataPath = EnemyWeaponDir + "/Soldier_Rifle.asset";
        const string CannonDataPath = EnemyWeaponDir + "/Turret_Cannon.asset";
        const string BlasterDataPath = EnemyWeaponDir + "/FlyingRobot_Blaster.asset";

        // Recortes de Enemies.png en píxeles (x, y desde arriba, ancho, alto).
        static readonly RectInt SoldierCrop = new(7, 10, 24, 41);
        static readonly RectInt FlyerCrop = new(284, 108, 59, 51);
        static readonly RectInt TurretCrop = new(284, 607, 38, 53);

        static readonly Vector2 FeetPivot = new(0.5f, 0f);

        // ------------------------------------------------------------------ Entrada

        static void CreateEnemyArtAndData()
        {
            foreach (var dir in new[] { EnemiesArtDir, EnemyDataDir, EnemyWeaponDir, EnemyPrefabDir, ProjectilesArtDir, ProjectilePrefabDir })
                EnsureFolder(dir);

            CropFromConceptSheet(SoldierSpritePath, SoldierCrop, FeetPivot);
            CropFromConceptSheet(TurretSpritePath, TurretCrop, FeetPivot);
            CropFromConceptSheet(FlyerSpritePath, FlyerCrop, new Vector2(0.5f, 0.5f));

            CreateSpriteIfMissing(IceSpritePath, 16, 16, new Vector2(0.5f, 0.5f), px =>
            {
                FillRect(px, 16, 0, 0, 15, 15, new Color32(200, 240, 255, 200));
                FillRect(px, 16, 1, 1, 14, 14, new Color32(120, 210, 255, 120));
                FillRect(px, 16, 3, 10, 5, 12, new Color32(240, 255, 255, 220));
            });
            CreateSpriteIfMissing(EnemyBulletSpritePath, 6, 6, new Vector2(0.5f, 0.5f), px =>
            {
                FillRect(px, 6, 1, 0, 4, 5, new Color32(255, 90, 60, 255));
                FillRect(px, 6, 0, 1, 5, 4, new Color32(255, 90, 60, 255));
                FillRect(px, 6, 2, 2, 3, 3, new Color32(255, 230, 150, 255));
            });

            foreach (var name in new[] { "Sfx_EnemyHit", "Sfx_EnemyDeath", "Sfx_EnemyShoot" }) EnsureSfx(name);
        }

        static void CreateEnemyPrefabsAndData()
        {
            CreateEnemyArtAndData();
            CreateEnemyBulletPrefab();
            var bullet = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyBulletPrefabPath).GetComponent<Projectile>();

            // Valores iniciales [AJUSTAR]. Solo se aplican al crear el asset.
            var rifle = EnsureWeapon(RifleDataPath, bullet, w =>
            {
                w.damage = 2; w.projectileSpeed = 9f; w.aimMode = EnemyAimMode.Forward;
                w.fireInterval = 1.6f; w.burstCount = 2; w.burstInterval = 0.2f; w.windup = 0.4f;
            });
            var cannon = EnsureWeapon(CannonDataPath, bullet, w =>
            {
                w.damage = 3; w.projectileSpeed = 7f; w.aimMode = EnemyAimMode.EightWayAtPlayer;
                w.fireInterval = 1.8f; w.burstCount = 2; w.burstInterval = TurretBurstInterval; w.windup = 0.5f;
            });
            // Dos cañones: dos balas por disparo, una por cañón (antes era una sola).
            if (cannon.burstCount == 1)
            {
                cannon.burstCount = 2;
                cannon.burstInterval = TurretBurstInterval;
                EditorUtility.SetDirty(cannon);
            }
            var blaster = EnsureWeapon(BlasterDataPath, bullet, w =>
            {
                w.damage = 2; w.projectileSpeed = 6f; w.aimMode = EnemyAimMode.AtPlayer;
                w.fireInterval = 2f; w.burstCount = 3; w.burstInterval = 0.12f; w.windup = 0.4f;
            });

            var soldier = EnsureEnemyData(SoldierDataPath, "Soldado", d =>
            {
                d.maxHealth = 3; d.contactDamage = 2; d.moveSpeed = 1.5f; d.detectionRange = 8f; d.verticalTolerance = 1.5f;
            });
            var turret = EnsureEnemyData(TurretDataPath, "Torreta", d =>
            {
                d.maxHealth = 6; d.contactDamage = 3; d.moveSpeed = 0f; d.detectionRange = 9f; d.knockbackResistance = 1f;
            });
            var flyer = EnsureEnemyData(FlyerDataPath, "Robot volador", d =>
            {
                d.maxHealth = 4; d.contactDamage = 3; d.moveSpeed = 2.5f; d.detectionRange = 9f; d.knockbackResistance = 0.5f;
            });

            // Soldado: cuerpo dinámico con gravedad; dispara hacia adelante desde la mano.
            EnsureEnemyPrefab(SoldierPrefabPath, "Enemy_Soldier", SoldierSpritePath, soldier, rifle,
                dynamicBody: true, hurtSize: new Vector2(1f, 2.4f), hurtOffset: new Vector2(0f, 1.2f),
                muzzle: new Vector2(1.125f, 1.3125f), muzzleRadius: 0f, addBrain: go => go.AddComponent<SoldierBrain>(),
                extraRefresh: go =>
                {
                    // La boca del rifle según el arte de Soldier_Shoot (antes era un valor provisional).
                    var m = go.transform.Find("Muzzle");
                    if (m != null && ((Vector2)m.localPosition - new Vector2(0.9f, 1.45f)).sqrMagnitude < 0.0001f)
                        m.localPosition = new Vector2(1.125f, 1.3125f);
                    // Frames de 42×42 con los pies en (22, 2); Soldier_Shoot está dibujado 3 px más arriba.
                    SetupEnemyAnimations(go, "Soldier", new Vector2Int(42, 42), new Vector2Int(22, 2),
                        ("Shoot", new Vector2Int(23, 5), 12f));
                });

            // Torreta: quieta; el disparo sale del centro en la dirección del tiro.
            EnsureEnemyPrefab(TurretPrefabPath, "Enemy_Turret", TurretSpritePath, turret, cannon,
                dynamicBody: false, hurtSize: TurretHurtSize, hurtOffset: TurretHurtOffset,
                muzzle: Vector2.zero, muzzleRadius: 1.2f, addBrain: go => go.AddComponent<TurretBrain>(),
                extraRefresh: go =>
                {
                    MigrateTurret(go);
                    // Frames de 48×56; la base está en la fila 49 desde arriba (6 px libres debajo).
                    // Clips por dirección: Turret_<Dir>_Shoot y Turret_<Dir>_Death (Horizontal, DiagUp, Diag, Up, Down).
                    SetupEnemyAnimations(go, "Turret", new Vector2Int(48, 56), new Vector2Int(24, 6));
                    // La animación de disparo se reproduce una vez por ráfaga (las dos balas), no por bala.
                    SetBool(go.GetComponent<EnemyAnimator>(), "restartShootPerBurst", true);
                });

            // Robot volador: cinemático, vuela entre sus puntos (hijos de Waypoints). Dispara desde la punta
            // del cañón (abajo, hacia delante).
            EnsureEnemyPrefab(FlyerPrefabPath, "Enemy_FlyingRobot", FlyerSpritePath, flyer, blaster,
                dynamicBody: false, hurtSize: FlyerHurtSize, hurtOffset: FlyerHurtOffset,
                muzzle: FlyerMuzzle, muzzleRadius: 0f, addBrain: go =>
                {
                    var brain = go.AddComponent<FlyerBrain>();
                    var points = Child(go.transform, "Waypoints", 0);
                    Child(points.transform, "Point_A", 0, new Vector2(-4f, 0f));
                    Child(points.transform, "Point_B", 0, new Vector2(4f, 1f));
                    SetRef(brain, "waypoints", points.transform);
                    return brain;
                },
                extraRefresh: go =>
                {
                    MigrateFlyer(go);
                    // Frames de 48×48 con el pivote en el centro (vuela: no hay pies).
                    SetupEnemyAnimations(go, "FlyingRobot", new Vector2Int(48, 48), new Vector2Int(24, 24));
                });
        }

        /// <summary>2 frames del clip de disparo (12 fps): la segunda bala sale con el retroceso del segundo cañón.</summary>
        const float TurretBurstInterval = 2f / 12f;
        /// <summary>Separación entre los dos cañones (u), perpendicular al disparo.</summary>
        const float TurretMuzzleSpread = 0.3125f;

        static readonly Vector2 TurretHurtSize = new Vector2(2.2f, 2.4f);
        static readonly Vector2 TurretHurtOffset = new Vector2(0f, 1.25f);

        /// <summary>Torreta con la caja provisional (1.9×2.8): la pasa al tamaño del arte final.</summary>
        static void MigrateTurret(GameObject go)
        {
            var hurtT = go.transform.Find("Hurtbox");
            var hurt = hurtT != null ? hurtT.GetComponent<BoxCollider2D>() : null;
            if (hurt != null && (hurt.size - new Vector2(1.9f, 2.8f)).sqrMagnitude < 0.0001f)
                ResizeEnemyBoxes(go, TurretHurtSize, TurretHurtOffset);
            if (go.TryGetComponent(out EnemyWeapon weapon))
            {
                var so = new SerializedObject(weapon);
                var radius = so.FindProperty("muzzleRadius");
                if (Mathf.Approximately(radius.floatValue, 1f)) radius.floatValue = 1.2f;
                var spread = so.FindProperty("muzzleSpread");
                if (spread.floatValue == 0f) spread.floatValue = TurretMuzzleSpread;
                // Boca por dirección, medida en el arte (base en (24, 6), mirando a la izquierda). [AJUSTAR]
                so.FindProperty("useAimMuzzles").boolValue = true;
                var m = so.FindProperty("aimMuzzles");
                if (m.FindPropertyRelative("horizontal").vector2Value == Vector2.zero)
                {
                    m.FindPropertyRelative("horizontal").vector2Value = new Vector2(1.25f, 1f);       // (4, 34) px
                    m.FindPropertyRelative("diagonalUp").vector2Value = new Vector2(1.1875f, 1.3125f); // (5, 29) px
                    m.FindPropertyRelative("diagonalDown").vector2Value = new Vector2(1.125f, 0.625f); // (6, 40) px
                    m.FindPropertyRelative("up").vector2Value = new Vector2(0f, 2.4375f);
                    m.FindPropertyRelative("down").vector2Value = new Vector2(0f, 0.0625f);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

        }

        /// <summary>Hurtbox, daño por contacto, sólido de congelado y hielo con un tamaño nuevo.</summary>
        static void ResizeEnemyBoxes(GameObject go, Vector2 size, Vector2 offset)
        {
            if (go.transform.Find("Hurtbox") is { } h && h.TryGetComponent(out BoxCollider2D hurt))
            {
                hurt.size = size;
                hurt.offset = offset;
            }
            if (go.transform.Find("Contact") is { } c && c.TryGetComponent(out BoxCollider2D contact))
            {
                contact.size = size * 0.9f;
                contact.offset = offset;
            }
            if (go.transform.Find("FrozenSolid") is { } s && s.TryGetComponent(out BoxCollider2D solid))
            {
                solid.size = size;
                solid.offset = offset;
            }
            if (go.transform.Find("Ice") is { } ice)
            {
                ice.localPosition = offset;
                ice.localScale = new Vector3(size.x, size.y, 1f);
            }
        }

        static readonly Vector2 FlyerHurtSize = new Vector2(1.9f, 2.4f);
        static readonly Vector2 FlyerHurtOffset = new Vector2(0f, 0.0625f);
        static readonly Vector2 FlyerMuzzle = new Vector2(0.4375f, -0.875f);

        /// <summary>
        /// Prefab del robot creado con los valores provisionales (frames 64×56, disparo desde un radio):
        /// lo pasa a la caja del arte final y a la boca del cañón. Si ya se cambió a mano, no lo toca.
        /// </summary>
        static void MigrateFlyer(GameObject go)
        {
            var hurtT = go.transform.Find("Hurtbox");
            var hurt = hurtT != null ? hurtT.GetComponent<BoxCollider2D>() : null;
            if (hurt != null && (hurt.size - new Vector2(2.6f, 2.4f)).sqrMagnitude < 0.0001f)
            {
                hurt.size = FlyerHurtSize;
                hurt.offset = FlyerHurtOffset;
                var contactT = go.transform.Find("Contact");
                if (contactT != null && contactT.TryGetComponent(out BoxCollider2D contact))
                {
                    contact.size = FlyerHurtSize * 0.9f;
                    contact.offset = FlyerHurtOffset;
                }
                var solidT = go.transform.Find("FrozenSolid");
                if (solidT != null && solidT.TryGetComponent(out BoxCollider2D solid))
                {
                    solid.size = FlyerHurtSize;
                    solid.offset = FlyerHurtOffset;
                }
                var ice = go.transform.Find("Ice");
                if (ice != null)
                {
                    ice.localPosition = FlyerHurtOffset;
                    ice.localScale = new Vector3(FlyerHurtSize.x, FlyerHurtSize.y, 1f);
                }
            }

            // Su muerte ya trae la explosión dibujada: desaparece al terminar el clip, sin quedarse ni
            // parpadear (si no, el humo del último frame se queda flotando).
            if (go.TryGetComponent(out Enemy enemy))
            {
                var so = new SerializedObject(enemy);
                var hold = so.FindProperty("deathHold");
                var blink = so.FindProperty("deathBlink");
                if (Mathf.Approximately(hold.floatValue, 0.6f) && Mathf.Approximately(blink.floatValue, 0.6f))
                {
                    hold.floatValue = 0f;
                    blink.floatValue = 0f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (go.TryGetComponent(out EnemyWeapon weapon) && go.transform.Find("Muzzle") == null)
            {
                SetFloat(weapon, "muzzleRadius", 0f);
                SetRef(weapon, "muzzle", Child(go.transform, "Muzzle", LayerMask.NameToLayer("Enemy"), FlyerMuzzle).transform);
            }
        }

        // ------------------------------------------------------------------ Sprites

        /// <summary>Recorta un sprite de Enemies.png si todavía no existe el PNG (para no pisar el arte final).</summary>
        static void CropFromConceptSheet(string path, RectInt crop, Vector2 pivot)
        {
            if (File.Exists(path)) return;
            if (!File.Exists(ConceptSheetPath))
            {
                Debug.LogWarning($"[Setup] No se encontró {ConceptSheetPath} en la raíz del proyecto; {path} será un cuadro de color.");
                CreateSpriteIfMissing(path, crop.width, crop.height, pivot, px =>
                    FillRect(px, crop.width, 0, 0, crop.width - 1, crop.height - 1, new Color32(200, 80, 80, 255)));
                return;
            }

            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            sheet.LoadImage(File.ReadAllBytes(ConceptSheetPath));
            int yFromBottom = sheet.height - crop.y - crop.height;
            var pixels = sheet.GetPixels32();
            int sheetW = sheet.width;
            Object.DestroyImmediate(sheet);

            CreateSpriteIfMissing(path, crop.width, crop.height, pivot, px =>
            {
                for (int y = 0; y < crop.height; y++)
                    for (int x = 0; x < crop.width; x++)
                        px[y * crop.width + x] = pixels[(yFromBottom + y) * sheetW + crop.x + x];
            });
        }

        // ------------------------------------------------------------------ Datos

        static EnemyWeaponData EnsureWeapon(string path, Projectile bullet, Action<EnemyWeaponData> initial)
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<EnemyWeaponData>(path) == null;
            var w = EnsureAsset<EnemyWeaponData>(path);
            if (isNew) initial(w);
            if (w.projectilePrefab == null) w.projectilePrefab = bullet;
            if (w.fireSfx == null) w.fireSfx = EnsureSfx("Sfx_EnemyShoot");
            EditorUtility.SetDirty(w);
            return w;
        }

        static EnemyData EnsureEnemyData(string path, string displayName, Action<EnemyData> initial)
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<EnemyData>(path) == null;
            var d = EnsureAsset<EnemyData>(path);
            if (isNew)
            {
                d.displayName = displayName;
                initial(d);
            }
            EditorUtility.SetDirty(d);
            return d;
        }

        // ------------------------------------------------------------------ Prefabs

        static void CreateEnemyBulletPrefab()
        {
            EnsurePrefab(EnemyBulletPrefabPath, "Bullet_Enemy", go =>
            {
                go.layer = LayerMask.NameToLayer("EnemyProjectile");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 20;
                // Collider trigger + Rigidbody cinemático: así la espada lo detecta y lo destruye (7.3).
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.1875f;
                var projectile = go.AddComponent<Projectile>();
                SetMask(projectile, "targetMask", LayerMask.GetMask("PlayerHurtbox"));
                SetMask(projectile, "solidMask", LayerMask.GetMask("Ground", "AbilityObstacle"));
                SetFloat(projectile, "radius", 0.125f);
                SetFloat(projectile, "maxLifetime", 4f);
            }, go => go.GetComponent<SpriteRenderer>().sprite = LoadSprite(EnemyBulletSpritePath));
        }

        static void EnsureEnemyPrefab(string path, string name, string spritePath, EnemyData data, EnemyWeaponData weaponData,
            bool dynamicBody, Vector2 hurtSize, Vector2 hurtOffset, Vector2 muzzle, float muzzleRadius,
            Func<GameObject, EnemyBrain> addBrain, Action<GameObject> extraRefresh = null)
        {
            EnsurePrefab(path, name, go =>
            {
                int enemyLayer = LayerMask.NameToLayer("Enemy");
                go.layer = enemyLayer;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                if (dynamicBody)
                {
                    rb.bodyType = RigidbodyType2D.Dynamic;
                    rb.gravityScale = 3f;
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                    // Collider físico para pisar el suelo (capa Enemy: choca con el suelo, no con el jugador).
                    var body = go.AddComponent<BoxCollider2D>();
                    body.size = new Vector2(hurtSize.x * 0.8f, hurtSize.y);
                    body.offset = hurtOffset;
                    body.sharedMaterial = EnsureNoFrictionMaterial();
                }
                else
                {
                    rb.bodyType = RigidbodyType2D.Kinematic;
                }

                var visual = Child(go.transform, "Visual", enemyLayer);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = EnsureFlashMaterial();
                sr.sortingOrder = 5;

                var hurtboxGO = Child(go.transform, "Hurtbox", LayerMask.NameToLayer("EnemyHurtbox"));
                var hurtbox = hurtboxGO.AddComponent<BoxCollider2D>();
                hurtbox.isTrigger = true;
                hurtbox.size = hurtSize;
                hurtbox.offset = hurtOffset;

                var contactGO = Child(go.transform, "Contact", enemyLayer);
                var contactCol = contactGO.AddComponent<BoxCollider2D>();
                contactCol.isTrigger = true;
                contactCol.size = hurtSize * 0.9f;
                contactCol.offset = hurtOffset;
                var contact = contactGO.AddComponent<ContactDamage>();
                SetMask(contact, "targetMask", LayerMask.GetMask("PlayerHurtbox"));

                // Congelado: collider sólido en la capa Ground (el jugador se para encima) y hielo encima.
                var solidGO = Child(go.transform, "FrozenSolid", LayerMask.NameToLayer("Ground"));
                var solid = solidGO.AddComponent<BoxCollider2D>();
                solid.size = hurtSize;
                solid.offset = hurtOffset;
                solid.enabled = false;
                var iceGO = Child(go.transform, "Ice", enemyLayer, hurtOffset);
                iceGO.transform.localScale = new Vector3(hurtSize.x, hurtSize.y, 1f);
                var ice = iceGO.AddComponent<SpriteRenderer>();
                ice.sortingOrder = 6;
                ice.enabled = false;

                var flash = go.AddComponent<DamageFlash>();
                SetRefArray(flash, "renderers", new Object[] { sr });

                var enemy = go.AddComponent<Enemy>();
                SetRef(enemy, "visual", visual.transform);
                SetRef(enemy, "flash", flash);
                SetRef(enemy, "hurtbox", hurtbox);
                SetRef(enemy, "contactDamage", contact);
                SetRef(enemy, "frozenSolid", solid);
                SetRef(enemy, "iceOverlay", ice);
                SetMask(enemy, "solidMask", LayerMask.GetMask("Ground", "AbilityObstacle"));

                var weapon = go.AddComponent<EnemyWeapon>();
                if (muzzleRadius > 0f) SetFloat(weapon, "muzzleRadius", muzzleRadius);
                else SetRef(weapon, "muzzle", Child(go.transform, "Muzzle", enemyLayer, muzzle).transform);

                var brain = addBrain(go);
                SetRef(brain, "weapon", weapon);
            }, go =>
            {
                go.transform.Find("Visual").GetComponent<SpriteRenderer>().sprite = LoadSprite(spritePath);
                go.transform.Find("Ice").GetComponent<SpriteRenderer>().sprite = LoadSprite(IceSpritePath);
                var enemy = go.GetComponent<Enemy>();
                SetRef(enemy, "data", data);
                SetRef(enemy, "deathEffect", AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath)?.GetComponent<Explosion>());
                SetRef(enemy, "hitSfx", EnsureSfx("Sfx_EnemyHit"));
                SetRef(enemy, "deathSfx", EnsureSfx("Sfx_EnemyDeath"));
                SetRef(go.GetComponent<EnemyWeapon>(), "data", weaponData);
                extraRefresh?.Invoke(go);
            });
        }

        // ------------------------------------------------------------------ Animación

        static readonly string[] EnemyClipNames =
        {
            EnemyAnimator.Idle, EnemyAnimator.Walk, EnemyAnimator.Fly, EnemyAnimator.Shoot, EnemyAnimator.Turn, EnemyAnimator.Stunned,
        };

        /// <summary>
        /// Busca las tiras Art/Enemies/&lt;nombre&gt;/&lt;nombre&gt;_&lt;Clip&gt;.png, las corta (frames de frameSize,
        /// pies en feetPixels; cada clip puede tener su propio pivote y fps) y llena el EnemyAnimator.
        /// Los clips que no existen se saltan: el enemigo usa su sprite fijo.
        /// </summary>
        static void SetupEnemyAnimations(GameObject root, string name, Vector2Int frameSize, Vector2Int feetPixels,
            params (string clip, Vector2Int pivot, float fps)[] overrides)
        {
            var found = new List<(string clip, Object[] frames, float fps, bool loop)>();
            var clipNames = new List<string>(EnemyClipNames);
            // Clips de muerte: Death, Death2, Death3… (al morir se elige uno al azar).
            string dir = $"{EnemiesArtDir}/{name}";
            if (Directory.Exists(dir))
            {
                // Por dirección (torreta): <Dir>_Shoot y <Dir>_Death*.
                foreach (var pattern in new[]
                         {
                             $"{name}_{EnemyAnimator.Death}*.png", $"{name}_*_{EnemyAnimator.Shoot}.png",
                             $"{name}_*_{EnemyAnimator.Death}*.png",
                         })
                    foreach (var file in Directory.GetFiles(dir, pattern))
                    {
                        string clipName = Path.GetFileNameWithoutExtension(file).Substring(name.Length + 1);
                        if (!clipNames.Contains(clipName)) clipNames.Add(clipName);
                    }
            }

            foreach (var clip in clipNames)
            {
                string path = $"{EnemiesArtDir}/{name}/{name}_{clip}.png";
                if (!File.Exists(path)) continue;

                var pivot = feetPixels;
                bool isShoot = clip == EnemyAnimator.Shoot || clip.EndsWith("_" + EnemyAnimator.Shoot);
                bool isDeath = clip.StartsWith(EnemyAnimator.Death) || clip.Contains("_" + EnemyAnimator.Death);
                float fps = isShoot ? 12f : 10f;
                foreach (var o in overrides)
                    if (o.clip == clip) { pivot = o.pivot; fps = o.fps; }

                SliceStrip(path, frameSize.x, frameSize.y, pivot);
                var frames = LoadFrames(path);
                if (frames.Length == 0) continue;
                bool loop = !isShoot && clip != EnemyAnimator.Turn && !isDeath;
                found.Add((clip, frames, fps, loop));
            }

            var animator = root.GetComponent<EnemyAnimator>();
            if (animator == null) animator = root.AddComponent<EnemyAnimator>();
            var so = new SerializedObject(animator);
            so.FindProperty("enemy").objectReferenceValue = root.GetComponent<Enemy>();
            so.FindProperty("target").objectReferenceValue = root.transform.Find("Visual").GetComponent<SpriteRenderer>();
            so.FindProperty("weapon").objectReferenceValue = root.GetComponent<EnemyWeapon>();
            var list = so.FindProperty("clips");
            list.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("name").stringValue = found[i].clip;
                e.FindPropertyRelative("fps").floatValue = found[i].fps;
                e.FindPropertyRelative("loop").boolValue = found[i].loop;
                var frames = e.FindPropertyRelative("frames");
                frames.arraySize = found[i].frames.Length;
                for (int f = 0; f < found[i].frames.Length; f++)
                    frames.GetArrayElementAtIndex(f).objectReferenceValue = found[i].frames[f];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Escena

        /// <summary>
        /// Enemigos del nivel de prueba: soldados en el pasillo (x 28) y antes de los fosos (x 76),
        /// la torreta sobre la plataforma sólida (x 134) y el robot volador sobre los fosos (x 106).
        /// </summary>
        static void PlaceTestEnemies(Scene scene)
        {
            var root = new GameObject("Hito5_Enemigos").transform;
            PlaceInstance(AssetDatabase.LoadAssetAtPath<GameObject>(SoldierPrefabPath), scene, root, "Soldado_Pasillo", new Vector3(28f, 0f, 0f));
            PlaceInstance(AssetDatabase.LoadAssetAtPath<GameObject>(SoldierPrefabPath), scene, root, "Soldado_Fosos", new Vector3(76f, 0f, 0f));
            PlaceInstance(AssetDatabase.LoadAssetAtPath<GameObject>(TurretPrefabPath), scene, root, "Torreta", new Vector3(134f, 4f, 0f));
            PlaceInstance(AssetDatabase.LoadAssetAtPath<GameObject>(FlyerPrefabPath), scene, root, "RobotVolador", new Vector3(106f, 6f, 0f));
        }
    }
}
