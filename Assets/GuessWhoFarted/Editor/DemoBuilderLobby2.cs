using TMPro;
using UnityEditor;
using UnityEngine;

namespace GuessWhoFarted.EditorTools
{
    public static partial class DemoBuilder
    {
        // ---------- the school lobby (v31) ----------
        // A school building, 48 x 40 m and 20 m high, around a big open hall in the middle (the atrium):
        //   ground floor  ENTRANCE HALL : start, wardrobe, mirror, lockers, vending machines, obstacle courses
        //   1st floor (5 m)   RECESS    : the playground
        //   2nd floor (10 m)  GYM       : basketball, climbing wall, bleachers, the glass bridge over the atrium
        //   rooftop (15 m)              : trees and benches, a glass skylight over the atrium
        // Three wide stairs climb along the edges of the atrium. Everything outside the atrium is a slab per floor.
        const float LobbyW = 48f, LobbyD = 40f, LobbyH = 20f;
        const float Floor1 = 5f, Floor2 = 10f, Roof = 15f;
        const float AtriumX = 10f, AtriumZ = 6f;
        const float StairWidth = 2.5f, StepRun = 0.7f;
        const int StepCount = 12;
        const string Lobby2Dir = "Assets/ThirdParty/PolyPizza/Lobby2/";

        static GameObject L2Prop(string file, Transform parent, Vector3 position, float yaw, float size, FitAxis fit = FitAxis.Height, bool collider = true) =>
            PlaceModel(Lobby2Dir + file + ".fbx", parent, position, yaw, size, fit, collider);

        /// <summary>The building: slabs, ceilings, stairs, railings, ceiling lights, the rooftop and its sky.</summary>
        static void SchoolBuilding(Transform env)
        {
            float W = LobbyW, D = LobbyD;
            var root = new GameObject("School Building").transform;
            root.SetParent(env, false);
            var trim = Mat("FloorTrim", new Color(0.95f, 0.75f, 0.2f), smoothness: 0.5f);
            var light = Mat("CeilingLight", new Color(1f, 0.97f, 0.88f), emissive: true);

            // Slabs of the 1st and 2nd floor and the rooftop around the atrium, each with a ceiling under it.
            var floors = new[] { (Floor1, "floor_tiles_06", 1.5f, new Color(0.8f, 1f, 0.82f)), (Floor2, "wood_floor", 2.5f, Color.white), (Roof, "large_grey_tiles", 2f, Color.white) };
            foreach (var (y, tex, repeat, tint) in floors)
            {
                foreach (var (cx, cz, sx, sz) in new[] {
                    (0f, (-D / 2f - AtriumZ) / 2f, W, D / 2f - AtriumZ), (0f, (D / 2f + AtriumZ) / 2f, W, D / 2f - AtriumZ),
                    ((-W / 2f - AtriumX) / 2f, 0f, W / 2f - AtriumX, 2f * AtriumZ), ((W / 2f + AtriumX) / 2f, 0f, W / 2f - AtriumX, 2f * AtriumZ) })
                {
                    if (y == Floor2 && cx > 0f && cz == 0f) continue; // the glass bridge room is two floors high

                    Prim(PrimitiveType.Cube, "Floor " + y, root, new Vector3(cx, y - 0.15f, cz), new Vector3(sx, 0.3f, sz), Surface(tex, sx, sz, repeat, tint));
                    Prim(PrimitiveType.Cube, "Ceiling " + y, root, new Vector3(cx, y - 0.32f, cz), new Vector3(sx, 0.02f, sz), Surface("ceiling_interior", sx, sz, 1.2f, new Color(0.95f, 0.95f, 1f), 1.5f));
                    // Flat ceiling lights in a grid (cheap: emissive boxes, no real lights).
                    for (float lx = cx - sx / 2f + 3f; lx < cx + sx / 2f - 1f; lx += 6f)
                        for (float lz = cz - sz / 2f + 3f; lz < cz + sz / 2f - 1f; lz += 6f)
                            NoCollider(Prim(PrimitiveType.Cube, "Ceiling Light", root, new Vector3(lx, y - 0.34f, lz), new Vector3(1.6f, 0.03f, 0.6f), light));
                }
                // A yellow band on the walls at each floor.
                foreach (var (pos, size) in new[] { (new Vector3(0f, y - 0.15f, D / 2f - 0.04f), new Vector3(W, 0.32f, 0.04f)), (new Vector3(0f, y - 0.15f, -D / 2f + 0.04f), new Vector3(W, 0.32f, 0.04f)),
                                                    (new Vector3(-W / 2f + 0.04f, y - 0.15f, 0f), new Vector3(0.04f, 0.32f, D)), (new Vector3(W / 2f - 0.04f, y - 0.15f, 0f), new Vector3(0.04f, 0.32f, D)) })
                    NoCollider(Prim(PrimitiveType.Cube, "Wall Band", root, pos, size, trim));
            }

            // Painted lower walls, one school colour per floor (blue, green, orange), like school corridors.
            foreach (var (y, color) in new[] { (0f, new Color(0.35f, 0.6f, 0.95f)), (Floor1, new Color(0.45f, 0.8f, 0.45f)), (Floor2, new Color(1f, 0.6f, 0.3f)) })
            {
                var paint = Mat("WallPaint " + y, color);
                foreach (var (pos, size) in new[] { (new Vector3(0f, y + 0.6f, D / 2f - 0.025f), new Vector3(W, 1.2f, 0.02f)), (new Vector3(0f, y + 0.6f, -D / 2f + 0.025f), new Vector3(W, 1.2f, 0.02f)),
                                                    (new Vector3(-W / 2f + 0.025f, y + 0.6f, 0f), new Vector3(0.02f, 1.2f, D)), (new Vector3(W / 2f - 0.025f, y + 0.6f, 0f), new Vector3(0.02f, 1.2f, D)) })
                    NoCollider(Prim(PrimitiveType.Cube, "Wall Paint", root, pos, size, paint));
            }

            // Pillars at the corners of the atrium, from the floor to the roof.
            var pillar = Mat("Pillar", new Color(0.92f, 0.9f, 0.86f), smoothness: 0.4f);
            foreach (float px in new[] { -AtriumX - 0.3f, AtriumX + 0.3f })
                foreach (float pz in new[] { -AtriumZ - 0.3f, AtriumZ + 0.3f })
                    Prim(PrimitiveType.Cube, "Pillar", root, new Vector3(px, Roof / 2f, pz), new Vector3(0.6f, Roof, 0.6f), pillar);

            // Stairs along the atrium edges: A ground -> 1st (front edge), B 1st -> 2nd (back edge), C 2nd -> roof (front edge).
            Stairs(root, "Stairs A", 0f, AtriumZ - StairWidth / 2f, -1f, new Color(0.25f, 0.55f, 0.95f));
            Stairs(root, "Stairs B", Floor1, -AtriumZ + StairWidth / 2f, 1f, new Color(0.3f, 0.75f, 0.4f));
            Stairs(root, "Stairs C", Floor2, AtriumZ - StairWidth / 2f, -1f, new Color(0.9f, 0.45f, 0.25f));

            // Railings around the atrium on each floor, open where a staircase arrives or the glass bridge starts.
            float open = StepCount * StepRun / 2f + 0.3f;
            Railing(root, Floor1, frontOpen: open, backOpen: open, sideOpen: 0f);
            Railing(root, Floor2, frontOpen: open, backOpen: open, sideOpen: 0f);
            // Rooftop: a walkable glass skylight over the atrium (open above stairs C) and a parapet around the outside.
            var glass = Mat("SkylightGlass", new Color(0.65f, 0.85f, 1f, 0.3f), transparent: true, smoothness: 0.95f);
            float skyDepth = 2f * AtriumZ - StairWidth;
            Prim(PrimitiveType.Cube, "Skylight", root, new Vector3(0f, Roof - 0.03f, -StairWidth / 2f), new Vector3(2f * AtriumX, 0.06f, skyDepth), glass);
            var steel = Mat("BridgeSteel", new Color(0.3f, 0.32f, 0.36f), smoothness: 0.7f);
            for (float x = -AtriumX; x <= AtriumX + 0.01f; x += 2.5f)
                NoCollider(Prim(PrimitiveType.Cube, "Skylight Frame", root, new Vector3(x, Roof - 0.01f, -StairWidth / 2f), new Vector3(0.06f, 0.06f, skyDepth), steel));
            var parapet = Mat("Parapet", new Color(0.85f, 0.8f, 0.72f));
            Prim(PrimitiveType.Cube, "Parapet", root, new Vector3(0f, Roof + 0.55f, D / 2f - 0.2f), new Vector3(W, 1.1f, 0.4f), parapet);
            Prim(PrimitiveType.Cube, "Parapet", root, new Vector3(0f, Roof + 0.55f, -D / 2f + 0.2f), new Vector3(W, 1.1f, 0.4f), parapet);
            Prim(PrimitiveType.Cube, "Parapet", root, new Vector3(-W / 2f + 0.2f, Roof + 0.55f, 0f), new Vector3(0.4f, 1.1f, D), parapet);
            Prim(PrimitiveType.Cube, "Parapet", root, new Vector3(W / 2f - 0.2f, Roof + 0.55f, 0f), new Vector3(0.4f, 1.1f, D), parapet);
            // The sky: walls and ceiling above the rooftop are painted as sky (unlit).
            var sky = Mat("SkyWall", new Color(0.55f, 0.78f, 1f), emissive: true);
            var skyTop = Mat("SkyTop", new Color(0.42f, 0.66f, 0.98f), emissive: true);
            float skyH = LobbyH - Roof - 1.1f, skyY = Roof + 1.1f + skyH / 2f;
            foreach (var (pos, size) in new[] { (new Vector3(0f, skyY, D / 2f - 0.03f), new Vector3(W, skyH, 0.02f)), (new Vector3(0f, skyY, -D / 2f + 0.03f), new Vector3(W, skyH, 0.02f)),
                                                (new Vector3(-W / 2f + 0.03f, skyY, 0f), new Vector3(0.02f, skyH, D)), (new Vector3(W / 2f - 0.03f, skyY, 0f), new Vector3(0.02f, skyH, D)) })
                NoCollider(Prim(PrimitiveType.Cube, "Sky", root, pos, size, sky));
            NoCollider(Prim(PrimitiveType.Cube, "Sky Top", root, new Vector3(0f, LobbyH - 0.02f, 0f), new Vector3(W, 0.02f, D), skyTop));

            // Floor names, facing the atrium.
            FloorSign(root, "ENTRANCE HALL", new Vector3(-16f, 3.6f, -D / 2f + 0.06f), new Color(1f, 0.85f, 0.25f), 180f);
            FloorSign(root, "1st FLOOR  -  RECESS", new Vector3(0f, Floor1 + 3.6f, D / 2f - 0.06f), new Color(0.5f, 0.9f, 0.5f));
            FloorSign(root, "2nd FLOOR  -  GYM", new Vector3(0f, Floor2 + 3.6f, D / 2f - 0.06f), new Color(1f, 0.6f, 0.35f));
            FloorSign(root, "ROOFTOP", new Vector3(0f, Roof + 2.4f, -D / 2f + 0.1f), Color.white, 180f);
            SchoolWindows(root);
            // Cheerful background music for the lobby ("Happy Adventure (Loop)" by TinyWorlds, CC0), streamed, quiet, everywhere.
            const string musicPath = SoundsDir + "Lobby/oga_happy_adventure.mp3";
            var importer = (AudioImporter)AssetImporter.GetAtPath(musicPath);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            var music = root.gameObject.AddComponent<AudioSource>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(musicPath);
            music.loop = true;
            music.playOnAwake = true;
            music.volume = 0.22f;
            music.spatialBlend = 0f;
        }

