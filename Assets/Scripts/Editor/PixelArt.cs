using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Procedural placeholder pixel art for Night Shift. Every sprite is an original design drawn from
// primitives, so the project has no third-party art. Swap the PNGs in Assets/Art/Sprites any time.
public static class PixelArt
{
    public const int PPU = 32;
    public const string Folder = "Assets/Art/Sprites";

    // Cold warehouse palette, warm orange reserved for blades, coins and hits.
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    static readonly Color32 Ink = new Color32(20, 18, 32, 255);
    static readonly Color32 NavyDark = new Color32(34, 40, 74, 255);
    static readonly Color32 Navy = new Color32(52, 64, 112, 255);
    static readonly Color32 NavyLight = new Color32(84, 104, 164, 255);
    static readonly Color32 Skin = new Color32(232, 190, 160, 255);
    static readonly Color32 Orange = new Color32(255, 140, 40, 255);
    static readonly Color32 OrangeLight = new Color32(255, 196, 92, 255);
    static readonly Color32 OrangeDark = new Color32(200, 88, 30, 255);
    static readonly Color32 GreyDark = new Color32(58, 62, 76, 255);
    static readonly Color32 Grey = new Color32(100, 106, 122, 255);
    static readonly Color32 GreyLight = new Color32(150, 158, 176, 255);
    static readonly Color32 Denim = new Color32(48, 56, 82, 255);
    static readonly Color32 Steel = new Color32(120, 140, 160, 255);
    static readonly Color32 SteelLight = new Color32(178, 196, 212, 255);
    static readonly Color32 Cyan = new Color32(80, 230, 255, 255);
    static readonly Color32 CyanLight = new Color32(220, 255, 255, 255);
    static readonly Color32 Red = new Color32(232, 60, 70, 255);
    static readonly Color32 Maroon = new Color32(96, 38, 56, 255);
    static readonly Color32 MaroonLight = new Color32(140, 58, 76, 255);
    static readonly Color32 MaroonDark = new Color32(62, 24, 38, 255);
    static readonly Color32 Gold = new Color32(255, 208, 64, 255);
    static readonly Color32 GoldLight = new Color32(255, 240, 160, 255);
    static readonly Color32 GoldDark = new Color32(196, 140, 30, 255);
    static readonly Color32 Floor = new Color32(44, 50, 64, 255);
    static readonly Color32 FloorLight = new Color32(54, 61, 77, 255);
    static readonly Color32 FloorSeam = new Color32(36, 41, 54, 255);
    static readonly Color32 Wall = new Color32(28, 32, 44, 255);
    static readonly Color32 WallLight = new Color32(62, 70, 92, 255);
    static readonly Color32 WallMortar = new Color32(20, 22, 32, 255);
    static readonly Color32 Wood = new Color32(122, 86, 56, 255);
    static readonly Color32 WoodLight = new Color32(162, 120, 78, 255);
    static readonly Color32 WoodDark = new Color32(84, 58, 40, 255);
    static readonly Color32 BarrelRed = new Color32(168, 50, 44, 255);
    static readonly Color32 BarrelLight = new Color32(214, 86, 62, 255);
    static readonly Color32 Hazard = new Color32(240, 200, 60, 255);
    static readonly Color32 White = new Color32(255, 255, 255, 255);

    class Canvas
    {
        public readonly int W, H;
        public readonly Color32[] Px;

        public Canvas(int w, int h)
        {
            W = w; H = h;
            Px = new Color32[w * h];
            for (int i = 0; i < Px.Length; i++) Px[i] = Clear;
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c;
        }

