using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SecondLife.Levels;
using SecondLife.Levels.Match3;
using SecondLife.Managers;
using SecondLife.Rooms;
using SecondLife.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static SecondLife.EditorTools.PixelArt;
using Object = UnityEngine.Object;

namespace SecondLife.EditorTools
{
    /// <summary>
    /// One-click project generator: menu "Second Life > Rebuild Project".
    ///
    /// - Placeholder PNGs / audio are only created when the file is MISSING, so your real art is never overwritten.
    /// - RoomData assets are only created when missing (your edits to them are kept).
    /// - Prefabs and scenes ARE regenerated (overwritten) every run.
    /// </summary>
    public static partial class ProjectBuilder
    {
        // Every sprite is imported at 100/6 pixels-per-unit, so 1 art pixel = 6 UI units on the 1920x1080 canvas.
        private const float PixelScale = 6f;
        private const float SpritePPU = 100f / PixelScale;

        private const string Sprites = "Assets/Sprites";
        private const string UISprites = Sprites + "/UI";
        private const string ScenesDir = "Assets/Scenes";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string DataDir = "Assets/Data/Rooms";
        private const string AudioDir = "Assets/Audio";

        // ------------------------------------------------------------------ room layout data

        private class ObjDef
        {
            public string File, Display; public float X, BaseY; public float? CenterY;
            public ObjDef(string file, string display, float x, float baseY = 20, float? centerY = null) { File = file; Display = display; X = x; BaseY = baseY; CenterY = centerY; }
        }

        private class RoomDef
        {
            public RoomId Id; public string Display;
            public PlaceholderArt.WallStyle Wall; public PlaceholderArt.FloorStyle Floor;
            public Color32 WallA, WallB, Wood, Door;
            public ObjDef[] Objects; public ObjDef[] Decor;
            public string Folder => $"{Sprites}/{Id}";
        }

        // Positions: x = center, BaseY = bottom edge of the sprite (canvas units, 0,0 = screen center).
        // The wall/floor line of the generated backgrounds is at y = 48.
        private static readonly RoomDef[] Rooms =
        {
            new RoomDef
            {
                Id = RoomId.LivingRoom, Display = "Living Room",
                Wall = PlaceholderArt.WallStyle.Stripes, Floor = PlaceholderArt.FloorStyle.Wood,
                WallA = C(238, 216, 208), WallB = C(222, 186, 180), Wood = C(222, 188, 146), Door = C(190, 110, 85),
                Objects = new[]
                {
                    new ObjDef("Couch", "Sofa", -470),
                    new ObjDef("Bookcase", "Bookshelf", 380),
                    new ObjDef("TVTable", "TV Stand", -40),
                    new ObjDef("FloorLamp", "Floor Lamp", -770),
                },
                Decor = new[]
                {
                    new ObjDef("Mirror", "Mirror", 720),
                    new ObjDef("CarpetMedium", "Carpet", -470, centerY: -170),
                },
            },
            new RoomDef
            {
                Id = RoomId.Kitchen, Display = "Kitchen",
                Wall = PlaceholderArt.WallStyle.Bricks, Floor = PlaceholderArt.FloorStyle.Grey,
                WallA = C(242, 226, 214), WallB = C(222, 192, 184), Wood = C(210, 170, 130), Door = C(204, 140, 82),
                Objects = new[]
                {
                    new ObjDef("Stove", "Stove", 300),
                    new ObjDef("Refrigerator", "Fridge", -770),
                    new ObjDef("KitchenWorkspace", "Cabinets & Sink", -240),
                    new ObjDef("Table", "Table", 380, -330),
                },
                Decor = new[]
                {
                    new ObjDef("WallShelf", "Wall Shelf", 660, 220),
                    new ObjDef("Chair", "Chair", 680, -330),
                },
            },
            new RoomDef
            {
                Id = RoomId.Bathroom, Display = "Bathroom",
                Wall = PlaceholderArt.WallStyle.Bricks, Floor = PlaceholderArt.FloorStyle.Tiles,
                WallA = C(244, 232, 222), WallB = C(222, 200, 192), Wood = C(210, 170, 130), Door = C(112, 152, 188),
                Objects = new[]
                {
                    new ObjDef("Bath", "Bathtub", 520, -390),
                    new ObjDef("Vanity", "Sink & Mirror", -200),
                    new ObjDef("Toilet", "Toilet", -640),
                    new ObjDef("WashingMachine", "Washing Machine", 230),
                },
                Decor = new[]
                {
                    new ObjDef("Cabinet", "Cabinet", 600),
                    new ObjDef("Rug", "Rug", -200, centerY: -230),
                },
            },
            new RoomDef
            {
                Id = RoomId.Bedroom, Display = "Bedroom",
                Wall = PlaceholderArt.WallStyle.Stripes, Floor = PlaceholderArt.FloorStyle.Parquet,
                WallA = C(234, 214, 222), WallB = C(216, 186, 202), Wood = C(206, 166, 126), Door = C(166, 96, 122),
                Objects = new[]
                {
                    new ObjDef("Bed", "Bed", -760, -80),
                    new ObjDef("Wardrobe", "Wardrobe", -100),
                    new ObjDef("Commode", "Nightstand", -480),
                    new ObjDef("WorkTable", "Desk", 420),
                },
                Decor = new[]
                {
                    new ObjDef("CarpetLarge", "Carpet", -60, centerY: -230),
                    new ObjDef("OfficeChair", "Office Chair", 660, -110),
                    new ObjDef("PedBed", "Pet Bed", -480, -420),
                },
            },
        };