        /// <summary>School windows on the side walls of the 1st and 2nd floor, with sky behind the glass.</summary>
        static void SchoolWindows(Transform root)
        {
            var sky = Mat("SkyWall", new Color(0.55f, 0.78f, 1f), emissive: true);
            foreach (float y in new[] { Floor1, Floor2 })
                foreach (float side in new[] { -1f, 1f })
                    for (float z = -15f; z <= 15.1f; z += 6f)
                    {
                        float x = side * (LobbyW / 2f - 0.04f);
                        var back = Prim(PrimitiveType.Cube, "Window Sky", root, new Vector3(x, y + 2.3f, z), new Vector3(0.01f, 1.5f, 1.9f), sky);
                        NoCollider(back);
                        PlaceModel("Assets/ThirdParty/PolyPizza/V11/window_q.fbx", root, new Vector3(x - side * 0.03f, y + 1.45f, z), side * -90f, 2.1f, FitAxis.Width, false);
                    }
        }

        static void NoCollider(GameObject go) => Object.DestroyImmediate(go.GetComponent<Collider>());

        static void FloorSign(Transform root, string text, Vector3 position, Color color, float yaw = 0f)
        {
            var sign = Sign(root, "Floor Sign " + text, position, yaw);
            float w = text.Length * 0.42f + 1f;
            Panel(sign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(w, 0.9f), PanelSprite, PanelColor, 0.2f);
            var label = PanelText("Label", sign, Vector3.zero, text, 4f, new Vector2(w - 0.2f, 0.8f));
            label.color = color;
        }

