using System; using System.IO; using System.Linq; using System.Collections.Generic;
using EmberHook; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UI; using Object = UnityEngine.Object;

public static class ArtBuilder
{
    class FontMap { public int width, height; public Glyph[] glyphs; } class Glyph { public int code, x, y, width; }
    static Dictionary<string, float> fps;
    static Color32 Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    static readonly Color32 K0 = Hex(0x110D1A), T1 = Hex(0x171C2E), T5 = Hex(0xA0B6CC), H3 = Hex(0x4FE9E2), P4 = Hex(0xE2C1F8), L0 = Hex(0xFFFDF5), W6 = Hex(0xFFEACD), E3 = Hex(0xFFC13D), E4 = Hex(0xFFF0A6);
    static Font font;

    static Sprite WickIcon(string n) => S("Wicks/wick_" + n);
    static Sprite S(string n) { var s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/" + n + ".png"); if (s == null) throw new Exception("no sprite " + n); return s; }
    static Sprite[] F(string n) { var l = new List<Sprite>(); for (int i = 1; File.Exists($"Assets/Art/{n}_{i:00}.png"); i++) l.Add(S($"{n}_{i:00}")); if (l.Count == 0) throw new Exception("no frames " + n); return l.ToArray(); }

    static SpriteRenderer Box(string name, Transform parent, Sprite sprite, int order, bool tiled = false)
    {
        var r = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false); r.sprite = sprite; r.sortingOrder = order;
        if (tiled) { r.drawMode = SpriteDrawMode.Tiled; r.tileMode = SpriteTileMode.Continuous; }
        return r;
    }
    static RectTransform Ui(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, params Type[] parts)
    {
        var r = new GameObject(name, parts).GetComponent<RectTransform>();
        r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = at; r.sizeDelta = size; return r;
    }
    static Image Pic(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Sprite sprite, bool sliced = false)
    {
        var i = Ui(name, parent, anchor, at, size, typeof(Image)).GetComponent<Image>(); i.sprite = sprite; i.raycastTarget = false; i.type = sliced ? Image.Type.Sliced : Image.Type.Simple; i.pixelsPerUnitMultiplier = 16f / 100f * 100f / 16f; return i;
    }
    static Text Label(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, string text, int times, Color color, TextAnchor align, bool outline = true)
    {
        var t = Ui(name, parent, anchor, at, size, typeof(Text), typeof(PixelTextEffect)).GetComponent<Text>();
        t.font = font; t.text = text; t.fontSize = 8 * times; t.color = color; t.alignment = align; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        var so = new SerializedObject(t.GetComponent<PixelTextEffect>()); so.FindProperty("outline").boolValue = outline; so.ApplyModifiedPropertiesWithoutUndo();
        return t;
    }
    static Button Push(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size, string look, Color ink, string text)
    {
        var frames = F("Interface/ui_button_" + look);
        var i = Pic(name, parent, anchor, at, size, frames[0], true); i.raycastTarget = true;
        var b = i.gameObject.AddComponent<PixelButton>(); b.transition = Selectable.Transition.SpriteSwap; b.spriteState = new SpriteState { pressedSprite = frames[1] };
        Label("Label", i.transform, new Vector2(.5f, .5f), Vector2.zero, size, text, 1, ink, TextAnchor.MiddleCenter, false); return b;
    }
    static Text Priced(Button b) { var t = b.GetComponentInChildren<Text>(); Pic("Coin", t.transform, Vector2.one / 2f, Vector2.zero, new Vector2(8f, 8f), S("Pickups/pickup_coin")); return t; }
    static AdButton AdPush(string name, Transform parent, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var b = Push(name, parent, anchor, at, size, "purple", L0, ""); var gold = F("Interface/ui_button_gold"); var ad = F("Interface/ui_button_purple");
        var play = Pic("Play Icon", b.transform, new Vector2(0f, .5f), new Vector2(6f, 1f), new Vector2(9f, 10f), S("Interface/ui_icon_play"));
        var words = b.GetComponentInChildren<Text>(); words.rectTransform.anchoredPosition = new Vector2(5f, 0f);
        var a = b.gameObject.AddComponent<AdButton>(); Wire(a, ("button", b), ("label", words), ("playIcon", play.gameObject), ("ad", ad[0]), ("adPressed", ad[1]), ("gold", gold[0]), ("goldPressed", gold[1]), ("onAd", (Color)L0), ("onGold", (Color)K0)); return a;
    }
    static CanvasGroup Group(string name, Transform parent)
    {
        var r = Ui(name, parent, Vector2.one / 2f, Vector2.zero, Vector2.zero, typeof(RectTransform), typeof(CanvasGroup)); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; return r.GetComponent<CanvasGroup>();
    }
    // Object, Object[], a clip name ("clip:Hero/hero_x") or a list of clip names.
    static void Set(SerializedProperty p, object v)
    {
        if (p == null) throw new Exception("no field"); if (v == null) throw new Exception("nothing for " + p.propertyPath);
        switch (v)
        {
            case float n: p.floatValue = n; break;
            case bool b: p.boolValue = b; break;
            case int n: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = n; else p.intValue = n; break;
            case Vector2 at: p.vector2Value = at; break;
            case Color tint: p.colorValue = tint; break;
            case int[] ns: p.arraySize = ns.Length; for (int i = 0; i < ns.Length; i++) p.GetArrayElementAtIndex(i).intValue = ns[i]; break;
            case Object o: p.objectReferenceValue = o; break;
            case Object[] list: p.arraySize = list.Length; for (int i = 0; i < list.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i]; break;
            case string clip: Set(p.FindPropertyRelative("frames"), F(clip)); p.FindPropertyRelative("fps").floatValue = fps[clip + "_01.png"]; break;
            case string[] clips: p.arraySize = clips.Length; for (int i = 0; i < clips.Length; i++) Set(p.GetArrayElementAtIndex(i), clips[i]); break;
            default: throw new Exception("type " + v.GetType());
        }
    }
    static void Wire(Component target, params (string field, object value)[] links)
    {
        var so = new SerializedObject(target);
        foreach (var (f, v) in links) { var p = so.FindProperty(f) ?? throw new Exception("no field " + f + " on " + target.GetType().Name); Set(p, v); }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static Material Mat(string name, string shader, string slot, Texture tex)
    {
        string path = "Assets/Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture(slot, tex); EditorUtility.SetDirty(m); return m;
    }
    static Font MakeFont()
    {
        var map = new FontMap { width = 128, height = 32, glyphs = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("Assets/Art/Interface/ui_font_capitals.json"), "\"code\":(\\d+),\"x\":(\\d+),\"y\":(\\d+),\"width\":(\\d+)").Cast<System.Text.RegularExpressions.Match>().Select(m => new Glyph { code = int.Parse(m.Groups[1].Value), x = int.Parse(m.Groups[2].Value), y = int.Parse(m.Groups[3].Value), width = int.Parse(m.Groups[4].Value) }).ToArray() }; if (map.glyphs.Length < 36) throw new Exception("font map");
        var tex = S("Interface/ui_font_capitals").texture;
        var mat = Mat("Font", "UI/Default Font", "_MainTex", tex);
        const string path = "Assets/Art/Interface/ui_font_capitals.fontsettings";
        var f = AssetDatabase.LoadAssetAtPath<Font>(path); if (f == null) { f = new Font("ui_font_capitals"); AssetDatabase.CreateAsset(f, path); }
        f.material = mat; var infos = new List<CharacterInfo>();
        CharacterInfo Info(int code, Glyph g)
        {
            float w = map.width, h = map.height, top = h - g.y;
            return new CharacterInfo { index = code, advance = g.width + 1, minX = 0, maxX = g.width, minY = 0, maxY = 5, glyphWidth = g.width, glyphHeight = 5,
                uvBottomLeft = new Vector2(g.x / w, (top - 5) / h), uvBottomRight = new Vector2((g.x + g.width) / w, (top - 5) / h), uvTopLeft = new Vector2(g.x / w, top / h), uvTopRight = new Vector2((g.x + g.width) / w, top / h) };
        }
        foreach (var g in map.glyphs) { infos.Add(Info(g.code, g)); if (g.code >= 'A' && g.code <= 'Z') infos.Add(Info(g.code + 32, g)); }
        infos.Add(new CharacterInfo { index = ' ', advance = 3 });
        f.characterInfo = infos.ToArray();
        var so = new SerializedObject(f); so.FindProperty("m_LineSpacing").floatValue = 8f; so.FindProperty("m_FontSize").floatValue = 8f; so.FindProperty("m_Ascent").floatValue = 5f; so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(f); return f;
    }