        public Color32 Get(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? Px[y * W + x] : Clear;

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Set(i, j, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float dx = (i + 0.5f - cx) / rx, dy = (j + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(i, j, c);
                }
        }

        // Rows are listed top to bottom like a picture; '.' is transparent.
        public void Map(string[] rows, Dictionary<char, Color32> palette, int ox = 0, int oy = 0)
        {
            for (int r = 0; r < rows.Length; r++)
            {
                int y = oy + rows.Length - 1 - r;
                for (int x = 0; x < rows[r].Length; x++)
                    if (palette.TryGetValue(rows[r][x], out Color32 c)) Set(ox + x, y, c);
            }
        }

        public void Outline(Color32 c)
        {
            var copy = (Color32[])Px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (copy[y * W + x].a != 0) continue;
                    bool edge = false;
                    for (int k = 0; k < 4 && !edge; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx >= 0 && ny >= 0 && nx < W && ny < H && copy[ny * W + nx].a > 200) edge = true;
                    }
                    if (edge) Px[y * W + x] = c;
                }
        }
    }

    public static Dictionary<string, Sprite> GenerateAll()
    {
        Directory.CreateDirectory(Folder);
        var sprites = new Dictionary<string, Sprite>
        {
            ["label_storage"] = Save("label_storage", GroundLabel("STORAGE", 80, new Color32(210, 190, 92, 180))),
            ["label_loading"] = Save("label_loading", GroundLabel("LOADING BAY", 112, new Color32(232, 160, 76, 180))),
            ["label_security"] = Save("label_security", GroundLabel("SECURITY", 88, new Color32(196, 92, 92, 180))),
            ["label_server"] = Save("label_server", GroundLabel("SERVER ROOM", 104, new Color32(92, 200, 220, 180))),
            ["kestrel"] = Save("kestrel", Kestrel()),
            ["rusher"] = Save("rusher", Rusher()),
            ["guardbot"] = Save("guardbot", GuardBot()),
            ["brute"] = Save("brute", Brute()),
            ["blade"] = Save("blade", Blade()),
            ["bolt"] = Save("bolt", Bolt()),
            ["coin"] = Save("coin", Coin()),
            ["medkit"] = Save("medkit", Medkit()),
            ["crate"] = Save("crate", Crate()),
            ["barrel"] = Save("barrel", Barrel()),
            ["shadow"] = Save("shadow", Shadow(24, 8)),
            ["shadow_big"] = Save("shadow_big", Shadow(40, 12)),
            ["floor"] = Save("floor", FloorTile(), tiled: true),
            ["wall"] = Save("wall", WallTile(), tiled: true),
            ["pillar"] = Save("pillar", StructuralPillar()),
            ["storage_shelf"] = Save("storage_shelf", StorageShelf()),
            ["server_rack"] = Save("server_rack", ServerRack()),
            ["loading_platform"] = Save("loading_platform", LoadingPlatform()),
            ["security_barrier"] = Save("security_barrier", SecurityBarrier()),
            ["floor_hazard"] = Save("floor_hazard", FloorHazard(), tiled: true),
            ["pallet"] = Save("pallet", WoodenPallet()),
            ["storage_floor"] = Save("storage_floor", ZoneFloor(0), tiled: true),
            ["server_floor"] = Save("server_floor", ZoneFloor(1), tiled: true),
            ["dock_floor"] = Save("dock_floor", ZoneFloor(2), tiled: true),
            ["security_floor"] = Save("security_floor", ZoneFloor(3), tiled: true),
            ["vent"] = Save("vent", Vent()),
            ["workbench"] = Save("workbench", Workbench()),
            ["tool_cabinet"] = Save("tool_cabinet", ToolCabinet()),
            ["paperwork"] = Save("paperwork", Paperwork()),
            ["cable_run"] = Save("cable_run", CableRun()),
            ["tire_marks"] = Save("tire_marks", TireMarks()),
            ["parking_outline"] = Save("parking_outline", ParkingOutline()),
            ["floor_arrow"] = Save("floor_arrow", FloorArrow()),
            ["spill"] = Save("spill", Spill()),
            ["floor_label"] = Save("floor_label", FloorLabel()),
            ["console"] = Save("console", ConsoleUnit()),
            ["contact_shadow"] = Save("contact_shadow", Solid(4, 4, new Color32(0, 0, 0, 65))),
            ["service_pad"] = Save("service_pad", ServicePad()),
            ["pixel"] = Save("pixel", Solid(2, 2, White)),
            ["marker"] = Save("marker", Ring(16)),
            ["aim"] = Save("aim", AimChevron()),
            ["ui_panel"] = Save("ui_panel", Frame(12, new Color32(16, 18, 28, 235), new Color32(84, 104, 164, 255)), border: 4),
            ["ui_button"] = Save("ui_button", Frame(12, new Color32(40, 48, 80, 255), new Color32(120, 140, 200, 255)), border: 4),
            ["ui_fill"] = Save("ui_fill", Solid(4, 4, White), border: 1),
            ["ui_knob"] = Save("ui_knob", Knob()),
            ["ui_check"] = Save("ui_check", Check()),
            ["ui_vignette"] = Save("ui_vignette", Vignette(64, 36), smooth: true),

            // Console-style UI kit.
            ["ui_frame"] = Save("ui_frame", PanelFrame(), border: 5),
            ["ui_header"] = Save("ui_header", HeaderBar(), border: 4),
            ["ui_hazard"] = Save("ui_hazard", HazardTile(), tiled: true),
            ["btn_primary"] = Save("btn_primary", ButtonSprite(Orange, OrangeLight, OrangeDark, false), border: 5),
            ["btn_primary_hover"] = Save("btn_primary_hover", ButtonSprite(OrangeLight, new Color32(255, 230, 160, 255), Orange, false), border: 5),
            ["btn_primary_pressed"] = Save("btn_primary_pressed", ButtonSprite(OrangeDark, Orange, OrangeDark, true), border: 5),
            ["btn_secondary"] = Save("btn_secondary", ButtonSprite(Navy, NavyLight, NavyDark, false), border: 5),
            ["btn_secondary_hover"] = Save("btn_secondary_hover", ButtonSprite(NavyLight, new Color32(130, 150, 210, 255), Navy, false), border: 5),
            ["btn_secondary_pressed"] = Save("btn_secondary_pressed", ButtonSprite(NavyDark, Navy, NavyDark, true), border: 5),
            ["btn_disabled"] = Save("btn_disabled", ButtonSprite(GreyDark, Grey, new Color32(40, 42, 54, 255), false), border: 5),
            ["ui_bar_bg"] = Save("ui_bar_bg", BarBack(), border: 3),
            ["ui_socket"] = Save("ui_socket", Socket(), border: 4),
            ["ui_keycap"] = Save("ui_keycap", Keycap(), border: 4),
            ["pip_done"] = Save("pip_done", Pip(Gold, GoldLight)),
            ["pip_current"] = Save("pip_current", Pip(Orange, OrangeLight)),
            ["pip_todo"] = Save("pip_todo", Pip(new Color32(34, 40, 66, 255), new Color32(48, 56, 90, 255))),
            ["dot_on"] = Save("dot_on", Dot(Orange)),
            ["dot_off"] = Save("dot_off", Dot(GreyDark)),
            ["ui_glow"] = Save("ui_glow", Glow(32), smooth: true),
            ["ui_gradient"] = Save("ui_gradient", Gradient(4, 64), smooth: true),
            ["ico_heart"] = Save("ico_heart", HeartIcon()),
            ["ico_moon"] = Save("ico_moon", MoonIcon(16)),
            ["ico_moon_big"] = Save("ico_moon_big", MoonIcon(40)),
            ["ico_sun"] = Save("ico_sun", SunIcon()),
            ["ico_intruder"] = Save("ico_intruder", IntruderIcon()),
            ["ico_recall"] = Save("ico_recall", RecallIcon()),
            ["ico_throwrate"] = Save("ico_throwrate", ThrowRateIcon()),
            ["ico_damage"] = Save("ico_damage", DamageIcon()),
            ["ico_vest"] = Save("ico_vest", VestIcon()),
            ["ico_boot"] = Save("ico_boot", BootIcon()),
            ["ico_fan"] = Save("ico_fan", FanIcon()),
            ["ico_mouse"] = Save("ico_mouse", MouseIcon()),
        };
        return sprites;
    }

    // ---------- UI kit ----------

    static readonly Color32 PanelFill = new Color32(18, 21, 34, 242);
    static readonly Color32 PanelShade = new Color32(26, 30, 52, 255);

    static Canvas PanelFrame()
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 0, 16, 16, Ink);
        c.Rect(1, 1, 14, 14, PanelShade);
        c.Rect(1, 14, 14, 1, NavyLight);         // top bevel
        c.Rect(1, 1, 1, 14, NavyLight);          // left bevel
        c.Rect(2, 2, 12, 12, PanelFill);
        foreach (var p in new[] { (3, 3), (12, 3), (3, 12), (12, 12) })
            c.Set(p.Item1, p.Item2, GreyLight); // rivets
        return c;
    }

    static Canvas HeaderBar()
    {
        var c = new Canvas(16, 12);
        c.Rect(0, 0, 16, 12, Ink);
        c.Rect(1, 1, 14, 10, Orange);
        c.Rect(1, 10, 14, 1, OrangeLight);
        c.Rect(1, 1, 14, 2, OrangeDark);
        return c;
    }

    static Canvas HazardTile()
    {
        var c = new Canvas(8, 8);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                c.Set(x, y, ((x + y) / 4) % 2 == 0 ? Hazard : Ink);
        return c;
    }

    static Canvas ButtonSprite(Color32 fill, Color32 light, Color32 dark, bool pressed)
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 0, 16, 16, Ink);
        if (pressed)
        {
            // Pressed: no depth lip, darker top edge, face sits lower.
            c.Rect(1, 1, 14, 13, fill);
            c.Rect(1, 13, 14, 1, dark);
        }
        else
        {
            c.Rect(1, 1, 14, 14, dark);              // depth lip
            c.Rect(1, 3, 14, 12, fill);
            c.Rect(1, 14, 14, 1, light);
            c.Rect(1, 3, 1, 11, light);
        }
        return c;
    }

    static Canvas BarBack()
    {
        var c = new Canvas(8, 8);
        c.Rect(0, 0, 8, 8, Ink);
        c.Rect(1, 1, 6, 6, new Color32(12, 14, 24, 255));
        c.Rect(1, 6, 6, 1, new Color32(6, 7, 12, 255));
        return c;
    }

    static Canvas Socket()
    {
        var c = new Canvas(12, 12);
        c.Rect(0, 0, 12, 12, Ink);
        c.Rect(1, 1, 10, 10, new Color32(22, 26, 42, 255));
        c.Rect(1, 10, 10, 1, new Color32(10, 12, 20, 255));
        c.Rect(1, 1, 10, 1, new Color32(46, 54, 86, 255));
        return c;
    }

    static Canvas Keycap()
    {
        var c = new Canvas(12, 12);
        c.Rect(0, 0, 12, 12, Ink);
        c.Rect(1, 1, 10, 10, Grey);
        c.Rect(1, 3, 10, 8, new Color32(214, 220, 232, 255));
        c.Rect(2, 10, 8, 1, White);
        return c;
    }

    static Canvas Pip(Color32 fill, Color32 light)
    {
        var c = new Canvas(8, 8);
        c.Rect(0, 0, 8, 8, Ink);
        c.Rect(1, 1, 6, 6, fill);
        c.Rect(1, 6, 6, 1, light);
        return c;
    }

    static Canvas Dot(Color32 color)
    {
        var c = new Canvas(6, 6);
        c.Ellipse(3f, 3f, 3f, 3f, Ink);
        c.Ellipse(3f, 3f, 2f, 2f, color);
        return c;
    }

    static Canvas Glow(int size)
    {
        var c = new Canvas(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                c.Set(x, y, new Color32(255, 255, 255, (byte)(a * a * 255)));
            }
        return c;
    }

    static Canvas Gradient(int w, int h)
    {
        var c = new Canvas(w, h);
        Color32 top = new Color32(16, 20, 40, 235), bottom = new Color32(4, 5, 10, 250);
        for (int y = 0; y < h; y++)
        {
            Color32 row = Color32.Lerp(bottom, top, y / (float)(h - 1));
            for (int x = 0; x < w; x++) c.Set(x, y, row);
        }
        return c;
    }

    // ---------- Icons ----------

    static Canvas HeartIcon()
    {
        var c = new Canvas(12, 10);
        c.Map(new[]
        {
            "..RR....RR..",
            ".RLLR..RRRR.",
            "RLLRRRRRRRRR",
            "RLRRRRRRRRRR",
            "RRRRRRRRRRRR",
            ".RRRRRRRRRR.",
            "..RRRRRRRR..",
            "...RRRRRR...",
            "....RRRR....",
            ".....RR.....",
        }, new Dictionary<char, Color32> { ['R'] = Red, ['L'] = new Color32(255, 160, 160, 255) });
        return c;
    }

    static Canvas MoonIcon(int size)
    {
        var c = new Canvas(size, size);
        float r = size / 2f - 1f;
        Color32 moon = new Color32(240, 232, 200, 255), shade = new Color32(196, 186, 152, 255);
        c.Ellipse(size / 2f, size / 2f, r, r, moon);
        c.Ellipse(size / 2f + r * 0.45f, size / 2f + r * 0.3f, r * 0.85f, r * 0.85f, Clear);
        c.Ellipse(size * 0.32f, size * 0.38f, r * 0.14f, r * 0.14f, shade);
        c.Ellipse(size * 0.42f, size * 0.22f, r * 0.1f, r * 0.1f, shade);
        c.Outline(Ink);
        return c;
    }

    static Canvas SunIcon()
    {
        var c = new Canvas(16, 16);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            for (float d = 5.5f; d < 7.5f; d += 0.5f)
                c.Set(Mathf.RoundToInt(7.5f + Mathf.Cos(a) * d), Mathf.RoundToInt(7.5f + Mathf.Sin(a) * d), Orange);
        }
        c.Ellipse(8f, 8f, 4.5f, 4.5f, Gold);
        c.Ellipse(7f, 9f, 2f, 2f, GoldLight);
        return c;
    }

    static Canvas IntruderIcon()
    {
        var c = new Canvas(12, 12);
        c.Ellipse(6f, 6f, 5f, 5f, GreyDark);
        c.Ellipse(6.5f, 5.5f, 3.4f, 3f, Ink);
        c.Set(5, 6, Red);
        c.Set(8, 6, Red);
        c.Outline(Ink);
        return c;
    }

    static Canvas RecallIcon()
    {
        var c = new Canvas(12, 12);
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
            {
                float dx = x + 0.5f - 6f, dy = y + 0.5f - 6f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (d > 3.2f && d < 5.4f && !(angle > 15f && angle < 75f)) c.Set(x, y, Orange);
            }
        c.Map(new[] { "OOO", ".O." }, new Dictionary<char, Color32> { ['O'] = OrangeLight }, 9, 6); // arrowhead
        return c;
    }

    static readonly string[] BladeMap =
    {
        "...LL...",
        "...OO...",
        "...OO...",
        "LOOWWOOL",
        "LOOWWOOL",
        "...OO...",
        "...OO...",
        "...LL...",
    };

    static Dictionary<char, Color32> BladePalette => new Dictionary<char, Color32>
    {
        ['L'] = OrangeLight, ['O'] = Orange, ['W'] = new Color32(255, 240, 210, 255),
    };

    static Canvas ThrowRateIcon()
    {
        var c = new Canvas(12, 12);
        c.Map(BladeMap, BladePalette, 4, 2);
        c.Rect(0, 6, 3, 1, GreyLight);
        c.Rect(1, 8, 2, 1, GreyLight);
        c.Rect(0, 4, 2, 1, GreyLight);
        return c;
    }

    static Canvas DamageIcon()
    {
        var c = new Canvas(12, 12);
        c.Map(BladeMap, BladePalette, 2, 2);
        foreach (var p in new[] { (0, 11), (1, 10), (11, 11), (10, 10), (11, 0), (10, 1), (0, 0) })
            c.Set(p.Item1, p.Item2, White);
        return c;
    }

    static Canvas VestIcon()
    {
        var c = new Canvas(12, 12);
        c.Map(new[]
        {
            "..NN....NN..",
            ".NNNN..NNNN.",
            ".NNNNNNNNNN.",
            ".NNNNNNNNNN.",
            "NNNNGGNNNNNN",
            "NNNNGGNNNNNN",
            "NNNNNNNNNNNN",
            "NNNNNNNNNNNN",
            "NNNNNNNNNNNN",
            ".NNNNNNNNNN.",
            ".NNNNNNNNNN.",
            ".LLLLLLLLLL.",
        }, new Dictionary<char, Color32> { ['N'] = NavyLight, ['G'] = Gold, ['L'] = SteelLight });
        return c;
    }

    static Canvas BootIcon()
    {
        var c = new Canvas(12, 12);
        c.Map(new[]
        {
            "............",
            "...BBBB.....",
            "...BBBB.....",
            "...BBBB.....",
            "...BBBBB....",
            "...BSSBBB...",
            "..BBBBBBBBB.",
            ".BBBBBBBBBBB",
            ".WWWWWWWWWWW",
            "............",
            "............",
            "............",
        }, new Dictionary<char, Color32> { ['B'] = NavyLight, ['S'] = Orange, ['W'] = White });
        return c;
    }

    static Canvas FanIcon()
    {
        var c = new Canvas(12, 12);
        foreach (var p in new[] { (6, 9), (2, 6), (10, 6) })
        {
            c.Rect(p.Item1 - 1, p.Item2, 3, 1, Orange);
            c.Rect(p.Item1, p.Item2 - 1, 1, 3, Orange);
            c.Set(p.Item1, p.Item2, OrangeLight);
        }
        c.Set(6, 2, GreyLight); c.Set(6, 4, GreyLight);
        c.Set(4, 3, GreyLight); c.Set(3, 4, GreyLight);
        c.Set(8, 3, GreyLight); c.Set(9, 4, GreyLight);
        c.Rect(5, 0, 3, 2, Navy);
        return c;
    }

    static Canvas MouseIcon()
    {
        var c = new Canvas(10, 14);
        c.Ellipse(5f, 6f, 5f, 6f, GreyLight);
        c.Rect(0, 6, 10, 2, GreyLight);
        c.Ellipse(5f, 8.5f, 5f, 5.5f, GreyLight);
        c.Rect(1, 8, 4, 5, Orange);              // left button
        c.Rect(5, 8, 1, 6, Grey);                // divider
        c.Rect(1, 7, 8, 1, Grey);
        c.Outline(Ink);
        return c;
    }

    static Canvas Kestrel()
    {
        // Kestrel: hooded night guard with an orange scarf, facing right.
        var c = new Canvas(32, 32);
        c.Rect(12, 2, 3, 5, GreyDark);           // boots
        c.Rect(17, 2, 3, 5, GreyDark);
        c.Rect(9, 6, 14, 3, NavyDark);           // coat hem
        c.Rect(10, 8, 12, 9, Navy);              // coat
        c.Rect(16, 7, 1, 9, NavyLight);          // zipper highlight
        c.Rect(10, 10, 12, 1, Ink);              // belt
        c.Rect(15, 10, 2, 1, Orange);            // buckle
        c.Rect(11, 12, 2, 2, Gold);              // security badge
        c.Rect(8, 9, 2, 6, NavyDark);            // back arm
        c.Rect(21, 10, 3, 5, Navy);              // front arm
        c.Rect(23, 11, 2, 2, Skin);              // hand
        c.Rect(25, 12, 3, 1, Orange);            // blade ready in hand
        c.Rect(10, 16, 12, 2, Orange);           // scarf
        c.Rect(10, 17, 12, 1, OrangeLight);
        c.Rect(6, 13, 4, 3, Orange);             // scarf tail
        c.Rect(5, 12, 2, 2, OrangeDark);
        c.Ellipse(16f, 22.5f, 6.5f, 6f, NavyDark); // hood
        c.Rect(9, 19, 2, 4, NavyDark);           // hood drape
        c.Ellipse(18.5f, 21.5f, 3.5f, 3.2f, Skin); // face opening
        c.Rect(19, 22, 1, 1, Ink);               // eye
        c.Rect(21, 22, 1, 1, Ink);
        c.Rect(12, 27, 7, 1, NavyLight);         // hood rim light
        c.Outline(Ink);
        return c;
    }

    static Canvas Rusher()
    {
        // Masked intruder in a grey hoodie, hunched forward.
        var c = new Canvas(32, 32);
        c.Rect(12, 2, 3, 6, Denim);
        c.Rect(18, 2, 3, 6, Denim);
        c.Rect(11, 2, 4, 1, Ink);
        c.Rect(17, 2, 4, 1, Ink);
        c.Rect(8, 10, 3, 6, GreyDark);           // backpack
        c.Ellipse(16f, 12.5f, 7f, 6f, Grey);     // hoodie body
        c.Rect(11, 8, 11, 2, GreyDark);          // hem shade
        c.Rect(15, 10, 4, 3, GreyLight);         // pocket
        c.Rect(21, 11, 5, 3, Grey);              // reaching arm
        c.Rect(25, 11, 2, 3, GreyDark);          // glove
        c.Ellipse(19f, 20.5f, 5.5f, 5f, GreyDark); // hood
        c.Ellipse(21f, 19.5f, 3.2f, 3f, Ink);    // mask
        c.Rect(21, 20, 1, 1, Red);               // eyes
        c.Rect(23, 20, 1, 1, Red);
        c.Outline(Ink);
        return c;
    }

    static Canvas GuardBot()
    {
        // Boxy security drone on treads with a cyan sensor eye.
        var c = new Canvas(32, 32);
        c.Rect(8, 2, 16, 4, GreyDark);           // treads
        for (int x = 9; x < 24; x += 3) c.Rect(x, 3, 1, 2, Grey);
        c.Rect(9, 6, 14, 11, Steel);             // body
        c.Rect(9, 6, 2, 11, Grey);
        c.Rect(9, 16, 14, 1, SteelLight);
        c.Rect(13, 10, 2, 2, Cyan);              // chest light
        c.Rect(23, 10, 5, 2, GreyDark);          // gun arm
        c.Rect(27, 10, 1, 2, Cyan);
        c.Rect(11, 17, 10, 6, SteelLight);       // head
        c.Rect(12, 19, 8, 2, Ink);               // visor
        c.Rect(17, 19, 3, 2, Cyan);              // eye
        c.Rect(18, 20, 1, 1, CyanLight);
        c.Rect(15, 23, 1, 3, Grey);              // antenna
        c.Rect(15, 26, 1, 1, Red);
        c.Outline(Ink);
        return c;
    }

    static Canvas Brute()
    {
        // Heavy armored intruder, drawn at 48px so it reads bigger without breaking the pixel grid.
        var c = new Canvas(48, 48);
        c.Rect(16, 2, 6, 9, MaroonDark);
        c.Rect(27, 2, 6, 9, MaroonDark);
        c.Rect(15, 2, 8, 2, Ink);
        c.Rect(26, 2, 8, 2, Ink);
        c.Rect(7, 12, 5, 12, Maroon);            // arms
        c.Rect(37, 12, 5, 12, Maroon);
        c.Ellipse(9.5f, 11f, 3.5f, 3f, GreyDark); // fists
        c.Ellipse(39.5f, 11f, 3.5f, 3f, GreyDark);
        c.Ellipse(24.5f, 20f, 13f, 11f, Maroon); // torso
        c.Ellipse(26f, 20f, 8f, 7f, MaroonLight); // chest plate
        c.Rect(14, 12, 21, 2, GreyDark);          // belt chain
        for (int x = 15; x < 34; x += 3) c.Rect(x, 12, 1, 2, Grey);
        c.Ellipse(12f, 27f, 5f, 4f, Grey);       // shoulder pads
        c.Ellipse(37f, 27f, 5f, 4f, Grey);
        c.Ellipse(26f, 33.5f, 5f, 4f, MaroonDark); // head
        c.Rect(27, 34, 1, 1, Red);
        c.Rect(30, 34, 1, 1, Red);
        c.Outline(Ink);
        return c;
    }

    static Canvas Blade()
    {
        var c = new Canvas(8, 8);
        c.Map(new[]
        {
            "...LL...",
            "...OO...",
            "...OO...",
            "LOOWWOOL",
            "LOOWWOOL",
            "...OO...",
            "...OO...",
            "...LL...",
        }, new Dictionary<char, Color32> { ['L'] = OrangeLight, ['O'] = Orange, ['W'] = new Color32(255, 240, 210, 255) });
        return c;
    }

    static Canvas Bolt()
    {
        var c = new Canvas(6, 6);
        c.Map(new[] { "..CC..", ".CWWC.", "CWWWWC", "CWWWWC", ".CWWC.", "..CC.." },
            new Dictionary<char, Color32> { ['C'] = Cyan, ['W'] = CyanLight });
        return c;
    }

    static Canvas Coin()
    {
        var c = new Canvas(8, 8);
        c.Map(new[] { "..DDDD..", ".DGGGGD.", "DGYYGGGD", "DGYGGGGD", "DGGGGGGD", "DGGGGGDD", ".DGGGDD.", "..DDDD.." },
            new Dictionary<char, Color32> { ['D'] = GoldDark, ['G'] = Gold, ['Y'] = GoldLight });
        return c;
    }

    static Canvas Medkit()
    {
        var c = new Canvas(10, 10);
        c.Map(new[]
        {
            "KKKKKKKKKK",
            "KWWWRRWWWK",
            "KWWWRRWWWK",
            "KWRRRRRRWK",
            "KWRRRRRRWK",
            "KWWWRRWWWK",
            "KWWWRRWWWK",
            "KWWWWWWWWK",
            "KSSSSSSSSK",
            "KKKKKKKKKK",
        }, new Dictionary<char, Color32> { ['K'] = Ink, ['W'] = White, ['R'] = Red, ['S'] = GreyLight });
        return c;
    }

    static Canvas Crate()
    {
        var c = new Canvas(32, 32);
        c.Rect(1, 1, 30, 30, Wood);
        for (int y = 8; y < 31; y += 7) c.Rect(1, y, 30, 1, WoodDark);   // planks
        for (int i = 3; i < 29; i++) { c.Set(i, i, WoodLight); c.Set(i + 1, i, WoodLight); } // brace
        c.Rect(1, 1, 30, 2, WoodDark);
        c.Rect(1, 29, 30, 2, WoodLight);
        c.Rect(1, 1, 2, 30, WoodDark);
        c.Rect(29, 1, 2, 30, WoodDark);
        c.Outline(Ink);
        return c;
    }

    static Canvas Barrel()
    {
        var c = new Canvas(24, 28);
        c.Rect(3, 2, 18, 20, BarrelRed);
        c.Rect(3, 2, 3, 20, new Color32(130, 38, 34, 255));
        c.Rect(16, 3, 2, 18, BarrelLight);
        c.Rect(3, 9, 18, 5, Hazard);             // hazard band
        for (int x = 3; x < 21; x += 4) c.Rect(x, 9, 2, 5, Ink);
        c.Ellipse(12f, 22.5f, 9f, 3.5f, BarrelLight); // lid
        c.Ellipse(12f, 22.5f, 6f, 2f, BarrelRed);
        c.Rect(3, 2, 18, 1, new Color32(110, 32, 30, 255));
        c.Outline(Ink);
        return c;
    }

    static Canvas Shadow(int w, int h)
    {
        var c = new Canvas(w, h);
        c.Ellipse(w / 2f, h / 2f, w / 2f, h / 2f, new Color32(0, 0, 0, 90));
        return c;
    }

    // ---------- Warehouse environmental assets ----------

    // Full-size, non-repeating objects. Dimensions correspond to 32 PPU.
    static Canvas StructuralPillar()
    {
        var c = new Canvas(48, 48);
        c.Rect(0, 0, 48, 48, Ink);
        c.Rect(2, 2, 44, 44, GreyDark);
        c.Rect(3, 3, 42, 42, Steel);
        c.Rect(7, 7, 34, 34, GreyDark);
        c.Rect(10, 10, 28, 28, Ink);
        c.Rect(12, 12, 24, 24, Steel);
        c.Rect(12, 12, 3, 24, SteelLight);
        c.Rect(12, 33, 24, 3, SteelLight);
        c.Rect(33, 12, 3, 21, GreyDark);
        c.Rect(12, 12, 24, 3, GreyDark);
        c.Rect(18, 19, 1, 11, Grey);
        c.Rect(29, 22, 1, 8, Grey);
        c.Rect(12, 12, 24, 5, Hazard);
        for (int y = 12; y < 17; y++)
            for (int x = 12; x < 36; x++)
                if (((x + y) / 4) % 2 == 0) c.Set(x, y, Ink);
        foreach (var p in new[] { (5, 5), (40, 5), (5, 40), (40, 40) })
        {
            c.Rect(p.Item1, p.Item2, 3, 3, Ink);
            c.Rect(p.Item1, p.Item2 + 1, 2, 2, SteelLight);
        }
        return c;
    }

    static Canvas StorageShelf()
    {
        var c = new Canvas(64, 224);
        c.Rect(0, 0, 64, 224, Ink);
        c.Rect(3, 3, 58, 218, GreyDark);
        c.Rect(7, 8, 50, 208, Wall);
        var rng = new System.Random(31);
        for (int bay = 0; bay < 6; bay++)
        {
            int y = 12 + bay * 33;
            c.Rect(7, y, 50, 3, Steel);
            c.Rect(8, y + 2, 48, 1, GreyLight);
            for (int col = 0; col < 2; col++)
            {
                int x = 10 + col * 24;
                int h = rng.Next(19, 26);
                Color32 box = (bay + col) % 3 == 0 ? WoodDark : Wood;
                c.Rect(x, y + 5, 20, h, box);
                c.Rect(x, y + 5 + h - 2, 20, 2, WoodLight);
                c.Rect(x + 9, y + 5, 3, h, WoodLight);
                c.Rect(x + 2, y + 9, 5, 4, GreyLight);
                c.Rect(x + 19, y + 5, 1, h, WoodDark);
            }
        }
        c.Rect(2, 2, 5, 220, Steel);
        c.Rect(57, 2, 5, 220, Grey);
        c.Rect(2, 2, 60, 5, Grey);
        c.Rect(2, 217, 60, 5, Steel);
        c.Rect(3, 221, 58, 1, SteelLight);
        for (int y = 10; y < 220; y += 17)
        { c.Set(4, y, Ink); c.Set(59, y, Ink); }
        return c;
    }

    static Canvas ServerRack()
    {
        var c = new Canvas(64, 192);
        c.Rect(0, 0, 64, 192, Ink);
        c.Rect(3, 3, 58, 186, GreyDark);
        c.Rect(7, 9, 50, 174, Wall);
        for (int y = 12; y <= 164; y += 19)
        {
            c.Rect(9, y, 46, 15, Denim);
            c.Rect(9, y + 14, 46, 1, Steel);
            for (int x = 13; x < 37; x += 4)
                c.Rect(x, y + 4, 2, 7, Ink);
            c.Rect(43, y + 5, 3, 3, new Color32(65, 175, 190, 255));
            c.Set(44, y + 6, CyanLight);
            c.Rect(49, y + 5, 2, 2, new Color32(80, 145, 100, 255));
        }
        c.Rect(3, 3, 4, 186, Steel);
        c.Rect(57, 3, 4, 186, Grey);
        c.Rect(3, 183, 58, 6, Steel);
        c.Rect(4, 188, 56, 1, SteelLight);
        c.Rect(3, 3, 58, 6, Grey);
        return c;
    }

    static Canvas LoadingPlatform()
    {
        var c = new Canvas(384, 32);
        c.Rect(0, 0, 384, 32, Ink);
        c.Rect(2, 2, 380, 28, GreyDark);
        for (int x = 8; x < 376; x += 16)
        {
            c.Rect(x, 4, 12, 20, Grey);
            c.Rect(x, 4, 1, 20, Steel);
        }
        c.Rect(3, 24, 378, 5, Hazard);
        for (int x = 3; x < 381; x++)
            for (int y = 24; y < 29; y++)
                if (((x + y) / 6) % 2 == 0) c.Set(x, y, Ink);
        c.Rect(2, 2, 3, 28, Steel);
        c.Rect(379, 2, 3, 28, Steel);
        return c;
    }

    static Canvas SecurityBarrier()
    {
        var c = new Canvas(256, 32);
        c.Rect(0, 0, 256, 32, Ink);
        c.Rect(3, 3, 250, 26, GreyDark);
        c.Rect(5, 8, 246, 16, Hazard);
        for (int y = 8; y < 24; y++)
            for (int x = 5; x < 251; x++)
                if (((x + y) / 8) % 2 == 0) c.Set(x, y, Ink);
        c.Rect(3, 27, 250, 2, Steel);
        c.Rect(3, 3, 5, 26, Grey);
        c.Rect(248, 3, 5, 26, Grey);
        return c;
    }

    static Canvas FloorHazard()
    {
        var c = new Canvas(16, 16);
        Color32 yellow = new Color32(150, 125, 52, 255);
        Color32 dark = new Color32(35, 39, 46, 255);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                c.Set(x, y, ((x + y) / 4) % 2 == 0 ? yellow : dark);
        return c;
    }

    static Canvas WoodenPallet()
    {
        var c = new Canvas(48, 48);
        c.Rect(2, 3, 44, 42, new Color32(0, 0, 0, 85));
        foreach (int y in new[] { 4, 21, 38 }) c.Rect(3, y, 42, 6, WoodDark);
        for (int x = 4; x <= 39; x += 7)
        {
            c.Rect(x, 3, 5, 42, Wood);
            c.Rect(x, 44, 5, 1, WoodLight);
            c.Rect(x, 3, 1, 42, WoodLight);
            c.Rect(x + 4, 3, 1, 42, WoodDark);
            foreach (int y in new[] { 7, 24, 41 }) c.Set(x + 2, y, Ink);
        }
        return c;
    }

    static Canvas ZoneFloor(int zone)
    {
        var c = new Canvas(64, 64);
        Color32[] bases = { new Color32(49, 54, 65, 255), new Color32(36, 51, 61, 255),
            new Color32(56, 53, 49, 255), new Color32(47, 47, 63, 255) };
        Color32 baseColor = bases[zone];
        Color32 seam = Color32.Lerp(baseColor, Ink, 0.35f);
        c.Rect(0, 0, 64, 64, baseColor);
        var rng = new System.Random(100 + zone);
        for (int i = 0; i < 140; i++)
        {
            int x = rng.Next(1, 63), y = rng.Next(1, 63);
            c.Set(x, y, Color32.Lerp(baseColor, i % 2 == 0 ? Grey : Ink, 0.10f));
        }
        c.Rect(0, 0, 64, 1, seam);
        c.Rect(0, 32, 64, 1, seam);
        c.Rect(0, 0, 1, 64, seam);
        c.Rect(32, 0, 1, 64, seam);
        return c;
    }

    static Canvas Vent()
    {
        var c = new Canvas(64, 32);
        c.Rect(0, 0, 64, 32, Ink);
        c.Rect(2, 2, 60, 28, GreyDark);
        for (int y = 5; y < 28; y += 4)
        { c.Rect(5, y, 54, 2, WallMortar); c.Rect(5, y + 2, 54, 1, Grey); }
        foreach (int x in new[] { 3, 60 })
            foreach (int y in new[] { 3, 28 }) c.Set(x, y, Steel);
        return c;
    }

    static Canvas ConsoleUnit()
    {
        var c = new Canvas(96, 48);
        c.Rect(0, 0, 96, 48, Ink);
        c.Rect(2, 2, 92, 44, GreyDark);
        c.Rect(4, 6, 88, 36, Grey);
        for (int x = 8; x <= 64; x += 28)
        {
            c.Rect(x, 22, 24, 17, Ink);
            c.Rect(x + 2, 24, 20, 13, new Color32(32, 83, 96, 255));
            c.Rect(x + 5, 32, 14, 1, Cyan);
            c.Rect(x + 5, 28, 8, 1, Steel);
            c.Rect(x, 9, 24, 8, Wall);
            for (int k = 0; k < 5; k++) c.Rect(x + 2 + k * 4, 11, 2, 3, GreyLight);
        }
        c.Rect(3, 44, 90, 2, Steel);
        return c;
    }

    static Canvas ServicePad()
    {
        var c = new Canvas(192, 192);
        Color32 line = new Color32(113, 103, 67, 255);
        for (int i = 4; i < 188; i += 16)
        {
            c.Rect(i, 4, 8, 2, line); c.Rect(i, 186, 8, 2, line);
            c.Rect(4, i, 2, 8, line); c.Rect(186, i, 2, 8, line);
        }
        for (int y = 0; y < 192; y++)
            for (int x = 0; x < 192; x++)
            {
                float dx = x - 95.5f, dy = y - 95.5f;
                float d = dx * dx + dy * dy;
                if (d >= 48 * 48 && d <= 50 * 50) c.Set(x, y, line);
            }
        c.Rect(75, 95, 42, 2, line); c.Rect(95, 75, 2, 42, line);
        return c;
    }

    // Warehouse work areas and wear: all artwork generated at build time.
    static Canvas Workbench()
    {
        var c = new Canvas(96, 48);
        c.Rect(0, 0, 96, 48, Ink);
        c.Rect(2, 2, 92, 44, GreyDark);
        c.Rect(4, 8, 88, 36, WoodDark);
        c.Rect(5, 10, 86, 32, Wood);
        c.Rect(5, 40, 86, 2, WoodLight);
        // Parts tray, wrench, screwdriver and job sheet.
        c.Rect(9, 15, 23, 19, Ink); c.Rect(11, 17, 19, 15, Grey);
        for (int x = 13; x < 29; x += 5) c.Rect(x, 21, 3, 5, SteelLight);
        c.Rect(40, 22, 19, 3, Steel); c.Rect(38, 19, 5, 9, SteelLight);
        c.Rect(47, 13, 17, 2, Steel); c.Rect(61, 12, 8, 4, OrangeDark);
        c.Rect(73, 23, 13, 14, GreyLight);
        for (int y = 26; y < 35; y += 3) c.Rect(75, y, 8, 1, GreyDark);
        c.Rect(5, 4, 86, 3, Steel);
        return c;
    }

    static Canvas ToolCabinet()
    {
        var c = new Canvas(48, 48);
        c.Rect(0, 0, 48, 48, Ink); c.Rect(2, 2, 44, 44, GreyDark);
        c.Rect(4, 5, 40, 39, new Color32(100, 49, 43, 255));
        for (int y = 7; y < 41; y += 8)
        {
            c.Rect(5, y, 38, 6, BarrelRed); c.Rect(18, y + 3, 12, 2, Steel);
        }
        c.Rect(4, 43, 40, 2, Steel); return c;
    }

    static Canvas Paperwork()
    {
        var c = new Canvas(32, 32);
        c.Rect(5, 4, 17, 23, new Color32(130, 133, 135, 255));
        c.Rect(7, 6, 17, 23, new Color32(169, 173, 171, 255));
        for (int y = 10; y < 25; y += 4) c.Rect(10, y, 11, 1, GreyDark);
        c.Rect(10, 26, 7, 1, Navy); return c;
    }

    static Canvas CableRun()
    {
        var c = new Canvas(32, 32);
        c.Rect(11, 0, 10, 32, new Color32(18, 23, 30, 170));
        c.Rect(12, 0, 2, 32, GreyDark); c.Rect(16, 0, 2, 32, Denim);
        c.Rect(19, 0, 1, 32, Steel);
        c.Rect(10, 3, 12, 2, Grey); c.Rect(10, 19, 12, 2, Grey);
        return c;
    }

    static Canvas TireMarks()
    {
        var c = new Canvas(64, 128);
        var rng = new System.Random(44);
        for (int y = 0; y < 128; y += 5)
            foreach (int x in new[] { 7, 48 })
            {
                byte a = (byte)rng.Next(20, 65);
                c.Rect(x, y, 9, 3, new Color32(12, 13, 17, a));
                c.Rect(x + 2, y + 3, 5, 1, new Color32(12, 13, 17, a));
            }
        return c;
    }

    static Canvas ParkingOutline()
    {
        var c = new Canvas(96, 96);
        var paint = new Color32(140, 122, 71, 190);
        c.Rect(2, 2, 2, 92, paint); c.Rect(92, 2, 2, 92, paint);
        c.Rect(2, 92, 92, 2, paint);
        return c;
    }

    static Canvas FloorArrow()
    {
        var c = new Canvas(32, 48);
        var paint = new Color32(151, 145, 113, 190);
        c.Rect(13, 4, 6, 26, paint);
        for (int y = 24; y < 43; y++)
        {
            int w = 43 - y; c.Rect(16 - w / 2, y, w, 1, paint);
        }
        return c;
    }

    static Canvas Spill()
    {
        var c = new Canvas(48, 48);
        var stain = new Color32(19, 22, 24, 72);
        c.Ellipse(22, 22, 13, 8, stain); c.Ellipse(32, 27, 8, 6, stain);
        c.Ellipse(13, 17, 5, 4, stain); c.Ellipse(36, 12, 3, 2, stain);
        return c;
    }

    static Canvas FloorLabel()
    {
        var c = new Canvas(48, 16);
        var paint = new Color32(151, 145, 113, 170);
        // Painted loading-bay identifier 01.
        c.Rect(8, 2, 3, 12, paint); c.Rect(19, 2, 3, 12, paint);
        c.Rect(8, 2, 14, 3, paint); c.Rect(8, 11, 14, 3, paint);
        c.Rect(32, 2, 3, 12, paint); c.Rect(28, 11, 7, 3, paint);
        c.Rect(28, 2, 11, 2, paint); return c;
    }

        // ---------- Ground location labels ----------

    static Canvas GroundLabel(string text, int width, Color32 paint)
    {
        int height = 20;
        var c = new Canvas(width, height);

        // Transparent decal base with subtle painted frame corners.
        Color32 frame = new Color32(
            (byte)Mathf.Clamp(paint.r - 30, 0, 255),
            (byte)Mathf.Clamp(paint.g - 30, 0, 255),
            (byte)Mathf.Clamp(paint.b - 30, 0, 255),
            140
        );

        // Corner brackets
        c.Rect(2, 2, 10, 2, frame);
        c.Rect(2, 2, 2, 6, frame);

        c.Rect(width - 12, 2, 10, 2, frame);
        c.Rect(width - 4, 2, 2, 6, frame);

        c.Rect(2, height - 4, 10, 2, frame);
        c.Rect(2, height - 8, 2, 6, frame);

        c.Rect(width - 12, height - 4, 10, 2, frame);
        c.Rect(width - 4, height - 8, 2, 6, frame);

        // Subtle worn strip behind text
        Color32 haze = new Color32(paint.r, paint.g, paint.b, 28);
        c.Rect(8, 5, width - 16, 10, haze);

        // Stencil text
        int textWidth = MeasureLabelText(text);
        int startX = Mathf.Max(4, (width - textWidth) / 2);
        DrawLabelText(c, text, startX, 6, paint);

        // Add a bit of "wear" so it feels painted on the floor.
        AddPaintWear(c, text, startX, 6);

        return c;
    }

    static void AddPaintWear(Canvas c, string text, int startX, int startY)
    {
        // Deterministic wear pattern.
        int seed = text.Length * 31;
        for (int i = 0; i < 24; i++)
        {
            int x = startX + (seed + i * 7) % Mathf.Max(1, c.W - startX - 6);
            int y = startY + 1 + ((seed + i * 11) % 6);

            Color32 current = c.Get(x, y);
            if (current.a > 80)
                c.Set(x, y, new Color32(current.r, current.g, current.b, (byte)Mathf.Max(0, current.a - 70)));
        }
    }

    static int MeasureLabelText(string text)
    {
        int width = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == ' ')
                width += 4;
            else
                width += 6; // 5 px glyph + 1 px spacing
        }
        return Mathf.Max(0, width - 1);
    }

    static void DrawLabelText(Canvas c, string text, int x, int y, Color32 color)
    {
        int cursor = x;
        foreach (char raw in text)
        {
            char ch = char.ToUpperInvariant(raw);
            if (ch == ' ')
            {
                cursor += 4;
                continue;
            }

            if (Glyph5x7.TryGetValue(ch, out string[] rows))
            {
                for (int r = 0; r < rows.Length; r++)
                {
                    int py = y + (rows.Length - 1 - r);
                    string row = rows[r];
                    for (int px = 0; px < row.Length; px++)
                    {
                        if (row[px] == '1')
                            c.Set(cursor + px, py, color);
                    }
                }
            }

            cursor += 6;
        }
    }

    static readonly Dictionary<char, string[]> Glyph5x7 = new Dictionary<char, string[]>
    {
        ['A'] = new[] { "01110","10001","10001","11111","10001","10001","10001" },
        ['B'] = new[] { "11110","10001","10001","11110","10001","10001","11110" },
        ['C'] = new[] { "01111","10000","10000","10000","10000","10000","01111" },
        ['D'] = new[] { "11110","10001","10001","10001","10001","10001","11110" },
        ['E'] = new[] { "11111","10000","10000","11110","10000","10000","11111" },
        ['G'] = new[] { "01111","10000","10000","10111","10001","10001","01110" },
        ['I'] = new[] { "11111","00100","00100","00100","00100","00100","11111" },
        ['L'] = new[] { "10000","10000","10000","10000","10000","10000","11111" },
        ['M'] = new[] { "10001","11011","10101","10101","10001","10001","10001" },
        ['N'] = new[] { "10001","11001","10101","10011","10001","10001","10001" },
        ['O'] = new[] { "01110","10001","10001","10001","10001","10001","01110" },
        ['R'] = new[] { "11110","10001","10001","11110","10100","10010","10001" },
        ['S'] = new[] { "01111","10000","10000","01110","00001","00001","11110" },
        ['T'] = new[] { "11111","00100","00100","00100","00100","00100","00100" },
        ['U'] = new[] { "10001","10001","10001","10001","10001","10001","01110" },
        ['V'] = new[] { "10001","10001","10001","10001","10001","01010","00100" },
        ['Y'] = new[] { "10001","10001","01010","00100","00100","00100","00100" },
    };
    
    static Canvas FloorTile()
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 0, 16, 16, Floor);
        var rng = new System.Random(7);
        for (int i = 0; i < 10; i++) c.Set(rng.Next(1, 15), rng.Next(1, 15), FloorLight);
        c.Rect(0, 0, 16, 1, FloorSeam);
        c.Rect(15, 0, 1, 16, FloorSeam);
        return c;
    }

    static Canvas WallTile()
    {
        var c = new Canvas(16, 16);
        c.Rect(0, 0, 16, 16, Wall);
        c.Rect(0, 7, 16, 1, WallMortar);
        c.Rect(0, 15, 16, 1, WallMortar);
        c.Rect(7, 8, 1, 7, WallMortar);
        c.Rect(3, 0, 1, 7, WallMortar);
        c.Rect(11, 0, 1, 7, WallMortar);
        c.Rect(0, 14, 7, 1, WallLight);
        c.Rect(8, 14, 8, 1, WallLight);
        c.Rect(0, 6, 3, 1, WallLight);
        c.Rect(4, 6, 7, 1, WallLight);
        c.Rect(12, 6, 4, 1, WallLight);
        return c;
    }

    static Canvas Solid(int w, int h, Color32 color)
    {
        var c = new Canvas(w, h);
        c.Rect(0, 0, w, h, color);
        return c;
    }

    static Canvas Ring(int size)
    {
        var c = new Canvas(size, size);
        c.Ellipse(size / 2f, size / 2f, size / 2f, size / 2f, White);
        c.Ellipse(size / 2f, size / 2f, size / 2f - 2f, size / 2f - 2f, Clear);
        return c;
    }

    static Canvas AimChevron()
    {
        var c = new Canvas(6, 6);
        c.Map(new[] { "O.....", "OO....", ".OO...", ".OO...", "OO....", "O....." },
            new Dictionary<char, Color32> { ['O'] = new Color32(255, 160, 60, 200) });
        return c;
    }

    static Canvas Frame(int size, Color32 fill, Color32 edge)
    {
        var c = new Canvas(size, size);
        c.Rect(0, 0, size, size, Ink);
        c.Rect(1, 1, size - 2, size - 2, edge);
        c.Rect(2, 2, size - 4, size - 4, fill);
        return c;
    }

    static Canvas Knob()
    {
        var c = new Canvas(8, 8);
        c.Ellipse(4f, 4f, 4f, 4f, Ink);
        c.Ellipse(4f, 4f, 3f, 3f, OrangeLight);
        return c;
    }

    static Canvas Check()
    {
        var c = new Canvas(8, 8);
        c.Map(new[] { "......OO", ".....OO.", "....OO..", "OO.OO...", ".OOO....", "..O.....", "........", "........" },
            new Dictionary<char, Color32> { ['O'] = Orange });
        return c;
    }

    static Canvas Vignette(int w, int h)
    {
        var c = new Canvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                c.Set(x, y, new Color32(220, 30, 40, (byte)(a * 255)));
            }
        return c;
    }

    static Sprite Save(string name, Canvas canvas, bool tiled = false, int border = 0, bool smooth = false)
    {
        string path = $"{Folder}/{name}.png";
        var tex = new Texture2D(canvas.W, canvas.H, TextureFormat.RGBA32, false);
        tex.SetPixels32(canvas.Px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PPU;
        importer.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteMeshType = tiled || border > 0 || name == "pallet" || name == "service_pad"
            ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
        settings.spriteBorder = new Vector4(border, border, border, border);
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
