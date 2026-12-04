using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.EditorTools
{
    /// <summary>Hito 5: escaleras (sección 6.3).</summary>
    public static partial class GameSetup
    {
        const string TileLadderPath = TilesArtDir + "/Tile_Ladder.png";

        /// <summary>Agrega la capa si no existe, en la primera capa de usuario libre.</summary>
        static void EnsureLayerExists(string layerName)
        {
            if (LayerMask.NameToLayer(layerName) >= 0) return;
            var tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManager.Length == 0) return;
            var so = new SerializedObject(tagManager[0]);
            var layers = so.FindProperty("layers");
            if (layers == null) return;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = layerName;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Setup] Capa creada: {layerName} (capa {i}).");
                return;
            }
            Debug.LogError($"[Setup] No hay capas libres para crear '{layerName}'.");
        }

        /// <summary>Tile placeholder de escalera (16×16): dos rieles y peldaños. Sin collider.</summary>
        static void CreateLadderArt()
        {
            CreateSpriteIfMissing(TileLadderPath, 16, 16, new Vector2(0.5f, 0.5f), px =>
            {
                var rail = new Color32(150, 110, 60, 255);
                var rung = new Color32(200, 160, 90, 255);
                FillRect(px, 16, 2, 0, 3, 15, rail);
                FillRect(px, 16, 12, 0, 13, 15, rail);
                FillRect(px, 16, 4, 2, 11, 3, rung);
                FillRect(px, 16, 4, 10, 11, 11, rung);
            });
            EnsureTile("Tile_Ladder", TileLadderPath, Tile.ColliderType.None);
        }

        /// <summary>
        /// Escaleras del nivel de prueba, en el pasillo largo (x 0..39):
        /// - x = 18: escalera suelta de 5 tiles (para pararse encima y bajar por ella).
        /// - x = 34: escalera de 6 tiles hasta una repisa en x 35..39 (superficie en y = 6).
        /// </summary>
        static void PaintLadders(Tilemap groundMap, Tilemap ladderMap, TileBase ground)
        {
            var ladder = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_Ladder.asset");
            if (ladder == null)
            {
                CreateLadderArt();
                ladder = AssetDatabase.LoadAssetAtPath<Tile>(TileAssetsDir + "/Tile_Ladder.asset");
            }

            Fill(ladderMap, ladder, 18, 0, 18, 4);
            Fill(ladderMap, ladder, 34, 0, 34, 5);
            Fill(groundMap, ground, 35, 5, 39, 5);
            ladderMap.CompressBounds();
        }
    }
}
