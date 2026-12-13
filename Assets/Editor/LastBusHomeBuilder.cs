#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// editor tool I use to set up the Game scene in one go
// menu: Last Bus Home > Build Game Scene
// it puts everything under one object (LastBusHome_Game) so I can delete and rebuild it
public static class LastBusHomeBuilder
{
    const string ART = "Assets/Art/";
    const string ROOT = "LastBusHome_Game";
    const float GROUND_Y = -0.8125f;   // top of the pavement in world units

    static Font pixelFont;   // Press Start 2P (titles, buttons)
    static Font smallFont;   // VT323 (small text)

    [MenuItem("Last Bus Home/Build Game Scene")]
    public static void Build()
    {
        // ---------- load my art ----------
        var frames = AssetDatabase.LoadAllAssetsAtPath(ART + "player_sheet.png")
            .OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
            .ToArray();

        if (frames.Length < 12 || S("bg_sky") == null || S("pint") == null)
        {
            EditorUtility.DisplayDialog("Last Bus Home",
                "Couldn't find the art. Check Assets/Art has all the images and player_sheet is sliced into 12 frames.", "OK");
            return;
        }

        pixelFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PressStart2P-Regular.ttf");
        smallFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/VT323-Regular.ttf");
        var builtIn = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (pixelFont == null) pixelFont = builtIn;
        if (smallFont == null) smallFont = builtIn;

        // delete the old build if I run this again
        var old = GameObject.Find(ROOT);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(ROOT).transform;

        // ---------- camera: 320x180 pixels like my Figma screens ----------
        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 2.8125f;   // 180 px / 2 / 32
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(13, 18, 38, 255);
        }

        // ---------- background (parallax) ----------
        var bg = new GameObject("Background").transform;
        bg.SetParent(root, false);
        MakeLayer(bg, "Sky", S("bg_sky"), 2.1875f, -30, 0.1f);
        SpriteObj("Moon", S("moon"), new Vector3(3.5f, 2.3f, 0), -25, bg);
        MakeLayer(bg, "Buildings", S("bg_buildings"), 0.1875f, -20, 0.4f);
        MakeLayer(bg, "Street", S("bg_ground"), -1.8125f, -10, 1f);

        // invisible floor the player stands on
        var ground = new GameObject("Ground");
        ground.transform.SetParent(root, false);
        ground.transform.position = new Vector3(0, -1.3125f, 0);
        ground.AddComponent<BoxCollider2D>().size = new Vector2(30, 1);

        // ---------- player ----------
        var player = SpriteObj("Player", frames[0], new Vector3(-3f, GROUND_Y, 0), 10, root);
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3.2f;
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var pcol = player.AddComponent<BoxCollider2D>();
        pcol.size = new Vector2(0.48f, 0.8f);
        pcol.offset = new Vector2(0f, 0.4f);

        var anim = player.AddComponent<SpriteAnimator>();
        anim.clips = new[]
        {
            Clip("Idle", frames, 0, 1, 3f, true),
            Clip("Run",  frames, 2, 5, 10f, true),
            Clip("Jump", frames, 6, 6, 1f, true),
            Clip("Fall", frames, 7, 7, 1f, true),
            Clip("Hit",  frames, 8, 9, 5f, false),
            Clip("Win",  frames, 10, 11, 4f, true),
        };
        var playerCtrl = player.AddComponent<PlayerController>();

        // ---------- prefabs (pint, puddle, bin) ----------
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        // hitboxes are the same size as the sprites so near misses count
        var puddle = MakePrefab("Puddle", S("puddle"), new Vector2(0.44f, 0.14f), new Vector2(0, 0.07f), typeof(Hazard));
        var bin = MakePrefab("Bin", S("bin"), new Vector2(0.44f, 0.56f), new Vector2(0, 0.28f), typeof(Hazard));
        var pint = MakePrefab("Pint", S("pint"), new Vector2(0.28f, 0.34f), new Vector2(0, 0.18f), typeof(Collectible));

