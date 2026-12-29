using Game.Abilities;
using Game.Combat;
using Game.Level;
using Game.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// Hito 5: obstáculos de habilidad (15.2), coleccionable de habilidad (8.9), prisioneros (15.2),
    /// cámara por secciones (13) y avisos del HUD.
    /// </summary>
    public static partial class GameSetup
    {
        const string TileBreakPath = TilesArtDir + "/Tile_BreakBlock.png";
        const string TileSteelPath = TilesArtDir + "/Tile_Steel.png";
        const string TileSteelHotPath = TilesArtDir + "/Tile_Steel_Hot.png";
        const string TileSteelRedPath = TilesArtDir + "/Tile_Steel_Red.png";
        const string PrisonerIdlePath = LevelArtDir + "/Prisoner_Idle.png";
        const string PrisonerThanksPath = LevelArtDir + "/Prisoner_Thanks.png";
        const string AbilityPickupPrefabPath = LevelPrefabDir + "/AbilityPickup.prefab";
        const string PrisonerPrefabPath = LevelPrefabDir + "/Prisoner.prefab";

        // ------------------------------------------------------------------ Arte

        static void CreateObstacleArt()
        {
            EnsureFolder(LevelArtDir);
            var center = new Vector2(0.5f, 0.5f);
            var outline = new Color32(25, 20, 30, 255);

            // Bloque destructible: café con grietas.
            CreateSpriteIfMissing(TileBreakPath, 16, 16, center, px =>
            {
                FillRect(px, 16, 0, 0, 15, 15, outline);
                FillRect(px, 16, 1, 1, 14, 14, new Color32(150, 100, 60, 255));
                var crack = new Color32(70, 45, 30, 255);
                for (int i = 0; i < 6; i++) FillRect(px, 16, 4 + i, 12 - i, 4 + i, 12 - i, crack);
                for (int i = 0; i < 4; i++) FillRect(px, 16, 9 + i, 6 - i, 9 + i, 6 - i, crack);
            });

            // Acero: normal, caliente y al rojo vivo (etapas de calor).
            PaintSteel(TileSteelPath, new Color32(120, 130, 150, 255), new Color32(170, 180, 200, 255));
            PaintSteel(TileSteelHotPath, new Color32(190, 110, 70, 255), new Color32(240, 170, 110, 255));
            PaintSteel(TileSteelRedPath, new Color32(230, 60, 40, 255), new Color32(255, 220, 150, 255));

            EnsureTile("Tile_BreakBlock", TileBreakPath, Tile.ColliderType.Grid);
            EnsureTile("Tile_Steel", TileSteelPath, Tile.ColliderType.Grid);
            EnsureTile("Tile_Steel_Hot", TileSteelHotPath, Tile.ColliderType.Grid);
            EnsureTile("Tile_Steel_Red", TileSteelRedPath, Tile.ColliderType.Grid);

            // Prisionero placeholder (16×24, pivote en los pies): de pie y con los brazos arriba.
            var bottom = new Vector2(0.5f, 0f);
            CreateSpriteIfMissing(PrisonerIdlePath, 16, 24, bottom, px => PaintPrisoner(px, false));
            CreateSpriteIfMissing(PrisonerThanksPath, 16, 24, bottom, px => PaintPrisoner(px, true));

            foreach (var n in new[] { "Sfx_BlockBreak", "Sfx_SteelMelt", "Sfx_AbilityPickup", "Sfx_PrisonerRescue" })
                EnsureSfx(n);
        }

        static void PaintSteel(string path, Color32 body, Color32 light)
        {
            CreateSpriteIfMissing(path, 16, 16, new Vector2(0.5f, 0.5f), px =>
            {
                FillRect(px, 16, 0, 0, 15, 15, new Color32(25, 20, 30, 255));
                FillRect(px, 16, 1, 1, 14, 14, body);
                FillRect(px, 16, 1, 14, 14, 14, light);
                FillRect(px, 16, 1, 1, 1, 14, light);
                var rivet = new Color32(40, 40, 50, 255);
                FillRect(px, 16, 3, 3, 3, 3, rivet);
                FillRect(px, 16, 12, 3, 12, 3, rivet);
                FillRect(px, 16, 3, 12, 3, 12, rivet);
                FillRect(px, 16, 12, 12, 12, 12, rivet);
            });
        }

        static void PaintPrisoner(Color32[] px, bool armsUp)
        {
            var skin = new Color32(230, 180, 140, 255);
            var shirt = new Color32(220, 200, 120, 255);
            var pants = new Color32(90, 80, 70, 255);
            var hair = new Color32(60, 40, 30, 255);
            FillRect(px, 16, 5, 0, 6, 7, pants);   // piernas
            FillRect(px, 16, 9, 0, 10, 7, pants);
            FillRect(px, 16, 4, 8, 11, 15, shirt); // torso
            FillRect(px, 16, 5, 16, 10, 21, skin); // cabeza
            FillRect(px, 16, 5, 21, 10, 22, hair);
            if (armsUp)
            {
                FillRect(px, 16, 2, 14, 3, 22, skin);
                FillRect(px, 16, 12, 14, 13, 22, skin);
            }
            else
            {
                FillRect(px, 16, 2, 8, 3, 14, skin);
                FillRect(px, 16, 12, 8, 13, 14, skin);
            }
        }

        // ------------------------------------------------------------------ Prefabs

        static void CreateCollectiblePrefabs()
        {
            if (LoadSprite(TileBreakPath) == null || LoadSprite(PrisonerIdlePath) == null) CreateObstacleArt();

            EnsurePrefab(AbilityPickupPrefabPath, "AbilityPickup", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 3;
                var pickup = go.AddComponent<AbilityPickup>();
                SetRef(pickup, "spriteRenderer", sr);
            }, go => SetRef(go.GetComponent<AbilityPickup>(), "collectSfx", EnsureSfx("Sfx_AbilityPickup")));

            EnsurePrefab(PrisonerPrefabPath, "Prisoner", go =>
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 2;
                var prisoner = go.AddComponent<Prisoner>();
                SetRef(prisoner, "spriteRenderer", sr);
            }, go =>
            {
                var p = go.GetComponent<Prisoner>();
                go.GetComponent<SpriteRenderer>().sprite = LoadSprite(PrisonerIdlePath);
                SetRef(p, "idleSprite", LoadSprite(PrisonerIdlePath));
                SetRef(p, "thanksSprite", LoadSprite(PrisonerThanksPath));
                SetRef(p, "rescueSfx", EnsureSfx("Sfx_PrisonerRescue"));
            });
        }

        // ------------------------------------------------------------------ Escena de prueba

        /// <summary>
        /// Al final del nivel de prueba (antes de la pared derecha, x 166):
        /// - x = 157: muro de bloques destructibles (taladro) de suelo a techo; detrás, un prisionero.
        /// - x = 161: muro de acero (lanzallamas); detrás, otro prisionero.
        /// - Un prisionero libre en el pasillo (x 9) y el coleccionable de la espada en x 22.
        /// </summary>
        static void PlaceObstaclesAndCollectibles(Scene scene, Transform grid)
        {
            var breakTile = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_BreakBlock.asset");
            if (breakTile == null)
            {
                CreateObstacleArt();
                breakTile = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_BreakBlock.asset");
            }
            var steel = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_Steel.asset");
            var steelHot = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_Steel_Hot.asset");
            var steelRed = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_Steel_Red.asset");
            var explosion = AssetDatabase.LoadAssetAtPath<GameObject>(ExplosionPrefabPath)?.GetComponent<Explosion>();

            var breakMap = CreateTilemap("Obstacles_Break", grid, "AbilityObstacle", 0, collider: true, oneWay: false);
            Fill(breakMap, breakTile, 157, 0, 157, 16);
            var breakObstacle = breakMap.gameObject.AddComponent<AbilityObstacleTilemap>();
            SetRef(breakObstacle, "requiredInteraction", AssetDatabase.LoadAssetAtPath<ObstacleInteraction>(BreakPath));
            SetInt(breakObstacle, "mode", (int)AbilityObstacleTilemap.DestroyMode.Instant);
            SetRef(breakObstacle, "destroyVfx", explosion);
            SetRef(breakObstacle, "destroySfx", EnsureSfx("Sfx_BlockBreak"));

            var steelMap = CreateTilemap("Obstacles_Steel", grid, "AbilityObstacle", 0, collider: true, oneWay: false);
            Fill(steelMap, steel, 161, 0, 161, 16);
            var steelObstacle = steelMap.gameObject.AddComponent<AbilityObstacleTilemap>();
            SetRef(steelObstacle, "requiredInteraction", AssetDatabase.LoadAssetAtPath<ObstacleInteraction>(MeltPath));
            SetInt(steelObstacle, "mode", (int)AbilityObstacleTilemap.DestroyMode.Heat);
            SetFloat(steelObstacle, "meltTime", 0.75f); // [AJUSTAR]
            SetRefArray(steelObstacle, "heatStages", new Object[] { steelHot, steelRed });
            SetRef(steelObstacle, "destroyVfx", explosion);
            SetRef(steelObstacle, "destroySfx", EnsureSfx("Sfx_SteelMelt"));

            var root = new GameObject("Hito5_Coleccionables").transform;
            var prisonerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrisonerPrefabPath);
            var ids = new[] { ("test_p1", 9.5f), ("test_p2", 159.5f), ("test_p3", 163.5f) };
            foreach (var (id, x) in ids)
            {
                var go = PlaceAndReturn(prisonerPrefab, scene, root, "Prisionero_" + id, new Vector3(x, 0f, 0f));
                if (go == null) continue;
                var so = new SerializedObject(go.GetComponent<Prisoner>());
                so.FindProperty("id").stringValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // Requisitos (para Game/Validate): el 2 está detrás de bloques, el 3 detrás de bloques y acero.
            SetRefArray(root.Find("Prisionero_test_p2").GetComponent<Prisoner>(), "requires",
                new Object[] { AssetDatabase.LoadAssetAtPath<ObstacleInteraction>(BreakPath) });
            SetRefArray(root.Find("Prisionero_test_p3").GetComponent<Prisoner>(), "requires",
                new Object[] { AssetDatabase.LoadAssetAtPath<ObstacleInteraction>(BreakPath),
                               AssetDatabase.LoadAssetAtPath<ObstacleInteraction>(MeltPath) });

            var pickup = PlaceAndReturn(AssetDatabase.LoadAssetAtPath<GameObject>(AbilityPickupPrefabPath), scene, root,
                "Coleccionable_Espada", new Vector3(22f, 1f, 0f));
            if (pickup != null)
            {
                var ap = pickup.GetComponent<AbilityPickup>();
                SetRef(ap, "ability", AssetDatabase.LoadAssetAtPath<AbilityData>(SwordPath));
                SetRef(ap, "owner", AssetDatabase.LoadAssetAtPath<Game.Player.CharacterData>(CharacterPath));
            }
        }

        /// <summary>
        /// Cámara por secciones (13): Confiner2D + CameraSectionController en la Cinemachine Camera, y dos
        /// secciones de prueba que se traslapan en x 76..80 (pasillo y escalones / fosos y plataformas).
        /// </summary>
        static void AddCameraSections(CinemachineCamera vcam)
        {
            vcam.gameObject.AddComponent<CinemachineConfiner2D>();
            vcam.gameObject.AddComponent<CameraSectionController>();

            var root = new GameObject("CameraSections").transform;
            AddSection(root, "Seccion_1", -4f, 80f);
            AddSection(root, "Seccion_2", 76f, 169f);
        }

        static void AddSection(Transform root, string name, float minX, float maxX)
        {
            const float minY = -4f, maxY = 17f;
            var go = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
            go.transform.SetParent(root, false);
            var shape = go.AddComponent<PolygonCollider2D>();
            shape.isTrigger = true;
            shape.points = new[]
            {
                new Vector2(minX, minY), new Vector2(maxX, minY), new Vector2(maxX, maxY), new Vector2(minX, maxY),
            };
            go.AddComponent<CameraSection>();
        }

        /// <summary>Avisos del HUD: coleccionable recogido (arriba al centro) y contador de prisioneros.</summary>
        static void AddLevelNotices(GameObject canvasGO)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var banner = UiChild(canvasGO.transform, "AbilityBanner", new Vector2(90, -24), new Vector2(140, 20));
            var bg = banner.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.03f, 0.07f, 0.85f);
            bg.raycastTarget = false;
            var icon = UiChild(banner.transform, "Icon", new Vector2(2, -2), new Vector2(16, 16)).AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var text = UiChild(banner.transform, "Text", new Vector2(22, -2), new Vector2(116, 16)).AddComponent<Text>();
            SetupText(text, font, TextAnchor.MiddleLeft);

            var prisoners = UiChild(canvasGO.transform, "PrisonerCounter", new Vector2(220, -8), new Vector2(92, 12)).AddComponent<Text>();
            SetupText(prisoners, font, TextAnchor.MiddleRight);

            var notices = canvasGO.AddComponent<LevelNotices>();
            SetRef(notices, "abilityBanner", banner);
            SetRef(notices, "abilityIcon", icon);
            SetRef(notices, "abilityText", text);
            SetRef(notices, "prisonerText", prisoners);
        }

        static void SetupText(Text text, Font font, TextAnchor alignment)
        {
            text.font = font;
            text.fontSize = 8;
            text.color = Color.white;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.raycastTarget = false;
        }
    }
}
