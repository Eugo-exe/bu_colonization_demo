using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Author assignment art into saved scenes, prefabs and data, rather than a temporary Play Mode skin.</summary>
public static class AssignmentArtworkInstaller
{
    private const string Atlas = "Assets/Resources/Assignment/Characters/faction-envoys.png";
    private static readonly string[] PortraitOrder = {
        "England", "France", "Spain", "Netherland", "Portugal", "Sioux", "Tupi", "Iroquois",
        "Apache", "Aztec", "Huron", "Maya", "Inca"
    };
    private static readonly Dictionary<string, Sprite> replacements = new Dictionary<string, Sprite>();

    [MenuItem("Colonization/Apply assignment artwork to saved scenes")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play Mode and wait for compilation before authoring artwork.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Save the open scenes before authoring artwork. Unsaved changes were left untouched.");

        var setup = EditorSceneManager.GetSceneManagerSetup();
        Directory.CreateDirectory("Temp/ArtworkReview/before");
        try
        {
            ImportAtlas();
            ConnectFactionPortraits();
            ConnectRemainingGoods();
            BuildUnitReplacements();
            ReplacePrefabImages();
            foreach (string name in new[] { "MainMenu", "SelectNation", "Map01" })
            {
                string path = "Assets/Scenes/" + name + ".unity";
                string backup = "Temp/ArtworkReview/before/" + name + ".unity";
                if (!File.Exists(backup)) File.Copy(path, backup);
                Scene scene = EditorSceneManager.OpenScene(path);
                ReplaceImages(scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Image>(true)));
                if (name == "SelectNation") ConnectSelection(scene);
                var authoring = new GameObject("Assignment artwork authoring");
                var presentation = authoring.AddComponent<AssignmentPresentation>();
                presentation.ApplySceneArtwork();
                UnityEngine.Object.DestroyImmediate(authoring);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Assignment artwork saved: three scenes, UI prefabs, 13 faction portraits and all 16 market goods.");
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    private static void ImportAtlas()
    {
        AssetDatabase.ImportAsset(Atlas, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Atlas);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.spritePixelsPerUnit = 100;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas);
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        float width = texture.width / 4f;
        float height = texture.height / 4f;
        var rects = PortraitOrder.Select((name, index) => new SpriteRect {
            name = name,
            rect = new Rect((index % 4) * width, texture.height - (index / 4 + 1) * height, width, height),
            alignment = SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f),
            spriteID = previous.ContainsKey(name) ? previous[name] : GUID.Generate()
        }).ToArray();
        provider.SetSpriteRects(rects);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        if (AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().Count() != 13)
            throw new InvalidOperationException("Faction atlas did not import all 13 portraits.");
    }

    private static void ConnectFactionPortraits()
    {
        replacements.Clear();
        var portraits = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToDictionary(s => s.name);
        foreach (string id in AssetDatabase.FindAssets("t:FactionData", new[] { "Assets/Scripts/FactionSO" }))
        {
            FactionData data = AssetDatabase.LoadAssetAtPath<FactionData>(AssetDatabase.GUIDToAssetPath(id));
            Sprite portrait = portraits[data.nation.ToString()];
            if (data.leaderSprite != null && AssetDatabase.GetAssetPath(data.leaderSprite) != Atlas)
                replacements[AssetDatabase.GetAssetPath(data.leaderSprite)] = portrait;
            data.leaderSprite = portrait;
            EditorUtility.SetDirty(data);
        }
        string[] old = { "EnglandViceroy", "Queen_nb", "FranceViceroy", "Human_28_nobg", "SpainViceroy", "Human_41_nobg 1",
            "NetherlandViceroy", "Merchant_nb", "PortugalViceroy", "Monsters_25_nobg" };
        string[] nation = { "England", "England", "France", "France", "Spain", "Spain", "Netherland", "Netherland", "Portugal", "Portugal" };
        for (int i = 0; i < old.Length; i++) replacements["Assets/Resources/LeaderIcons/" + old[i] + ".png"] = portraits[nation[i]];
    }