        /// <summary>A straight staircase along an atrium edge, from <paramref name="baseY"/> up 5 m, climbing towards <paramref name="dir"/> (+1 = +X).</summary>
        static void Stairs(Transform root, string name, float baseY, float z, float dir, Color color)
        {
            var parent = new GameObject(name).transform;
            parent.SetParent(root, false);
            var a = Mat(name + " Step", color);
            var b = Mat(name + " Step Light", Color.Lerp(color, Color.white, 0.3f));
            float run = StepCount * StepRun, startX = -dir * run / 2f;
            for (int i = 0; i < StepCount; i++)
            {
                float top = Floor1 * (i + 1) / StepCount;
                // Solid down to the floor the flight starts on: with floating steps a gorilla could crawl under them into the atrium.
                const float bottom = 0f;
                Prim(PrimitiveType.Cube, "Step " + (i + 1), parent, new Vector3(startX + dir * (i + 0.5f) * StepRun, baseY + (top + bottom) / 2f, z),
                    new Vector3(StepRun, top - bottom, StairWidth), i % 2 == 0 ? a : b);
            }
            // Glass at the open ends of the flight, so walking straight on doesn't drop you into the atrium; you step off sideways onto the floor.
            var endGlass = Mat("RailGlass", new Color(0.7f, 0.9f, 1f, 0.22f), transparent: true, smoothness: 0.9f);
            Prim(PrimitiveType.Cube, "Stair End Glass", parent, new Vector3(startX + dir * (run + 0.02f), baseY + Floor1 + 0.6f, z), new Vector3(0.04f, 1.2f, StairWidth), endGlass);
            if (baseY > 0f)
                Prim(PrimitiveType.Cube, "Stair Start Glass", parent, new Vector3(startX - dir * 0.02f, baseY + 0.7f, z), new Vector3(0.04f, 1.4f, StairWidth), endGlass);
            // A stepped glass wall on the atrium side, from the floor below up to 1 m over each step: no falling off or walking under the flight into the atrium.
            float side = z + (z > 0f ? -1f : 1f) * (StairWidth / 2f - 0.02f);
            for (int i = 0; i < StepCount; i++)
            {
                float h = Floor1 * (i + 1) / StepCount + 1f;
                Prim(PrimitiveType.Cube, "Stair Side Glass", parent, new Vector3(startX + dir * (i + 0.5f) * StepRun, baseY + h / 2f, side), new Vector3(StepRun, h, 0.04f), endGlass);
            }
        }

        /// <summary>Glass railings around the atrium at height <paramref name="y"/>; openings centred on the front/back edges and the sides.</summary>
        static void Railing(Transform root, float y, float frontOpen, float backOpen, float sideOpen)
        {
            var rail = Mat("UpperRail", new Color(0.95f, 0.75f, 0.2f), smoothness: 0.6f);
            var glass = Mat("RailGlass", new Color(0.7f, 0.9f, 1f, 0.22f), transparent: true, smoothness: 0.9f);
            void Run(Vector3 a, Vector3 b)
            {
                float len = Vector3.Distance(a, b);
                if (len < 0.2f) return;
                var mid = (a + b) / 2f;
                bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
                Prim(PrimitiveType.Cube, "Rail Glass", root, mid + Vector3.up * (y + 0.5f), alongX ? new Vector3(len, 1f, 0.04f) : new Vector3(0.04f, 1f, len), glass);
                NoCollider(Prim(PrimitiveType.Cube, "Rail Top", root, mid + Vector3.up * (y + 1.03f), alongX ? new Vector3(len, 0.07f, 0.09f) : new Vector3(0.09f, 0.07f, len), rail));
            }
            float X = AtriumX, Z = AtriumZ;
            foreach (var (z, gap) in new[] { (Z, frontOpen), (-Z, backOpen) })
            {
                Run(new Vector3(-X, 0f, z), new Vector3(-gap, 0f, z));
                Run(new Vector3(gap, 0f, z), new Vector3(X, 0f, z));
            }
            foreach (float sx in new[] { -X, X })
            {
                Run(new Vector3(sx, 0f, -Z), new Vector3(sx, 0f, -sideOpen));
                Run(new Vector3(sx, 0f, sideOpen), new Vector3(sx, 0f, Z));
            }
        }

        // ---------- what's on each floor ----------

