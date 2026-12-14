using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GuessWhoFarted.EditorTools
{
    /// <summary>
    /// Looks downloaded from the internet: Kenney UI Pack sprites (rounded, see-through panels and buttons),
    /// Kenney Input Prompts (keyboard keys, Quest buttons), Poly Haven textures (floors, walls, ceilings)
    /// and Poly Pizza props.
    /// </summary>
    public static partial class DemoBuilder
    {
        const string UiPack = "Assets/ThirdParty/Kenney/UIPack/";
        const string Prompts = "Assets/ThirdParty/Kenney/InputPrompts/";
        const string PolyHaven = "Assets/ThirdParty/PolyHaven/";
        const string PolyPizza = "Assets/ThirdParty/PolyPizza/";
        const int PlayerHeadLayer = 11;
        /// <summary>Turn that makes the Poly Pizza wall props (board, clock, corkboard) face -Z.</summary>
        const float BoardYaw = 180f;

        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        // ---------- sprites ----------

        /// <summary>Imports a PNG as a sprite (9-sliced when a border is given) and returns it.</summary>
        static Sprite UiSprite(string path, float borderPx = 0f)
        {
            if (Sprites.TryGetValue(path, out var cached)) return cached;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogError("Missing sprite " + path); return null; }
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 100f;
            settings.spriteBorder = new Vector4(borderPx, borderPx, borderPx, borderPx);
            settings.mipmapEnabled = true;
            settings.filterMode = FilterMode.Trilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.alphaIsTransparency = true;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Sprites[path] = sprite;
            return sprite;
        }

        static Sprite PanelSprite => UiSprite(UiPack + "panel.png", 24f);
        static Sprite ButtonSprite(string color) => UiSprite(UiPack + "button_" + color + ".png", 30f);
        static Sprite PromptSprite(string name) => UiSprite(Prompts + name + ".png");

        static Material spriteMaterial;
        static Material SpriteMaterial()
        {
            if (spriteMaterial != null) return spriteMaterial;
            string path = $"{Gen}/M_UISprite.mat";
            spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (spriteMaterial == null)
            {
                spriteMaterial = new Material(shader);
                AssetDatabase.CreateAsset(spriteMaterial, path);
            }
            spriteMaterial.shader = shader;
            EditorUtility.SetDirty(spriteMaterial);
            return spriteMaterial;
        }

        /// <summary>
        /// A rounded, sliced sprite panel facing -Z (like the text), <paramref name="size"/> in the parent's units.
        /// <paramref name="corner"/> is the size of the rounded corners in the same units.
        /// </summary>
        static SpriteRenderer Panel(Transform parent, string name, Vector3 localPosition, Vector2 size, Sprite sprite, Color color, float corner, int order = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            float borderUnits = Mathf.Max(1f, sprite.border.x) / sprite.pixelsPerUnit;
            float k = corner / borderUnits;
            go.transform.localScale = Vector3.one * k;
            sr.size = size / k;
            sr.color = color;
            sr.sharedMaterial = SpriteMaterial();
            sr.sortingOrder = order;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            return sr;
        }

        /// <summary>A plain (not sliced) sprite icon, <paramref name="size"/> wide.</summary>
        static SpriteRenderer Icon(Transform parent, string name, Vector3 localPosition, Sprite sprite, float size, int order = 3)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            float w = sprite.bounds.size.x;
            go.transform.localScale = Vector3.one * (size / Mathf.Max(w, 0.0001f));
            sr.sharedMaterial = SpriteMaterial();
            sr.sortingOrder = order;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            return sr;
        }

        static readonly Color PanelColor = new Color(0.07f, 0.09f, 0.14f, 0.78f);

        // ---------- textures ----------

        static Texture2D Tex(string path, bool normal)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogError("Missing texture " + path); return null; }
            bool dirty = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type) { importer.textureType = type; dirty = true; }
            if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A Poly Haven surface (diffuse + normal map) repeated every <paramref name="repeat"/> metres over a w x h face.</summary>
        static Material Surface(string id, float w, float h, float repeat, Color tint, float glow = 0f)
        {
            string name = $"{id}_{w:0.##}x{h:0.##}";
            if (Mats.TryGetValue(name, out var cached)) return cached;
            string path = $"{Gen}/Surfaces/M_{name}.mat";
            System.IO.Directory.CreateDirectory($"{Gen}/Surfaces");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", Tex($"{PolyHaven}{id}_diff_1k.jpg", false));
            mat.SetTexture("_BumpMap", Tex($"{PolyHaven}{id}_nor_gl_1k.jpg", true));
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(0.1f, w / repeat), Mathf.Max(0.1f, h / repeat)));
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", 0.15f);
            if (glow > 0f)
            {
                // Ceilings face away from the lights and would look nearly black: draw them unlit, brightened.
                mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
                mat.SetColor("_BaseColor", new Color(tint.r * glow, tint.g * glow, tint.b * glow, 1f));
            }
            EditorUtility.SetDirty(mat);
            Mats[name] = mat;
            return mat;
        }

        /// <summary>The look of a room: textures for walls, floor and ceiling.</summary>
        class RoomLook
        {
            public string wall, floor, ceiling;
            public float wallRepeat = 2.5f, floorRepeat = 2f, ceilingRepeat = 1.2f;
            public Color wallTint = Color.white, floorTint = Color.white, ceilingTint = Color.white;
            public Material Wall(float w, float h) => Surface(wall, w, h, wallRepeat, wallTint);
            public Material Floor(float w, float d) => Surface(floor, w, d, floorRepeat, floorTint);
            public Material Ceiling(float w, float d) => Surface(ceiling, w, d, ceilingRepeat, ceilingTint, 1.5f);
        }

        /// <summary>An opening in the back wall (-Z): x from -halfWidth to halfWidth, y from bottom to top.</summary>
        class WallOpening
        {
            public float halfWidth, bottom, top;
        }

        /// <summary>
        /// Floor, ceiling and four walls (each a box, textured to scale). Optional window openings on the right wall (+X)
        /// and one opening in the back (-Z) or front (+Z) wall.
        /// </summary>
        static void TexturedRoom(Transform parent, float w, float d, float h, RoomLook look, float[] windowZsOnRightWall,
                                 WallOpening backOpening = null, WallOpening frontOpening = null, bool frontWall = true)
        {
            Prim(PrimitiveType.Cube, "Floor", parent, new Vector3(0f, -0.05f, 0f), new Vector3(w, 0.1f, d), look.Floor(w, d));
            Prim(PrimitiveType.Cube, "Ceiling", parent, new Vector3(0f, h + 0.05f, 0f), new Vector3(w, 0.1f, d), look.Ceiling(w, d));
            if (frontWall) EndWall(parent, "Wall Front", d / 2f + 0.05f, w, h, look, frontOpening);
            EndWall(parent, "Wall Back", -d / 2f - 0.05f, w, h, look, backOpening);
            Prim(PrimitiveType.Cube, "Wall Left", parent, new Vector3(-w / 2f - 0.05f, h / 2f, 0f), new Vector3(0.1f, h, d), look.Wall(d, h));

            float x = w / 2f + 0.05f;
            if (windowZsOnRightWall == null)
            {
                Prim(PrimitiveType.Cube, "Wall Right", parent, new Vector3(x, h / 2f, 0f), new Vector3(0.1f, h, d), look.Wall(d, h));
                return;
            }
            const float sill = 1.0f, top = 2.2f, half = 0.6f;
            Prim(PrimitiveType.Cube, "Wall Right Low", parent, new Vector3(x, sill / 2f, 0f), new Vector3(0.1f, sill, d), look.Wall(d, sill));
            Prim(PrimitiveType.Cube, "Wall Right High", parent, new Vector3(x, (top + h) / 2f, 0f), new Vector3(0.1f, h - top, d), look.Wall(d, h - top));
            float z0 = -d / 2f;
            foreach (float wz in windowZsOnRightWall)
            {
                float z1 = wz - half;
                if (z1 > z0) Prim(PrimitiveType.Cube, "Wall Right Pillar", parent, new Vector3(x, (sill + top) / 2f, (z0 + z1) / 2f), new Vector3(0.1f, top - sill, z1 - z0), look.Wall(z1 - z0, top - sill));
                z0 = wz + half;
            }
            if (d / 2f > z0) Prim(PrimitiveType.Cube, "Wall Right Pillar", parent, new Vector3(x, (sill + top) / 2f, (z0 + d / 2f) / 2f), new Vector3(0.1f, top - sill, d / 2f - z0), look.Wall(d / 2f - z0, top - sill));
        }

        static void EndWall(Transform parent, string name, float z, float w, float h, RoomLook look, WallOpening hole)
        {
            if (hole == null)
            {
                Prim(PrimitiveType.Cube, name, parent, new Vector3(0f, h / 2f, z), new Vector3(w, h, 0.1f), look.Wall(w, h));
                return;
            }
            float side = w / 2f - hole.halfWidth;
            Prim(PrimitiveType.Cube, name + " Left", parent, new Vector3(-(hole.halfWidth + side / 2f), h / 2f, z), new Vector3(side, h, 0.1f), look.Wall(side, h));
            Prim(PrimitiveType.Cube, name + " Right", parent, new Vector3(hole.halfWidth + side / 2f, h / 2f, z), new Vector3(side, h, 0.1f), look.Wall(side, h));
            Prim(PrimitiveType.Cube, name + " Low", parent, new Vector3(0f, hole.bottom / 2f, z), new Vector3(hole.halfWidth * 2f, hole.bottom, 0.1f), look.Wall(hole.halfWidth * 2f, hole.bottom));
            Prim(PrimitiveType.Cube, name + " High", parent, new Vector3(0f, (hole.top + h) / 2f, z), new Vector3(hole.halfWidth * 2f, h - hole.top, 0.1f), look.Wall(hole.halfWidth * 2f, h - hole.top));
        }

        // ---------- props from Poly Pizza ----------

        /// <summary>Like <see cref="Model"/>, for any FBX path.</summary>
        static GameObject Prop(string fbx, Transform parent, Vector3 position, float yaw, float size, FitAxis fit = FitAxis.Height, bool collider = true)
        {
            return PlaceModel(PolyPizza + fbx + ".fbx", parent, position, yaw, size, fit, collider);
        }

        // ---------- mirror ----------

        /// <summary>A wall mirror (see <see cref="MirrorCamera"/>). <paramref name="yaw"/> turns its front (+Z) into the room.</summary>
        static void Mirror(Transform parent, Vector3 center, float yaw, float width, float height)
        {
            var root = new GameObject("Mirror").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));

            // Frame: a rounded panel just behind the glass
            var frame = Panel(root, "Frame", new Vector3(0f, 0f, -0.01f), new Vector2(width + 0.16f, height + 0.16f), PanelSprite, new Color(0.55f, 0.4f, 0.25f), 0.08f);
            frame.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Glass";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the quad's visible side faces +Z (the room)
            quad.transform.localScale = new Vector3(width, height, 1f);
            string matPath = $"{Gen}/M_Mirror.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = Shader.Find("Universal Render Pipeline/Unlit");
            mat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f)); // turned around, so flip it back
            mat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
            EditorUtility.SetDirty(mat);
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;

            var camGo = new GameObject("MirrorCamera");
            camGo.transform.SetParent(root, false);
            var cam = camGo.AddComponent<Camera>();
            cam.depth = -10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.6f, 0.6f, 0.65f);
            cam.allowMSAA = true;

            var mirror = root.gameObject.AddComponent<MirrorCamera>();
            mirror.width = width;
            mirror.height = height;
            mirror.mirrorCamera = cam;
            mirror.surface = r;
            mirror.cullingMask = ~0;
        }

        /// <summary>Distance along +Z from a point to the first surface of <paramref name="target"/> (its real mesh, not its box).</summary>
        static float SurfaceZ(GameObject target, Vector3 from, float fallback)
        {
            var temp = new List<MeshCollider>();
            foreach (var mf in target.GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                temp.Add(mc);
            }
            Physics.SyncTransforms();
            float z = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(from, Vector3.forward, 20f))
                if (hit.collider is MeshCollider mc && temp.Contains(mc)) z = Mathf.Min(z, hit.point.z);
            foreach (var mc in temp) Object.DestroyImmediate(mc);
            return z == float.MaxValue ? fallback : z;
        }

        // ---------- sounds ----------

        const string SoundsDir = "Assets/ThirdParty/Sounds/";

        static AudioClip Sound(string file)
        {
            string path = SoundsDir + file;
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { Debug.LogError("Missing sound " + path); return null; }
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        /// <summary>Resources/SoundBank.asset with all the downloaded sounds (credits in Assets/ThirdParty/Sounds/CREDITS.txt).</summary>
        static void BuildSoundBank()
        {
            const string dir = Root + "/Resources";
            System.IO.Directory.CreateDirectory(dir);
            string path = dir + "/SoundBank.asset";
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(path);
            if (bank == null) { bank = ScriptableObject.CreateInstance<SoundBank>(); AssetDatabase.CreateAsset(bank, path); }
            // One simple sound for each thing (esti): a cartoon fart made for the game and one short cough.
            bank.farts = new[] { Sound("Farts/mixkit_cartoon_fart.mp3") }; // v20: a real cartoon fart (esti)
            bank.coughs = new[] { Sound("Coughs/cough_03.wav") };
            bank.rulerHits = new[] { Sound("Effects/ruler_02.wav"), Sound("Effects/ruler_03.wav"), Sound("Effects/ruler_04.wav"), Sound("Effects/ruler_05.wav") };
            bank.spray = Sound("Effects/spray.wav");
            bank.click = Sound("Effects/click.ogg");
            bank.correct = Sound("Effects/correct.ogg");
            bank.wrong = Sound("Effects/wrong.ogg");
            bank.bell = Sound("Effects/bell.ogg");
            bank.squishes = new[] { Sound("Fury/oga_squish_02.mp3"), Sound("Fury/oga_squishsplat_impact.mp3"), Sound("Fury/oga_squishpop.mp3") };
            bank.furyMusic = Sound("Fury/mixkit_epical_drums_01.mp3");
            bank.glassBreak = Sound("Lobby/oga_glass_breaking.wav");
            bank.screams = new[] { Sound("Fury/oga_aw01.ogg"), Sound("Fury/oga_aw03.ogg"), Sound("Fury/oga_aw05.ogg"), Sound("Fury/oga_wscream_2.ogg") };
            // Music is long: stream it instead of keeping ~9 MB decompressed in memory.
            var music = (AudioImporter)AssetImporter.GetAtPath(SoundsDir + "Fury/mixkit_epical_drums_01.mp3");
            var ms = music.defaultSampleSettings;
            ms.loadType = AudioClipLoadType.Streaming;
            music.defaultSampleSettings = ms;
            music.SaveAndReimport();
            bank.window = Sound("Effects/window.ogg");
            bank.deskSlap = Sound("Effects/desk_slap.ogg");
            EditorUtility.SetDirty(bank);
        }

        // ---------- text on panels ----------

        /// <summary>Text drawn after (on top of) panels and sprites.</summary>
        static TextMeshPro PanelText(string name, Transform parent, Vector3 localPosition, string content, float fontSize, Vector2 area)
        {
            var t = Text(name, parent, localPosition, content, fontSize, area);
            t.sortingOrder = 5;
            return t;
        }
    }
}