    static AudioClip Clip(string n) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + n); if (c == null) throw new Exception("no clip " + n); return c; }
    public static string Sounds() => MakeSounds().sounds.Length + " sounds";
    static SoundSet MakeSounds()
    {
        const string path = "Assets/Data/SoundSet.asset"; var set = AssetDatabase.LoadAssetAtPath<SoundSet>(path);
        if (set == null) { set = ScriptableObject.CreateInstance<SoundSet>(); AssetDatabase.CreateAsset(set, path); }
        // file, loudness, rank, random pitch, most at once, duck
        var rows = new (string file, float loud, int rank, float wobble, int most, float duck)[] {
            ("hurt", 1f, 220, 0f, 1, .5f), ("last-flame-out", 1f, 250, 0f, 1, 1.4f), ("boss-beaten", 1f, 240, 0f, 1, 1.6f), ("brazier", .8f, 180, 0f, 1, 0f), ("coin-run", .5f, 180, 0f, 1, 0f),
            ("warning_soup", .75f, 160, 0f, 1, 0f), ("warning_arm", .75f, 160, 0f, 1, 0f), ("warning_boil", .75f, 160, 0f, 1, 0f), ("warning_pages", .75f, 160, 0f, 1, 0f), ("warning_dive", .75f, 160, 0f, 1, 0f), ("warning_storm", .75f, 160, 0f, 1, 0f), ("warning_weights", .75f, 160, 0f, 1, 0f), ("warning_swing", .75f, 160, 0f, 1, 0f), ("warning_feathers", .75f, 160, 0f, 1, 0f), ("warning_moth", .7f, 160, 0f, 1, 0f), ("warning_imp", .75f, 160, 0f, 1, 0f), ("warning_false-ring", .4f, 160, 0f, 1, 0f),
            ("hook-hit", .6f, 150, 0f, 3, 0f), ("coin", .4f, 110, 0f, 3, 0f),
            ("spark", .1f, 60, .12f, 2, 0f), ("step", .3f, 80, .08f, 2, 0f), ("fusion_lightning", .5f, 130, 0f, 1, 0f), ("fusion_ball", .6f, 130, 0f, 1, 0f), ("fusion_fishing", .5f, 130, 0f, 1, 0f), ("fusion_lighthouse", .3f, 130, 0f, 1, 0f) };
        set.sounds = rows.Select((r, i) => new SoundSet.Sound { id = (SoundId)i, clip = Clip("Sounds/sound_" + r.file + ".wav"), loudness = r.loud, rank = r.rank, randomPitch = r.wobble, most = r.most, duck = r.duck }).ToArray();
        set.menu = Clip("Music/music_menu.ogg"); set.blazeGrowl = Clip("Sounds/sound_blaze-growl.wav");
        SoundSet.FloorSongs Songs(string floor, string key, string boss) => new SoundSet.FloorSongs { floor = floor, boss = Clip("Music/" + boss + ".ogg"), layers = new[] { "1-cold", "2-warm", "3-bright", "4-white" }.Select(l => Clip("Music/music_" + key + "_" + l + ".ogg")).ToArray() };
        set.floors = new[] { Songs("The Kitchens", "kitchens", "music_boss"), Songs("The Library", "library", "music_library_boss"), Songs("The Clockwork", "clockwork", "music_clockwork_boss") };
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); return set;
    }
    static HeroLooks MakeHeroes()
    {
        const string path = "Assets/Data/HeroLooks.asset"; var set = AssetDatabase.LoadAssetAtPath<HeroLooks>(path);
        if (set == null) { set = ScriptableObject.CreateInstance<HeroLooks>(); AssetDatabase.CreateAsset(set, path); }
        var so = new SerializedObject(set); var looks = so.FindProperty("looks"); looks.arraySize = Avatars.All.Count; string[] acts = { "stand", "throw", "zip", "rise", "fall", "swing" };
        foreach (AvatarKind kind in Avatars.All)
        {
            string who = kind.ToString().ToLowerInvariant(), folder = "Hero/" + (kind == AvatarKind.Lamplighter ? "" : char.ToUpperInvariant(who[0]) + who.Substring(1) + "/"), part = folder + "hero_" + (kind == AvatarKind.Lamplighter ? "" : who + "_"), body = folder + "hero_" + who + "_";
            var p = looks.GetArrayElementAtIndex((int)kind); void Put(string f, object v) => Set(p.FindPropertyRelative(f), v);
            Put("actions", acts.Concat(new[] { "land", "hurt", "out" }).Select(a => body + a).ToArray()); Put("scared", acts.Select(a => body + a + "-scared").ToArray()); Put("arms", F(part + "arm_point")); Put("scarves", F(part + "scarf_trail"));
            Put("lanterns", new[] { "cold", "warm", "bright", "white", "out" }.SelectMany(h => F(part + "lantern_" + h)).ToArray()); Put("locked", S(body + "locked"));
        }
        so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(set); return set;
    }

    static FloorLooks MakeLooks()
    {
        const string path = "Assets/Data/FloorLooks.asset"; var set = AssetDatabase.LoadAssetAtPath<FloorLooks>(path);
        if (set == null) { set = ScriptableObject.CreateInstance<FloorLooks>(); AssetDatabase.CreateAsset(set, path); }
        var rows = new (string floor, string art, string ledge, string[] props, string drift, Vector2 by)[] { // the order of tower_all_wall
            ("The Kitchens", "kitchens", "kitchens", new[] { "pans", "tools", "herbs", "oven" }, "steam", new Vector2(0f, 2.5f)),
            ("The Library", "library", "kitchens", new[] { "bookcase", "ladder", "shelf", "notes" }, "page", new Vector2(1.5f, -5f)),
            ("The Clockwork", "clockwork", "clockwork", new[] { "gears", "weights", "pendulum", "dial" }, "dust", new Vector2(3f, 0f)) };
        set.floors = rows.Select(r => { string t = "Tower/tower_" + r.art + "_"; return new FloorLooks.Look { floor = r.floor, ledges = F("Tower/tower_" + r.ledge + "_ledge"), props = r.props.Select(p => new FloorLooks.Prop { levels = F(t + p) }).ToArray(), chips = F(t + "chip"), front = S(t + "front"),
            drift = new SpriteClip { frames = F(t + r.drift), fps = fps[t + r.drift + "_01.png"] }, driftBy = r.by }; }).ToArray();
        EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); return set;
    }
    static void WireEffects(EffectView view)
    {
        Object[] Bits(string names) => names.Split(' ').Select(n => (Object)S("Effects/effect_bit_" + n)).ToArray();
        var none = Vector2.zero; string BossOf(string clip) => !clip.StartsWith("boss_beaten") ? "" : clip.EndsWith("-overdue") ? "Overdue" : clip.EndsWith("-regulator") ? "Regulator" : "Stockpot"; var rows = new (RunEvent on, string clip, Vector2 offset, bool follows, float delay, string bits, int[] bursts, float speed, float gravity, bool up, int shake, bool side, Buzz buzz, string flash)[] {
            (RunEvent.HookHit, "hook_hit", none, false, 0f, "l0 h4 h3", new[] { 8 }, 6f, 0f, false, 0, false, Buzz.None, ""),
            (RunEvent.Strike, "", none, false, 0f, "", new int[0], 0f, 0f, false, 1, false, Buzz.Light, ""),
            (RunEvent.Hurled, "enemy_hurl", new Vector2(0f, 1f), false, 0f, "p4", new[] { 6 }, 5f, 14f, false, 0, false, Buzz.None, ""),
            (RunEvent.Burst, "enemy_burst", none, false, 0f, "", new int[0], 0f, 0f, false, 0, false, Buzz.None, ""),
            (RunEvent.BlazeMeal, "blaze_splash", new Vector2(0f, .25f), false, 0f, "f4 f3 e3", new[] { 12 }, 11f, 18f, true, 2, false, Buzz.Light, ""),
            (RunEvent.BrazierLit, "brazier_kindle", new Vector2(0f, .75f), false, EffectView.BrazierPause, "e4 e3", new[] { 16 }, 7f, 4f, false, 2, false, Buzz.Medium, ""),
            (RunEvent.Singed, "hero_singed", new Vector2(-.5f, .25f), true, 0f, "t4", new[] { 4 }, 1.5f, -4f, true, 0, false, Buzz.Light, ""),
            (RunEvent.Hurt, "hero_hurt", none, true, 0f, "l0 f4 f3", new[] { 10 }, 9f, 0f, false, 4, true, Buzz.Heavy, "f3"),
            (RunEvent.BossBeaten, "boss_beaten", none, false, 0f, "t4 t5 e3", new[] { 24, 23, 23 }, 12f, 14f, false, 5, false, Buzz.Heavy, "l0"),
            (RunEvent.BossBeaten, "boss_beaten-overdue", none, false, 0f, "w6 p3 e3", new[] { 24, 23, 23 }, 12f, 14f, false, 5, false, Buzz.Heavy, "l0"),
            (RunEvent.BossBeaten, "boss_beaten-regulator", none, false, 0f, "w4 n3 e3", new[] { 24, 23, 23 }, 12f, 14f, false, 5, false, Buzz.Heavy, "l0"),
            (RunEvent.Coin, "coin_take", none, false, 0f, "", new int[0], 0f, 0f, false, 0, false, Buzz.None, ""),
            (RunEvent.CleanCatch, "", none, false, 0f, "l0 h4", new[] { 14 }, 11f, 0f, false, 0, false, Buzz.Light, ""),
            (RunEvent.Healed, "", new Vector2(0f, .5f), true, 0f, "e4 e3 l0", new[] { 14 }, 5f, -6f, true, 0, false, Buzz.Light, ""),
            (RunEvent.LetGo, "", none, false, 0f, "l0", new[] { 6 }, 4f, 14f, false, 0, false, Buzz.None, "") };
        var so = new SerializedObject(view); var looks = so.FindProperty("looks"); looks.arraySize = rows.Length;
        for (int i = 0; i < rows.Length; i++)
        {
            var p = looks.GetArrayElementAtIndex(i); var r = rows[i]; void Put(string f, object v) => Set(p.FindPropertyRelative(f), v);
            Put("on", (int)r.on); p.FindPropertyRelative("boss").stringValue = BossOf(r.clip); if (r.clip != "") Put("clip", "Effects/effect_" + r.clip); else p.FindPropertyRelative("clip.frames").arraySize = 0;
            Put("order", r.on is RunEvent.BlazeMeal or RunEvent.Burst or RunEvent.BossBeaten ? 45 : 29); Put("offset", r.offset); Put("followsHero", r.follows); Put("onBlaze", r.on == RunEvent.BlazeMeal); Put("delay", r.delay); Put("bits", r.bits == "" ? new Object[0] : Bits(r.bits)); Put("bursts", r.bursts); Put("speed", r.speed); Put("gravity", r.gravity); Put("upward", r.up);
            Put("shake", r.shake); Put("sideways", r.side); Put("buzz", (int)r.buzz); p.FindPropertyRelative("flash").objectReferenceValue = r.flash == "" ? null : S("Effects/effect_flash_" + r.flash);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static string Scene()
    {
        if (EditorSceneManager.GetActiveScene().isDirty && GameObject.Find("Toy") == null) return "REFUSED: open scene has unsaved changes";
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Single);
        var tuning = AssetDatabase.LoadAssetAtPath<ClimbTuning>("Assets/Data/ClimbTuning.asset");
        fps = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("Assets/Art/art_manifest.json"), "\"file\": \"([^\"]+)\",\\s*\"fps\": ([0-9.]+)").Cast<System.Text.RegularExpressions.Match>().ToDictionary(m => m.Groups[1].Value, m => float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        font = MakeFont();
        var wallMat = Mat("BrickWall", "EmberHook/BrickWall", "_Bricks", S("Tower/tower_all_wall").texture);
        var sideMat = Mat("BrickSide", "EmberHook/BrickWall", "_Bricks", S("Tower/tower_all_side").texture); sideMat.SetFloat("_Side", 1f);
        var ropeMat = Mat("Rope", "Universal Render Pipeline/2D/Sprite-Unlit-Default", "_MainTex", S("Pickups/pickup_rope").texture);
        AssetDatabase.SaveAssets();
        var floorLooks = MakeLooks(); var heroes = MakeHeroes(); Sprite white = S("Dev/dev_white"), flat = S("Topples/topple_cable");

        var old = GameObject.Find("Toy"); if (old != null) Object.DestroyImmediate(old);
        var canvas = GameObject.Find("Canvas").GetComponent<Canvas>(); canvas.vertexColorAlwaysGammaSpace = true; // or tinted text leaves the palette
        var ui = (RectTransform)canvas.transform.Find("Safe Frame");
        var oldNight = canvas.transform.Find("Menu Backdrop"); if (oldNight != null) Object.DestroyImmediate(oldNight.gameObject);
        Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>().sendNavigationEvents = false; // Space hooks; it must never press the button tapped last
        for (int i = ui.childCount - 1; i >= 0; i--) Object.DestroyImmediate(ui.GetChild(i).gameObject);

        var toy = new GameObject("Toy", typeof(ToyView), typeof(ToyGame), typeof(ToyHud), typeof(ResultsView), typeof(LanternShop), typeof(UpgradeShop), typeof(AvatarScreen), typeof(AvatarUnlock), typeof(GoalScreen), typeof(SettingsView), typeof(WallLight), typeof(WallProps), typeof(KitchenView), typeof(StockpotView), typeof(OverdueView), typeof(RegulatorView), typeof(EffectView), typeof(TiltInput), typeof(ScreenChange)).transform;
        var cam = Camera.main; var light = toy.GetComponent<WallLight>();
        var walls = new GameObject("Walls").transform; walls.SetParent(toy, false);
        var back = Box("Lit Bricks", walls, white, 0); back.sharedMaterial = wallMat; back.transform.localScale = new Vector3(8.75f, 60f, 1f);
        var depth = S("Blaze/blaze_bands_depth");
        foreach (int s in new[] { -1, 1 })
        {
            string side = s < 0 ? "Left " : "Right ";
            var w = Box(side + "Wall", walls, white, 3); w.sharedMaterial = sideMat; w.transform.localScale = new Vector3(10f, 60f, 1f); w.transform.localPosition = new Vector3(s * (4.375f + 5f), 0f, 0f);
            var e = Box(side + "Edge", walls, S("Interface/ui_pixel_k0"), 4, true); e.size = new Vector2(.125f, 60f); e.transform.localPosition = new Vector3(s * 4.4375f, 0f, 0f);
        }
        SpriteRenderer Thin(string n, string art, int order, float wide) { var b = Prefab(n, S(art), order, true); b.size = new Vector2(wide, 1f); return b; }
        SpriteRenderer Prefab(string n, Sprite sp, int order, bool tiled = false) { var b = Box(n, toy, sp, order, tiled); b.enabled = false; return b; }
        var propBox = Prefab("Wall Prop", S("Tower/tower_kitchens_pans_01"), 1); var chipBox = Prefab("Wall Chip", S("Tower/tower_kitchens_chip_01"), 1);
        var fronts = new Object[2]; for (int i = 0; i < 2; i++) { var fr = Box(i == 0 ? "Front Left" : "Front Right", toy, S("Tower/tower_kitchens_front"), 35, true); fr.size = new Vector2(10f / 16f, 75f); fr.flipX = i == 1; fronts[i] = fr; }
        var ledge = Prefab("Ledge", S("Tower/tower_kitchens_ledge_01"), 10, true);
        var brazier = Prefab("Brazier", S("Pickups/pickup_brazier_dark_01"), 11); var ring = Prefab("Ring", S("Pickups/pickup_ring"), 20); var coin = Prefab("Coin", S("Pickups/pickup_coin"), 21);
        var enemy = Prefab("Enemy", S("Enemies/enemy_soot_idle_01"), 22); var shield = Prefab("Shield", S("Enemies/enemy_guard_shield"), 23);
        var warning = Prefab("Warning", S("Pickups/pickup_warning"), 24); var prize = Prefab("Prize", S("Pickups/pickup_treasure"), 24); var spark = Prefab("Spark", S("Pickups/pickup_spark"), 28);

        var hero = new GameObject("Hero", typeof(HeroView)).transform; hero.SetParent(toy, false);
        var body = new GameObject("Body").transform; body.SetParent(hero, false);
        var scarf = Box("Scarf", body, S("Hero/hero_scarf_trail_01"), 30); var arm = Box("Hook Arm", body, S("Hero/hero_arm_point_01"), 31);
        var figure = Box("Figure", body, S("Hero/hero_lamplighter_stand_01"), 32); var lantern = Box("Lantern", body, S("Hero/hero_lantern_cold_02"), 33);
        Wire(hero.GetComponent<HeroView>(), ("body", body.gameObject), ("figure", figure), ("arm", arm), ("scarf", scarf), ("lantern", lantern), ("looks", heroes));

        var rope = new GameObject("Rope", typeof(LineRenderer)).GetComponent<LineRenderer>(); rope.transform.SetParent(toy, false);
        rope.sharedMaterial = ropeMat; rope.startWidth = rope.endWidth = 1f / 16f; rope.textureMode = LineTextureMode.Tile; rope.textureScale = new Vector2(4f, 1f);
        rope.positionCount = 2; rope.sortingOrder = 29; rope.enabled = false; rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rope.receiveShadows = false;

        var blaze = new GameObject("Blaze", typeof(BlazeView)).transform; blaze.SetParent(toy, false);
        var deep = Box("Depths", blaze, depth, 40, true); deep.size = new Vector2(20f, 30f); deep.transform.localPosition = new Vector3(0f, -20f, 0f);
        var bands = Box("Bands", blaze, S("Blaze/blaze_bands_burn_01"), 41, true); bands.size = new Vector2(20f, 7f);
        var face = Box("Face", blaze, S("Blaze/blaze_face_hungry_01"), 42); var pl = Box("Left Pupil", face.transform, S("Blaze/blaze_face_pupil"), 43); var pr = Box("Right Pupil", face.transform, S("Blaze/blaze_face_pupil"), 43);
        Wire(blaze.GetComponent<BlazeView>(), ("tuning", tuning), ("bands", bands), ("face", face), ("leftPupil", pl), ("rightPupil", pr), ("burn", "Blaze/blaze_bands_burn"), ("hungry", "Blaze/blaze_face_hungry"),
            ("flinch", S("Blaze/blaze_face_flinch_01")), ("burp", S("Blaze/blaze_face_burp_01")), ("sparkPrefab", Prefab("Blaze Spark", S("Effects/effect_bit_f3"), 39)), ("sparks", new Object[] { S("Effects/effect_bit_f3"), S("Effects/effect_bit_f4") }));

        var frame = Box("Target Frame", toy, S("Interface/ui_target_frame"), 50); var blocked = Box("Blocked Cross", frame.transform, S("Interface/ui_target_blocked"), 51); blocked.enabled = false;
        var view = toy.GetComponent<ToyView>();
        Wire(view, ("tuning", tuning), ("looks", floorLooks), ("viewCamera", cam), ("wallLight", light), ("walls", walls), ("backWall", back), ("props", toy.GetComponent<WallProps>()), ("hero", hero.GetComponent<HeroView>()), ("blaze", blaze.GetComponent<BlazeView>()), ("rope", rope), ("bestMark", Prefab("Best Mark", S("Pickups/pickup_best"), 5)), ("frame", frame), ("blockedCross", blocked), ("frameReady", S("Interface/ui_target_frame")), ("frameWaiting", S("Interface/ui_target_frame-wait")),
            ("ringPrefab", ring), ("ledgePrefab", ledge), ("brazierPrefab", brazier), ("enemyPrefab", enemy), ("shieldPrefab", shield), ("warningPrefab", warning), ("sparkPrefab", spark), ("coinPrefab", coin), ("prizePrefab", prize), ("candle", "Pickups/pickup_candle"), ("fireballPrefab", Prefab("Fireball", S("Enemies/enemy_fireball_fly_01"), 28)), ("gearPrefab", Prefab("Gear", S("Pickups/pickup_wheel_01"), 8)), ("shutTreasure", S("Pickups/pickup_treasure-shut")), ("lentLanterns", new Object[] { S("Pickups/pickup_lantern"), S("Pickups/pickup_lantern-fan"), S("Pickups/pickup_lantern-firework"), S("Pickups/pickup_lantern-prism"), S("Pickups/pickup_lantern-bullseye") }), ("spark", S("Pickups/pickup_spark")), ("slantedSpark", S("Pickups/pickup_spark-slant")), ("heavySpark", S("Pickups/pickup_spark-heavy")), ("liftingGear", S("Pickups/pickup_wheel_01")), ("sinkingGear", S("Pickups/pickup_wheel_02")), ("fireball", "Enemies/enemy_fireball_fly"),
            ("woodLedges", F("Tower/tower_library_ledge")), ("burningLedge", "Tower/tower_library_ledge-burning"), ("brazierDark", "Pickups/pickup_brazier_dark"), ("brazierLit", "Pickups/pickup_brazier_lit"), ("fallenLantern", S("Pickups/pickup_lantern")), ("treasure", S("Pickups/pickup_treasure")));
        var so = new SerializedObject(view); var looks = so.FindProperty("enemyLooks"); var kinds = new[] { (EnemyKind.SootSprite, "soot"), (EnemyKind.ShieldGuard, "guard"), (EnemyKind.Thornball, "thornball"), (EnemyKind.PageMoth, "moth"), (EnemyKind.BellowsImp, "imp"), (EnemyKind.FalseRing, "false") }; looks.arraySize = kinds.Length;
        for (int i = 0; i < kinds.Length; i++)
        {
            var l = looks.GetArrayElementAtIndex(i); l.FindPropertyRelative("type").enumValueIndex = (int)kinds[i].Item1; string n = "Enemies/enemy_" + kinds[i].Item2;
            Set(l.FindPropertyRelative("idle"), n + "_idle"); Set(l.FindPropertyRelative("warn"), n + "_warn"); l.FindPropertyRelative("hurled").objectReferenceValue = File.Exists("Assets/Art/" + n + "_hurled_01.png") ? S(n + "_hurled_01") : S(n + "_idle_01");
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        var wp = toy.GetComponent<WallProps>(); Wire(wp, ("tuning", tuning), ("viewCamera", cam), ("wallLight", light), ("propPrefab", propBox), ("chipPrefab", chipBox), ("looks", floorLooks), ("fronts", fronts), ("driftPrefab", Prefab("Drift", S("Tower/tower_kitchens_steam_01"), 2)));

        // Interface. Everything hangs from the top or stands on the bottom, so odd screen heights keep whole pixels.
        Vector2 mid = new Vector2(.5f, .5f), topMid = new Vector2(.5f, 1f), topLeft = new Vector2(0f, 1f), lowMid = new Vector2(.5f, 0f);
        var hud = Group("Hud", ui); var hudAt = hud.transform;
        var hook = Pic("Hook Button", hudAt, new Vector2(1f, 0f), new Vector2(-4f, 4f), new Vector2(48f, 48f), S("Interface/ui_hook_button_01"));
        var hookFill = Pic("Hook Fill", hook.transform, Vector2.zero, Vector2.zero, new Vector2(48f, 48f), S("Interface/ui_hook_button_01")); hookFill.type = Image.Type.Filled; hookFill.fillMethod = Image.FillMethod.Vertical; hookFill.fillOrigin = 0; hookFill.enabled = false;
        var hookButton = hook.gameObject.AddComponent<HookButton>(); Wire(hookButton, ("face", hook), ("fill", hookFill), ("up", S("Interface/ui_hook_button_01")), ("down", S("Interface/ui_hook_button_02")), ("dimUp", S("Interface/ui_hook_button-dim_01")), ("dimDown", S("Interface/ui_hook_button-dim_02")), ("missed", S("Interface/ui_hook_button-miss_01")));
        var flames = new Object[6]; for (int i = 0; i < 6; i++) flames[i] = Pic("Flame " + (i + 1), hudAt, topLeft, new Vector2(4f + i % 3 * 10f, -4f - i / 3 * 13f), new Vector2(8f, 12f), S("Interface/ui_flame_01"));
        var coinIcon = Pic("Coin Icon", hudAt, topLeft, new Vector2(4f, -18f), new Vector2(8f, 8f), S("Pickups/pickup_coin"));
        var coins = Label("Coins", hudAt, topLeft, new Vector2(14f, -20f), new Vector2(60f, 8f), "0", 1, E3, TextAnchor.UpperLeft);
        var height = Label("Height", hudAt, Vector2.one, new Vector2(-4f, -7f), new Vector2(80f, 8f), "0 M", 1, W6, TextAnchor.UpperRight);
        var middle = Ui("Middle", hudAt, topMid, Vector2.zero, new Vector2(180f, 90f), typeof(RectTransform));
        var chain = Label("Chain", middle, topMid, new Vector2(0f, -28f), new Vector2(80f, 12f), "", 2, E3, TextAnchor.UpperCenter);
        var heat = Label("Heat", middle, topMid, new Vector2(0f, -43f), new Vector2(80f, 8f), "", 1, E4, TextAnchor.UpperCenter);
        var pot = Label("Pot", hudAt, topLeft, new Vector2(4f, -30f), new Vector2(60f, 8f), "", 1, E3, TextAnchor.UpperLeft);
        var note = Label("Note", hudAt, topMid, new Vector2(0f, -53f), new Vector2(170f, 18f), "", 1, E3, TextAnchor.UpperCenter);
        var noteDetail = Label("Note Detail", hudAt, topMid, new Vector2(0f, -67f), new Vector2(170f, 8f), "", 1, W6, TextAnchor.UpperCenter);
        var noteIcon = Pic("Note Icon", hudAt, topMid, new Vector2(0f, -52f), new Vector2(16f, 16f), S("Wicks/wick_long-rope")); noteIcon.enabled = false;
        var iconSet = Enum.GetNames(typeof(Wick)).Select(w => (Object)WickIcon(System.Text.RegularExpressions.Regex.Replace(w, "(?<!^)([A-Z])", "-$1").ToLower())).ToArray();
        var bossBar = Ui("Boss Bar", hudAt, topMid, new Vector2(0f, -4f), new Vector2(102f, 18f), typeof(RectTransform));
        var bossName = Label("Boss Name", bossBar, topMid, Vector2.zero, new Vector2(100f, 8f), "THE STOCKPOT", 1, W6, TextAnchor.UpperCenter);
        Pic("Back", bossBar, topMid, new Vector2(0f, -8f), new Vector2(102f, 8f), S("Interface/ui_bossbar_back"), true);
        var bossFill = Pic("Fill", bossBar, topLeft, new Vector2(1f, -9f), new Vector2(100f, 6f), S("Interface/ui_bossbar_fill")).rectTransform; bossBar.gameObject.SetActive(false);
        var pause = Pic("Pause", hudAt, Vector2.one, new Vector2(0f, -12f), new Vector2(28f, 28f), null); pause.color = Color.clear; pause.raycastTarget = true; // bigger than its picture, for a thumb
        var pauseButton = pause.gameObject.AddComponent<Button>(); pauseButton.transition = Selectable.Transition.None; Pic("Icon", pause.transform, mid, new Vector2(4f, 0f), new Vector2(12f, 12f), S("Interface/ui_icon_pause"));
        var names = new Object[3]; for (int i = 0; i < 3; i++) { var w = Label("Wick " + (i + 1), hudAt, mid, Vector2.zero, new Vector2(46f, 36f), "", 1, W6, TextAnchor.UpperCenter); w.rectTransform.pivot = new Vector2(.5f, 1f); w.enabled = false; names[i] = w; }

        var bolt = Prefab("Bolt", S("Pickups/pickup_bolt"), 27); var door = Prefab("Secret Door", S("Pickups/pickup_door"), 9); var topple = Prefab("Topple", S("Topples/topple_chandelier"), 25); var crack = Prefab("Crack", S("Topples/topple_crack"), 11);
        var wick = Prefab("Wick", S("Wicks/wick_flame_01"), 27); var icon = Prefab("Wick Icon", S("Wicks/wick_long-rope"), 27); var line = Prefab("Line", flat, 24, true);
        Wire(toy.GetComponent<KitchenView>(), ("tuning", tuning), ("viewCamera", cam), ("uiFrame", hud.transform), ("wickNames", names), ("boltPrefab", bolt), ("doorPrefab", door), ("bodyPrefab", topple), ("crackPrefab", crack), ("wickPrefab", wick), ("iconPrefab", icon), ("linePrefab", line), ("glowPrefab", Prefab("Wick Glow", S("Wicks/wick_glow_01"), 26)), ("oilPrefab", Prefab("Oil Drop", S("Effects/effect_wick_oil_01"), 28)), ("arcPrefab", Thin("Arc", "Effects/effect_wick_arc_01", 29, 7f / 16f)), ("beamPrefab", Thin("Beam", "Effects/effect_wick_beam_01", 12, 12f / 16f)), ("steadyBeamPrefab", Thin("Steady Beam", "Effects/effect_lantern_beam_01", 12, 8f / 16f)), ("wickGlow", "Wicks/wick_glow"), ("oil", "Effects/effect_wick_oil"), ("arc", "Effects/effect_wick_arc"), ("beam", "Effects/effect_wick_beam"), ("steadyBeam", "Effects/effect_lantern_beam"), ("plainName", (Color)T5), ("glowingName", (Color)E3), ("effectWords", (Color)W6),
            ("chandelier", S("Topples/topple_chandelier")), ("panRack", S("Topples/topple_panrack")), ("crackedLedge", S("Topples/topple_slab")), ("bookcase", S("Topples/topple_bookcase")), ("clockWeight", S("Topples/topple_clockweight")), ("cable", flat), ("lanePost", S("Wicks/wick_post")), ("wickFlame", "Wicks/wick_flame"),
            ("wickIcons", iconSet));

        var fx = toy.GetComponent<EffectView>(); WireEffects(fx);
        Wire(fx, ("viewCamera", cam), ("wallLight", light), ("flash", Prefab("Flash", S("Effects/effect_flash_f3"), 48, true)), ("counter", coinIcon.rectTransform),
            ("effectPrefab", Prefab("Effect", S("Effects/effect_hook_hit_01"), 45)), ("bitPrefab", Prefab("Bit", S("Effects/effect_bit_l0"), 46)), ("coinPrefab", Prefab("Poured Coin", S("Pickups/pickup_coin"), 47)));
        var set = MakeSounds(); var speaker = new GameObject("Sound", typeof(SoundPlayer), typeof(MusicPlayer), typeof(RunSounds)); speaker.transform.SetParent(toy, false);
        var music = speaker.GetComponent<MusicPlayer>(); var player = speaker.GetComponent<SoundPlayer>(); var sounds = speaker.GetComponent<RunSounds>();
        Wire(music, ("set", set)); Wire(player, ("set", set), ("music", music)); Wire(sounds, ("set", set), ("player", player), ("music", music));
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>(); if (cam.GetComponent<MasterLimiter>() == null) cam.gameObject.AddComponent<MasterLimiter>();

        string B(string n) => "Boss/boss_stockpot_" + n;
        var pots = new GameObject("Stockpot").transform; pots.SetParent(toy, false); SpriteRenderer Part(string n, string art, int order, bool tiled = false) { var p = Box(n, pots, S(art), order, tiled); p.enabled = false; return p; }
        var soup = Part("Soup", B("soup_01"), 14); var lidR = Part("Lid", B("lid"), 16);
        Wire(toy.GetComponent<StockpotView>(), ("tuning", tuning), ("viewCamera", cam), ("pot", Part("Pot", B("idle_01"), 15)), ("lid", lidR), ("ring", Part("Ring", B("ring_01"), 18)), ("soup", soup),
            ("arms", new Object[] { Part("Ladle Arm", B("ladle_idle_01"), 13), Part("Cleaver Arm", B("cleaver_idle_01"), 13) }), ("slam", Part("Slam", B("slam_01"), 26)),
            ("blobPrefab", Part("Soup Blob", B("blob_fall_01"), 28)), ("boilPrefab", Part("Boil Over", B("boil_01"), 26, true)), ("warningPrefab", Part("Boss Warning", "Pickups/pickup_warning", 29)),
            ("idle", B("idle")), ("warn", B("warn")), ("angry", B("angry")), ("hurt", S(B("hurt_01"))), ("soupBoil", B("soup")), ("armIdle", new[] { B("ladle_idle"), B("cleaver_idle") }), ("slams", F(B("slam"))),
            ("ringReady", S(B("ring_01"))), ("ringNotNow", S(B("ring_02"))), ("blobFalling", B("blob_fall")), ("blobRising", S(B("blob_rise_01"))), ("boilOver", B("boil")));
        var mothRoot = new GameObject("Overdue").transform; mothRoot.SetParent(toy, false); SpriteRenderer MPart(string n, string art, int order, bool tiled = false) { var p = Box(n, mothRoot, S(art), order, tiled); p.enabled = false; return p; }
        string O(string n) => "Boss/boss_overdue_" + n; var diveLine = MPart("Dive Line", "Effects/effect_flash_f3", 25, true);
        Wire(toy.GetComponent<OverdueView>(), ("tuning", tuning), ("body", MPart("Body", O("idle_01"), 15)), ("wings", new Object[] { MPart("Left Wing", O("wing-left"), 14), MPart("Right Wing", O("wing-right"), 14) }), ("bookcases", new Object[] { MPart("Left Bookcase", O("bookcase"), 16), MPart("Right Bookcase", O("bookcase"), 16) }),
            ("bolts", new Object[] { MPart("Left Bolt", "Pickups/pickup_bolt", 27), MPart("Right Bolt", "Pickups/pickup_bolt", 27) }), ("ring", MPart("Weak Point", B("ring_01"), 18)), ("diveLine", diveLine),
            ("pagePrefab", MPart("Page", O("page_01"), 28)), ("stormPrefab", MPart("Page Storm", O("storm_01"), 26, true)), ("warningPrefab", MPart("Moth Warning", "Pickups/pickup_warning", 29)), ("idle", O("idle")), ("warn", O("warn")), ("angry", O("angry")), ("hurt", S(O("hurt_01"))), ("dive", O("dive")), ("page", O("page")), ("storm", O("storm")), ("ringReady", S(B("ring_01"))), ("ringNotNow", S(B("ring_02"))));

        var owl = new GameObject("Regulator").transform; owl.SetParent(toy, false); SpriteRenderer RPart(string n, string art, int order, bool tiled = false) { var p = Box(n, owl, S(art), order, tiled); p.enabled = false; return p; }
        string R(string n) => "Boss/boss_regulator_" + n; var rod = RPart("Rod", R("rod"), 12, true); rod.size = new Vector2(4f / 16f, 10f);
        Wire(toy.GetComponent<RegulatorView>(), ("tuning", tuning), ("body", RPart("Body", R("idle_01"), 14)), ("hourHand", RPart("Hour Hand", R("hand-hour"), 16)), ("minuteHand", RPart("Minute Hand", R("hand-minute"), 17)), ("ring", RPart("Chest", B("ring_01"), 18)), ("bob", RPart("Bob", R("bob"), 28)), ("rod", rod),
            ("weightPrefab", RPart("Weight", R("weight"), 28)), ("featherPrefab", RPart("Feather", R("feather"), 28)), ("warningPrefab", RPart("Owl Warning", "Pickups/pickup_warning", 29)), ("idle", R("idle")), ("warn", R("warn")), ("angry", R("angry")), ("hurt", S(R("hurt_01"))), ("ringReady", S(B("ring_01"))), ("ringNotNow", S(B("ring_02"))));

        // Places are pixels from the top of the smallest screen, 320 high. Taller screens show more above.
        Vector2 Down(float top, float tall) => new Vector2(0f, 320f - top - tall);
        var night = Ui("Menu Backdrop", canvas.transform, mid, Vector2.zero, Vector2.zero, typeof(Image)); night.anchorMin = Vector2.zero; night.anchorMax = Vector2.one; night.SetAsFirstSibling();
        night.GetComponent<Image>().color = T1; night.GetComponent<Image>().raycastTarget = false;
        var sky = Pic("Sky", night, lowMid, Vector2.zero, new Vector2(540f, 400f), S("Menu/menu_sky")); sky.type = Image.Type.Tiled; // an odd number of tiles keeps the hill in the middle
        var keep = Pic("Tower", night, lowMid, Vector2.zero, new Vector2(128f, 280f), S("Menu/menu_tower_dark")); // its windows are lit by MenuTower
        var spots = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("Assets/Art/Menu/menu_tower_windows.json"), "\"x\":([0-9.]+),\"y\":([0-9.]+)").Cast<System.Text.RegularExpressions.Match>().Select(m => new Vector2(float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture))).ToArray(); if (spots.Length != 40) throw new Exception("windows " + spots.Length);
        var lights = spots.Select((at, i) => { var w = Pic("Window " + (i + 1), keep.transform, Vector2.zero, new Vector2(at.x - 4.5f, at.y - 7.5f), new Vector2(9f, 15f), S("Menu/menu_window_lit_01")); w.enabled = false; return (Object)w; }).ToArray();
        // He hangs from a beam in the wall of the Spire. The ring of the beam is where the rope begins.
        Pic("Beam", keep.transform, Vector2.zero, new Vector2(-4f, 229f), new Vector2(33f, 13f), S("Menu/menu_beam"));
        var ringAt = Ui("Rope Ring", keep.transform, Vector2.zero, new Vector2(0f, 235f), Vector2.zero, typeof(RectTransform));
        var climber = Ui("Climber", ringAt, Vector2.zero, new Vector2(0f, -40f), Vector2.zero, typeof(RectTransform), typeof(MenuHero)); climber.pivot = mid; var clothes = heroes.looks[0];
        Image Cloth(string n, Sprite sp) { var c = Pic(n, climber, mid, Vector2.zero, sp.rect.size, sp); c.rectTransform.pivot = sp.pivot / sp.rect.size; return c; }
        var strand = Enumerable.Range(0, 17).Select(i => { var r = Pic("Rope " + i, climber, mid, Vector2.zero, new Vector2(1f, 3f), null); r.color = i % 2 == 0 ? (Color)H3 : (Color)Hex(0x1E9BB2); return (Object)r.rectTransform; }).ToArray();
        var hScarf = Cloth("Scarf", clothes.scarves[10]); var hArm = Cloth("Arm", clothes.arms[4]); var hFigure = Cloth("Figure", clothes.actions[(int)HeroAction.Swing].frames[0]); var hLantern = Cloth("Lantern", clothes.lanterns[7]);
        var menuHero = climber.GetComponent<MenuHero>(); Wire(menuHero, ("heroes", heroes), ("figure", hFigure), ("arm", hArm), ("scarf", hScarf), ("lantern", hLantern), ("rope", strand), ("length", 40f));
        var fire = Pic("Blaze", night, lowMid, new Vector2(0f, -80f), new Vector2(480f, 112f), S("Blaze/blaze_bands_burn_01")); fire.type = Image.Type.Tiled; Wire(fire.gameObject.AddComponent<ClipImage>(), ("clip", "Blaze/blaze_bands_burn"));

        var menu = Group("Menu", ui); Pic("Logo", menu.transform, topMid, new Vector2(0f, -4f), new Vector2(124f, 27f), S("Menu/menu_logo"));
        var relit = Label("Relit", menu.transform, topMid, new Vector2(-1f, -34f), new Vector2(150f, 8f), "", 1, W6, TextAnchor.UpperCenter);
        var bestEver = Label("Best", menu.transform, topLeft, new Vector2(5f, -44f), new Vector2(50f, 16f), "", 1, W6, TextAnchor.UpperLeft);
        Pic("Purse Coin", menu.transform, Vector2.one, new Vector2(-5f, -43f), new Vector2(8f, 8f), S("Pickups/pickup_coin")); var savings = Label("Purse", menu.transform, Vector2.one, new Vector2(-15f, -44f), new Vector2(50f, 8f), "", 1, E3, TextAnchor.UpperRight);
        var climb = Push("Climb", menu.transform, lowMid, new Vector2(0f, 40f), new Vector2(104f, 30f), "gold", K0, "CLIMB"); climb.GetComponentInChildren<Text>().fontSize = 16;
        Image Dot(Button on) { var d = Pic("Dot", on.transform, Vector2.one, new Vector2(-2f, -2f), new Vector2(9f, 9f), S("Interface/ui_dot")); d.enabled = false; return d; }
        Button Door(string name, string label, string icon, float x)
        {
            var b = Push(name, menu.transform, lowMid, new Vector2(x, 5f), new Vector2(43f, 32f), "stone", W6, label); b.GetComponentInChildren<Text>().rectTransform.anchoredPosition = new Vector2(0f, -7f);
            Pic("Icon", b.transform, mid, new Vector2(0f, 5f), new Vector2(16f, 14f), S("Interface/ui_menu_" + icon)); return b;
        }
        var goalsButton = Door("Goals", "GOALS", "goals", -66f);
        var lanternsButton = Door("Lanterns", "LANTERNS", "lanterns", -22f); var upgradesButton = Door("Upgrades", "UPGRADES", "upgrades", 22f); var avatarsButton = Door("Avatars", "AVATARS", "avatars", 66f);
        var goalsDot = Dot(goalsButton); var lanternsDot = Dot(lanternsButton); var upgradesDot = Dot(upgradesButton);
        var menuTower = keep.gameObject.AddComponent<MenuTower>(); Wire(menuTower, ("windows", lights), ("burning", F("Menu/menu_window_lit")), ("catching", S("Menu/menu_window_catch")), ("count", relit), ("best", bestEver), ("coins", savings), ("sounds", player));
        var gear = Push("Menu Settings", menu.transform, Vector2.one, new Vector2(-2f, -8f), new Vector2(24f, 24f), "stone", W6, ""); Pic("Icon", gear.transform, mid, new Vector2(0f, 1f), new Vector2(16f, 16f), S("Interface/ui_icon_gear"));
        var help = Push("How To Play", menu.transform, topLeft, new Vector2(2f, -8f), new Vector2(24f, 24f), "stone", W6, "?"); help.GetComponentInChildren<Text>().fontSize = 16; var helpDot = Dot(help); helpDot.rectTransform.anchoredPosition = new Vector2(3f, 3f);
        var crate = AdPush("Night Crate", menu.transform, lowMid, new Vector2(-45f, 74f), new Vector2(88f, 24f)); var headStart = AdPush("Head Start", menu.transform, lowMid, new Vector2(45f, 74f), new Vector2(88f, 24f));

        Transform Panel(string name, CanvasGroup group, float top, float tall, float wide, string title)
        {
            var p = Pic(name, group.transform, lowMid, Down(top, tall), new Vector2(wide, tall), S("Interface/ui_panel"), true); p.raycastTarget = true;
            if (title != "") Label("Title", p.transform, topMid, new Vector2(0f, -12f), new Vector2(130f, 12f), title, 2, W6, TextAnchor.UpperCenter, false); return p.transform;
        }
        var pausing = Group("Pause Screen", ui); var pp = Panel("Panel", pausing, 90f, 130f, 152f, "PAUSED");
        var resume = Push("Resume", pp, topMid, new Vector2(0f, -32f), new Vector2(132f, 32f), "gold", K0, "RESUME"); var pauseSet = Push("Pause Settings", pp, topMid, new Vector2(0f, -68f), new Vector2(132f, 24f), "stone", W6, "SETTINGS"); var endRun = Push("End Run", pp, topMid, new Vector2(0f, -96f), new Vector2(132f, 24f), "stone", W6, "END RUN");

        var setting = Group("Settings Screen", ui); var sp = Panel("Panel", setting, 47f, 226f, 152f, "SETTINGS");
        var level = Push("Tilt Speed", sp, topMid, new Vector2(0f, -30f), new Vector2(132f, 24f), "stone", W6, "");
        Pic("Tilt Bar", sp, topMid, new Vector2(0f, -60f), new Vector2(114f, 8f), S("Interface/ui_pixel_k0")); Pic("Tilt Middle", sp, topMid, new Vector2(0f, -58f), new Vector2(2f, 12f), S("Interface/ui_pixel_k0"));
        var marker = Pic("Tilt Marker", sp, topMid, new Vector2(0f, -61f), new Vector2(8f, 6f), S("Interface/ui_goalbar_fill")).rectTransform;
        var center = Push("Set Center", sp, topMid, new Vector2(-24f, -74f), new Vector2(84f, 24f), "stone", W6, "SET CENTER"); var level0 = Push("Reset Center", sp, topMid, new Vector2(44f, -74f), new Vector2(44f, 24f), "stone", W6, "RESET");
        var switches = Enum.GetNames(typeof(GameSwitch)).Select((n, i) => (Object)Push(n, sp, topMid, new Vector2(0f, -102f - 28f * i), new Vector2(132f, 24f), "stone", W6, "")).ToArray();
        var onOff = switches.Select(s => (Object)Pic("Flame", ((Button)s).transform, new Vector2(0f, .5f), new Vector2(12f, 1f), new Vector2(8f, 12f), S("Interface/ui_flame_01"))).ToArray();
        var done = Push("Done", sp, topMid, new Vector2(0f, -188f), new Vector2(132f, 28f), "stone", W6, "DONE");
        Wire(toy.GetComponent<TiltInput>(), ("tuning", tuning)); Wire(toy.GetComponent<SettingsView>(), ("switches", switches), ("flames", onOff), ("flameLit", S("Interface/ui_flame_01")), ("flameOut", S("Interface/ui_flame_02")), ("tilt", toy.GetComponent<TiltInput>()), ("levelButton", level), ("centerButton", center), ("resetButton", level0), ("marker", marker), ("markerRange", 52f));

        var results = Group("Results Screen", ui); var rs = results.transform;
        var head = Label("Title", rs, lowMid, Down(11f, 12f), new Vector2(170f, 12f), "", 2, E4, TextAnchor.UpperCenter);
        var hung = Pic("Lantern", rs, lowMid, Down(28f, 28f), new Vector2(20f, 28f), S("Pickups/pickup_lantern")); var waits = Label("Lantern Height", rs, lowMid, Down(60f, 8f), new Vector2(170f, 8f), "", 1, W6, TextAnchor.UpperCenter);
        var newsTexts = new Object[3]; var newsIcons = new Object[3];
        for (int i = 0; i < 3; i++) { newsIcons[i] = Pic("News Icon " + i, rs, lowMid, Down(26f + 11f * i, 10f) + new Vector2(-80f, 0f), new Vector2(10f, 10f), S("Interface/ui_news_window")); newsTexts[i] = Label("News " + i, rs, lowMid, Down(28f + 11f * i, 8f) + new Vector2(8f, 0f), new Vector2(160f, 8f), "", 1, E3, TextAnchor.UpperLeft); }
        var stats = Panel("Stats", results, 70f, 82f, 160f, ""); var rows = new[] { ("HEIGHT", W6), ("BEST EVER", W6), ("BEST CHAIN", H3), ("COINS", E3), ("BRAZIERS", E3), ("HURLED", P4) }; var values = new Object[rows.Length];
        for (int i = 0; i < rows.Length; i++) { Label(rows[i].Item1, stats, topLeft, new Vector2(10f, -9f - 12f * i), new Vector2(70f, 8f), rows[i].Item1, 1, T5, TextAnchor.UpperLeft, false); values[i] = Label("Value", stats, Vector2.one, new Vector2(-10f, -9f - 12f * i), new Vector2(50f, 8f), "", 1, rows[i].Item2, TextAnchor.UpperRight, false); }
        var next = Panel("Next Goal", results, 155f, 41f, 160f, ""); var goalHead = Label("Head", next, topLeft, new Vector2(9f, -7f), new Vector2(80f, 8f), "", 1, E3, TextAnchor.UpperLeft, false); var goalCount = Label("Count", next, Vector2.one, new Vector2(-9f, -7f), new Vector2(60f, 8f), "", 1, E3, TextAnchor.UpperRight, false);
        var goalWords = Label("Words", next, topLeft, new Vector2(9f, -17f), new Vector2(142f, 8f), "", 1, W6, TextAnchor.UpperLeft, false);
        var goalBar = Pic("Bar", next, topMid, new Vector2(0f, -27f), new Vector2(144f, 8f), S("Interface/ui_pixel_k0")); var goalFill = Pic("Fill", goalBar.transform, topLeft, new Vector2(1f, -1f), new Vector2(142f, 6f), S("Interface/ui_goalbar_fill")).rectTransform;
        var toShop = Push("Goal Shop", next, Vector2.one, new Vector2(-7f, -8f), new Vector2(52f, 25f), "gold", K0, "TO SHOP");
        var again = Push("Climb Again", rs, lowMid, Down(200f, 32f), new Vector2(132f, 32f), "gold", K0, "CLIMB AGAIN"); var home = Push("Back To Tower", rs, lowMid, Down(236f, 24f), new Vector2(132f, 24f), "stone", W6, "MENU"); var twice = AdPush("Double Coins", rs, lowMid, Down(264f, 24f), new Vector2(132f, 24f));
        Wire(toy.GetComponent<ResultsView>(), ("tuning", tuning), ("sounds", player), ("title", head), ("lanternIcon", hung), ("lanternText", waits), ("values", values), ("newsTexts", newsTexts), ("newsIcons", newsIcons), ("newsSprites", Enum.GetNames(typeof(NewsKind)).Select(n => (Object)S("Interface/ui_news_" + n.ToLowerInvariant())).ToArray()),
            ("goalHead", goalHead), ("goalCount", goalCount), ("goalText", goalWords), ("goalBar", goalBar.gameObject), ("goalFill", goalFill), ("goalWidth", 142f), ("shopButton", toShop));

        var shop = Group("Lanterns Screen", ui); var lp = Panel("Panel", shop, 20f, 252f, 168f, "LANTERNS");
        Text Purse(Transform on) { Pic("Purse Coin", on, Vector2.one, new Vector2(-8f, -12f), new Vector2(8f, 8f), S("Pickups/pickup_coin")); return Label("Purse", on, Vector2.one, new Vector2(-18f, -14f), new Vector2(40f, 8f), "", 1, E3, TextAnchor.UpperRight, false); }
        var purse = Purse(lp); int lanternKinds = Enum.GetNames(typeof(LanternKind)).Length; var buys = new Object[lanternKinds]; var states = new Object[lanternKinds];
        for (int i = 0; i < lanternKinds; i++)
        {
            var kind = (LanternKind)i; float y = -29f - 29f * i;
            Pic(kind + " Icon", lp, topLeft, new Vector2(8f, y - 4f), new Vector2(16f, 16f), S("Interface/ui_lantern_" + kind.ToString().ToLowerInvariant()));
            Label(kind + " Name", lp, topLeft, new Vector2(28f, y - 4f), new Vector2(80f, 8f), LanternWords.Name(kind), 1, W6, TextAnchor.UpperLeft, false);
            Label(kind + " Sparks", lp, topLeft, new Vector2(28f, y - 15f), new Vector2(80f, 8f), LanternWords.Sparks(kind), 1, T5, TextAnchor.UpperLeft, false);
            var b = Push(kind + " Button", lp, Vector2.one, new Vector2(-8f, y), new Vector2(54f, 25f), "gold", K0, ""); buys[i] = b; states[i] = Priced(b);
        }
        Pic("Mastery Back", lp, topMid, new Vector2(0f, -177f), new Vector2(158f, 34f), S("Interface/ui_pixel_k0")); var masterName = Label("Mastery Name", lp, topLeft, new Vector2(10f, -182f), new Vector2(100f, 8f), "", 1, E3, TextAnchor.UpperLeft, false); var masterDetail = Label("Mastery Detail", lp, topLeft, new Vector2(10f, -198f), new Vector2(80f, 8f), "", 1, T5, TextAnchor.UpperLeft, false);
        var masterPips = Enumerable.Range(0, tuning.masteryPrices.Length).Select(i => (Object)Pic("Mastery Pip " + (i + 1), lp, topLeft, new Vector2(85f + 6f * i, -197f), new Vector2(6f, 7f), S("Interface/ui_pip_02"))).ToArray(); var masterButton = Push("Mastery Button", lp, Vector2.one, new Vector2(-8f, -181f), new Vector2(54f, 26f), "gold", K0, ""); var masterState = Priced(masterButton);
        var loan = AdPush("Lantern Loan", shop.transform, lowMid, Down(280f, 24f), new Vector2(132f, 24f)); var shopDone = Push("Lanterns Done", lp, topMid, new Vector2(0f, -214f), new Vector2(132f, 28f), "stone", W6, "DONE");
        Wire(toy.GetComponent<LanternShop>(), ("masteryName", masterName), ("masteryDetail", masterDetail), ("pips", masterPips), ("pipFull", S("Interface/ui_pip_01")), ("pipEmpty", S("Interface/ui_pip_02")), ("masteryButton", masterButton), ("masteryState", masterState), ("tuning", tuning), ("coins", purse), ("buttons", buys), ("states", states), ("looks.gold", F("Interface/ui_button_gold")[0]), ("looks.goldPressed", F("Interface/ui_button_gold")[1]), ("looks.stone", F("Interface/ui_button_stone")[0]), ("looks.onGold", (Color)K0), ("looks.onStone", (Color)W6), ("looks.onPanel", (Color)T5));

        var lab = Group("Upgrades Screen", ui); var gp = Panel("Panel", lab, 16f, 286f, 168f, "UPGRADES");
        var purse2 = Purse(gp); const int Pips = 5; var pips = new List<Object>(); int many = Upgrades.All.Count; var raises = new Object[many]; var costs = new Object[many]; var details = new Object[many];
        foreach (UpgradeKind kind in Upgrades.All)
        {
            int i = (int)kind; float y = -30f - 27f * i;
            Pic(kind + " Icon", gp, topLeft, new Vector2(6f, y - 4f), new Vector2(16f, 16f), S("Interface/ui_upgrade_" + System.Text.RegularExpressions.Regex.Replace(kind.ToString(), "(?<!^)([A-Z])", "-$1").ToLower()));
            Label(kind + " Name", gp, topLeft, new Vector2(25f, y - 5f), new Vector2(100f, 8f), UpgradeWords.Name(kind), 1, W6, TextAnchor.UpperLeft, false);
            details[i] = Label(kind + " Detail", gp, topLeft, new Vector2(25f, y - 15f), new Vector2(100f, 8f), "", 1, T5, TextAnchor.UpperLeft, false);
            for (int p = 0; p < Pips; p++) pips.Add(Pic(kind + " Pip " + (p + 1), gp, topLeft, new Vector2(79f + 6f * p, y - 4f), new Vector2(6f, 7f), S("Interface/ui_pip_02")));
            var b = Push(kind + " Button", gp, Vector2.one, new Vector2(-8f, y), new Vector2(46f, 24f), "gold", K0, ""); raises[i] = b; costs[i] = Priced(b);
        }
        var labDone = Push("Upgrades Done", gp, topMid, new Vector2(0f, -250f), new Vector2(132f, 28f), "stone", W6, "DONE");
        Wire(toy.GetComponent<UpgradeShop>(), ("tuning", tuning), ("coins", purse2), ("buttons", raises), ("states", costs), ("details", details), ("pips", pips.ToArray()), ("pipFull", S("Interface/ui_pip_01")), ("pipEmpty", S("Interface/ui_pip_02")), ("looks.gold", F("Interface/ui_button_gold")[0]), ("looks.goldPressed", F("Interface/ui_button_gold")[1]), ("looks.stone", F("Interface/ui_button_stone")[0]), ("looks.onGold", (Color)K0), ("looks.onStone", (Color)W6), ("looks.onPanel", (Color)T5));

        // His feet stand 13 pixels under his middle, on the sill of the alcove 9 pixels up.
        HeroPortrait Portrait(string name, Transform parent, Vector2 anchor, Vector2 at)
        {
            var r = Ui(name, parent, anchor, at, Vector2.zero, typeof(RectTransform), typeof(HeroPortrait)); r.pivot = mid; var look = heroes.looks[0];
            Image Layer(string n, Sprite sp, Vector2 off) { var i = Pic(n, r, mid, off * 16f, sp.rect.size, sp); i.rectTransform.pivot = sp.pivot / sp.rect.size; return i; }
            var sc = Layer("Scarf", look.scarves[10], HeroView.ScarfKnot); var fi = Layer("Figure", look.locked, Vector2.zero); var la = Layer("Lantern", look.lanterns[7], HeroView.LanternHandle);
            var c = r.GetComponent<HeroPortrait>(); Wire(c, ("figure", fi), ("scarf", sc), ("lantern", la)); return c;
        }
        var tower = Group("Avatars Screen", ui); var ap = Panel("Panel", tower, 14f, 292f, 168f, "AVATARS"); int crowd = Avatars.All.Count;
        var found = Label("Found", ap, topMid, new Vector2(0f, -28f), new Vector2(150f, 8f), "", 1, T5, TextAnchor.UpperCenter, false);
        var alcoves = new Object[crowd]; var portraits = new Object[crowd]; var padlocks = new Object[crowd]; var smallFills = new Object[crowd];
        for (int i = 0; i < crowd; i++)
        {
            var kind = (AvatarKind)i; var nook = Pic(kind + " Alcove", ap, topLeft, new Vector2(5f + 40f * (i % 4), -42f - 54f * (i / 4)), new Vector2(38f, 50f), S("Interface/ui_alcove_01")); nook.raycastTarget = true;
            var press = nook.gameObject.AddComponent<Button>(); press.transition = Selectable.Transition.None; alcoves[i] = press; portraits[i] = Portrait("Portrait", nook.transform, lowMid, new Vector2(0f, 22f));
            padlocks[i] = Pic("Padlock", nook.transform, new Vector2(1f, 0f), new Vector2(-3f, 9f), new Vector2(11f, 13f), S("Interface/ui_padlock"));
            var smallBar = Pic("Small Bar", nook.transform, lowMid, new Vector2(0f, 2f), new Vector2(32f, 5f), S("Interface/ui_pixel_k0")); var smallFill = Pic("Fill", smallBar.transform, topLeft, new Vector2(1f, -1f), new Vector2(30f, 3f), null); smallFill.color = E3; smallFills[i] = smallFill.rectTransform;
        }
        var chosen = Ui("Chosen", ap, topLeft, Vector2.zero, new Vector2(38f, 50f), typeof(RectTransform)); Pic("Frame", chosen, mid, Vector2.zero, new Vector2(42f, 54f), S("Interface/ui_chosen"), true);
        var worn = Ui("Worn", ap, topLeft, Vector2.zero, new Vector2(38f, 50f), typeof(RectTransform)); Pic("Flame", worn, topLeft, new Vector2(4f, -4f), new Vector2(8f, 12f), S("Interface/ui_flame_01"));
        var whoName = Label("Name", ap, topMid, new Vector2(0f, -154f), new Vector2(150f, 12f), "", 2, W6, TextAnchor.UpperCenter, false); var whoLine = Label("Line", ap, topMid, new Vector2(0f, -171f), new Vector2(160f, 8f), "", 1, T5, TextAnchor.UpperCenter, false);
        var whoTask = Label("Task", ap, topMid, new Vector2(0f, -185f), new Vector2(160f, 8f), "", 1, W6, TextAnchor.UpperCenter, false);
        Pic("Bar", ap, topMid, new Vector2(0f, -196f), new Vector2(114f, 8f), S("Interface/ui_pixel_k0")); var whoFill = Pic("Fill", ap, topLeft, new Vector2(28f, -197f), new Vector2(112f, 6f), S("Interface/ui_goalbar_fill")).rectTransform;
        var whoFar = Label("Progress", ap, topMid, new Vector2(0f, -208f), new Vector2(150f, 8f), "", 1, E3, TextAnchor.UpperCenter, false);
        var wear = Push("Wear", ap, topMid, new Vector2(0f, -221f), new Vector2(132f, 28f), "gold", K0, ""); var wearWords = Priced(wear); var avatarsDone = Push("Avatars Done", ap, topMid, new Vector2(0f, -254f), new Vector2(132f, 28f), "stone", W6, "DONE");
        Wire(toy.GetComponent<AvatarScreen>(), ("tuning", tuning), ("heroes", heroes), ("found", found), ("alcoves", alcoves), ("portraits", portraits), ("locks", padlocks), ("smallFills", smallFills), ("smallWidth", 30f), ("lit", S("Interface/ui_alcove_01")), ("dark", S("Interface/ui_alcove_02")), ("frame", chosen), ("wornMark", worn),
            ("nameText", whoName), ("lineText", whoLine), ("taskText", whoTask), ("progressText", whoFar), ("fill", whoFill), ("width", 112f), ("wearButton", wear), ("wearText", wearWords), ("looks.gold", F("Interface/ui_button_gold")[0]), ("looks.goldPressed", F("Interface/ui_button_gold")[1]), ("looks.stone", F("Interface/ui_button_stone")[0]), ("looks.onGold", (Color)K0), ("looks.onStone", (Color)W6), ("looks.onPanel", (Color)T5));

        var fresh = Group("New Avatar Screen", ui); var np = Panel("Panel", fresh, 24f, 270f, 168f, "NEW AVATAR");
        var rays = Pic("Rays", np, topMid, new Vector2(0f, -32f), new Vector2(124f, 124f), S("Interface/ui_rays_01")); var stage = Pic("Alcove", np, topMid, new Vector2(0f, -69f), new Vector2(38f, 50f), S("Interface/ui_alcove_02")); var star = Portrait("Portrait", np, topMid, new Vector2(0f, -97f));
        var sparks = Enumerable.Range(0, 24).Select(i => { var sp = S("Effects/effect_bit_" + new[] { "e3", "e4", "l0" }[i % 3]); return (Object)Pic("Bit", np, topMid, Vector2.zero, sp.rect.size, sp).rectTransform; }).ToArray();
        var newWords = Ui("Words", np, topMid, Vector2.zero, new Vector2(168f, 270f), typeof(RectTransform)); var newName = Label("Name", newWords, topMid, new Vector2(0f, -161f), new Vector2(150f, 12f), "", 2, E3, TextAnchor.UpperCenter, false); var newLine = Label("Line", newWords, topMid, new Vector2(0f, -178f), new Vector2(160f, 8f), "", 1, T5, TextAnchor.UpperCenter, false);
        var newButtons = Ui("Buttons", np, topMid, Vector2.zero, new Vector2(168f, 270f), typeof(RectTransform)); var wearNow = Push("Wear New", newButtons, topMid, new Vector2(0f, -192f), new Vector2(132f, 32f), "gold", K0, "WEAR IT"); var later = Push("Wear Later", newButtons, topMid, new Vector2(0f, -230f), new Vector2(132f, 28f), "stone", W6, "LATER");
        var burst = Pic("Flash", fresh.transform, mid, Vector2.zero, new Vector2(640f, 640f), S("Effects/effect_flash_l0")); burst.type = Image.Type.Tiled; burst.enabled = false;
        Wire(toy.GetComponent<AvatarUnlock>(), ("heroes", heroes), ("sounds", player), ("portrait", star), ("stage", stage), ("lit", S("Interface/ui_alcove_01")), ("dark", S("Interface/ui_alcove_02")), ("rays", rays), ("rayFrames", F("Interface/ui_rays")), ("flash", burst), ("bits", sparks), ("words", newWords.gameObject), ("nameText", newName), ("lineText", newLine), ("buttons", newButtons.gameObject), ("wearButton", wearNow), ("laterButton", later));

        var aims = Group("Goals Screen", ui); var tp = Panel("Panel", aims, 18f, 282f, 172f, "GOALS");
        Label("Today", tp, topLeft, new Vector2(9f, -31f), new Vector2(60f, 8f), "TODAY", 1, E3, TextAnchor.UpperLeft, false); var renewed = Label("New In", tp, Vector2.one, new Vector2(-9f, -31f), new Vector2(80f, 8f), "", 1, T5, TextAnchor.UpperRight, false);
        var taskWords = new Object[DailyTasks.Count]; var taskCounts = new Object[DailyTasks.Count]; var taskFills = new Object[DailyTasks.Count];
        for (int i = 0; i < DailyTasks.Count; i++)
        {
            float y = -42f - 17f * i; taskWords[i] = Label("Task " + (i + 1), tp, topLeft, new Vector2(9f, y), new Vector2(130f, 8f), "", 1, W6, TextAnchor.UpperLeft, false); taskCounts[i] = Label("Task Coins " + (i + 1), tp, Vector2.one, new Vector2(-9f, y), new Vector2(30f, 8f), "", 1, E3, TextAnchor.UpperRight, false);
            var track = Pic("Task Bar " + (i + 1), tp, topMid, new Vector2(0f, y - 7f), new Vector2(154f, 5f), S("Interface/ui_pixel_k0")); var part = Pic("Fill", track.transform, topLeft, new Vector2(1f, -1f), new Vector2(152f, 3f), null); part.color = E3; taskFills[i] = part.rectTransform;
        }
        var floorName = Label("Floor", tp, topMid, new Vector2(0f, -106f), new Vector2(110f, 8f), "", 1, W6, TextAnchor.UpperCenter, false);
        Button Way(string name, bool left) { var b = Push(name, tp, left ? topLeft : Vector2.one, new Vector2(left ? 8f : -8f, -96f), new Vector2(24f, 24f), "stone", W6, ""); Pic("Icon", b.transform, mid, new Vector2(0f, 1f), new Vector2(8f, 11f), S(left ? "Interface/ui_icon_left" : "Interface/ui_icon_right")); return b; }
        var lower = Way("Lower Floor", true); var higher = Way("Higher Floor", false); var panes = new Object[Windows.PerFloor]; var signs = new Object[Windows.PerFloor];
        for (int i = 0; i < Windows.PerFloor; i++)
        {
            var g = Pic("Goal " + (i + 1), tp, topLeft, new Vector2(8f + 32f * (i % 5), -160f + 36f * (i / 5)), new Vector2(28f, 34f), S("Interface/ui_goal_window_02")); g.raycastTarget = true; var press = g.gameObject.AddComponent<PixelButton>(); press.transition = Selectable.Transition.None; panes[i] = press;
            signs[i] = Pic("Sign", g.transform, mid, new Vector2(0f, 0f), new Vector2(12f, 12f), S("Interface/ui_sign_height"));
        }
        var picked = Ui("Chosen Goal", tp, topLeft, Vector2.zero, new Vector2(28f, 34f), typeof(RectTransform)); Pic("Frame", picked, mid, Vector2.zero, new Vector2(32f, 38f), S("Interface/ui_chosen"), true);
        var aimWords = Label("Goal Words", tp, topMid, new Vector2(0f, -201f), new Vector2(160f, 8f), "", 1, W6, TextAnchor.UpperCenter, false);
        var aimBar = Pic("Goal Bar", tp, topMid, new Vector2(0f, -211f), new Vector2(154f, 8f), S("Interface/ui_pixel_k0")); var aimFill = Pic("Fill", aimBar.transform, topLeft, new Vector2(1f, -1f), new Vector2(152f, 6f), S("Interface/ui_goalbar_fill")).rectTransform;
        var aimCount = Label("Goal Count", tp, topLeft, new Vector2(9f, -223f), new Vector2(80f, 8f), "", 1, T5, TextAnchor.UpperLeft, false); var aimCoins = Label("Goal Coins", tp, Vector2.one, new Vector2(-9f, -223f), new Vector2(60f, 8f), "", 1, E3, TextAnchor.UpperRight, false);
        var aimsDone = Push("Goals Done", tp, topMid, new Vector2(0f, -240f), new Vector2(132f, 28f), "stone", W6, "DONE");
        string[] signOf = { "height", "chain", "coin", "coin", "hurl", "hurl", "crush", "fire", "singed", "wick", "fusion", "catch", "unhurt", "boss", "boss", "height", "coin", "hurl", "spark", "crush", "fire", "singed", "catch", "door", "lantern", "boss", "task" }; if (signOf.Length != Feats.All.Count) throw new Exception("signs");
        Wire(toy.GetComponent<GoalScreen>(), ("tuning", tuning), ("restText", renewed), ("taskWords", taskWords), ("taskCounts", taskCounts), ("taskFills", taskFills), ("taskWidth", 152f), ("floorText", floorName), ("lowerButton", lower), ("higherButton", higher), ("windows", panes), ("signs", signs), ("feats", signOf.Select(n => (Object)S("Interface/ui_sign_" + n)).ToArray()),
            ("lit", S("Interface/ui_goal_window_01")), ("dark", S("Interface/ui_goal_window_02")), ("signLit", (Color)Hex(0x7A3D14)), ("signDark", (Color)T5), ("frame", picked), ("goalText", aimWords), ("countText", aimCount), ("coinText", aimCoins), ("fill", aimFill), ("width", 152f));

        // How to play: small pictures made of the game's own sprites, that turn like a flip book.
        var guide = Group("How To Screen", ui); var hp = Panel("Panel", guide, 16f, 288f, 168f, "HOW TO PLAY"); int pageCount = Enum.GetNames(typeof(HowToPage)).Length;
        var stageAt = Ui("Stage", hp, topMid, new Vector2(0f, -28f), new Vector2(152f, 106f), typeof(Image), typeof(RectMask2D)); stageAt.GetComponent<Image>().color = K0; stageAt.GetComponent<Image>().raycastTarget = false;
        // Only the two plain rows of the first floor's wall: the texture holds every floor and every light.
        for (int i = 0; i < 24; i++) { var row = Ui("Bricks " + (i + 1), stageAt, Vector2.zero, new Vector2(i % 4 * 40f, i / 4 * 20f), new Vector2(40f, 20f), typeof(RawImage)).GetComponent<RawImage>(); row.texture = S("Tower/tower_all_wall").texture; row.uvRect = new Rect(0f, 1f / 9f, 1f, 1f / 9f); row.raycastTarget = false; }
        Image Prop(Transform on, float x, float y, string sprite) { var sp = S(sprite); return Pic(sp.name, on, Vector2.zero, new Vector2(x - Mathf.Floor(sp.rect.width / 2f), y - Mathf.Floor(sp.rect.height / 2f)), sp.rect.size, sp); }
        void Say(Transform on, float x, float y, string words, Color ink) => Label("Words", on, Vector2.zero, new Vector2(x - 40f, y), new Vector2(80f, 8f), words, 1, ink, TextAnchor.MiddleCenter);
        void Climber2(Transform on, float x, float y, HeroAction act, Vector2? hook = null)
        {
            var look = heroes.looks[0]; var at = new Vector2(x, y); var body = Ui("Climber", on, Vector2.zero, at, Vector2.zero, typeof(RectTransform)); var up = hook is { } h ? (h - at).normalized : Vector2.up;
            Image Layer(string n, Sprite sp, Vector2 off) { var i = Pic(n, body, mid, off, sp.rect.size, sp); i.rectTransform.pivot = sp.pivot / sp.rect.size; return i; }
            Layer("Scarf", look.scarves[10], HeroView.ScarfKnot * 16f); var arm = new Vector2(up.x < 0f ? -4f : 4f, -2f); if (hook != null) Layer("Arm", look.arms[HeroView.ArmFrame(up)], arm);
            Layer("Figure", look.actions[(int)act].frames[0], Vector2.zero); Layer("Lantern", look.lanterns[7], HeroView.LanternHandle * 16f);
            if (hook is not { } end) return; var hand = at + arm + up * 11f; int steps = Mathf.Max(1, Mathf.RoundToInt((end - hand).magnitude / 2f));
            for (int i = 0; i <= steps; i++) { var spot = Vector2.Lerp(hand, end, (float)i / steps); var bit = Pic("Rope", on, Vector2.zero, new Vector2(Mathf.Round(spot.x), Mathf.Round(spot.y) - 1f), new Vector2(1f, 3f), null); bit.color = i % 2 == 0 ? (Color)H3 : (Color)Hex(0x1E9BB2); }
        }
        void Flames3(Transform on, int lit) { for (int i = 0; i < 3; i++) Prop(on, 10f + 11f * i, 96f, i < lit ? "Interface/ui_flame_01" : "Interface/ui_flame_02"); }
        GameObject Book(HowToPage page, float seconds, params Action<Transform>[] drawn)
        {
            var book = Ui(page + " Page", stageAt, Vector2.zero, Vector2.zero, new Vector2(152f, 106f), typeof(RectTransform)).gameObject;
            var sheets = drawn.Select((draw, i) => { var one = Ui("Picture " + (i + 1), book.transform, Vector2.zero, Vector2.zero, new Vector2(152f, 106f), typeof(RectTransform)); draw(one); return (Object)one.gameObject; }).ToArray();
            Wire(book.AddComponent<FlipBook>(), ("pictures", sheets), ("seconds", seconds)); book.SetActive(false); return book;
        }
        void Thumb(Transform on, bool down) => Prop(on, 126f, 26f, down ? "Interface/ui_hook_button_02" : "Interface/ui_hook_button_01");
        void Lean(Transform on, int way) { Prop(on, 76f, 20f, "Interface/ui_phone_0" + (way + 2)); if (way != 0) Prop(on, 76f + way * 24f, 20f, way < 0 ? "Interface/ui_icon_left" : "Interface/ui_icon_right"); Climber2(on, 76f + way * 40f, 66f, HeroAction.Rise); }
        void Spikes(Transform on) { Prop(on, 128f, 28f, "Enemies/enemy_thornball_idle_01"); Say(on, 128f, 6f, "KEEP OFF", Hex(0xFF7A8A)); }
        var ringSpot = new Vector2(60f, 62f); var books = new Object[]
        {
            Book(HowToPage.Tilt, .6f, on => Lean(on, 0), on => Lean(on, -1), on => Lean(on, 0), on => Lean(on, 1)),
            Book(HowToPage.Hook, .55f,
                on => { Prop(on, ringSpot.x, ringSpot.y, "Pickups/pickup_ring"); Prop(on, ringSpot.x, ringSpot.y, "Interface/ui_target_frame"); Climber2(on, 40f, 20f, HeroAction.Fall); Thumb(on, false); },
                on => { Prop(on, ringSpot.x, ringSpot.y, "Pickups/pickup_ring"); Climber2(on, 40f, 20f, HeroAction.Throw, ringSpot); Thumb(on, true); },
                on => { Prop(on, ringSpot.x, ringSpot.y, "Pickups/pickup_ring"); Climber2(on, 50f, 40f, HeroAction.Zip, ringSpot); Thumb(on, true); },
                on => { Prop(on, ringSpot.x, ringSpot.y, "Pickups/pickup_ring"); Climber2(on, 66f, 86f, HeroAction.Rise); Thumb(on, false); }),
            Book(HowToPage.Fight, .6f,
                on => { Spikes(on); Climber2(on, 34f, 22f, HeroAction.Rise); Prop(on, 34f, 52f, "Pickups/pickup_spark"); Prop(on, 34f, 68f, "Pickups/pickup_spark"); Prop(on, 34f, 88f, "Enemies/enemy_soot_idle_01"); Prop(on, 76f, 60f, "Enemies/enemy_imp_idle_01"); Prop(on, 112f, 84f, "Enemies/enemy_soot_idle_02"); },
                on => { Spikes(on); Climber2(on, 34f, 22f, HeroAction.Rise); Prop(on, 34f, 88f, "Effects/effect_enemy_burst_02"); Prop(on, 76f, 60f, "Enemies/enemy_imp_idle_02"); Prop(on, 76f, 60f, "Interface/ui_target_frame"); Prop(on, 112f, 84f, "Enemies/enemy_soot_idle_03"); },
                on => { Spikes(on); Climber2(on, 44f, 32f, HeroAction.Throw, new Vector2(76f, 60f)); Prop(on, 76f, 60f, "Enemies/enemy_imp_warn_01"); Prop(on, 112f, 84f, "Enemies/enemy_soot_idle_04"); },
                on => { Spikes(on); Climber2(on, 66f, 60f, HeroAction.Rise); Prop(on, 98f, 74f, "Enemies/enemy_imp_hurled_01"); Prop(on, 116f, 88f, "Effects/effect_enemy_burst_03"); }),
            Book(HowToPage.Flames, .8f,
                on => { Flames3(on, 3); Climber2(on, 44f, 34f, HeroAction.Fall); Prop(on, 70f, 44f, "Enemies/enemy_imp_warn_01"); Prop(on, 118f, 56f, "Pickups/pickup_candle_01"); },
                on => { Flames3(on, 2); Climber2(on, 40f, 34f, HeroAction.Hurt); Prop(on, 70f, 44f, "Enemies/enemy_imp_idle_01"); Prop(on, 118f, 56f, "Pickups/pickup_candle_02"); Say(on, 40f, 56f, "-1", Hex(0xFF7A8A)); },
                on => { Flames3(on, 2); Climber2(on, 92f, 48f, HeroAction.Rise); Prop(on, 118f, 56f, "Pickups/pickup_candle_03"); },
                on => { Flames3(on, 3); Climber2(on, 114f, 56f, HeroAction.Rise); Say(on, 114f, 80f, "+1 FLAME", E3); }),
            Book(HowToPage.Goal, .8f,
                on => { Prop(on, 76f, -26f, "Blaze/blaze_bands_burn_01"); Prop(on, 112f, 48f, "Tower/tower_kitchens_ledge_01"); Climber2(on, 50f, 52f, HeroAction.Rise); Say(on, 50f, 74f, "POT 24", E3); },
                on => { Prop(on, 76f, -22f, "Blaze/blaze_bands_burn_02"); Prop(on, 112f, 48f, "Tower/tower_kitchens_ledge_01"); Climber2(on, 112f, 68f, HeroAction.Land); Prop(on, 100f, 95f, "Pickups/pickup_coin"); Say(on, 120f, 91f, "+24", E3); },
                on => { Prop(on, 76f, -26f, "Blaze/blaze_bands_burn_03"); Prop(on, 40f, 78f, "Wicks/wick_flame_01"); Prop(on, 40f, 98f, "Wicks/wick_twin-flame"); Climber2(on, 76f, 60f, HeroAction.Rise); },
                on => { Prop(on, 76f, -30f, "Blaze/blaze_bands_burn_04"); Prop(on, 40f, 98f, "Wicks/wick_twin-flame"); Climber2(on, 42f, 72f, HeroAction.Rise); Say(on, 100f, 76f, "NEW POWER", E3); })
        };
        var topic = Label("Topic", hp, topMid, new Vector2(0f, -140f), new Vector2(150f, 12f), "", 2, E3, TextAnchor.UpperCenter, false); var guideLines = new Object[HowToWords.Rows]; var guideIcons = new Object[HowToWords.Rows];
        for (int i = 0; i < HowToWords.Rows; i++) { var slot = Ui("Line " + (i + 1), hp, topLeft, new Vector2(8f, -156f - 16f * i), new Vector2(16f, 16f), typeof(RectTransform)); guideIcons[i] = Pic("Icon", slot, mid, Vector2.zero, new Vector2(16f, 16f), S("Pickups/pickup_ring")); guideLines[i] = Label("Text", hp, topLeft, new Vector2(30f, -160f - 16f * i), new Vector2(130f, 8f), "", 1, W6, TextAnchor.UpperLeft, false); }
        string[] guideSprites = { "Interface/ui_icon_phone", "Interface/ui_sign_task", "Interface/ui_icon_gear", null, "Pickups/pickup_ring", "Wicks/wick_long-rope", "Wicks/wick_double-knot", null, "Pickups/pickup_spark", "Interface/ui_upgrade_heavy-throw", "Enemies/enemy_guard_shield", "Interface/ui_sign_boss", "Interface/ui_flame_02", "Pickups/pickup_candle_01", "Interface/ui_sign_boss", "Hero/hero_lantern_out_02", "Interface/ui_sign_height", "Pickups/pickup_coin", "Wicks/wick_flame_01", "Interface/ui_menu_upgrades" };
        if (guideSprites.Length != pageCount * HowToWords.Rows || books.Length != pageCount) throw new Exception("help pages");
        Button Leaf(string name, bool left) { var b = Push(name, hp, left ? topLeft : Vector2.one, new Vector2(left ? 8f : -8f, -224f), new Vector2(32f, 24f), "stone", W6, ""); Pic("Icon", b.transform, mid, new Vector2(0f, 1f), new Vector2(8f, 11f), S(left ? "Interface/ui_icon_left" : "Interface/ui_icon_right")); return b; }
        var leafBack = Leaf("Help Back", true); var leafNext = Leaf("Help Next", false); var leafPips = Enumerable.Range(0, pageCount).Select(i => (Object)Pic("Help Pip " + (i + 1), hp, topMid, new Vector2(-16f + 8f * i, -233f), new Vector2(6f, 7f), S("Interface/ui_pip_02"))).ToArray();
        var helpDone = Push("Help Done", hp, topMid, new Vector2(0f, -252f), new Vector2(132f, 28f), "stone", W6, "DONE");
        var howTo = toy.GetComponent<HowToScreen>(); if (howTo == null) howTo = toy.gameObject.AddComponent<HowToScreen>();
        Wire(howTo, ("tuning", tuning), ("pages", books), ("title", topic), ("lines", guideLines), ("icons", guideIcons), ("iconSprites", guideSprites.Select(n => n == null ? null : (Object)S(n)).ToArray()), ("backButton", leafBack), ("nextButton", leafNext), ("pips", leafPips), ("pipOn", S("Interface/ui_pip_01")), ("pipOff", S("Interface/ui_pip_02")));

        var wind = Group("Second Wind Screen", ui); var windAt = Panel("Panel", wind, 90f, 118f, 160f, "SECOND WIND");
        Label("Offer", windAt, topMid, new Vector2(0f, -32f), new Vector2(150f, 8f), "BLAZE DROPS BACK", 1, T5, TextAnchor.UpperCenter, false);
        var goOn = AdPush("Go On", windAt, topMid, new Vector2(0f, -46f), new Vector2(140f, 32f)); var noWind = Push("No Second Wind", windAt, topMid, new Vector2(0f, -84f), new Vector2(140f, 24f), "stone", W6, "END RUN");

        var first = Group("Head Start Screen", ui); var fp = Panel("Panel", first, 60f, 192f, 168f, "HEAD START");
        Label("Offer", fp, topMid, new Vector2(0f, -30f), new Vector2(150f, 8f), "PICK 1 WICK", 1, T5, TextAnchor.UpperCenter, false);
        var wickButtons = new Object[3]; var wickPics = new Object[3]; var wickWords = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            float y = -44f - 37f * i;
            wickPics[i] = Pic("Wick Icon " + i, fp, topLeft, new Vector2(10f, y - 4f), new Vector2(16f, 16f), S("Wicks/wick_long-rope")); wickButtons[i] = AdPush("Wick " + i, fp, Vector2.one, new Vector2(-10f, y), new Vector2(126f, 24f));
            wickWords[i] = Label("Wick Effect " + i, fp, Vector2.one, new Vector2(-10f, y - 26f), new Vector2(126f, 8f), "", 1, T5, TextAnchor.UpperCenter, false);
        }
        var noStart = Push("No Head Start", fp, topMid, new Vector2(0f, -158f), new Vector2(148f, 24f), "stone", W6, "BACK");

        var oldCover = canvas.transform.Find("Cover"); if (oldCover != null) Object.DestroyImmediate(oldCover.gameObject);
        var cover = Ui("Cover", canvas.transform, mid, Vector2.zero, Vector2.zero, typeof(Image)); cover.anchorMin = Vector2.zero; cover.anchorMax = Vector2.one; cover.SetAsLastSibling(); cover.GetComponent<Image>().color = K0; cover.GetComponent<Image>().raycastTarget = false; cover.gameObject.SetActive(false);
        Wire(toy.GetComponent<ScreenChange>(), ("cover", cover));
        var oldAd = canvas.transform.Find("Test Ad"); if (oldAd != null) Object.DestroyImmediate(oldAd.gameObject);
        var adScreen = Ui("Test Ad", canvas.transform, mid, Vector2.zero, Vector2.zero, typeof(Image)); adScreen.anchorMin = Vector2.zero; adScreen.anchorMax = Vector2.one; adScreen.SetAsLastSibling(); adScreen.GetComponent<Image>().color = K0;
        Label("Title", adScreen, mid, new Vector2(0f, 60f), new Vector2(150f, 12f), "TEST AD", 2, P4, TextAnchor.MiddleCenter); Label("Words", adScreen, mid, new Vector2(0f, 40f), new Vector2(150f, 8f), "REAL AD GOES HERE", 1, W6, TextAnchor.MiddleCenter);
        var adTime = Label("Time", adScreen, mid, Vector2.zero, new Vector2(150f, 12f), "", 2, W6, TextAnchor.MiddleCenter);
        var adEarly = Push("Close Ad Early", adScreen, mid, new Vector2(0f, -50f), new Vector2(132f, 24f), "stone", W6, "CLOSE: NO REWARD"); var adAfter = Push("Close Ad", adScreen, mid, new Vector2(0f, -90f), new Vector2(132f, 32f), "gold", K0, "TAKE REWARD");
        var testAd = toy.GetComponent<TestAd>(); if (testAd == null) testAd = toy.gameObject.AddComponent<TestAd>(); Wire(testAd, ("screen", adScreen.gameObject), ("time", adTime), ("closeEarly", adEarly), ("closeAfter", adAfter));
        var offers = toy.GetComponent<RewardOffers>(); if (offers == null) offers = toy.gameObject.AddComponent<RewardOffers>();
        Wire(offers, ("tuning", tuning), ("testAd", testAd), ("secondWind", goOn), ("doubleCoins", twice), ("lanternLoan", loan), ("nightCrate", crate), ("headStart", headStart), ("wickButtons", wickButtons), ("wickIcons", wickPics), ("wickEffects", wickWords),
            ("icons", Enum.GetNames(typeof(Wick)).Select(w => (Object)WickIcon(System.Text.RegularExpressions.Regex.Replace(w, "(?<!^)([A-Z])", "-$1").ToLower())).ToArray()));

        Wire(toy.GetComponent<ToyHud>(), ("flames", flames), ("belowFlames", new Object[] { coinIcon.rectTransform, coins.rectTransform, pot.rectTransform }), ("flameLit", S("Interface/ui_flame_01")), ("flameLost", S("Interface/ui_flame_02")), ("coinText", coins), ("heightText", height), ("chainText", chain), ("heatText", heat), ("potText", pot), ("noteText", note), ("noteDetail", noteDetail), ("noteIcon", noteIcon), ("wickIcons", iconSet), ("lanternIcons", Enum.GetNames(typeof(LanternKind)).Select(n => (Object)S("Interface/ui_lantern_" + n.ToLowerInvariant())).ToArray()), ("fusionIcon", S("Interface/ui_sign_fusion")), ("tuning", tuning),
            ("bossBar", bossBar.gameObject), ("bossFill", bossFill), ("bossName", bossName), ("bossWidth", 100f), ("middle", middle.gameObject));
        foreach (var g in new[] { hud, pausing, setting, results, shop, lab, wind, first, tower, fresh, aims, guide }) { g.alpha = 0f; g.interactable = g.blocksRaycasts = false; }
        Wire(toy.GetComponent<ToyGame>(), ("tuning", tuning), ("view", view), ("kitchen", toy.GetComponent<KitchenView>()), ("stockpot", toy.GetComponent<StockpotView>()), ("overdue", toy.GetComponent<OverdueView>()), ("regulator", toy.GetComponent<RegulatorView>()), ("hud", toy.GetComponent<ToyHud>()), ("results", toy.GetComponent<ResultsView>()), ("effects", fx), ("sounds", sounds), ("tilt", toy.GetComponent<TiltInput>()), ("hookButton", hookButton),
            ("screens", new Object[] { menu, hud, pausing, setting, results, shop, lab, wind, first, tower, fresh, aims, guide }), ("howToScreen", howTo), ("howToButton", help), ("howToDoneButton", helpDone), ("howToDot", helpDot), ("goalScreen", toy.GetComponent<GoalScreen>()), ("menuTower", menuTower), ("menuHero", menuHero), ("goalsButton", goalsButton), ("goalsDoneButton", aimsDone), ("goalsDot", goalsDot), ("lanternsDot", lanternsDot), ("upgradesDot", upgradesDot), ("offers", offers), ("noSecondWindButton", noWind), ("noHeadStartButton", noStart), ("menuBackdrop", night.gameObject), ("change", toy.GetComponent<ScreenChange>()), ("climbButton", climb), ("menuSettingsButton", gear), ("lanternShop", toy.GetComponent<LanternShop>()), ("upgradeShop", toy.GetComponent<UpgradeShop>()), ("avatarScreen", toy.GetComponent<AvatarScreen>()), ("avatarUnlock", toy.GetComponent<AvatarUnlock>()), ("avatarsButton", avatarsButton), ("avatarsDoneButton", avatarsDone), ("upgradesButton", upgradesButton), ("upgradesDoneButton", labDone), ("lanternsButton", lanternsButton), ("lanternsDoneButton", shopDone), ("pauseButton", pauseButton), ("resumeButton", resume), ("pauseSettingsButton", pauseSet), ("endRunButton", endRun),
            ("settingsDoneButton", done), ("climbAgainButton", again), ("resultsMenuButton", home));
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "saved, " + toy.childCount + " parts";
    }
}