        static void EntranceHall(Transform env)
        {
            float W = LobbyW, D = LobbyD;
            var root = new GameObject("Entrance Hall").transform;
            root.SetParent(env, false);
            // Lockers along the left wing (school hallway), with benches and cork boards.
            for (int i = 0; i < 14; i++)
                L2Prop("locker_toastie", root, new Vector3(-W / 2f + 0.3f, 0f, -5.4f + i * 0.8f), 90f, 1.9f);
            L2Prop("bench_quaternius", root, new Vector3(-W / 2f + 2.2f, 0f, -2f), 90f, 1.6f, FitAxis.Width);
            L2Prop("bench_quaternius", root, new Vector3(-W / 2f + 2.2f, 0f, 2.5f), 90f, 1.6f, FitAxis.Width);
            PlaceModel("Assets/ThirdParty/PolyPizza/Corkboard.fbx", root, new Vector3(-W / 2f + 0.05f, 2.3f, -8.5f), 90f, 1.6f, FitAxis.Width, false);
            // Vending machines, a trophy shelf, a clock and plants on the right wing.
            foreach (float z in new[] { -4f, -2.2f })
                L2Prop("vending_toastie", root, new Vector3(W / 2f - 0.6f, 0f, z), -90f, 1.9f);
            PlaceModel("Assets/ThirdParty/PolyPizza/V11/shelves_toastie.fbx", root, new Vector3(W / 2f - 0.4f, 0f, 1.5f), -90f, 1.8f, FitAxis.Height, true);
            PlaceModel("Assets/ThirdParty/PolyPizza/WallClock.fbx", root, new Vector3(W / 2f - 0.05f, 3.2f, -1f), -90f, 0.6f, FitAxis.Width, false);
            PlaceModel("Assets/ThirdParty/PolyPizza/WallClock.fbx", root, new Vector3(-W / 2f + 0.05f, 3.4f, -7f), 90f, 0.6f, FitAxis.Width, false);
            foreach (var p in new[] { new Vector3(-AtriumX + 0.9f, 0f, -AtriumZ + 0.9f), new Vector3(AtriumX - 0.9f, 0f, -AtriumZ + 0.9f), new Vector3(-AtriumX + 0.9f, 0f, AtriumZ - 3.4f), new Vector3(AtriumX - 0.9f, 0f, AtriumZ - 3.4f) })
                L2Prop("fiddleleaf_google", root, p, 0f, 2.2f);
            // A floor guide by the entrance: what is on each floor.
            var guide = Sign(root, "Floor Guide", new Vector3(-10.5f, 2.6f, D / 2f - 0.06f), 0f); // the backing is in front of the wall paint
            Panel(guide, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(3.4f, 2.6f), PanelSprite, PanelColor, 0.2f);
            PanelText("Title", guide, new Vector3(0f, 1f, 0f), "FLOOR GUIDE", 2.6f, new Vector2(3.2f, 0.45f)).color = new Color(1f, 0.85f, 0.25f);
            PanelText("Floors", guide, new Vector3(0f, -0.2f, 0f),
                "<color=#FFFFFF>ROOFTOP</color>  garden\n" +
                "<color=#FF9955>2nd  GYM</color>  basketball, glass bridge,\ntargets, climbing wall\n" +
                "<color=#77DD77>1st  RECESS</color>  playground,\nred light green light\n" +
                "<color=#66AAFF>HALL</color>  start, wardrobe, courses",
                1.7f, new Vector2(3.2f, 1.9f));

            // School posters.
            FloorSign(root, "NO FARTING IN CLASS!", new Vector3(W / 2f - 0.06f, 2.7f, -9.5f), new Color(1f, 0.45f, 0.4f), 90f);
            FloorSign(root, "WASH YOUR HANDS", new Vector3(4f, 2.7f, -D / 2f + 0.06f), new Color(0.45f, 0.8f, 1f), 180f);
            FloorSign(root, "LOCKERS", new Vector3(-W / 2f + 0.06f, 3.5f, 0f), new Color(0.75f, 0.75f, 0.8f), -90f);
            // The back office: bookcases, a desk with a globe and a chalkboard.
            V9Prop("bookcase_q", root, new Vector3(-20f, 0f, -D / 2f + 0.3f), 0f, 2.1f);
            V9Prop("bookcase_q", root, new Vector3(-17.5f, 0f, -D / 2f + 0.3f), 0f, 2.1f);
            PlaceModel("Assets/ThirdParty/PolyPizza/Chalkboard.fbx", root, new Vector3(-8f, 1f, -D / 2f + 0.05f), 0f, 3f, FitAxis.Width, false);
            var desk = V9Prop("desk_q", root, new Vector3(-8f, 0f, -16f), 180f, 1.4f, FitAxis.Width);
            if (desk != null) PlaceModel("Assets/ThirdParty/PolyPizza/Globe.fbx", root, new Vector3(-8.4f, WorldTop(desk), -16f), 0f, 0.35f, FitAxis.Height, false);
            // Obstacle courses in the back right.
            ObstacleCourses(env, new[] { 12f, 16.5f, 21f }, -7.5f, -19f);

            // In the atrium: the bouncy castle and trampolines, where you land if you fall from the bridge.
            var castle = new Vector3(0f, 0f, -1.5f);
            Climbable(V9Prop("bouncy", root, castle, 90f, 2.6f, FitAxis.Height, false));
            BounceZone(root, "Castle Bounce", castle + Vector3.up * 0.9f, new Vector3(3.2f, 0.6f, 1.9f), 10f);
            foreach (var t in new[] { new Vector3(-6.5f, 0f, -2.5f), new Vector3(6.5f, 0f, -2.5f), new Vector3(-6.5f, 0f, 1f), new Vector3(6.5f, 0f, 1f) })
            {
                var tramp = V9Prop("trampoline", root, t, 0f, 2.2f, FitAxis.Width, false);
                Paint(tramp, Mat("TrampolineMat", new Color(0.12f, 0.14f, 0.2f)));
                Climbable(tramp);
                BounceZone(root, "Trampoline Bounce", t + Vector3.up * 0.9f, new Vector3(1.8f, 0.5f, 1.8f), 9f);
            }
        }

        /// <summary>The 1st floor: the playground. Returns the play structure (a secret hides on top).</summary>
        static GameObject Recess(Transform env)
        {
            float W = LobbyW, D = LobbyD, y = Floor1;
            var root = new GameObject("Recess").transform;
            root.SetParent(env, false);
            float back = -D / 2f;
            var play = V9Prop("playstructure", root, new Vector3(-13f, y, back + 4.2f), 0f, 7.5f, FitAxis.Width, false);
            Climbable(play);
            Climbable(V9Prop("monkeybars", root, new Vector3(-3.5f, y, back + 4.6f), 90f, 2.2f, FitAxis.Height, false));
            var gym = V9Prop("junglegym", root, new Vector3(5f, y, back + 4f), 15f, 2.6f, FitAxis.Height, false);
            Paint(gym, Mat("GymMetal", new Color(0.9f, 0.3f, 0.2f), smoothness: 0.6f));
            Climbable(gym);
            var slide = V9Prop("slide_google", root, new Vector3(-W / 2f + 1.6f, y, back + 10f), 180f, 2.4f, FitAxis.Height, false);
            Paint(slide, Mat("SlideMetal", new Color(0.75f, 0.78f, 0.82f), smoothness: 0.8f));
            Climbable(slide);
            Climbable(V9Prop("tunnel_cat", root, new Vector3(12f, y, back + 4f), 30f, 2.8f, FitAxis.Longest, false));
            var swings = V9Prop("swingset", root, new Vector3(19f, y, back + 5f), 90f, 2.4f, FitAxis.Height, false);
            Paint(swings, Mat("SwingWood", new Color(0.55f, 0.35f, 0.2f)));
            Climbable(swings);
            // The front of the recess floor: trees in planters, benches and bins, like a school yard.
            var planter = Mat("Planter", new Color(0.55f, 0.42f, 0.3f));
            foreach (float x in new[] { -18f, -6f, 6f, 18f })
            {
                Prim(PrimitiveType.Cube, "Planter", root, new Vector3(x, y + 0.3f, 14f), new Vector3(1.6f, 0.6f, 1.6f), planter);
                PlaceModel("Assets/ThirdParty/PolyPizza/School/tree_q.fbx", root, new Vector3(x, y + 0.6f, 14f), 0f, 3.2f, FitAxis.Height, false);
                L2Prop("bench_quaternius", root, new Vector3(x + 2.4f, y, 14f), 90f, 1.6f, FitAxis.Width);
            }
            RedLightRoom(root);
            Model("trashcan", root, new Vector3(-12f, y, 18.5f), 0f, 0.7f);
            Model("trashcan", root, new Vector3(12f, y, 18.5f), 0f, 0.7f);
            return play;
        }