        // ---------- spawner ----------
        var spawnerGO = new GameObject("Spawner");
        spawnerGO.transform.SetParent(root, false);
        var spawner = spawnerGO.AddComponent<Spawner>();
        spawner.puddlePrefab = puddle;
        spawner.binPrefab = bin;
        spawner.pintPrefab = pint;
        spawner.groundY = GROUND_Y;

        // ---------- bus stop + last bus (end of the level) ----------
        var finishGO = new GameObject("Finish");
        finishGO.transform.SetParent(root, false);
        finishGO.transform.position = new Vector3(10f, GROUND_Y, 0);
        SpriteObj("BusStop", S("bus_stop"), finishGO.transform.position, 4, finishGO.transform);
        var busGO = SpriteObj("Bus", S("bus"), finishGO.transform.position + new Vector3(0.9f, -1.7f, 0), 12, finishGO.transform);
        var mover = finishGO.AddComponent<WorldMover>();
        mover.destroyOffscreen = false;
        var finish = finishGO.AddComponent<FinishLine>();
        finish.player = player.transform;
        finish.bus = busGO;
        finish.spawnX = 10f;
        finishGO.SetActive(false);

        // ---------- audio ----------
        var audioGO = new GameObject("Audio");
        audioGO.transform.SetParent(root, false);
        var am = audioGO.AddComponent<AudioManager>();
        am.musicSource = audioGO.AddComponent<AudioSource>();
        am.musicSource.playOnAwake = false;
        am.musicSource.volume = 0.5f;
        am.sfxSource = audioGO.AddComponent<AudioSource>();
        am.sfxSource.playOnAwake = false;
        am.music = FindClip("music", "theme", "song");
        am.jump = FindClip("jump");
        am.pint = FindClip("pint", "collect", "coin", "pickup");
        am.hit = FindClip("hit", "crash", "splash", "fail");
        am.win = FindClip("win", "victory", "bus");

        // ---------- game manager ----------
        var gmGO = new GameObject("GameManager");
        gmGO.transform.SetParent(root, false);
        var gm = gmGO.AddComponent<GameManager>();
        gm.player = playerCtrl;
        gm.spawner = spawner;
        gm.finish = finish;

        // ---------- UI ----------
        gm.ui = BuildUI(root, gm, S("pint"));

