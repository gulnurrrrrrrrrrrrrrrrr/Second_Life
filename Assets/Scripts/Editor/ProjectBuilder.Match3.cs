using System.Collections.Generic;
using System.IO;
using System.Linq;
using SecondLife.Levels;
using SecondLife.Levels.Match3;
using SecondLife.Managers;
using SecondLife.Rooms;
using SecondLife.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SecondLife.EditorTools.PixelArt;

namespace SecondLife.EditorTools
{
    /// <summary>Match-3 part of the builder: tile art, level data assets, tile prefab and the Level_Match3 scene.</summary>
    public static partial class ProjectBuilder
    {
        private const string Match3Sprites = Sprites + "/Match3";
        private const string LevelsDir = "Assets/Data/Levels";
        private const string Match3DataDir = "Assets/Data/Match3";

        /// <summary>Folders holding smooth, high-resolution art (imported with bilinear filtering at 100 PPU).</summary>
        private static readonly string[] SmoothArtFolders =
        {
            Match3Sprites + "/Board", Match3Sprites + "/UI",
        };

        private static readonly (TileType type, Color32 color, PlaceholderArt.Glyph glyph)[] TileArt =
        {
            (TileType.Nail, C(150, 156, 170), PlaceholderArt.Glyph.Nail),
            (TileType.Bolt, C(64, 112, 196), PlaceholderArt.Glyph.Bolt),
            (TileType.WoodPlank, C(176, 112, 58), PlaceholderArt.Glyph.Plank),
            (TileType.FabricPatch, C(226, 104, 170), PlaceholderArt.Glyph.Fabric),
            (TileType.PaintCan, C(212, 56, 52), PlaceholderArt.Glyph.PaintCan),
            (TileType.GlassShard, C(64, 196, 206), PlaceholderArt.Glyph.Glass),
        };

        /// <summary>Which materials each object needs (first = main goal). Keyed by sprite file name.</summary>
        private static readonly Dictionary<string, (TileType main, TileType second)> GoalTheme = new Dictionary<string, (TileType, TileType)>
        {
            { "Couch", (TileType.FabricPatch, TileType.Nail) },
            { "Bookcase", (TileType.WoodPlank, TileType.Nail) },
            { "TVTable", (TileType.GlassShard, TileType.Bolt) },
            { "FloorLamp", (TileType.Bolt, TileType.FabricPatch) },
            { "Stove", (TileType.Bolt, TileType.PaintCan) },
            { "Refrigerator", (TileType.PaintCan, TileType.Bolt) },
            { "KitchenWorkspace", (TileType.WoodPlank, TileType.PaintCan) },
            { "Table", (TileType.WoodPlank, TileType.Nail) },
            { "Bath", (TileType.PaintCan, TileType.Bolt) },
            { "Vanity", (TileType.GlassShard, TileType.WoodPlank) },
            { "Toilet", (TileType.Bolt, TileType.PaintCan) },
            { "WashingMachine", (TileType.Bolt, TileType.GlassShard) },
            { "Bed", (TileType.WoodPlank, TileType.FabricPatch) },
            { "Wardrobe", (TileType.WoodPlank, TileType.Nail) },
            { "Commode", (TileType.WoodPlank, TileType.PaintCan) },
            { "WorkTable", (TileType.WoodPlank, TileType.Bolt) },
        };

        /// <summary>Blocked-cell layouts for a 7x8 board, by object index within its room.</summary>
        private static readonly Vector2Int[][] BlockedLayouts =
        {
            new[] { V(0, 0), V(6, 0), V(0, 7), V(6, 7) },
            new[] { V(3, 0), V(3, 7), V(0, 3), V(0, 4), V(6, 3), V(6, 4) },
            new[] { V(0, 7), V(1, 7), V(5, 7), V(6, 7), V(3, 3), V(3, 4) },
            new[] { V(0, 0), V(6, 0), V(0, 7), V(6, 7), V(3, 4) },
        };

        private static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        private static Match3TileSet tileSetAsset;
        private static Match3LevelData fallbackLevelAsset;
        private static Match3TileView tileViewPrefab;

        // ------------------------------------------------------------------ files

        private static void GenerateMatch3Files()
        {
            foreach (var (type, color, glyph) in TileArt)
                PlaceholderArt.Tile($"{Match3Sprites}/Tiles/Tile_{type}.png", color, glyph);
            PlaceholderArt.LineClear($"{Match3Sprites}/Tiles/LineClear_Row.png", true);
            PlaceholderArt.LineClear($"{Match3Sprites}/Tiles/LineClear_Column.png", false);
            PlaceholderArt.Gear($"{UISprites}/UI_Gear.png");
            PlaceholderArt.BackArrow($"{UISprites}/UI_BackArrow.png");
        }