        /// <summary>The 2nd floor: the gym. Returns the top bleacher (a secret hides on it).</summary>
        static GameObject Gym(Transform env)
        {
            float W = LobbyW, D = LobbyD, y = Floor2;
            var root = new GameObject("Gym").transform;
            root.SetParent(env, false);
            // Each minigame has its own room in a side wing, with a door from the 2nd floor hallway.
            float wing = W / 2f - AtriumX, wingX = AtriumX + wing / 2f;
            var basket = new GameObject("Basketball Room").transform;
            basket.SetParent(root, false);
            BasketballCourt(basket, y, -W / 2f, 0f);
            RoomWall(basket, true, AtriumZ, -W / 2f, -AtriumX, y, Roof - 0.32f, (-wingX, 2f, 2.5f));
            RoomWall(basket, true, -AtriumZ, -W / 2f, -AtriumX, y, Roof - 0.32f);
            RoomWall(basket, false, -AtriumX - 0.15f, -AtriumZ, AtriumZ, y, Roof - 0.32f);
            FloorSign(basket, "BASKETBALL", new Vector3(-AtriumX + 0.06f, y + 2.6f, 0f), new Color(1f, 0.6f, 0.25f), -90f);
            FloorSign(basket, "BASKETBALL", new Vector3(-wingX, y + 3.1f, AtriumZ + 0.16f), new Color(1f, 0.6f, 0.25f), 180f);
            // Bleachers along the back wall of the basketball room: big steps to sit or climb on.
            var seat = Mat("Bleacher", new Color(0.3f, 0.45f, 0.85f));
            var seatLight = Mat("BleacherLight", new Color(0.45f, 0.6f, 0.95f));
            GameObject top = null;
            for (int i = 0; i < 3; i++)
                top = Prim(PrimitiveType.Cube, "Bleacher", basket, new Vector3(-16f, y + (i + 1) * 0.225f, -AtriumZ + 0.4f + (2 - i) * 0.6f), new Vector3(8f, (i + 1) * 0.45f, 0.6f), i % 2 == 0 ? seat : seatLight);
            GlassBridgeRoom(root, wingX);
            // A climbing wall on the back wall: colourful holds to climb with the hands, up to the ceiling.
            var holds = new[] { Mat("HoldRed", new Color(0.9f, 0.25f, 0.2f)), Mat("HoldYellow", new Color(1f, 0.8f, 0.2f)), Mat("HoldGreen", new Color(0.3f, 0.8f, 0.35f)), Mat("HoldBlue", new Color(0.25f, 0.5f, 0.95f)) };
            Prim(PrimitiveType.Cube, "Climbing Wall", root, new Vector3(0f, y + 2.35f, -D / 2f + 0.06f), new Vector3(10f, 4.7f, 0.1f), Mat("ClimbWall", new Color(0.75f, 0.7f, 0.65f)));
            var rng = new System.Random(7);
            for (float hy = y + 0.6f; hy < y + 4.5f; hy += 0.45f)
                for (float hx = -4.5f; hx <= 4.5f; hx += 0.9f)
                    Prim(PrimitiveType.Cube, "Hold", root, new Vector3(hx + (float)(rng.NextDouble() - 0.5) * 0.4f, hy + (float)(rng.NextDouble() - 0.5) * 0.15f, -D / 2f + 0.15f),
                        new Vector3(0.16f, 0.11f, 0.12f), holds[rng.Next(holds.Length)]).transform.localRotation = Quaternion.Euler(0f, 0f, rng.Next(90));
            // Vending machines and sofas in the front, a place to rest.
            L2Prop("vending_toastie", root, new Vector3(-20f, y, D / 2f - 0.6f), 180f, 1.9f);
            L2Prop("vending_toastie", root, new Vector3(-18.4f, y, D / 2f - 0.6f), 180f, 1.9f);
            Model("loungeSofa", root, new Vector3(-12f, y, 16f), 180f, 0.9f);
            TargetRoom(root);
            L2Prop("houseplant_quaternius", root, new Vector3(-15f, y, D / 2f - 0.8f), 0f, 0.9f);
            return top;
        }

        static void Rooftop(Transform env)
        {
            float y = Roof;
            var root = new GameObject("Rooftop").transform;
            root.SetParent(env, false);
            var planter = Mat("Planter", new Color(0.55f, 0.42f, 0.3f));
            var grass = Mat("RoofGrass", new Color(0.35f, 0.65f, 0.3f));
            foreach (var p in new[] { new Vector3(-18f, 0f, -15f), new Vector3(18f, 0f, -15f), new Vector3(-18f, 0f, 14f), new Vector3(18f, 0f, 14f), new Vector3(-16f, 0f, 0f), new Vector3(16f, 0f, 0f) })
            {
                Prim(PrimitiveType.Cube, "Roof Planter", root, new Vector3(p.x, y + 0.25f, p.z), new Vector3(3f, 0.5f, 3f), planter);
                NoCollider(Prim(PrimitiveType.Cube, "Roof Grass", root, new Vector3(p.x, y + 0.51f, p.z), new Vector3(2.8f, 0.02f, 2.8f), grass));
                PlaceModel("Assets/ThirdParty/PolyPizza/School/tree_q.fbx", root, new Vector3(p.x, y + 0.5f, p.z), 0f, 3.5f, FitAxis.Height, false);
            }
            foreach (float x in new[] { -10f, -4f, 4f, 10f })
            {
                L2Prop("bench_quaternius", root, new Vector3(x, y, 12f), 180f, 1.6f, FitAxis.Width);
                L2Prop("bench_quaternius", root, new Vector3(x, y, -12f), 0f, 1.6f, FitAxis.Width);
            }
        }

        // ---------- the minigames ----------