        // ---------- save + add the scene to the build ----------
        var scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (!string.IsNullOrEmpty(scene.path))
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scene.path, true) };

        PlayerSettings.productName = "Last Bus Home";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;

        EditorUtility.DisplayDialog("Last Bus Home", "Game scene built! Press Play to test it.", "OK");
    }

    // ======================================================================
    // UI - same screens as my Figma prototype
    // ======================================================================
    static UIManager BuildUI(Transform root, GameManager gm, Sprite pintSprite)
    {
        var canvasGO = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(root, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var c = canvasGO.transform;

        var es = new GameObject("EventSystem");
        es.transform.SetParent(root, false);
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif

        var ui = canvasGO.AddComponent<UIManager>();
        Color yellow = H("FFD84A"), navy = H("050812"), panelCol = H("141A2C");
        Color green = H("2F8A4A"), greenDark = H("0F2D18"), blue = H("3A4566"), blueDark = H("141A2C");
        Color red = H("C0392B"), redDark = H("3A0C06"), redText = H("E2533F"), winText = H("6FE08A");

        // ---------- MAIN MENU ----------
        var menu = Panel(c, "MenuPanel");
        Fullscreen(menu, "Overlay", new Color(navy.r, navy.g, navy.b, 0.5f));
        var title = Txt(menu, "Title", "LAST BUS\nHOME", pixelFont, 96, yellow, new Vector2(0, 320), new Vector2(1400, 280));
        title.lineSpacing = 1.25f;
        AddShadow(title, H("7A1F12"), 8);
        var subBox = Box(menu, "SubtitleBox", new Color(navy.r, navy.g, navy.b, 0.85f), new Vector2(0, 150), new Vector2(1100, 64));
        AddOutline(subBox, yellow, 4);
        Txt(subBox.transform, "Subtitle", "Catch the last bus. Don't spill a drop.", pixelFont, 24, Color.white, Vector2.zero, new Vector2(1100, 64));
        Btn(menu, "Btn Play", "PLAY", new Vector2(0, 30), new Vector2(520, 96), green, greenDark, 36, gm.StartRun);
        Btn(menu, "Btn How To Play", "HOW TO PLAY", new Vector2(0, -105), new Vector2(520, 96), blue, blueDark, 36, gm.ShowHowTo);
        Btn(menu, "Btn Quit", "QUIT", new Vector2(0, -230), new Vector2(360, 76), blue, blueDark, 28, gm.QuitGame);
        ui.menuBest = Txt(menu, "Best", "BEST: 0 PINTS", smallFont, 40, yellow, new Vector2(0, -330), new Vector2(800, 50));
        Txt(menu, "Hint", "SPACE / CLICK / TAP to jump", smallFont, 40, H("E0E6F5"), new Vector2(0, -420), new Vector2(1000, 50));
        ui.menuPanel = menu.gameObject;

        // ---------- HOW TO PLAY ----------
        var how = Panel(c, "HowToPanel");
        Fullscreen(how, "Overlay", new Color(navy.r, navy.g, navy.b, 0.6f));
        var howBox = Box(how, "Panel", panelCol, new Vector2(0, 30), new Vector2(1100, 820));
        AddOutline(howBox, yellow, 8);
        var howTitle = Txt(how, "Title", "HOW TO PLAY", pixelFont, 56, yellow, new Vector2(0, 345), new Vector2(1000, 80));
        AddShadow(howTitle, H("7A1F12"), 6);
        string[] rules =
        {
            "SPACE / CLICK / TAP  =  JUMP",
            "You never stop running - time your jumps!",
            "Grab pints of Guinness:  +1 point",
            "Pints above puddles are risky... but worth it",
            "Puddles and bins:  GAME OVER",
            "5 levels, 1 min each - every bus stop = next level",
            "Reach the LAST BUS at the end of level 5 to WIN",
            "ESC or P  =  pause",
        };
        for (int i = 0; i < rules.Length; i++)
            Txt(how, "Rule " + (i + 1), rules[i], smallFont, 42, i == 0 ? yellow : H("E0E6F5"), new Vector2(0, 255 - i * 60), new Vector2(1000, 56));
        Btn(how, "Btn Back", "BACK", new Vector2(0, -300), new Vector2(420, 96), blue, blueDark, 36, gm.ShowMenu);
        Txt(how, "Credits", "Music: Kevin MacLeod (incompetech.com), CC BY 4.0   |   Sound effects: Pixabay", smallFont, 28, H("8F99C2"), new Vector2(0, -470), new Vector2(1600, 40));
        ui.howToPanel = how.gameObject;

        // ---------- HUD ----------
        var hud = Panel(c, "HUD");
        Box(hud, "HUD Bar", new Color(navy.r, navy.g, navy.b, 0.75f), new Vector2(0, 480), new Vector2(1920, 120));
        Box(hud, "HUD Line", yellow, new Vector2(0, 418), new Vector2(1920, 5));
        var icon = Box(hud, "Pint Icon", Color.white, new Vector2(-870, 480), new Vector2(80, 96));
        icon.sprite = pintSprite;
        icon.preserveAspect = true;
        ui.hudPints = Txt(hud, "Pint Count", "x 00", pixelFont, 32, Color.white, new Vector2(-700, 480), new Vector2(240, 60), TextAnchor.MiddleLeft);
        ui.hudLevel = Txt(hud, "Level", "LEVEL 1/5", pixelFont, 24, yellow, new Vector2(-470, 480), new Vector2(300, 40));
        Txt(hud, "Distance Label", "DISTANCE TO BUS STOP", pixelFont, 20, H("CFE3FF"), new Vector2(0, 510), new Vector2(640, 30));
        var track = Box(hud, "Progress Track", H("22263A"), new Vector2(0, 465), new Vector2(640, 34));
        AddOutline(track, Color.white, 5);
        var fill = UIObj("Progress Fill", track.transform);
        fill.AddComponent<Image>().color = yellow;
        var fr = fill.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = new Vector2(0f, 1f);
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        ui.progressFill = fr;
        ui.hudTimer = Txt(hud, "Timer", "STOP IN 1:00", pixelFont, 22, yellow, new Vector2(620, 480), new Vector2(560, 40));
        Txt(hud, "Pause Hint", "ESC = PAUSE", smallFont, 30, H("CFE3FF"), new Vector2(830, 440), new Vector2(240, 30));
        var banner = Box(hud, "Level Banner", new Color(navy.r, navy.g, navy.b, 0.85f), new Vector2(0, 320), new Vector2(1000, 120));
        AddOutline(banner, yellow, 4);
        ui.levelBannerText = Txt(banner.transform, "Text", "LEVEL 1 - O'CONNELL ST", pixelFont, 32, yellow, new Vector2(0, 18), new Vector2(1000, 50));
        Txt(banner.transform, "Objective", "REACH THE BUS STOP!", smallFont, 40, Color.white, new Vector2(0, -28), new Vector2(1000, 40));
        ui.levelBanner = banner.gameObject;
        ui.hudPanel = hud.gameObject;

        // ---------- PAUSE ----------
        var pause = Panel(c, "PausePanel");
        Fullscreen(pause, "Overlay", new Color(navy.r, navy.g, navy.b, 0.6f));
        var pTitle = Txt(pause, "Title", "PAUSED", pixelFont, 72, yellow, new Vector2(0, 150), new Vector2(1000, 100));
        AddShadow(pTitle, H("7A1F12"), 6);
        Txt(pause, "Hint", "Press ESC or P to keep running", smallFont, 44, H("E0E6F5"), new Vector2(0, 40), new Vector2(1000, 60));
        Btn(pause, "Btn Resume", "RESUME", new Vector2(0, -80), new Vector2(520, 96), green, greenDark, 36, gm.Resume);
        Btn(pause, "Btn Main Menu", "MAIN MENU", new Vector2(0, -215), new Vector2(520, 96), blue, blueDark, 36, gm.BackToMenu);
        ui.pausePanel = pause.gameObject;

        // ---------- LEVEL CLEAR ----------
        var lc = Panel(c, "LevelCompletePanel");
        Fullscreen(lc, "Overlay", new Color(navy.r, navy.g, navy.b, 0.45f));
        var lcBox = Box(lc, "Panel", panelCol, new Vector2(0, 60), new Vector2(1100, 560));
        AddOutline(lcBox, yellow, 8);
        ui.levelCompleteTitle = Txt(lc, "Title", "LEVEL 1 CLEAR!", pixelFont, 60, winText, new Vector2(0, 250), new Vector2(1100, 80));
        AddShadow(ui.levelCompleteTitle, greenDark, 6);
        Txt(lc, "Subtitle", "Made it to the stop... but the last bus isn't here yet.", smallFont, 40, Color.white, new Vector2(0, 160), new Vector2(1100, 50));
        ui.levelCompleteInfo = Txt(lc, "Info", "PINTS SO FAR: 0", pixelFont, 24, yellow, new Vector2(0, 80), new Vector2(1100, 40));
        Btn(lc, "Btn Next Level", "NEXT LEVEL", new Vector2(0, -40), new Vector2(520, 96), green, greenDark, 36, gm.NextLevel);
        Btn(lc, "Btn Main Menu", "MAIN MENU", new Vector2(0, -170), new Vector2(520, 96), blue, blueDark, 36, gm.BackToMenu);
        ui.levelCompletePanel = lc.gameObject;

        // ---------- WIN ----------
        var win = Panel(c, "WinPanel");
        Fullscreen(win, "Overlay", new Color(navy.r, navy.g, navy.b, 0.2f));
        var winBox = Box(win, "Panel", panelCol, new Vector2(0, 389), new Vector2(1240, 270));
        AddOutline(winBox, yellow, 8);
        var winTitle = Txt(win, "Title", "YOU MADE IT!", pixelFont, 64, winText, new Vector2(0, 464), new Vector2(1200, 80));
        AddShadow(winTitle, greenDark, 6);
        Txt(win, "Subtitle", "You caught the last bus home.", pixelFont, 24, Color.white, new Vector2(0, 403), new Vector2(1200, 40));
        var wIcon = Box(win, "Pint Icon", Color.white, new Vector2(-528, 330), new Vector2(64, 76));
        wIcon.sprite = pintSprite;
        wIcon.preserveAspect = true;
        ui.winPints = Txt(win, "Pint Count", "x 00", pixelFont, 40, Color.white, new Vector2(-370, 340), new Vector2(220, 50), TextAnchor.MiddleLeft);
        ui.winBest = Txt(win, "Best", "BEST: 0", pixelFont, 16, yellow, new Vector2(-370, 296), new Vector2(220, 30), TextAnchor.MiddleLeft);
        Btn(win, "Btn Play Again", "PLAY AGAIN", new Vector2(30, 322), new Vector2(400, 76), green, greenDark, 28, gm.Restart);
        Btn(win, "Btn Main Menu", "MAIN MENU", new Vector2(430, 322), new Vector2(320, 76), blue, blueDark, 28, gm.BackToMenu);
        ui.winPanel = win.gameObject;

        // ---------- GAME OVER ----------
        var over = Panel(c, "GameOverPanel");
        Fullscreen(over, "Overlay", new Color(navy.r, navy.g, navy.b, 0.5f));
        var overBox = Box(over, "Panel", panelCol, new Vector2(0, 50), new Vector2(1000, 780));
        AddOutline(overBox, redText, 8);
        var oTitle = Txt(over, "Title", "GAME OVER", pixelFont, 64, redText, new Vector2(0, 335), new Vector2(1000, 80));
        AddShadow(oTitle, redDark, 6);
        Txt(over, "Subtitle", "You missed the last bus...", pixelFont, 28, Color.white, new Vector2(0, 250), new Vector2(1000, 40));
        var oIcon = Box(over, "Pint Icon", Color.white, new Vector2(-110, 130), new Vector2(100, 120));
        oIcon.sprite = pintSprite;
        oIcon.preserveAspect = true;
        ui.overPints = Txt(over, "Pint Count", "x 00", pixelFont, 56, Color.white, new Vector2(110, 130), new Vector2(300, 70), TextAnchor.MiddleLeft);
        Txt(over, "Pints Label", "PINTS COLLECTED", pixelFont, 28, yellow, new Vector2(0, 20), new Vector2(1000, 40));
        ui.overInfo = Txt(over, "Info", "LEVEL 1/5", smallFont, 40, H("E0E6F5"), new Vector2(0, -40), new Vector2(1000, 50));
        Btn(over, "Btn Try Again", "TRY LEVEL AGAIN", new Vector2(0, -150), new Vector2(520, 96), red, redDark, 36, gm.Restart);
        Btn(over, "Btn Main Menu", "MAIN MENU", new Vector2(0, -280), new Vector2(520, 96), blue, blueDark, 36, gm.BackToMenu);
        ui.gameOverPanel = over.gameObject;

        // only the menu shows in the editor, the game manager sorts the rest out when you press play
        how.gameObject.SetActive(false);
        hud.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        lc.gameObject.SetActive(false);
        win.gameObject.SetActive(false);
        over.gameObject.SetActive(false);
        return ui;
    }

    // ======================================================================
    // little helpers
    // ======================================================================
    static Sprite S(string n)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(ART + n + ".png");
    }

    static GameObject SpriteObj(string name, Sprite sprite, Vector3 pos, int order, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return go;
    }

    // a looping layer = parent with ScrollingLayer + 2 copies of the image
    static void MakeLayer(Transform parent, string name, Sprite sprite, float y, int order, float factor)
    {
        var layer = new GameObject(name);
        layer.transform.SetParent(parent, false);
        layer.transform.position = new Vector3(0, y, 0);
        var sl = layer.AddComponent<ScrollingLayer>();
        sl.factor = factor;
        sl.width = sprite.bounds.size.x;
        for (int i = 0; i < 2; i++)
        {
            var part = SpriteObj(name + " " + (i + 1), sprite, Vector3.zero, order, layer.transform);
            part.transform.localPosition = new Vector3(i * sl.width, 0, 0);
        }
    }

    static GameObject MakePrefab(string name, Sprite sprite, Vector2 size, Vector2 offset, System.Type script)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        col.offset = offset;
        go.AddComponent(script);
        go.AddComponent<WorldMover>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static SpriteAnimator.Clip Clip(string name, Sprite[] f, int from, int to, float fps, bool loop)
    {
        var list = new List<Sprite>();
        for (int i = from; i <= to; i++) list.Add(f[i]);
        return new SpriteAnimator.Clip { name = name, frames = list.ToArray(), fps = fps, loop = loop };
    }

    static AudioClip FindClip(params string[] keys)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Audio")) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var file = System.IO.Path.GetFileNameWithoutExtension(path).ToLower();
            foreach (var k in keys)
                if (file.Contains(k)) return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return null;
    }

    static Color H(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var col);
        return col;
    }

    static GameObject UIObj(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    // full screen empty panel (one per screen)
    static Transform Panel(Transform parent, string name)
    {
        var rt = UIObj(name, parent).GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image Fullscreen(Transform parent, string name, Color col)
    {
        var img = Panel(parent, name).gameObject.AddComponent<Image>();
        img.color = col;
        return img;
    }

    static Image Box(Transform parent, string name, Color col, Vector2 pos, Vector2 size)
    {
        var go = UIObj(name, parent);
        var img = go.AddComponent<Image>();
        img.color = col;
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return img;
    }

    static Text Txt(Transform parent, string name, string text, Font font, int size, Color col, Vector2 pos, Vector2 box,
                    TextAnchor align = TextAnchor.MiddleCenter)
    {
        var go = UIObj(name, parent);
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = col;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        return t;
    }

    static void AddOutline(Graphic g, Color col, float d)
    {
        var o = g.gameObject.AddComponent<Outline>();
        o.effectColor = col;
        o.effectDistance = new Vector2(d, -d);
    }

    static void AddShadow(Graphic g, Color col, float d)
    {
        var s = g.gameObject.AddComponent<Shadow>();
        s.effectColor = col;
        s.effectDistance = new Vector2(d, -d);
    }

    // button = coloured box + dark border + drop shadow + label, and the click calls a GameManager method
    static Button Btn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color fill, Color dark,
                      int fontSize, UnityAction onClick)
    {
        var img = Box(parent, name, fill, pos, size);
        AddOutline(img, dark, 6);
        var sh = img.gameObject.AddComponent<Shadow>();
        sh.effectColor = dark;
        sh.effectDistance = new Vector2(0, -10);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Txt(img.transform, "Label", label, pixelFont, fontSize, Color.white, Vector2.zero, size);
        UnityEventTools.AddPersistentListener(b.onClick, onClick);
        return b;
    }
}
#endif