        // ------------------------------------------------------------------ entry points

        [MenuItem("Second Life/Rebuild Project (prefabs + scenes)")]
        private static void BuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild Second Life",
                    "This regenerates all prefabs and scenes (your changes to them will be lost).\n\n" +
                    "Sprites, audio and RoomData assets that already exist are NOT touched.", "Rebuild", "Cancel"))
                return;
            BuildAll();
        }

        /// <summary>Command line: Unity -batchmode -executeMethod SecondLife.EditorTools.ProjectBuilder.BuildBatch -quit</summary>
        public static void BuildBatch()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Builder] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildAll()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GeneratePlaceholderFiles();
            AssetDatabase.Refresh();
            ConfigureImporters();

            AudioMixer mixer = AudioSetup.Mixer($"{AudioDir}/MainMixer.mixer", out AudioMixerGroup musicGroup, out AudioMixerGroup sfxGroup);
            Debug.Log($"[Builder] Mixer: {(mixer ? mixer.name : "none")}, Music group: {musicGroup}, SFX group: {sfxGroup}, " +
                      $"MusicVolume exposed: {mixer != null && mixer.GetFloat(AudioManager.MusicParam, out _)}, " +
                      $"SFXVolume exposed: {mixer != null && mixer.GetFloat(AudioManager.SfxParam, out _)}");

            LoadSharedAssets();
            Dictionary<RoomId, RoomData> roomData = CreateRoomData();
            CreateMatch3Data(roomData);

            BuildPrefabs(roomData, mixer, musicGroup, sfxGroup);
            BuildMatch3Prefabs();
            BuildScenes(roomData);

            PlayerSettings.productName = "Second Life";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{ScenesDir}/MainMenu.unity");
            Debug.Log("[Builder] Done. Open Assets/Scenes/MainMenu.unity and press Play.");
        }

        // ------------------------------------------------------------------ files

        private static void GeneratePlaceholderFiles()
        {
            foreach (RoomDef r in Rooms)
            {
                PlaceholderArt.RoomBackground($"{r.Folder}/{r.Id}_Background.png", r.Wall, r.Floor, r.WallA, r.WallB, r.Wood);
                foreach (ObjDef o in r.Objects)
                {
                    string restored = $"{r.Folder}/{o.File}_Restored.png";
                    if (!File.Exists(restored)) PlaceholderBox(restored, r.Door);
                    PlaceholderArt.BrokenFromRestored(restored, $"{r.Folder}/{o.File}_Broken.png");
                }
                PlaceholderArt.Door($"{Sprites}/Corridor/Door_{r.Id}.png", r.Door);
            }

            PlaceholderArt.RoomBackground($"{Sprites}/Corridor/Corridor_Background.png",
                PlaceholderArt.WallStyle.Stripes, PlaceholderArt.FloorStyle.Wood, C(224, 216, 192), C(206, 196, 166), C(196, 152, 110));
            PlaceholderArt.WorkbenchBackground($"{Sprites}/Level/Level_Background.png");
            if (!File.Exists($"{Sprites}/MainMenu/MainMenu_Background.png"))
                PlaceholderArt.RoomBackground($"{Sprites}/MainMenu/MainMenu_Background.png",
                    PlaceholderArt.WallStyle.Stripes, PlaceholderArt.FloorStyle.Wood, C(200, 180, 170), C(180, 150, 145), C(170, 130, 95));

            PlaceholderArt.Panel($"{UISprites}/UI_Panel.png");
            PlaceholderArt.Padlock($"{UISprites}/UI_Padlock.png");
            PlaceholderArt.Bar($"{UISprites}/UI_SliderTrack.png", C(120, 88, 72));
            PlaceholderArt.Bar($"{UISprites}/UI_SliderFill.png", C(214, 150, 118));
            PlaceholderArt.SliderHandle($"{UISprites}/UI_SliderHandle.png");

            AudioSetup.MusicLoop($"{AudioDir}/Music/Music_Main.wav");
            AudioSetup.Click($"{AudioDir}/SFX/SFX_Click.wav");

            GenerateMatch3Files();
        }

        /// <summary>Flat coloured square used only if a room object has no art at all.</summary>
        private static void PlaceholderBox(string path, Color32 color)
        {
            var a = new PixelArt(48, 48);
            a.Rect(0, 0, 48, 48, Scale(color, 0.6f));
            a.Rect(2, 2, 44, 44, color);
            a.Save(path);
        }

        // ------------------------------------------------------------------ import settings

        private static readonly (string file, int cols, int rows, Vector4 border)[] Sheets =
        {
            ("ClassicalButtons", 4, 3, new Vector4(5, 6, 5, 5)),
            ("LittleButtons", 4, 3, new Vector4(5, 6, 5, 5)),
            ("LongButtons", 4, 3, new Vector4(5, 6, 5, 5)),
            ("LongButtons2", 4, 3, new Vector4(5, 6, 5, 5)),
            ("IconButtons", 8, 4, Vector4.zero),
        };

        private static readonly Dictionary<string, Vector4> SingleBorders = new Dictionary<string, Vector4>
        {
            { "UI_Panel", new Vector4(5, 5, 5, 5) },
            { "UI_SliderTrack", new Vector4(3, 2, 3, 2) },
            { "UI_SliderFill", new Vector4(3, 2, 3, 2) },
        };

        private static void ConfigureImporters()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Sprites }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;

                ti.textureType = TextureImporterType.Sprite;
                // Hi-res painted art (match-3 pack, blurred backdrops) is smoothed; pixel art stays crisp.
                bool smooth = SmoothArtFolders.Any(f => path.StartsWith(f + "/"));
                ti.spritePixelsPerUnit = smooth ? 100f : SpritePPU;
                ti.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                if (Rooms.Any(room => path.StartsWith(room.Folder + "/") &&
                                      room.Objects.Any(item => name == item.File + "_Broken" || name == item.File + "_Restored")))
                    ti.isReadable = true;

                var sheet = Sheets.FirstOrDefault(s => s.file == name);
                if (sheet.file != null)
                {
                    ti.spriteImportMode = SpriteImportMode.Multiple;
                    ti.SaveAndReimport();
                    SliceGrid(ti, name, sheet.cols, sheet.rows, sheet.border);
                }
                else
                {
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spriteBorder = SingleBorders.TryGetValue(name, out Vector4 b) ? b : Vector4.zero;
                    ti.SaveAndReimport();
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets/Fonts" }))
            {
                var fi = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TrueTypeFontImporter;
                if (fi == null) continue;
                fi.fontTextureCase = FontTextureCase.Dynamic;
                fi.fontRenderingMode = FontRenderingMode.HintedRaster;
                fi.SaveAndReimport();
            }
        }

        private static void SliceGrid(TextureImporter ti, string baseName, int cols, int rows, Vector4 border)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();

            // Keep existing slices (and their IDs) so references survive a rebuild.
            if (dp.GetSpriteRects().Length == cols * rows) return;

            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            int cw = w / cols, ch = h / rows;
            var rects = new List<SpriteRect>();
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                    rects.Add(new SpriteRect
                    {
                        name = $"{baseName}_{row * cols + col}",
                        rect = new Rect(col * cw, h - (row + 1) * ch, cw, ch),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        border = border,
                        spriteID = GUID.Generate(),
                    });

            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            ti.SaveAndReimport();
        }

        // ------------------------------------------------------------------ shared assets

        private static Font fontBody, fontTitle;
        private static Sprite btnNormal, btnHover, btnPressed, btnDisabled;
        private static Sprite panelSprite, padlockSprite, trackSprite, fillSprite, handleSprite;

        private static readonly Color Cream = new Color32(250, 238, 222, 255);
        private static readonly Color DarkBrown = new Color32(70, 46, 38, 255);

        private static void LoadSharedAssets()
        {
            fontBody = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/LazyFoxPixel_1.ttf");
            fontTitle = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/LazyFoxPixel_2.ttf");
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fontBody == null) fontBody = fallback;
            if (fontTitle == null) fontTitle = fontBody;

            btnNormal = SubSprite($"{UISprites}/ClassicalButtons.png", "ClassicalButtons_4");
            btnHover = SubSprite($"{UISprites}/ClassicalButtons.png", "ClassicalButtons_8");
            btnPressed = SubSprite($"{UISprites}/ClassicalButtons.png", "ClassicalButtons_5");
            btnDisabled = SubSprite($"{UISprites}/ClassicalButtons.png", "ClassicalButtons_1");

            panelSprite = SpriteAt($"{UISprites}/UI_Panel.png");
            padlockSprite = SpriteAt($"{UISprites}/UI_Padlock.png");
            trackSprite = SpriteAt($"{UISprites}/UI_SliderTrack.png");
            fillSprite = SpriteAt($"{UISprites}/UI_SliderFill.png");
            handleSprite = SpriteAt($"{UISprites}/UI_SliderHandle.png");
        }

        private static Sprite SpriteAt(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning($"[Builder] Sprite not found: {path}");
            return s;
        }

        private static Sprite SubSprite(string path, string name)
        {
            var s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(x => x.name == name);
            if (s == null) Debug.LogWarning($"[Builder] Sprite not found: {path} / {name}");
            return s;
        }

        // ------------------------------------------------------------------ room data

        private static Dictionary<RoomId, RoomData> CreateRoomData()
        {
            Directory.CreateDirectory(DataDir);
            var result = new Dictionary<RoomId, RoomData>();

            foreach (RoomDef r in Rooms)
            {
                string path = $"{DataDir}/{r.Id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<RoomData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<RoomData>();
                    data.roomId = r.Id;
                    data.displayName = r.Display;
                    data.sceneName = r.Id.ToString();
                    data.background = SpriteAt($"{r.Folder}/{r.Id}_Background.png");

                    foreach (ObjDef o in r.Objects)
                    {
                        Sprite restored = SpriteAt($"{r.Folder}/{o.File}_Restored.png");
                        Vector2 size = NativeSize(restored);
                        data.objects.Add(new RoomObjectData
                        {
                            objectName = o.Display,
                            brokenSprite = SpriteAt($"{r.Folder}/{o.File}_Broken.png"),
                            restoredSprite = restored,
                            size = size,
                            position = new Vector2(o.X, o.CenterY ?? o.BaseY + size.y / 2f),
                            levelSceneName = SceneNames.DefaultLevel,
                        });
                    }

                    foreach (ObjDef d in r.Decor)
                    {
                        Sprite s = SpriteAt($"{r.Folder}/Decor/{d.File}.png");
                        Vector2 size = NativeSize(s);
                        data.decor.Add(new RoomDecorData
                        {
                            decorName = d.Display,
                            sprite = s,
                            size = size,
                            position = new Vector2(d.X, d.CenterY ?? d.BaseY + size.y / 2f),
                        });
                    }

                    AssetDatabase.CreateAsset(data, path);
                }
                result[r.Id] = data;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        private static Vector2 NativeSize(Sprite s) =>
            s == null ? new Vector2(288, 288) : s.rect.size * PixelScale;

        // ------------------------------------------------------------------ prefabs

        private static RoomObjectView roomObjectPrefab;
        private static GameObject doorPrefab, settingsPrefab, pausePrefab, roomPrefab;

        private static void BuildPrefabs(Dictionary<RoomId, RoomData> rooms, AudioMixer mixer, AudioMixerGroup musicGroup, AudioMixerGroup sfxGroup)
        {
            Directory.CreateDirectory($"{PrefabsDir}/Rooms");
            Directory.CreateDirectory($"{PrefabsDir}/Corridor");
            Directory.CreateDirectory($"{PrefabsDir}/UI");
            Directory.CreateDirectory("Assets/Resources");

            // --- RoomObject: image + padlock + name label
            {
                GameObject root = UIObject("RoomObject", null);
                var img = root.AddComponent<RoomObjectImage>();
                img.preserveAspect = true;
                var btn = root.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = img;
                root.AddComponent<UIClickSound>();

                GameObject lockGo = UIObject("Lock", root.transform);
                Place(lockGo, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72, 90));
                var lockImg = lockGo.AddComponent<Image>();
                lockImg.sprite = padlockSprite;
                lockImg.raycastTarget = false;

                Text label = MakeText(root.transform, "NameLabel", "Object", fontBody, 34, Color.white, TextAnchor.UpperCenter,
                    new Vector2(0, -6), new Vector2(420, 50), new Vector2(0.5f, 0f), shadow: true);
                label.rectTransform.pivot = new Vector2(0.5f, 1f);

                var view = root.AddComponent<RoomObjectView>();
                SetRefs(view, ("image", img), ("button", btn), ("lockOverlay", lockGo), ("nameLabel", label));
                roomObjectPrefab = SavePrefab(root, $"{PrefabsDir}/Rooms/RoomObject.prefab").GetComponent<RoomObjectView>();
            }

            // --- Door
            {
                GameObject root = UIObject("Door", null);
                ((RectTransform)root.transform).sizeDelta = new Vector2(192, 288);
                var img = root.AddComponent<Image>();
                img.preserveAspect = true;
                var btn = root.AddComponent<Button>();
                btn.targetGraphic = img;
                var colors = btn.colors;
                colors.highlightedColor = new Color(1f, 0.92f, 0.8f);
                colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
                colors.selectedColor = Color.white;
                btn.colors = colors;
                root.AddComponent<UIClickSound>();

                Text name = MakeText(root.transform, "NameLabel", "Room", fontTitle, 44, Cream, TextAnchor.LowerCenter,
                    new Vector2(0, 24), new Vector2(460, 60), new Vector2(0.5f, 1f), shadow: true);
                name.rectTransform.pivot = new Vector2(0.5f, 0f);

                GameObject badge = UIObject("ProgressBadge", root.transform);
                Place(badge, new Vector2(0.5f, 0f), new Vector2(0, -60), new Vector2(170, 78));
                var badgeImg = badge.AddComponent<Image>();
                badgeImg.sprite = btnNormal;
                badgeImg.type = Image.Type.Sliced;
                badgeImg.raycastTarget = false;
                Text progress = MakeText(badge.transform, "ProgressLabel", "0/4", fontTitle, 44, Cream, TextAnchor.MiddleCenter,
                    new Vector2(0, 4), Vector2.zero, null);
                Stretch(progress.rectTransform, new Vector2(0, 4));

                var door = root.AddComponent<DoorButton>();
                SetRefs(door, ("nameLabel", name), ("progressLabel", progress));
                doorPrefab = SavePrefab(root, $"{PrefabsDir}/Corridor/Door.prefab");
            }

            // --- Settings panel
            {
                GameObject root = UIObject("SettingsPanel", null);
                Stretch((RectTransform)root.transform);
                var dim = root.AddComponent<Image>();
                dim.color = new Color(0, 0, 0, 0.6f);

                GameObject window = MakePanel(root.transform, "Window", new Vector2(900, 640));
                MakeText(window.transform, "Title", "Settings", fontTitle, 72, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 230), new Vector2(800, 100));
                MakeText(window.transform, "MusicLabel", "Music volume", fontBody, 44, DarkBrown, TextAnchor.MiddleLeft, new Vector2(0, 150), new Vector2(660, 60));
                Slider music = MakeSlider(window.transform, "MusicSlider", new Vector2(0, 80));
                MakeText(window.transform, "SFXLabel", "Sound effects volume", fontBody, 44, DarkBrown, TextAnchor.MiddleLeft, new Vector2(0, -10), new Vector2(660, 60));
                Slider sfx = MakeSlider(window.transform, "SFXSlider", new Vector2(0, -80));
                Button back = MakeButton(window.transform, "BackButton", "Back", new Vector2(0, -230), new Vector2(320, 100));

                var panel = root.AddComponent<SettingsPanel>();
                SetRefs(panel, ("musicSlider", music), ("sfxSlider", sfx), ("backButton", back));
                settingsPrefab = SavePrefab(root, $"{PrefabsDir}/UI/SettingsPanel.prefab");
            }

            // --- Pause menu (own canvas, drawn above everything)
            {
                GameObject root = MakeCanvas("PauseMenu", 50, null);
                GameObject pausePanel = UIObject("PausePanel", root.transform);
                Stretch((RectTransform)pausePanel.transform);
                pausePanel.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);
                GameObject window = MakePanel(pausePanel.transform, "Window", new Vector2(700, 620));
                MakeText(window.transform, "Title", "Paused", fontTitle, 72, DarkBrown, TextAnchor.MiddleCenter, new Vector2(0, 205), new Vector2(600, 100));
                Button resume = MakeButton(window.transform, "ResumeButton", "Resume", new Vector2(0, 70), new Vector2(440, 100));
                Button settings = MakeButton(window.transform, "SettingsButton", "Settings", new Vector2(0, -50), new Vector2(440, 100));
                Button menu = MakeButton(window.transform, "MainMenuButton", "Main Menu", new Vector2(0, -170), new Vector2(440, 100));

                var settingsInstance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, root.transform);
                var pause = root.AddComponent<PauseMenu>();
                SetRefs(pause, ("pausePanel", pausePanel), ("resumeButton", resume), ("settingsButton", settings),
                    ("mainMenuButton", menu), ("settingsPanel", settingsInstance.GetComponent<SettingsPanel>()));
                pausePanel.SetActive(false);
                settingsInstance.SetActive(false);
                pausePrefab = SavePrefab(root, $"{PrefabsDir}/UI/PauseMenu.prefab");
            }

            // --- Room (shared by every room scene; only the RoomData reference differs)
            {
                GameObject root = MakeCanvas("Room", 0, null);
                GameObject bg = UIObject("Background", root.transform);
                Stretch((RectTransform)bg.transform);
                var bgImg = bg.AddComponent<Image>();
                bgImg.raycastTarget = false;

                GameObject decor = UIObject("Decor", root.transform);
                Stretch((RectTransform)decor.transform);
                GameObject objects = UIObject("Objects", root.transform);
                Stretch((RectTransform)objects.transform);

                GameObject top = UIObject("TopBar", root.transform);
                Stretch((RectTransform)top.transform);
                Button back = MakeButton(top.transform, "BackButton", "Back to Corridor", new Vector2(290, -75), new Vector2(520, 100), new Vector2(0, 1), fontSize: 42);
                Text title = MakeText(top.transform, "RoomTitle", "Room", fontTitle, 80, Cream, TextAnchor.MiddleCenter, new Vector2(0, -75), new Vector2(900, 110), new Vector2(0.5f, 1f), shadow: true);
                Text progress = MakeText(top.transform, "ProgressLabel", "Restored 0/4", fontTitle, 48, Cream, TextAnchor.MiddleRight, new Vector2(-60, -75), new Vector2(600, 80), new Vector2(1, 1), shadow: true);
                progress.rectTransform.pivot = new Vector2(1, 0.5f);
                MakeText(top.transform, "Hint", "Click a broken object to repair it. Esc: pause", fontBody, 34, Cream, TextAnchor.MiddleCenter, new Vector2(0, 50), new Vector2(1400, 50), new Vector2(0.5f, 0f), shadow: true);

                var controller = root.AddComponent<RoomController>();
                SetRefs(controller, ("backgroundImage", bgImg), ("decorContainer", decor.transform), ("objectContainer", objects.transform),
                    ("objectPrefab", roomObjectPrefab), ("titleLabel", title), ("progressLabel", progress), ("backButton", back));
                roomPrefab = SavePrefab(root, $"{PrefabsDir}/Rooms/Room.prefab");
            }

            // --- Managers (spawned at startup by GameBootstrap, lives in Resources)
            {
                var root = new GameObject("Managers");
                var progress = root.AddComponent<ProgressManager>();
                var so = new SerializedObject(progress);
                SerializedProperty arr = so.FindProperty("rooms");
                arr.arraySize = Rooms.Length;
                for (int i = 0; i < Rooms.Length; i++)
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = rooms[Rooms[i].Id];
                so.ApplyModifiedPropertiesWithoutUndo();

                var musicGo = new GameObject("Music");
                musicGo.transform.SetParent(root.transform);
                var musicSrc = musicGo.AddComponent<AudioSource>();
                musicSrc.playOnAwake = false;
                musicSrc.loop = true;
                musicSrc.outputAudioMixerGroup = musicGroup;

                var sfxGo = new GameObject("SFX");
                sfxGo.transform.SetParent(root.transform);
                var sfxSrc = sfxGo.AddComponent<AudioSource>();
                sfxSrc.playOnAwake = false;
                sfxSrc.outputAudioMixerGroup = sfxGroup;

                var audio = root.AddComponent<AudioManager>();
                SetRefs(audio, ("mixer", mixer), ("musicSource", musicSrc), ("sfxSource", sfxSrc),
                    ("musicClip", AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/Music/Music_Main.wav")),
                    ("uiClickClip", AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/SFX/SFX_Click.wav")));
                SavePrefab(root, "Assets/Resources/Managers.prefab");
            }
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ------------------------------------------------------------------ scenes

        private static void BuildScenes(Dictionary<RoomId, RoomData> rooms)
        {
            Directory.CreateDirectory(ScenesDir);
            var sceneList = new List<string>();

            // --- MainMenu
            {
                Scene scene = NewScene();
                GameObject canvas = MakeCanvas("MainMenuCanvas", 0, null);

                GameObject bg = UIObject("Background", canvas.transform);
                var bgImg = bg.AddComponent<Image>();
                bgImg.sprite = SpriteAt($"{Sprites}/MainMenu/MainMenu_Background.png");
                bgImg.raycastTarget = false;
                var fitter = bg.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = bgImg.sprite != null ? bgImg.sprite.rect.width / bgImg.sprite.rect.height : 16f / 9f;

                GameObject dim = UIObject("Dim", canvas.transform);
                Stretch((RectTransform)dim.transform);
                var dimImg = dim.AddComponent<Image>();
                dimImg.color = new Color(0.08f, 0.05f, 0.04f, 0.6f);
                dimImg.raycastTarget = false;

                MakeText(canvas.transform, "Title", "Second Life", fontTitle, 170, Cream, TextAnchor.MiddleCenter, new Vector2(0, 300), new Vector2(1600, 220), shadow: true);
                MakeText(canvas.transform, "Subtitle", "Restore the old house, one room at a time", fontBody, 44, Cream, TextAnchor.MiddleCenter, new Vector2(0, 175), new Vector2(1400, 60), shadow: true);
                Button play = MakeButton(canvas.transform, "PlayButton", "Play", new Vector2(0, 20), new Vector2(460, 110));
                Button settings = MakeButton(canvas.transform, "SettingsButton", "Settings", new Vector2(0, -120), new Vector2(460, 110));
                Button quit = MakeButton(canvas.transform, "QuitButton", "Quit", new Vector2(0, -260), new Vector2(460, 110));
                MakeText(canvas.transform, "Credits", "Font: LazyFox", fontBody, 28, new Color(1, 1, 1, 0.6f), TextAnchor.LowerRight, new Vector2(-30, 24), new Vector2(600, 40), new Vector2(1, 0)).rectTransform.pivot = new Vector2(1, 0);

                var settingsPanel = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas.transform);
                settingsPanel.SetActive(false);

                var controller = canvas.AddComponent<MainMenuController>();
                SetRefs(controller, ("playButton", play), ("settingsButton", settings), ("quitButton", quit),
                    ("settingsPanel", settingsPanel.GetComponent<SettingsPanel>()));
                sceneList.Add(SaveScene(scene, "MainMenu"));
            }

            // --- Corridor
            {
                Scene scene = NewScene();
                GameObject canvas = MakeCanvas("CorridorCanvas", 0, null);
                var selection = canvas.AddComponent<RoomSelection>();
                SetRefs(selection, ("cottage", SpriteAt($"{Sprites}/MainMenu/MainMenu_Background.png")),
                    ("resident", SpriteAt($"{Sprites}/MainMenu/NewResident.png")));
                GameObject bg = UIObject("Background", canvas.transform);
                Stretch((RectTransform)bg.transform);
                var bgImg = bg.AddComponent<Image>();
                bgImg.sprite = SpriteAt($"{Sprites}/Corridor/Corridor_Background.png");
                bgImg.raycastTarget = false;

                MakeText(canvas.transform, "Title", "Corridor", fontTitle, 80, Cream, TextAnchor.MiddleCenter, new Vector2(0, -75), new Vector2(900, 110), new Vector2(0.5f, 1f), shadow: true);
                MakeText(canvas.transform, "Hint", "Choose a room to restore. Esc: pause", fontBody, 34, Cream, TextAnchor.MiddleCenter, new Vector2(0, 50), new Vector2(1400, 50), new Vector2(0.5f, 0f), shadow: true);

                GameObject doors = UIObject("Doors", canvas.transform);
                Stretch((RectTransform)doors.transform);
                float[] xs = { -720, -240, 240, 720 };
                for (int i = 0; i < Rooms.Length; i++)
                {
                    RoomDef r = Rooms[i];
                    var door = (GameObject)PrefabUtility.InstantiatePrefab(doorPrefab, doors.transform);
                    door.name = $"Door_{r.Id}";
                    var rt = (RectTransform)door.transform;
                    rt.anchoredPosition = new Vector2(xs[i], 20 + 144);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
                    var img = door.GetComponent<Image>();
                    img.sprite = SpriteAt($"{Sprites}/Corridor/Door_{r.Id}.png");
                    PrefabUtility.RecordPrefabInstancePropertyModifications(img);
                    SetRefs(door.GetComponent<DoorButton>(), ("room", rooms[r.Id]));
                    door.GetComponentInChildren<Text>().text = r.Display; // edit-time preview; DoorButton sets it at runtime
                    PrefabUtility.RecordPrefabInstancePropertyModifications(door.GetComponentInChildren<Text>());
                }

                PrefabUtility.InstantiatePrefab(pausePrefab);
                sceneList.Add(SaveScene(scene, "Corridor"));
            }

            // --- Rooms
            foreach (RoomDef r in Rooms)
            {
                Scene scene = NewScene();
                var room = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab);
                room.name = $"Room_{r.Id}";
                SetRefs(room.GetComponent<RoomController>(), ("roomData", rooms[r.Id]));
                // Edit-time preview of the background (RoomController applies RoomData.background at runtime).
                var bg = room.transform.Find("Background").GetComponent<Image>();
                bg.sprite = rooms[r.Id].background;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bg);
                PrefabUtility.InstantiatePrefab(pausePrefab);
                sceneList.Add(SaveScene(scene, r.Id.ToString()));
            }

            sceneList.Add(BuildMatch3Scene());

            EditorBuildSettings.scenes = sceneList.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }

        private static Scene NewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(30, 22, 20, 255);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            return scene;
        }

        private static string SaveScene(Scene scene, string name)
        {
            string path = $"{ScenesDir}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // ------------------------------------------------------------------ UI helpers

        private static GameObject UIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject MakeCanvas(string name, int sortingOrder, Transform parent)
        {
            GameObject go = UIObject(name, parent);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static void Stretch(RectTransform rt, Vector2 offset = default)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offset;
            rt.offsetMax = offset;
        }

        private static void Place(GameObject go, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static Text MakeText(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align,
            Vector2 pos, Vector2 rectSize, Vector2? anchor = null, bool shadow = false)
        {
            GameObject go = UIObject(name, parent);
            Place(go, anchor ?? new Vector2(0.5f, 0.5f), pos, rectSize);
            var t = go.AddComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (shadow)
            {
                var s = go.AddComponent<Shadow>();
                s.effectColor = new Color(0.1f, 0.06f, 0.05f, 0.85f);
                s.effectDistance = new Vector2(4, -4);
            }
            return t;
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 size)
        {
            GameObject go = UIObject(name, parent);
            Place(go, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var img = go.AddComponent<Image>();
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            return go;
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Vector2? anchor = null, int fontSize = 48)
        {
            GameObject go = UIObject(name, parent);
            Place(go, anchor ?? new Vector2(0.5f, 0.5f), pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = btnNormal;
            img.type = Image.Type.Sliced;

            var b = go.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = btnHover,
                pressedSprite = btnPressed,
                selectedSprite = btnNormal,
                disabledSprite = btnDisabled,
            };
            go.AddComponent<UIClickSound>();

            Text t = MakeText(go.transform, "Label", label, fontTitle, fontSize, Cream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            Stretch(t.rectTransform, new Vector2(0, 5));
            return b;
        }

        private static Slider MakeSlider(Transform parent, string name, Vector2 pos)
        {
            GameObject go = UIObject(name, parent);
            Place(go, new Vector2(0.5f, 0.5f), pos, new Vector2(660, 48));

            GameObject bg = UIObject("Background", go.transform);
            Stretch((RectTransform)bg.transform);
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = trackSprite;
            bgImg.type = Image.Type.Sliced;

            GameObject fillArea = UIObject("Fill Area", go.transform);
            Stretch((RectTransform)fillArea.transform);
            GameObject fill = UIObject("Fill", fillArea.transform);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(0, 1);
            fillRt.sizeDelta = Vector2.zero;
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = fillSprite;
            fillImg.type = Image.Type.Sliced;

            GameObject handleArea = UIObject("Handle Slide Area", go.transform);
            var haRt = (RectTransform)handleArea.transform;
            Stretch(haRt);
            haRt.offsetMin = new Vector2(20, 0); haRt.offsetMax = new Vector2(-20, 0);
            GameObject handle = UIObject("Handle", handleArea.transform);
            var hRt = (RectTransform)handle.transform;
            hRt.anchorMin = new Vector2(0, 0.5f); hRt.anchorMax = new Vector2(0, 0.5f);
            hRt.sizeDelta = new Vector2(44, 56);
            var hImg = handle.AddComponent<Image>();
            hImg.sprite = handleSprite;

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0; slider.maxValue = 1;
            slider.value = 0.8f;
            return slider;
        }

        /// <summary>Assigns [SerializeField] private fields by name.</summary>
        private static void SetRefs(Object target, params (string prop, Object value)[] refs)
        {
            // Fields are set directly (then recorded) - SerializedObject edits on prefab instances were not kept on scene save.
            foreach ((string prop, Object value) in refs)
            {
                FieldInfo field = target.GetType().GetField(prop, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                                  ?? throw new Exception($"{target.GetType().Name}.{prop} not found");
                field.SetValue(target, value);
            }
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);

            var check = new SerializedObject(target);
            foreach ((string prop, Object value) in refs)
                if (check.FindProperty(prop).objectReferenceValue != value)
                    throw new Exception($"Could not assign {target.GetType().Name}.{prop} on '{target.name}'");
        }
    }
}
