using Game.Audio;
using Game.Combat;
using Game.Enemies;
using Game.Level;
using Game.Pickups;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Game.EditorTools
{
    /// <summary>
    /// Hito 5: pickups y drops (10.2), checkpoints, peligros (pinchos y fosos), reaparición de enemigos
    /// y DamageZone (8.7).
    /// </summary>
    public static partial class GameSetup
    {
        const string PickupArtDir = Root + "/Art/Pickups";
        const string LevelArtDir = Root + "/Art/Level";
        const string PickupDataDir = Root + "/Data/Pickups";
        const string PickupPrefabPath = LevelPrefabDir + "/Pickup.prefab";
        const string CheckpointPrefabPath = LevelPrefabDir + "/Checkpoint.prefab";
        const string SpikesPrefabPath = LevelPrefabDir + "/Spikes.prefab";
        const string CheckpointOffPath = LevelArtDir + "/Checkpoint_Off.png";
        const string CheckpointOnPath = LevelArtDir + "/Checkpoint_On.png";

        // nombre, tipo, cantidad, tamaño del sprite placeholder
        static readonly (string name, PickupKind kind, int amount, int size)[] PickupTypes =
        {
            ("HealthSmall", PickupKind.Health, 2, 8),
            ("HealthLarge", PickupKind.Health, 10, 12),
            ("EnergySmall", PickupKind.Energy, 2, 8),
            ("EnergyLarge", PickupKind.Energy, 10, 12),
        };

        // Tabla de drops por defecto de los enemigos (una tirada: 30 % de soltar algo). [AJUSTAR]
        static readonly (string name, float chance)[] DefaultDrops =
        {
            ("HealthSmall", 0.12f), ("EnergySmall", 0.12f), ("HealthLarge", 0.03f), ("EnergyLarge", 0.03f),
        };

        static string PickupSpritePath(string name) => $"{PickupArtDir}/Pickup_{name}.png";
        static string PickupDataPath(string name) => $"{PickupDataDir}/Pickup_{name}.asset";

        // ------------------------------------------------------------------ Arte

        /// <summary>Placeholders: cápsulas roja (vida) y cian (energía), pivote abajo; banderas de checkpoint.</summary>
        static void CreatePickupArt()
        {
            EnsureFolder(PickupArtDir);
            EnsureFolder(LevelArtDir);
            var bottom = new Vector2(0.5f, 0f);
            var outline = new Color32(20, 20, 30, 255);
            var white = new Color32(255, 255, 255, 255);
            foreach (var (name, kind, _, size) in PickupTypes)
            {
                var color = kind == PickupKind.Health ? new Color32(230, 50, 60, 255) : new Color32(60, 200, 240, 255);
                CreateSpriteIfMissing(PickupSpritePath(name), size, size, bottom, px =>
                {
                    FillRect(px, size, 0, 1, size - 1, size - 2, outline);
                    FillRect(px, size, 1, 0, size - 2, size - 1, outline);
                    FillRect(px, size, 1, 1, size - 2, size - 2, color);
                    FillRect(px, size, 2, size - 3, 3, size - 3, white); // brillo
                    // franja central
                    FillRect(px, size, 1, size / 2 - 1, size - 2, size / 2 - 1, outline);
                });
            }

            CreateSpriteIfMissing(CheckpointOffPath, 16, 32, bottom, px => PaintFlag(px, new Color32(120, 120, 140, 255)));
            CreateSpriteIfMissing(CheckpointOnPath, 16, 32, bottom, px => PaintFlag(px, new Color32(70, 220, 110, 255)));

            foreach (var n in new[] { "Sfx_PickupHealth", "Sfx_PickupEnergy", "Sfx_Checkpoint" }) EnsureSfx(n);
        }

        static void PaintFlag(Color32[] px, Color32 flag)
        {
            var pole = new Color32(200, 200, 210, 255);
            var dark = new Color32(30, 30, 40, 255);
            FillRect(px, 16, 3, 0, 12, 1, dark);   // base
            FillRect(px, 16, 7, 2, 8, 29, pole);  // mástil
            FillRect(px, 16, 9, 20, 14, 28, flag); // bandera
        }

        // ------------------------------------------------------------------ Prefabs y datos

        static void CreatePickupAndLevelPrefabs()
        {
            if (LoadSprite(PickupSpritePath("HealthSmall")) == null || LoadSprite(CheckpointOffPath) == null)
                CreatePickupArt();
            EnsureFolder(PickupDataDir);

            // Pickup genérico: los datos ponen el sprite y la cantidad.
            EnsurePrefab(PickupPrefabPath, "Pickup", go =>
            {
                go.layer = LayerMask.NameToLayer("Pickup");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 3;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 2.5f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.5f, 0.5f);
                box.offset = new Vector2(0f, 0.25f);
                var pickup = go.AddComponent<Pickup>();
                SetRef(pickup, "spriteRenderer", sr);
            }, null);
            var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath).GetComponent<Pickup>();

            foreach (var (name, kind, amount, _) in PickupTypes)
            {
                string path = PickupDataPath(name);
                bool isNew = AssetDatabase.LoadAssetAtPath<PickupData>(path) == null;
                var data = EnsureAsset<PickupData>(path);
                if (isNew)
                {
                    data.kind = kind;
                    data.amount = amount;
                }
                if (data.frames == null || data.frames.Length == 0)
                    data.frames = new[] { LoadSprite(PickupSpritePath(name)) };
                if (data.sfx == null) data.sfx = EnsureSfx(kind == PickupKind.Health ? "Sfx_PickupHealth" : "Sfx_PickupEnergy");
                data.prefab = pickupPrefab;
                EditorUtility.SetDirty(data);
            }

            // Checkpoint: bandera que cambia de color al activarse.
            EnsurePrefab(CheckpointPrefabPath, "Checkpoint", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = -2;
                var cp = go.AddComponent<Checkpoint>();
                SetRef(cp, "spriteRenderer", sr);
            }, go =>
            {
                var cp = go.GetComponent<Checkpoint>();
                go.GetComponent<SpriteRenderer>().sprite = LoadSprite(CheckpointOffPath);
                SetRef(cp, "inactiveSprite", LoadSprite(CheckpointOffPath));
                SetRef(cp, "activeSprite", LoadSprite(CheckpointOnPath));
                SetRef(cp, "activateSfx", EnsureSfx("Sfx_Checkpoint"));
            });

            // Pinchos: matan al instante al jugador y a los enemigos (ignoran los i-frames, 10.1).
            // 1 tile; en la escena se estira con el tamaño del SpriteRenderer y del collider.
            EnsurePrefab(SpikesPrefabPath, "Spikes", go =>
            {
                go.layer = LayerMask.NameToLayer("Hazard");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = Vector2.one;
                sr.sortingOrder = 1;
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.875f, 0.4375f);
                col.offset = new Vector2(0f, -0.28125f);
                var damage = go.AddComponent<ContactDamage>();
                SetBool(damage, "instantKill", true);
                SetMask(damage, "targetMask", LayerMask.GetMask("PlayerHurtbox", "EnemyHurtbox"));
            }, go => go.GetComponent<SpriteRenderer>().sprite = LoadSprite(HazardPath));

            AssignDefaultDrops();
        }

        /// <summary>Pone la tabla de drops por defecto a los enemigos que no tienen ninguna.</summary>
        static void AssignDefaultDrops()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyData", new[] { EnemyDataDir }))
            {
                var data = AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || (data.drops != null && data.drops.Length > 0)) continue;
                data.drops = new PickupDrop[DefaultDrops.Length];
                for (int i = 0; i < DefaultDrops.Length; i++)
                    data.drops[i] = new PickupDrop
                    {
                        pickup = AssetDatabase.LoadAssetAtPath<PickupData>(PickupDataPath(DefaultDrops[i].name)),
                        chance = DefaultDrops[i].chance,
                    };
                EditorUtility.SetDirty(data);
            }
        }

        static void SetBool(Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ Escena de prueba

        /// <summary>
        /// Objetos del Hito 5 en el nivel de prueba:
        /// - Pickups de vida y energía en el pasillo (x 14..17) para probarlos.
        /// - Checkpoints en x 41 (después del pasillo), x 78 (antes de los fosos) y x 125 (después).
        /// - Pinchos en el fondo del foso de 7 tiles (x 100..106).
        /// - El foso de 9 tiles (x 113..121) se vuelve sin fondo, con una zona de muerte debajo del nivel.
        /// - EnemyRespawner: los enemigos vuelven a su sitio al reaparecer el jugador.
        /// </summary>
        static void PlaceHito5LevelObjects(Scene scene, Tilemap groundMap)
        {
            var root = new GameObject("Hito5_Nivel").transform;

            var pickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPrefabPath);
            float x = 14f;
            foreach (var (name, _, _, _) in PickupTypes)
            {
                var go = PlaceAndReturn(pickupPrefab, scene, root, "Pickup_" + name, new Vector3(x, 0f, 0f));
                if (go != null) SetRef(go.GetComponent<Pickup>(), "data", AssetDatabase.LoadAssetAtPath<PickupData>(PickupDataPath(name)));
                x += 1f;
            }

            var checkpointPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointPrefabPath);
            int order = 1;
            foreach (float cx in new[] { 41.5f, 78.5f, 125.5f })
            {
                var go = PlaceAndReturn(checkpointPrefab, scene, root, $"Checkpoint_{order}", new Vector3(cx, 0f, 0f));
                if (go != null) SetInt(go.GetComponent<Checkpoint>(), "order", order);
                order++;
            }

            // Pinchos en el fondo del foso de 7 (fondo en y = -3).
            var spikes = PlaceAndReturn(AssetDatabase.LoadAssetAtPath<GameObject>(SpikesPrefabPath), scene, root,
                "Pinchos_Foso7", new Vector3(103.5f, -2.5f, 0f));
            if (spikes != null)
            {
                spikes.GetComponent<SpriteRenderer>().size = new Vector2(7f, 1f);
                spikes.GetComponent<BoxCollider2D>().size = new Vector2(6.875f, 0.4375f);
            }

            // Foso de 9 sin fondo + zona de muerte debajo de todo el nivel (fosos).
            Clear(groundMap, 113, -4, 121, -1);
            groundMap.CompressBounds();
            var kill = new GameObject("ZonaDeMuerte") { layer = LayerMask.NameToLayer("Hazard") };
            kill.transform.SetParent(root, false);
            kill.transform.position = new Vector3(82f, -5.5f, 0f);
            var killCol = kill.AddComponent<BoxCollider2D>();
            killCol.isTrigger = true;
            killCol.size = new Vector2(190f, 3f);
            var killDamage = kill.AddComponent<ContactDamage>();
            SetBool(killDamage, "instantKill", true);
            SetMask(killDamage, "targetMask", LayerMask.GetMask("PlayerHurtbox", "EnemyHurtbox"));

            new GameObject("EnemyRespawner").AddComponent<EnemyRespawner>();
        }

        static GameObject PlaceAndReturn(GameObject prefab, Scene scene, Transform parent, string name, Vector3 position)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }
    }
}
