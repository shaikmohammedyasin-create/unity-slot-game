#if UNITY_EDITOR
using System.Collections.Generic;
using SlotGame.Core;
using SlotGame.Data;
using SlotGame.Reels;
using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-click Editor utility that generates the balanced SymbolData ScriptableObjects
    /// and SlotConfig asset using the exact imported sprites in Assets/UI/Symbols/.
    /// Menu: Tools -> Slot Game -> Generate ScriptableObject Assets
    /// </summary>
    public static class SlotGameSetupWizard
    {
        private const string DataFolder = "Assets/ScriptableObjects";

        [MenuItem("Tools/Slot Game/Generate ScriptableObject Assets")]
        public static void GenerateAssets()
        {
            if (!AssetDatabase.IsValidFolder(DataFolder))
            {
                AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
            }

            // Ensure all sprites under Assets/UI are imported as Sprite (2D and UI)
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" });
            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.SaveAndReimport();
                }
            }

            // Create the 4 balanced symbols (Analytical Effective RTP = 93.97%, Hit Rate = 19.17%)
            var symbols = new List<SymbolData>
            {
                CreateOrUpdateSymbol("Lucky7", SymbolType.Lucky7, "Lucky 7",
                    "Assets/UI/Symbols/slot-symbol1.png", new Color(1f, 0.28f, 0.28f),
                    dropWeight: 12, threeMatchMult: 50, twoMatchMult: 0, freeSpins: 0, jackpot: true),

                CreateOrUpdateSymbol("Bar", SymbolType.Bar, "Triple BAR",
                    "Assets/UI/Symbols/slot-symbol4.png", new Color(0.55f, 0.72f, 1f),
                    dropWeight: 20, threeMatchMult: 22, twoMatchMult: 0, freeSpins: 0, jackpot: false),

                CreateOrUpdateSymbol("Bell", SymbolType.Bell, "Golden Bell",
                    "Assets/UI/Symbols/slot-symbol3.png", new Color(1f, 0.82f, 0.25f),
                    dropWeight: 28, threeMatchMult: 12, twoMatchMult: 0, freeSpins: 3, jackpot: false),

                CreateOrUpdateSymbol("Cherry", SymbolType.Cherry, "Cherries",
                    "Assets/UI/Symbols/slot-symbol2.png", new Color(1f, 0.35f, 0.45f),
                    dropWeight: 40, threeMatchMult: 4, twoMatchMult: 1, freeSpins: 0, jackpot: false),
            };

            string configPath = $"{DataFolder}/SlotConfig.asset";
            SlotConfig config = AssetDatabase.LoadAssetAtPath<SlotConfig>(configPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotConfig>();
                AssetDatabase.CreateAsset(config, configPath);
            }
            config.SetSymbols(symbols);
            EditorUtility.SetDirty(config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotGameSetupWizard] Successfully generated 4 SymbolData assets and SlotConfig in Assets/ScriptableObjects/.");
        }

        private static SymbolData CreateOrUpdateSymbol(
            string fileName,
            SymbolType type,
            string displayName,
            string spritePath,
            Color tint,
            int dropWeight,
            int threeMatchMult,
            int twoMatchMult,
            int freeSpins,
            bool jackpot)
        {
            string assetPath = $"{DataFolder}/Symbol_{fileName}.asset";
            SymbolData asset = AssetDatabase.LoadAssetAtPath<SymbolData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SymbolData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            asset.Configure(type, displayName, sprite, tint, dropWeight, threeMatchMult, twoMatchMult, freeSpins, jackpot);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
#endif