    private static void ConnectRemainingGoods()
    {
        string source = "Artifacts/DialogUI/2026-11-07/goods-256/";
        string target = "Assets/Resources/Assignment/Goods/";
        string[] exports = { "08-silver.png", "09-horse.png", "14-trade-goods.png" };
        string[] names = { "silver", "horse", "trade-goods" };
        int[] ids = { 7, 8, 13 };
        for (int i = 0; i < exports.Length; i++)
        {
            string path = target + names[i] + ".png";
            File.Copy(source + exports[i], path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 100;
            importer.SaveAndReimport();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            ProductData data = AssetDatabase.FindAssets("t:ProductData", new[] { "Assets/Scripts/ProductSO" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ProductData>(AssetDatabase.GUIDToAssetPath(g))).First(d => d.id == ids[i]);
            foreach (Sprite old in data.icons) if (old != null) replacements[AssetDatabase.GetAssetPath(old)] = sprite;
            data.icons = new[] { sprite };
            EditorUtility.SetDirty(data);
        }
    }

    private static void BuildUnitReplacements()
    {
        string[] legacy = { "FreeColonists", "VeteranSoldiers", "HardyPioneers", "PlainIndian", "Tropical_Indians", "Soldiers",
            "Farmers", "Fishermen", "LumberJacks", "MasterCarpenters", "OreMiners", "Blacksmith", "SugarPlanter", "TobaccoPlanter",
            "CottonPlanters", "FurTrapper", "MasterDistiller", "MasterTobacconist", "MasterWeaver", "MasterFurTrader", "Missionary",
            "Preacher", "Statesman", "MasterGunsmith", "Indentured_Servants" };
        int[] indices = { 0, 1, 2, 3, 4, 1, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 18, 19, 20, 21, 22, 23, 24, 25, 26 };
        var land = AssetDatabase.FindAssets("t:LandUnitData", new[] { "Assets/Scripts/LandUnitSO" })
            .Select(g => AssetDatabase.LoadAssetAtPath<LandUnitData>(AssetDatabase.GUIDToAssetPath(g)))
            .ToDictionary(d => (int)d.landUnitType, d => d.unitIcon);
        for (int i = 0; i < legacy.Length; i++) replacements["Assets/Textures/LandUnits/" + legacy[i] + ".png"] = land[indices[i]];
        string[] ships = { "ship_caravel", "Merchantman", "ship_carrack", "ship_ketch", "ship_sloop", "Frigate", "ship_man-o-war" };
        string[] artwork = { "Caravel", "Merchantman", "Galleon", "Privateer", "Privateer", "Frigate", "ManOfWar" };
        for (int i = 0; i < ships.Length; i++) replacements["Assets/Textures/NavalUnits/" + ships[i] + ".png"] =
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/AssignmentArtwork/NavalUnits/" + artwork[i] + ".png");
        var goods = AssetDatabase.FindAssets("t:ProductData", new[] { "Assets/Scripts/ProductSO" })
            .Select(g => AssetDatabase.LoadAssetAtPath<ProductData>(AssetDatabase.GUIDToAssetPath(g))).ToDictionary(d => d.id);
        string[] goodsFiles = { "maize", "sugarcane", "tobacco", "cotton", "furs", "planks", "iron_ore", "silver_ingots" };
        for (int i = 0; i < goodsFiles.Length; i++)
            foreach (string guid in AssetDatabase.FindAssets(goodsFiles[i] + " t:Texture2D", new[] { "Assets/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("Assignment/") && Path.GetFileNameWithoutExtension(path) == goodsFiles[i])
                    replacements[path] = goods[i].icons[0];
            }
    }

    private static void ConnectSelection(Scene scene)
    {
        var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SelectNation>(true)).Single();
        var so = new SerializedObject(controller);
        var array = so.FindProperty("leaderSprites");
        var portraits = AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToDictionary(s => s.name);
        for (int i = 0; i < array.arraySize; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = portraits[PortraitOrder[i]];
        // The controller updates its separate preview, never a portrait inside a nation card.
        so.FindProperty("leaderImage").objectReferenceValue = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Image>(true))
            .Single(i => i.name == "LeaderImage" && i.transform.parent.name == "LeaderPanel");
        var image = (Image)so.FindProperty("leaderImage").objectReferenceValue;
        image.sprite = portraits["England"];
        image.preserveAspect = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ReplaceImages(IEnumerable<Image> images)
    {
        foreach (Image image in images)
        {
            Sprite sprite;
            if (image.sprite != null && replacements.TryGetValue(AssetDatabase.GetAssetPath(image.sprite), out sprite) && sprite != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
                EditorUtility.SetDirty(image);
            }
        }
    }

    private static void ReplacePrefabImages()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ReplaceImages(root.GetComponentsInChildren<Image>(true));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