        // ------------------------------------------------------------------ data

        private static void CreateMatch3Data(Dictionary<RoomId, RoomData> rooms)
        {
            Directory.CreateDirectory(LevelsDir);
            Directory.CreateDirectory(Match3DataDir);

            // Tile set: create if missing, fill any empty slot (never overwrites your assignments).
            string setPath = $"{Match3DataDir}/Match3TileSet.asset";
            tileSetAsset = AssetDatabase.LoadAssetAtPath<Match3TileSet>(setPath);
            if (tileSetAsset == null)
            {
                tileSetAsset = ScriptableObject.CreateInstance<Match3TileSet>();
                AssetDatabase.CreateAsset(tileSetAsset, setPath);
            }
            var so = new SerializedObject(tileSetAsset);
            void Fill(string field, string path)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p.objectReferenceValue == null) p.objectReferenceValue = SpriteAt(path);
            }
            foreach (var (type, _, _) in TileArt) Fill($"Tile_{type}", $"{Match3Sprites}/Tiles/Tile_{type}.png");
            Fill("LineClear_Row", $"{Match3Sprites}/Tiles/LineClear_Row.png");
            Fill("LineClear_Column", $"{Match3Sprites}/Tiles/LineClear_Column.png");
            Fill("Cell_Light", $"{Match3Sprites}/Board/Cell_Light.png");
            Fill("Cell_Dark", $"{Match3Sprites}/Board/Cell_Dark.png");
            Fill("Tile_Selected", $"{Match3Sprites}/Board/Tile_Selected.png");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tileSetAsset);

            // Fallback level (used only if an object has no level assigned).
            string fallbackPath = $"{LevelsDir}/Fallback_Level.asset";
            fallbackLevelAsset = AssetDatabase.LoadAssetAtPath<Match3LevelData>(fallbackPath);
            if (fallbackLevelAsset == null)
            {
                fallbackLevelAsset = ScriptableObject.CreateInstance<Match3LevelData>();
                fallbackLevelAsset.goals = new List<CollectionGoal> { new CollectionGoal { type = TileType.Nail, count = 10 } };
                fallbackLevelAsset.LevelBackground = SpriteAt($"{Sprites}/Level/Level_Background.png");
                AssetDatabase.CreateAsset(fallbackLevelAsset, fallbackPath);
            }

            // One level per object, linked from the RoomData. Existing assets/links are left alone.
            for (int r = 0; r < Rooms.Length; r++)
            {
                RoomDef def = Rooms[r];
                RoomData data = rooms[def.Id];
                for (int i = 0; i < def.Objects.Length && i < data.objects.Count; i++)
                {
                    string file = def.Objects[i].File;
                    string path = $"{LevelsDir}/{def.Id}_{i + 1}_{file}.asset";
                    var level = AssetDatabase.LoadAssetAtPath<Match3LevelData>(path);
                    if (level == null)
                    {
                        level = MakeLevel(data, r, i, file);
                        AssetDatabase.CreateAsset(level, path);
                    }

                    RoomObjectData obj = data.objects[i];
                    if (obj.levelData == null) obj.levelData = level;
                    if (string.IsNullOrEmpty(obj.levelSceneName) || obj.levelSceneName == "Level_Placeholder")
                        obj.levelSceneName = SceneNames.DefaultLevel;
                }
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Starting difficulty curve: later objects in a room need more materials and get more moves.</summary>
        private static Match3LevelData MakeLevel(RoomData room, int roomIndex, int i, string file)
        {
            var (main, second) = GoalTheme.TryGetValue(file, out var g) ? g : (TileType.Nail, TileType.Bolt);
            var level = ScriptableObject.CreateInstance<Match3LevelData>();
            level.game = room.roomId switch
            {
                RoomId.Kitchen => RepairGame.KitchenTiles,
                RoomId.Bathroom => RepairGame.TapNetwork,
                RoomId.Bedroom => RepairGame.QuiltPattern,
                _ => RepairGame.Match3
            };
            level.columns = 7;
            level.rows = 8;
            level.blockedCells = BlockedLayouts[i % BlockedLayouts.Length].ToList();
            level.moveLimit = new[] { 10, 11, 13, 14 }[i];
            level.goals = new List<CollectionGoal>();
            if (i == 0)
            {
                level.goals.Add(new CollectionGoal { type = main, count = 12 + roomIndex });
            }
            else
            {
                level.goals.Add(new CollectionGoal { type = main, count = 9 + 2 * i + roomIndex / 2 });
                level.goals.Add(new CollectionGoal { type = second, count = 7 + 2 * i });
            }

            // First two levels of a room use 5 materials (easier), later ones all 6.
            var all = TileArt.Select(t => t.type).ToList();
            if (i < 2)
            {
                var unused = all.Where(t => t != main && t != second).ToList();
                all.Remove(unused[(roomIndex + i) % unused.Count]);
            }
            level.tileTypes = all;
            level.LevelBackground = room.background;
            return level;
        }

        // ------------------------------------------------------------------ prefabs

        private static void BuildMatch3Prefabs()
        {
            Directory.CreateDirectory($"{PrefabsDir}/Match3");
            GameObject root = UIObject("Tile", null);
            var icon = root.AddComponent<Image>();
            icon.preserveAspect = true;

            GameObject overlay = UIObject("LineClear", root.transform);
            Stretch((RectTransform)overlay.transform);
            var overlayImg = overlay.AddComponent<Image>();
            overlayImg.raycastTarget = false;
            overlay.SetActive(false);

            var view = root.AddComponent<Match3TileView>();
            SetRefs(view, ("icon", icon), ("specialOverlay", overlayImg));
            tileViewPrefab = SavePrefab(root, $"{PrefabsDir}/Match3/Tile.prefab").GetComponent<Match3TileView>();
        }

        // ------------------------------------------------------------------ scene

        private static string BuildMatch3Scene()
        {
            Scene scene = NewScene();
            GameObject canvas = MakeCanvas("LevelCanvas", 0, null);

            GameObject bg = UIObject("LevelBackground", canvas.transform);
            Stretch((RectTransform)bg.transform);
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = fallbackLevelAsset.LevelBackground;
            bgImg.raycastTarget = false;

            // --- Board
            GameObject boardArea = UIObject("Board", canvas.transform);
            Place(boardArea, new Vector2(0.5f, 0.5f), new Vector2(30, -10), new Vector2(780, 900));
            GameObject frame = UIObject("Frame", boardArea.transform);
            Place(frame, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 900));
            var frameImg = frame.AddComponent<Image>();
            frameImg.sprite = btnPressed;
            frameImg.type = Image.Type.Sliced;
            frameImg.raycastTarget = false;
            GameObject cells = UIObject("Cells", boardArea.transform);
            Place(cells, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 800));
            GameObject mask = UIObject("Tiles", boardArea.transform);
            Place(mask, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 800));
            mask.AddComponent<RectMask2D>();
            var boardView = boardArea.AddComponent<Match3BoardView>();
            SetRefs(boardView, ("boardArea", boardArea.transform), ("frame", frame.transform), ("cellLayer", cells.transform),
                ("tileMask", mask.transform), ("tilePrefab", tileViewPrefab));

            // --- Back (top-left) and settings (bottom-left)
            Button back = MakeButton(canvas.transform, "BackButton", "", new Vector2(95, -80), new Vector2(130, 110), new Vector2(0, 1));
            AddIcon(back.transform, SpriteAt($"{UISprites}/UI_BackArrow.png"), new Vector2(72, 72));
            Button gear = MakeButton(canvas.transform, "SettingsButton", "", new Vector2(95, 85), new Vector2(130, 120), new Vector2(0, 0));
            AddIcon(gear.transform, SpriteAt($"{UISprites}/UI_Gear.png"), new Vector2(80, 80));

            // --- Goals panel (left)
            GameObject goals = MakePanel(canvas.transform, "GoalPanel", new Vector2(340, 380));
            Place(goals, new Vector2(0, 1), new Vector2(225, -380), new Vector2(340, 380));
            MakeText(goals.transform, "Title", "Goals", fontTitle, 56, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 140), new Vector2(300, 70));
            GameObject list = UIObject("GoalList", goals.transform);
            Place(list, new Vector2(0.5f, 0.5f), new Vector2(0, -35), new Vector2(280, 250));
            var layout = list.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            GameObject rowGo = UIObject("GoalRow (template)", list.transform);
            ((RectTransform)rowGo.transform).sizeDelta = new Vector2(280, 110);
            GameObject rowIcon = UIObject("Icon", rowGo.transform);
            Place(rowIcon, new Vector2(0, 0.5f), new Vector2(60, 0), new Vector2(100, 100));
            var rowIconImg = rowIcon.AddComponent<Image>();
            rowIconImg.preserveAspect = true;
            Text rowCount = MakeText(rowGo.transform, "Count", "10", fontTitle, 64, DarkBrown, TextAnchor.MiddleCenter, new Vector2(195, 0), new Vector2(170, 100), new Vector2(0, 0.5f));
            var row = rowGo.AddComponent<Match3GoalRow>();
            SetRefs(row, ("icon", rowIconImg), ("countLabel", rowCount));

            // --- Moves panel (below goals)
            GameObject moves = MakePanel(canvas.transform, "MovesPanel", new Vector2(340, 220));
            Place(moves, new Vector2(0, 1), new Vector2(225, -705), new Vector2(340, 220));
            MakeText(moves.transform, "Title", "Moves", fontTitle, 56, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 62), new Vector2(300, 70));
            AddIcon(moves.transform, SpriteAt($"{Match3Sprites}/UI/Icon_Moves.png"), new Vector2(100, 100)).rectTransform.anchoredPosition = new Vector2(-80, -30);
            Text movesLabel = MakeText(moves.transform, "MovesLabel", "20", fontTitle, 96, DarkBrown, TextAnchor.MiddleCenter, new Vector2(55, -30), new Vector2(170, 110));

            // --- Object prop (right)
            GameObject prop = MakePanel(canvas.transform, "ObjectProp", new Vector2(420, 600));
            Place(prop, new Vector2(1, 0.5f), new Vector2(-260, 0), new Vector2(420, 600));
            Text propLabel = MakeText(prop.transform, "Label", "Repairing\nObject", fontBody, 40, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 185), new Vector2(380, 180));
            GameObject propImgGo = UIObject("Prop", prop.transform);
            Place(propImgGo, new Vector2(0.5f, 0.5f), new Vector2(0, -75), new Vector2(300, 300));
            var propImg = propImgGo.AddComponent<Image>();
            propImg.preserveAspect = true;
            propImg.raycastTarget = false;

            // --- Popups
            GameObject win = MakePopup(canvas.transform, "WinPopup", new Vector2(760, 600));
            Transform winWindow = win.transform.GetChild(0);
            MakeText(winWindow, "Title", "Level Complete!", fontTitle, 76, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 210), new Vector2(700, 100));
            GameObject winImgGo = UIObject("RestoredObject", winWindow);
            Place(winImgGo, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(280, 280));
            var winImg = winImgGo.AddComponent<Image>();
            winImg.preserveAspect = true;
            MakeText(winWindow, "Subtitle", "Good as new!", fontBody, 44, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, -220), new Vector2(700, 60));

            GameObject lose = MakePopup(canvas.transform, "LosePopup", new Vector2(760, 560));
            Transform loseWindow = lose.transform.GetChild(0);
            MakeText(loseWindow, "Title", "Out of moves!", fontTitle, 76, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 190), new Vector2(700, 100));
            MakeText(loseWindow, "Body", "Nothing is lost - give it another go.", fontBody, 40, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 85), new Vector2(700, 60));
            Button tryAgain = MakeButton(loseWindow, "TryAgainButton", "Try Again", new Vector2(0, -45), new Vector2(460, 110));
            Button leave = MakeButton(loseWindow, "BackToRoomButton", "Back to Room", new Vector2(0, -175), new Vector2(460, 100), fontSize: 42);

            // --- Shared settings panel (same prefab as the menus)
            var settings = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas.transform);
            settings.SetActive(false);

            // --- Controller
            var levelGo = new GameObject("Level");
            var level = levelGo.AddComponent<Match3Level>();
            SetRefs(level,
                ("tileSet", tileSetAsset), ("fallbackLevel", fallbackLevelAsset), ("boardView", boardView),
                ("LevelBackground", bgImg), ("objectPropRoot", prop), ("objectProp", propImg), ("objectLabel", propLabel),
                ("goalList", list.transform), ("goalRowTemplate", row), ("movesLabel", movesLabel),
                ("backButton", back), ("settingsButton", gear), ("settingsPanel", settings.GetComponent<SettingsPanel>()),
                ("winPopup", win), ("winObjectImage", winImg), ("losePopup", lose),
                ("tryAgainButton", tryAgain), ("loseLeaveButton", leave));

            win.SetActive(false);
            lose.SetActive(false);
            return SaveScene(scene, SceneNames.DefaultLevel);
        }

        private static Image AddIcon(Transform parent, Sprite sprite, Vector2 size)
        {
            GameObject go = UIObject("Icon", parent);
            Place(go, new Vector2(0.5f, 0.5f), new Vector2(0, 3), size);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Full-screen dimmer (blocks clicks) whose first child is the popup window.</summary>
        private static GameObject MakePopup(Transform parent, string name, Vector2 windowSize)
        {
            GameObject root = UIObject(name, parent);
            Stretch((RectTransform)root.transform);
            root.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);
            MakePanel(root.transform, "Window", windowSize);
            return root;
        }
    }
}