        /// <summary>A throwing range in the front right of the 2nd floor: press START, hit the targets that pop up with the balls.</summary>
        static void TargetRoom(Transform root)
        {
            float y = Floor2, top = Roof - 0.32f, x0 = 4f, x1 = LobbyW / 2f - 4f, z0 = 10.5f, z1 = LobbyD / 2f;
            var room = new GameObject("Target Room").transform;
            room.SetParent(root, false);
            RoomWall(room, true, z0, x0, x1, y, top, (x0 + 2f, 2f, 2.5f));
            RoomWall(room, false, x0, z0, z1, y, top);
            RoomWall(room, false, x1, z0, z1, y, top);
            FloorSign(room, "TARGETS", new Vector3(x0 + 2f, y + 3.1f, z0 - 0.16f), new Color(1f, 0.85f, 0.25f));
            // A counter to throw from, with the balls and the START button on it.
            var wood = Mat("RackWood", new Color(0.5f, 0.32f, 0.18f));
            float counterZ = 12.6f, cx = (x0 + x1) / 2f;
            Prim(PrimitiveType.Cube, "Counter", room, new Vector3(cx, y + 0.35f, counterZ), new Vector3(10f, 0.7f, 0.5f), wood);
            var balls = new Rigidbody[5];
            for (int i = 0; i < balls.Length; i++)
            {
                var pos = new Vector3(cx - 3f + i * 0.6f, y + 0.72f, counterZ);
                var ball = L2Prop("basketball_toastie", room, pos, 0f, 0.22f, FitAxis.Width, false);
                ball.name = "Target Ball " + (i + 1);
                GameObjectUtility.SetStaticEditorFlags(ball, 0);
                Paint(ball, Mat("DodgeBall", new Color(0.95f, 0.3f, 0.3f)));
                var sphere = ball.AddComponent<SphereCollider>();
                sphere.radius = 0.11f / ball.transform.lossyScale.x;
                sphere.center = ball.transform.InverseTransformPoint(pos + Vector3.up * 0.11f);
                balls[i] = MakeGrabbable(ball, false).GetComponent<Rigidbody>();
                balls[i].mass = 0.4f;
                balls[i].collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
            var start = new GameObject("Targets Start");
            start.transform.SetParent(room, false);
            start.transform.position = new Vector3(cx + 2.5f, y + 0.73f, counterZ);
            start.transform.localScale = new Vector3(0.36f, 0.06f, 0.2f);
            var button = PokeButton(start);
            button.touchMargin = 0.05f;
            var startVisual = Sign(room, "Targets Start Visual", new Vector3(cx + 2.5f, y + 0.706f, counterZ), 0f);
            startVisual.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Panel(startVisual, "Button", Vector3.zero, new Vector2(0.4f, 0.22f), ButtonSprite("green"), Color.white, 0.05f, 1);
            PanelText("Label", startVisual, new Vector3(0f, 0.008f, -0.004f), "START", 0.9f, new Vector2(0.38f, 0.2f)).textWrappingMode = TextWrappingModes.NoWrap;
            button.pressVisual = startVisual;

            // Six targets on posts at the far end (a red and white disc facing the counter); they fold down backwards.
            var red = Mat("TargetRed", new Color(0.9f, 0.2f, 0.2f));
            var white = Mat("CourtLine", new Color(0.95f, 0.95f, 0.9f));
            var post = Mat("BridgeSteel", new Color(0.3f, 0.32f, 0.36f), smoothness: 0.7f);
            var targets = new Transform[6];
            for (int i = 0; i < targets.Length; i++)
            {
                var t = new GameObject("Target " + (i + 1)).transform;
                t.SetParent(room, false);
                t.position = new Vector3(x0 + 1.8f + i * (x1 - x0 - 3.6f) / (targets.Length - 1), y, 18.2f + (i % 2) * 0.8f);
                float h = 0.9f + (i % 3) * 0.45f;
                NoCollider(Prim(PrimitiveType.Cylinder, "Post", t, Vector3.up * h / 2f, new Vector3(0.06f, h / 2f, 0.06f), post));
                var disc = Prim(PrimitiveType.Cylinder, "Disc", t, Vector3.up * (h + 0.3f), new Vector3(0.6f, 0.02f, 0.6f), red);
                disc.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                Object.DestroyImmediate(disc.GetComponent<Collider>());
                disc.AddComponent<BoxCollider>().size = new Vector3(1f, 5f, 1f); // 10 cm thick, so fast balls don't pass through
                var ring = Prim(PrimitiveType.Cylinder, "Bullseye", t, new Vector3(0f, h + 0.3f, -0.025f), new Vector3(0.3f, 0.005f, 0.3f), white);
                ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                NoCollider(ring);
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                foreach (Transform c in t) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
                targets[i] = t;
            }
            var range = room.gameObject.AddComponent<TargetRange>();
            range.targets = targets;
            range.balls = balls;
            range.startButton = button;
            var sign = Sign(room, "Targets Score", new Vector3(cx, y + 3.4f, z1 - 0.06f), 0f);
            Panel(sign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(3.6f, 1.1f), PanelSprite, PanelColor, 0.2f);
            range.scoreText = PanelText("Score", sign, Vector3.zero, "Press START", 2.6f, new Vector2(3.4f, 1f));
        }

        /// <summary>"Red light, green light" in the left wing of the 1st floor: run to the giant sloth while it looks away, freeze when it turns.</summary>
        static void RedLightRoom(Transform root)
        {
            float y = Floor1, top = Floor2 - 0.32f, x0 = -LobbyW / 2f, x1 = -AtriumX - 0.25f;
            var room = new GameObject("Red Light Room").transform;
            room.SetParent(root, false);
            RoomWall(room, true, AtriumZ, x0, x1, y, top, (-12f, 2f, 2.5f));
            RoomWall(room, true, -AtriumZ, x0, x1, y, top);
            RoomWall(room, false, -AtriumX - 0.15f, -AtriumZ, AtriumZ, y, top);
            FloorSign(room, "RED LIGHT, GREEN LIGHT", new Vector3(-AtriumX + 0.06f, y + 2.6f, 0f), new Color(1f, 0.45f, 0.4f), -90f);
            FloorSign(room, "RED LIGHT, GREEN LIGHT", new Vector3(-12f, y + 3.1f, AtriumZ + 0.16f), new Color(1f, 0.45f, 0.4f), 180f);
            // Start and finish lines painted on the floor.
            NoCollider(Prim(PrimitiveType.Cube, "Start Line", room, new Vector3(-12.5f, y + 0.006f, 0f), new Vector3(0.15f, 0.01f, 2f * AtriumZ - 0.4f), Mat("CourtLine", new Color(0.95f, 0.95f, 0.9f))));
            NoCollider(Prim(PrimitiveType.Cube, "Finish Line", room, new Vector3(-20.5f, y + 0.006f, 0f), new Vector3(0.15f, 0.01f, 2f * AtriumZ - 0.4f), Mat("HoldRed", new Color(0.9f, 0.25f, 0.2f))));

            // The "doll": a giant sloth on a stage at the end; yaw 0 looks at the wall, 180 at the players.
            var stage = new Vector3(-22.6f, y, 0f);
            Prim(PrimitiveType.Cylinder, "Doll Stage", room, stage + Vector3.up * 0.15f, new Vector3(2f, 0.15f, 2f), Mat("Bleacher", new Color(0.3f, 0.45f, 0.85f)));
            var pivot = new GameObject("Doll Base").transform;
            pivot.SetParent(room, false);
            pivot.SetPositionAndRotation(stage + Vector3.up * 0.3f, Quaternion.Euler(0f, -90f, 0f));
            var doll = new GameObject("Doll").transform;
            doll.SetParent(pivot, false);
            var sloth = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GuessWhoFarted/Models/Sloth/Sloth.prefab"), doll);
            var b = WorldBounds(sloth);
            sloth.transform.localScale *= 3f / b.size.y;
            b = WorldBounds(sloth);
            sloth.transform.position += new Vector3(pivot.position.x - b.center.x, pivot.position.y - b.min.y, pivot.position.z - b.center.z);
            var lamp = Prim(PrimitiveType.Sphere, "Light Lamp", room, new Vector3(-23.6f, y + 3.6f, 0f), Vector3.one * 0.5f, Mat("LampGreen", new Color(0.3f, 1f, 0.4f), emissive: true));
            NoCollider(lamp);

            var game = room.gameObject.AddComponent<RedLightGreenLight>();
            game.doll = doll;
            game.lamp = lamp.GetComponent<Renderer>();
            var start = new GameObject("Red Light Start").transform;
            start.SetParent(room, false);
            start.SetPositionAndRotation(new Vector3(-11.3f, y, 3.5f), Quaternion.Euler(0f, -90f, 0f));
            game.startSpot = start;
            game.playZone = new Bounds(new Vector3((x0 - 12.5f) / 2f, y + 1.5f, 0f), new Vector3(-12.5f - x0, 3f, 2f * AtriumZ)); // starts when you cross the start line
            game.finishZone = new Bounds(new Vector3(-22.25f, y + 1.5f, 0f), new Vector3(3.5f, 3f, 2f * AtriumZ));
            var sign = Sign(room, "Red Light Sign", new Vector3(-17f, y + 3.2f, -AtriumZ + 0.16f), 180f);
            Panel(sign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(4.4f, 1.2f), PanelSprite, PanelColor, 0.2f);
            game.statusText = PanelText("Status", sign, Vector3.zero, "Step in to play", 3f, new Vector2(4.2f, 1.1f));
        }

        /// <summary>A wall along X (at z = <paramref name="at"/>) or along Z (at x), from..to, y0..y1, with doors (centre, width, height).</summary>
        static void RoomWall(Transform root, bool alongX, float at, float from, float to, float y0, float y1, params (float c, float w, float h)[] doors)
        {
            var wall = Surface("plastered_wall_04", Mathf.Abs(to - from), y1 - y0, 2f, new Color(0.95f, 0.9f, 0.8f));
            void Piece(float a, float b, float bottom, float top)
            {
                if (b - a < 0.05f || top - bottom < 0.05f) return;
                float mid = (a + b) / 2f, h = top - bottom;
                Prim(PrimitiveType.Cube, "Room Wall", root, alongX ? new Vector3(mid, bottom + h / 2f, at) : new Vector3(at, bottom + h / 2f, mid),
                    alongX ? new Vector3(b - a, h, 0.2f) : new Vector3(0.2f, h, b - a), wall);
            }
            float cursor = from;
            foreach (var (c, w, h) in doors)
            {
                Piece(cursor, c - w / 2f, y0, y1);
                Piece(c - w / 2f, c + w / 2f, y0 + h, y1);
                cursor = c + w / 2f;
            }
            Piece(cursor, to, y0, y1);
        }

        /// <summary>The glass bridge room: the right wing, two floors high. You cross on the 2nd floor; a wrong glass drops you 5 m into a foam pit on the 1st floor.</summary>
        static void GlassBridgeRoom(Transform root, float x)
        {
            float y = Floor2, top = Roof - 0.32f, x0 = AtriumX + 0.25f, x1 = LobbyW / 2f;
            var room = new GameObject("Glass Bridge Room").transform;
            room.SetParent(root, false);
            // Walls: doors to the start (front) and from the goal (back) on the 2nd floor, and a way out of the pit on the 1st floor.
            RoomWall(room, true, AtriumZ, x0, x1, Floor1, y, (x, 2f, 2.5f));
            RoomWall(room, true, AtriumZ, x0, x1, y, top, (x, 2f, 2.5f));
            RoomWall(room, true, -AtriumZ, x0, x1, Floor1, top);
            RoomWall(room, true, -AtriumZ, x0, x1, y, top, (x, 2f, 2.5f));
            RoomWall(room, false, AtriumX + 0.15f, -AtriumZ, AtriumZ, Floor1, top);
            FloorSign(room, "GLASS BRIDGE", new Vector3(AtriumX - 0.06f, y + 2.6f, 0f), new Color(0.6f, 0.9f, 1f), 90f);
            FloorSign(room, "GLASS BRIDGE", new Vector3(x, y + 3.1f, AtriumZ + 0.16f), new Color(0.6f, 0.9f, 1f), 180f);
            FloorSign(room, "EXIT", new Vector3(x, Floor1 + 3.1f, AtriumZ - 0.16f), new Color(0.5f, 1f, 0.5f));
            // Start and goal platforms at both ends.
            var deck = Surface("wood_floor", x1 - x0, 1.5f, 2.5f, Color.white);
            Prim(PrimitiveType.Cube, "Bridge Start", room, new Vector3((x0 + x1) / 2f, y - 0.15f, AtriumZ - 0.75f), new Vector3(x1 - x0, 0.3f, 1.5f), deck);
            Prim(PrimitiveType.Cube, "Bridge End", room, new Vector3((x0 + x1) / 2f, y - 0.15f, -AtriumZ + 0.75f), new Vector3(x1 - x0, 0.3f, 1.5f), deck);
            // The foam pit at the bottom.
            Prim(PrimitiveType.Cube, "Foam Pit", room, new Vector3((x0 + x1) / 2f, Floor1 + 0.2f, 0f), new Vector3(x1 - x0, 0.4f, 2f * AtriumZ - 0.2f), Mat("FoamBlue", new Color(0.3f, 0.5f, 0.95f)));
            var foam = new[] { Mat("HoldRed", new Color(0.9f, 0.25f, 0.2f)), Mat("HoldYellow", new Color(1f, 0.8f, 0.2f)), Mat("HoldGreen", new Color(0.3f, 0.8f, 0.35f)) };
            var rng = new System.Random(3);
            for (int i = 0; i < 70; i++)
            {
                var cube = Prim(PrimitiveType.Cube, "Foam", room, new Vector3(Mathf.Lerp(x0 + 0.4f, x1 - 0.4f, (float)rng.NextDouble()), Floor1 + 0.5f, Mathf.Lerp(-AtriumZ + 0.5f, AtriumZ - 0.5f, (float)rng.NextDouble())),
                    Vector3.one * 0.45f, foam[rng.Next(foam.Length)]);
                cube.transform.localRotation = Quaternion.Euler(rng.Next(30), rng.Next(360), rng.Next(30));
                NoCollider(cube);
            }
            GlassBridgeGame(room, x, y);
        }

        static void GlassBridgeGame(Transform root, float cx, float y)
        {
            var bridge = new GameObject("Glass Bridge").transform;
            bridge.SetParent(root, false);
            const int rows = 8;
            float start = AtriumZ - 1.5f, rowLength = 2f * start / rows;
            var glass = Mat("BridgeGlass", new Color(0.6f, 0.85f, 1f, 0.35f), smoothness: 0.95f, transparent: true);
            var steel = Mat("BridgeSteel", new Color(0.3f, 0.32f, 0.36f), smoothness: 0.7f);
            var left = new Renderer[rows];
            var right = new Renderer[rows];
            for (int i = 0; i < rows; i++)
            {
                float z = start - (i + 0.5f) * rowLength;
                left[i] = Prim(PrimitiveType.Cube, "Glass L" + (i + 1), bridge, new Vector3(cx - 0.65f, y - 0.03f, z), new Vector3(1.05f, 0.05f, rowLength - 0.25f), glass).GetComponent<Renderer>();
                right[i] = Prim(PrimitiveType.Cube, "Glass R" + (i + 1), bridge, new Vector3(cx + 0.65f, y - 0.03f, z), new Vector3(1.05f, 0.05f, rowLength - 0.25f), glass).GetComponent<Renderer>();
            }
            // Steel frame: looks only, no colliders (you can't walk on it).
            foreach (float dx in new[] { -1.22f, 0f, 1.22f })
                NoCollider(Prim(PrimitiveType.Cube, "Bridge Beam", bridge, new Vector3(cx + dx, y - 0.09f, 0f), new Vector3(0.06f, 0.06f, 2f * start), steel));

            var game = bridge.gameObject.AddComponent<GlassBridge>();
            game.leftPanels = left;
            game.rightPanels = right;
            game.goalZone = new Bounds(new Vector3(cx, y + 0.75f, -AtriumZ + 0.75f), new Vector3(2f * (LobbyW / 2f - cx), 1.5f, 1.5f));
            NoCollider(Prim(PrimitiveType.Cube, "Bridge Goal", bridge, new Vector3(cx, y + 0.01f, -AtriumZ + 0.75f), new Vector3(2.4f, 0.02f, 1.3f), Mat("GoalGold", new Color(1f, 0.78f, 0.2f), emissive: true)));

            var sign = Sign(bridge, "Glass Bridge Sign", new Vector3(cx, y + 3.4f, -AtriumZ + 0.16f), 180f);
            Panel(sign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(3.4f, 1.1f), PanelSprite, PanelColor, 0.2f);
            var title = PanelText("Title", sign, new Vector3(0f, 0.22f, 0f), "GLASS BRIDGE", 3f, new Vector2(3.2f, 0.5f));
            title.color = new Color(0.6f, 0.9f, 1f);
            game.statusText = PanelText("Status", sign, new Vector3(0f, -0.25f, 0f), "One glass of each pair breaks!", 1.6f, new Vector2(3.2f, 0.45f));
        }

        static void BasketballCourt(Transform court, float y, float wallX, float hoopZ)
        {
            Prim(PrimitiveType.Cube, "Court Paint", court, new Vector3(wallX + 6.5f, y + 0.005f, hoopZ), new Vector3(10f, 0.01f, 8.5f), Mat("CourtOrange", new Color(0.85f, 0.45f, 0.18f)));
            NoCollider(Prim(PrimitiveType.Cylinder, "Court Circle", court, new Vector3(wallX + 3.2f, y + 0.008f, hoopZ), new Vector3(3.6f, 0.002f, 3.6f), Mat("CourtLine", new Color(0.95f, 0.95f, 0.9f))));
            NoCollider(Prim(PrimitiveType.Cylinder, "Court Key", court, new Vector3(wallX + 3.2f, y + 0.009f, hoopZ), new Vector3(3.4f, 0.002f, 3.4f), Mat("CourtOrange", new Color(0.85f, 0.45f, 0.18f))));

            // Backboard on the wall, the hoop ("Basket ball and hoop" by Armory_3D, public domain) in front of it.
            float ringY = y + 2.2f;
            Prim(PrimitiveType.Cube, "Backboard", court, new Vector3(wallX + 0.45f, ringY + 0.45f, hoopZ), new Vector3(0.06f, 1.05f, 1.8f), Mat("Backboard", new Color(0.95f, 0.95f, 0.95f)));
            NoCollider(Prim(PrimitiveType.Cube, "Backboard Square", court, new Vector3(wallX + 0.485f, ringY + 0.3f, hoopZ), new Vector3(0.01f, 0.45f, 0.6f), Mat("HoldRed", new Color(0.9f, 0.25f, 0.2f))));
            Prim(PrimitiveType.Cube, "Backboard Arm", court, new Vector3(wallX + 0.22f, ringY + 0.3f, hoopZ), new Vector3(0.45f, 0.12f, 0.12f), Mat("BridgeSteel", new Color(0.3f, 0.32f, 0.36f), smoothness: 0.7f));
            var ringCenter = new Vector3(wallX + 0.95f, ringY, hoopZ);
            var hoop = L2Prop("hoop_armory", court, ringCenter, 0f, 0.6f, FitAxis.Width, false);
            if (hoop != null)
            {
                hoop.transform.position += Vector3.up * (ringY - WorldBounds(hoop).max.y); // the ring is the model's top
                GameObjectUtility.SetStaticEditorFlags(hoop, 0);
            }
            var scoreZone = new GameObject("Basket Score Zone");
            scoreZone.transform.SetParent(court, false);
            scoreZone.transform.position = ringCenter + Vector3.down * 0.15f;
            scoreZone.layer = 2; // Ignore Raycast: the hands go through it
            var zone = scoreZone.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(0.36f, 0.2f, 0.36f);
            var hoopGame = scoreZone.AddComponent<BasketballHoop>();
            var center = new GameObject("Ring Center").transform;
            center.SetParent(court, false);
            center.position = ringCenter;
            hoopGame.ringCenter = center;

            var scoreSign = Sign(court, "Basket Score", new Vector3(wallX + 0.06f, ringY + 1.6f, hoopZ), -90f);
            Panel(scoreSign, "Backing", new Vector3(0f, 0f, 0.02f), new Vector2(2f, 0.9f), PanelSprite, PanelColor, 0.15f);
            hoopGame.scoreText = PanelText("Score", scoreSign, Vector3.zero, "SCORE 0\nBEST 0", 2.4f, new Vector2(1.9f, 0.8f));

            // Three balls on a low rack ("Basket Ball" by J-Toastie, CC-BY 3.0).
            float rackX = wallX + 7f;
            Prim(PrimitiveType.Cube, "Ball Rack", court, new Vector3(rackX, y + 0.25f, hoopZ), new Vector3(0.5f, 0.5f, 1.6f), Mat("RackWood", new Color(0.5f, 0.32f, 0.18f)));
            var balls = new Rigidbody[3];
            for (int i = 0; i < balls.Length; i++)
            {
                var pos = new Vector3(rackX, y + 0.52f, hoopZ + (i - 1) * 0.5f);
                var ball = L2Prop("basketball_toastie", court, pos, 0f, 0.24f, FitAxis.Width, false);
                ball.name = "Basketball " + (i + 1);
                GameObjectUtility.SetStaticEditorFlags(ball, 0);
                var sphere = ball.AddComponent<SphereCollider>();
                sphere.radius = 0.12f / ball.transform.lossyScale.x;
                sphere.center = ball.transform.InverseTransformPoint(pos + Vector3.up * 0.12f);
                sphere.material = new PhysicsMaterial("BallBounce") { bounciness = 0.75f, bounceCombine = PhysicsMaterialCombine.Maximum, dynamicFriction = 0.5f };
                balls[i] = MakeGrabbable(ball, false).GetComponent<Rigidbody>();
                balls[i].mass = 0.6f;
                balls[i].collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
            hoopGame.balls = balls;
        }
    }
}
