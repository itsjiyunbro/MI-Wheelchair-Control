using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using P = EEGWheelchairSimulator.Editor.ConvergenceHallClassroomProps;

namespace EEGWheelchairSimulator.Editor
{
    public static class ConvergenceHallUpperFloorHelpers
    {
        public const float H = 2.85f;
        public const float StoreyRise = 4.50f;
        public const float UpperStoreyRise = 3.70f;
        public const string Mats = "Assets/Art/Materials/ConvergenceHall/";

        public struct R
        {
            public float u0, v0, u1, v1;
            public R(float a, float b, float c, float d) { u0 = a; v0 = b; u1 = c; v1 = d; }
            public bool Contains(float u, float v) => u > u0 + .0001f && u < u1 - .0001f && v > v0 + .0001f && v < v1 - .0001f;
        }

        public static Material white, navy, black, silver, stone, tile, wood, concrete, mint, glass, frostedGlass, lamp, red, green, brick, stairTile, yellow;
        public static Material contBlue, contGray, contNavy, contWhite, meshCeil, chairOak, chairCream, steelDoor;
        public static Font font;
        public static int obstacle;

        public static Vector3 At(float u, float v, float h = 0) => new Vector3(-v, h, -u);
        public static Vector3 World(Transform floor, float u, float v, float h = 0) => floor.TransformPoint(At(u, v, h));

        public static Material Surface(string name, Color color, string texture = null, float repeat = .6f)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");
            if (!m)
            {
                var shader = Shader.Find("ConvergenceHall/Lounge Matte Surface");
                if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, Mats + name + ".mat");
            }
            m.SetColor("_BaseColor", color);
            if (m.HasProperty("_TextureMetres")) m.SetFloat("_TextureMetres", repeat);
            if (m.HasProperty("_BaseMap"))
                m.SetTexture("_BaseMap", texture == null ? Texture2D.whiteTexture : AssetDatabase.LoadAssetAtPath<Texture2D>(Mats + texture + ".asset"));
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void LoadMaterials()
        {
            white = Surface("1F_WhitePaint", new Color(.91f, .91f, .88f));
            navy = Surface("1F_NavySlat", new Color(.032f, .052f, .10f));
            black = Surface("1F_Charcoal", new Color(.035f, .039f, .043f));
            silver = Surface("1F_SatinAluminium", new Color(.64f, .66f, .66f));
            stone = Surface("1F_SpeckledStone", Color.white, "MeasuredSpeckledStoneTexture");
            tile = Surface("1F_GrayTile", new Color(1.12f, 1.10f, 1.05f), "MeasuredGrayFloorTileTexture");
            wood = Surface("1F_Oak", new Color(1.13f, 1.08f, 1), "BluebellOakTexture", 1.4f);
            concrete = Surface("1F_Concrete", new Color(.79f, .80f, .77f), "B112ConcreteGrain", 2.4f);
            mint = Surface("1F_PrivacyFilm", new Color(.57f, .72f, .68f));
            frostedGlass = Surface("1F_FrostedExitGlass", new Color(.74f, .81f, .79f));
            glass = AssetDatabase.LoadAssetAtPath<Material>(Mats + "ClearCorridorGlass.mat")
                 ?? AssetDatabase.LoadAssetAtPath<Material>(Mats + "BluebellRailGlass.mat");
            lamp = Surface("1F_LampDiffuser", new Color(.98f, .98f, .95f));
            red = Surface("1F_ExtinguisherRed", new Color(.64f, .035f, .03f));
            green = Surface("1F_ExitGreen", new Color(.025f, .38f, .23f));
            brick = Surface("3F_BrickMasonry", Color.white, EnsureBrickTexture(), .9f);
            stairTile = AssetDatabase.LoadAssetAtPath<Material>(Mats + "StairTile.mat") ?? tile;
            yellow = AssetDatabase.LoadAssetAtPath<Material>(Mats + "TactileYellow.mat") ?? Surface("TactileYellow", new Color(.85f, .68f, .12f));

            contBlue = Surface("2F_ContainerBlue", new Color(.11f, .22f, .62f));
            contGray = Surface("2F_ContainerGray", new Color(.52f, .54f, .56f));
            contNavy = Surface("2F_ContainerNavy", new Color(.09f, .12f, .32f));
            contWhite = Surface("2F_ContainerWhite", new Color(.88f, .89f, .88f));
            meshCeil = Surface("2F_MeshCeiling", new Color(.18f, .19f, .20f));
            chairOak = Surface("2F_ChairOak", new Color(.58f, .40f, .22f));
            chairCream = Surface("2F_ChairCream", new Color(.86f, .84f, .78f));
            steelDoor = Surface("3F_SteelDoorGray", new Color(.68f, .70f, .72f));

            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/ConvergenceHall/NotoSansCJKkr-Regular.otf");
            if (!font) throw new Exception("NotoSansCJKkr-Regular.otf missing.");
            obstacle = LayerMask.NameToLayer("WheelchairObstacle");
            if (obstacle < 0) throw new Exception("WheelchairObstacle layer missing.");
        }

        static string EnsureBrickTexture()
        {
            const string texName = "BrickMasonryTexture";
            string path = Mats + texName + ".asset";
            const int w = 128, h = 128;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? new Texture2D(w, h, TextureFormat.RGBA32, true);
            var mortar = new Color(.64f, .61f, .57f, 1f);
            var palette = new[] { new Color(.48f, .21f, .15f), new Color(.42f, .18f, .13f), new Color(.53f, .24f, .17f), new Color(.45f, .20f, .14f) };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int row = x / 16, rx = x % 16;
                    int yOff = (row % 2) * 16;
                    int ry = (y + yOff) % 32, col = ((y + yOff) / 32) % 4;
                    bool isMortar = rx < 2 || ry < 2;
                    if (isMortar) tex.SetPixel(x, y, mortar);
                    else
                    {
                        float grain = (((x * 13 + y * 29) & 15) - 7) * .003f;
                        var b = palette[(row * 3 + col) & 3];
                        tex.SetPixel(x, y, new Color(b.r + grain, b.g + grain * .6f, b.b + grain * .5f, 1f));
                    }
                }
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            if (!AssetDatabase.Contains(tex)) AssetDatabase.CreateAsset(tex, path);
            else EditorUtility.SetDirty(tex);
            return texName;
        }

        public static Transform Box(Transform p, string n, Vector3 at, Vector3 size, Material m, bool collision = false)
        {
            var t = P.Box(p, n, at, size, m);
            if (collision) { t.gameObject.AddComponent<BoxCollider>(); t.gameObject.layer = obstacle; }
            if (m == glass) t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        public static Transform Rect(Transform p, string n, R r, float y, float thick, Material m, bool collision = false)
            => Box(p, n, At((r.u0 + r.u1) / 2, (r.v0 + r.v1) / 2, y), new Vector3(r.v1 - r.v0, thick, r.u1 - r.u0), m, collision);

        public static void Label(Transform p, string n, string value, Vector3 at, Vector2 size, Color color, int fontSize = 60, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = new GameObject(n, typeof(RectTransform), typeof(Canvas), typeof(Text)).transform;
            t.SetParent(p, false);
            t.localPosition = at;
            t.localScale = Vector3.one * .001f;
            ((RectTransform)t).sizeDelta = size / .001f;
            t.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var text = t.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = fontSize;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
        }

        public static Transform Face(Transform p, string name, Vector3 centre, float yaw)
        {
            var g = P.Group(p, name);
            g.localPosition = centre;
            g.localRotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }

        public static void Panel(Transform g, string name, float a, float b, bool glazed, Material solid = null, bool frosted = false)
        {
            if (b - a < .01f) return;
            float mid = (a + b) / 2, w = b - a;
            if (!glazed)
                Box(g, name, new Vector3(mid, H / 2, .065f), new Vector3(w, H, .13f), solid ? solid : white, true);
            else
            {
                // Clear vision bands at bottom & top with privacy film strictly in the mid band per real 2F/3F photos.
                Box(g, name + "GlassLow", new Vector3(mid, .25f, .062f), new Vector3(w, .48f, .020f), glass);
                Box(g, name + "Privacy", new Vector3(mid, 1.44f, .063f), new Vector3(w, 1.90f, .022f), frosted ? frostedGlass : mint);
                Box(g, name + "GlassHigh", new Vector3(mid, 2.62f, .062f), new Vector3(w, .45f, .020f), glass);
                var barrier = g.gameObject.AddComponent<BoxCollider>();
                barrier.center = new Vector3(mid, H / 2, .065f);
                barrier.size = new Vector3(w, H, .13f);
                g.gameObject.layer = obstacle;
                int count = Mathf.Max(1, Mathf.CeilToInt(w / 1.05f));
                for (int i = 0; i <= count; i++)
                    Box(g, name + "Mullion" + i, new Vector3(Mathf.Lerp(a, b, i / (float)count), H / 2, .06f), new Vector3(.018f, H, .05f), silver);
                Box(g, name + "GlassHead", new Vector3(mid, H - .02f, .06f), new Vector3(w, .04f, .05f), silver);
            }
            Box(g, name + "Skirting", new Vector3(mid, .035f, -.006f), new Vector3(w, .07f, .014f), glazed ? silver : black);
        }

        public static bool IsNumberedRoom(string code)
            => !string.IsNullOrEmpty(code) && code.All(c => (c >= '0' && c <= '9') || c == '-') && code.Any(char.IsDigit);

        public static void Plaque(Transform g, string code, string korean, string english, float x, bool glazedWall = false)
        {
            if (IsNumberedRoom(code))
            {
                ConvergenceHallClassroomSigns.CreateRoomPlaque(g, "Sign_" + code, code, korean ?? "", english ?? "",
                    new Vector3(x, 1.49f, glazedWall ? .048f : -.004f));
            }
            else
            {
                var sign = P.Group(g, "Sign_" + code);
                sign.localPosition = new Vector3(x, 1.58f, -.034f);
                Box(sign, "Navy", Vector3.zero, new Vector3(.19f, .25f, .014f), navy);
                Box(sign, "NumberBand", new Vector3(0, .089f, -.009f), new Vector3(.19f, .070f, .008f), white);
                Label(sign, "RoomNumber", code, new Vector3(0, .089f, -.015f), new Vector2(.18f, .059f), Color.black, 42);
                if (!string.IsNullOrEmpty(korean))
                    Label(sign, "RoomTitle", korean, new Vector3(0, -.01f, -.014f), new Vector2(.18f, .095f), Color.white, 26);
            }
            Box(g, "CardReader", new Vector3(x, 1.15f, -.043f), new Vector3(.075f, .13f, .04f), black);
        }

        public static InteractiveDoor Door(Transform p, string floorTag, string code, string korean, string english, float width, bool clear = false, bool glazedWall = false, bool addPlaque = true, float initial = 0f, bool auto = false, bool locked = false, bool frosted = false)
        {
            const float dh = 2.30f;
            float leafWidth = width > 1.3f ? width / 2 : width;
            for (int side = -1; side <= 1; side += 2)
                Box(p, "Jamb" + side, new Vector3(side * (width / 2 + .025f), dh / 2, .032f), new Vector3(.05f, dh, .13f), clear ? black : white, true);
            Box(p, "Header", new Vector3(0, dh + .028f, .032f), new Vector3(width + .10f, .056f, .13f), clear ? black : white, true);
            if (frosted && glazedWall)
            {
                Box(p, "GlassTransom", new Vector3(0, (dh + .06f + H) / 2, .062f), new Vector3(width + .08f, H - dh - .06f, .022f), frostedGlass);
                Box(p, "TransomHead", new Vector3(0, H - .02f, .06f), new Vector3(width + .10f, .04f, .05f), silver);
                var trCol = p.gameObject.AddComponent<BoxCollider>();
                trCol.center = new Vector3(0, (dh + .06f + H) / 2, .065f);
                trCol.size = new Vector3(width + .10f, H - dh - .06f, .12f);
                p.gameObject.layer = obstacle;
            }
            else
            {
                Box(p, "OpaqueTransom", new Vector3(0, (dh + .06f + H) / 2, .06f), new Vector3(width + .10f, H - dh - .06f, .12f), white, true);
            }
            var motions = new List<InteractiveDoor.Motion>();
            var colliders = new List<BoxCollider>();
            int leaves = width > 1.3f ? 2 : 1;
            var leafMat = frosted ? frostedGlass : (clear ? glass : white);
            for (int i = 0; i < leaves; i++)
            {
                float x = leaves == 1 ? 0 : (i == 0 ? -1 : 1) * width / 4;
                var leaf = P.Group(p, "Leaf" + i);
                leaf.localPosition = new Vector3(x, 0, 0);
                Box(leaf, "Surface", new Vector3(0, dh / 2, .025f), new Vector3(leafWidth - .014f, dh - .01f, .045f), leafMat);
                if (clear)
                {
                    foreach (int s in new[] { -1, 1 }) Box(leaf, "Stile" + s, new Vector3(s * (leafWidth / 2 - .025f), dh / 2, 0), new Vector3(.05f, dh, .075f), black);
                    foreach (float y in new[] { .035f, dh - .035f }) Box(leaf, "Rail" + y, new Vector3(0, y, 0), new Vector3(leafWidth, .07f, .075f), black);
                }
                float handle = (i == 0 ? 1 : -1) * (leafWidth / 2 - .12f);
                foreach (int s in new[] { -1, 1 })
                {
                    P.Cylinder(leaf, "Rose" + s, new Vector3(handle, 1.0f, s * .046f), new Vector3(.060f, .009f, .060f), silver, Quaternion.Euler(90, 0, 0));
                    P.Tube(leaf, "Lever" + s, new Vector3(handle, 1, s * .075f), new Vector3(handle - .10f * (i == 0 ? 1 : -1), 1, s * .075f), .020f, silver);
                }
                foreach (float y in new[] { .22f, 1.20f, 2.10f })
                    P.Cylinder(leaf, "Hinge" + y, new Vector3((i == 0 ? -1 : 1) * leafWidth / 2, y, -.018f), new Vector3(.022f, .065f, .022f), silver, Quaternion.identity);
                var c = leaf.gameObject.AddComponent<BoxCollider>();
                c.center = new Vector3(0, dh / 2, .045f);
                c.size = new Vector3(leafWidth, dh, .11f);
                leaf.gameObject.layer = obstacle;
                colliders.Add(c);
                motions.Add(new InteractiveDoor.Motion
                {
                    target = leaf,
                    closedPosition = leaf.localPosition,
                    closedRotation = Quaternion.identity,
                    hinge = new Vector3(x + (i == 0 ? -1 : 1) * leafWidth / 2, 0, 0),
                    angle = i == 0 ? -95 : 95
                });
            }
            InteractiveDoor door = null;
            if (!locked)
            {
                door = p.gameObject.AddComponent<InteractiveDoor>();
                string doorTitle = string.IsNullOrEmpty(korean) ? $"{floorTag} {code}" : $"{floorTag} {code} {korean}";
                door.Configure(doorTitle, motions.ToArray(), colliders.ToArray(), new Vector3(0, 1.1f, -.1f), auto: auto, initial: initial);
            }
            if (addPlaque && !string.IsNullOrEmpty(code)) Plaque(p, code, korean, english, -width / 2 - .17f, glazedWall);
            return door;
        }

        public static void Wall(Transform parent, string name, Vector3 at, float yaw, float length, string floorTag = "2F",
            string code = null, string korean = "", string english = "", bool glazed = false, float doorOffset = 0, bool doubleDoor = false, Material solid = null, bool clearDoor = false, bool locked = false, bool frosted = false)
        {
            var f = Face(parent, name, at, yaw);
            if (code == null) { Panel(f, "Wall", -length / 2, length / 2, glazed, solid, frosted); return; }
            float w = doubleDoor ? 1.7f : 1.0f, half = w / 2 + .05f;
            Panel(f, "Left", -length / 2, doorOffset - half, glazed, solid, frosted);
            Panel(f, "Right", doorOffset + half, length / 2, glazed, solid, frosted);
            var d = P.Group(f, "Door_" + code);
            d.localPosition = new Vector3(doorOffset, 0, 0);
            Door(d, floorTag, code, korean, english, w, clearDoor, glazedWall: glazed, addPlaque: true, locked: locked, frosted: frosted);
        }

        public static void LockedExitFacade(Transform parent, string name, Vector3 at, float yaw, float length, string floorTag, string subtitle = "비상구")
        {
            var f = Face(parent, name, at, yaw);
            float w = Mathf.Min(1.7f, Mathf.Max(.9f, length - .3f));
            float half = w / 2 + .05f;
            Panel(f, "Left", -length / 2, -half, true, frosted: true);
            Panel(f, "Right", half, length / 2, true, frosted: true);
            var d = P.Group(f, "LockedExitDoor");
            Door(d, floorTag, "EXIT", subtitle, "Exit", w, clear: true, glazedWall: true, addPlaque: false, locked: true, frosted: true);
            ExitSign(d, new Vector3(0, 2.65f, -.035f));
        }

        public static void StairMouthGuard(Transform details, string name, Vector3 pos, float yaw, float width)
        {
            var g = Face(details, name, pos, yaw);
            var c = g.gameObject.AddComponent<BoxCollider>();
            c.center = new Vector3(0, .55f, 0);
            c.size = new Vector3(width, 1.10f, .16f);
            g.gameObject.layer = obstacle;
        }

        public static Transform Room(Transform architecture, Transform roofs, string floorTag, string code, R r, string edge,
            string korean = "", string english = "", bool glaze = false, bool doubles = false, Material front = null, float doorOffset = 0f, bool clearDoor = false, bool locked = false, bool frosted = false)
        {
            var room = P.Group(architecture, "Room" + code);
            float u = (r.u0 + r.u1) / 2, v = (r.v0 + r.v1) / 2;
            Wall(room, "U0", At(r.u0, v), 180, r.v1 - r.v0, floorTag, edge == "u0" ? code : null, korean, english, edge == "u0" && glaze, doorOffset, doubles, edge == "u0" ? front : null, clearDoor, locked, edge == "u0" && frosted);
            Wall(room, "U1", At(r.u1, v), 0, r.v1 - r.v0, floorTag, edge == "u1" ? code : null, korean, english, edge == "u1" && glaze, doorOffset, doubles, edge == "u1" ? front : null, clearDoor, locked, edge == "u1" && frosted);
            Wall(room, "V0", At(u, r.v0), -90, r.u1 - r.u0, floorTag, edge == "v0" ? code : null, korean, english, edge == "v0" && glaze, doorOffset, doubles, edge == "v0" ? front : null, clearDoor, locked, edge == "v0" && frosted);
            Wall(room, "V1", At(u, r.v1), 90, r.u1 - r.u0, floorTag, edge == "v1" ? code : null, korean, english, edge == "v1" && glaze, doorOffset, doubles, edge == "v1" ? front : null, clearDoor, locked, edge == "v1" && frosted);
            Rect(roofs, "Room" + code + "Ceiling", r, H + .05f, .10f, white);
            return room;
        }

        public static void TeachingRoom(Transform architecture, Transform roofs, Transform details, string floorTag, string code, R bounds,
            string entrance, string korean = "", string english = "", bool glazed = false, bool doubleDoor = false, bool sideEntry = false, bool computers = false, bool locked = false)
        {
            var shell = Room(architecture, roofs, floorTag, code, bounds, entrance, korean, english, glazed, doubleDoor, locked: locked);
            bool frontAlongV = sideEntry || entrance[0] == 'v';
            float uSize = bounds.u1 - bounds.u0, vSize = bounds.v1 - bounds.v0;
            float width = frontAlongV ? uSize : vSize, depth = frontAlongV ? vSize : uSize;
            float yaw = sideEntry || entrance == "v0" ? -90 : entrance == "v1" ? 90 : entrance == "u0" ? 180 : 0;
            var interior = Face(shell, "ClassroomInterior", At((bounds.u0 + bounds.u1) / 2, (bounds.v0 + bounds.v1) / 2), yaw);

            const float aisleHalfWidth = .65f;
            float deskWidth = 1.5f * P.FurnitureScale;
            float columnPitch = deskWidth + .17f;
            int columnsPerSide = Mathf.FloorToInt((width / 2 - aisleHalfWidth - .30f + .17f) / columnPitch);
            if (computers) columnsPerSide = Mathf.Min(3, columnsPerSide);
            bool useSideAisle = sideEntry || columnsPerSide <= 0;
            int columns = useSideAisle ? Mathf.Max(1, Mathf.FloorToInt((width - 1.6f) / columnPitch)) : columnsPerSide * 2;
            float firstDesk = depth / 2 - (depth <= 4.6f ? 1.30f : 2.02f);
            float lastDesk = -depth / 2 + (depth <= 4.6f ? .85f : (sideEntry ? 1.10f : useSideAisle ? 2.20f : 1.50f));
            float rowPitch = computers ? 1.75f : depth <= 4.6f ? 1.18f : depth <= 6f ? 1.38f : 1.55f;
            if (width >= 2.4f && depth >= 3.2f)
            {
                int rows = 0;
                for (float z = firstDesk; z >= lastDesk - .001f; z -= rowPitch)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        float x;
                        if (useSideAisle) x = -width / 2 + .42f + deskWidth / 2 + column * columnPitch;
                        else
                        {
                            int side = column < columnsPerSide ? -1 : 1;
                            x = side * (aisleHalfWidth + deskWidth / 2 + (column % columnsPerSide) * columnPitch);
                        }
                        if (Mathf.Abs(x) + deskWidth / 2 > width / 2 - .15f) continue;
                        var desk = P.Instance(interior, "TwoSeatFoldingDesk", $"Desk_{rows}_{column}", new Vector3(x, 0, z));
                        if (computers)
                        {
                            foreach (int seat in new[] { -1, 1 })
                            {
                                var pc = P.Group(interior, $"PC_{rows}_{column}_{seat}");
                                pc.localPosition = new Vector3(x + seat * .34f, .74f, z);
                                Box(pc, "Monitor", new Vector3(0, .24f, .08f), new Vector3(.46f, .30f, .035f), black);
                                Box(pc, "Screen", new Vector3(0, .24f, .06f), new Vector3(.42f, .25f, .008f), contNavy);
                                Box(pc, "Stand", new Vector3(0, .08f, .10f), new Vector3(.08f, .14f, .08f), black);
                                Box(pc, "Tower", new Vector3(seat * .26f, -.46f, .05f), new Vector3(.18f, .44f, .42f), chairCream);
                            }
                        }
                        foreach (int seat in new[] { -1, 1 })
                            P.Instance(interior, "BlueMeshChair", $"Chair_{rows}_{column}_{seat}", new Vector3(x + seat * .36f, 0, z - .60f));
                    }
                    rows++;
                }
            }

            float boardWidth = Mathf.Min(5.6f, Mathf.Max(1.2f, width - .65f));
            var board = P.Group(interior, "FrontWhiteboard");
            board.localPosition = new Vector3(0, 1.57f, depth / 2 - .18f);
            Box(board, "AluminiumFrame", Vector3.zero, new Vector3(boardWidth, 1.15f, .043f), silver);
            Box(board, "WritingSurface", new Vector3(0, 0, -.023f), new Vector3(boardWidth - .038f, 1.11f, .010f), white);
            Box(board, "MarkerTray", new Vector3(0, -.586f, -.048f), new Vector3(boardWidth, .027f, .092f), silver);

            if (width >= 2.8f && depth >= 3.5f)
            {
                float lecternX = useSideAisle ? -width / 2 + .85f : -Mathf.Min(width * .25f, 2.1f);
                var lectern = P.Instance(interior, "ElectronicLectern", "Lectern", new Vector3(lecternX, 0, depth / 2 - .76f));
                lectern.localRotation = Quaternion.Euler(0, 180, 0);
            }

            int lightColumns = Mathf.Max(1, Mathf.RoundToInt(width / 3f));
            int lightRows = Mathf.Max(1, Mathf.RoundToInt(depth / 2.7f));
            for (int row = 0; row < lightRows; row++)
                for (int column = 0; column < lightColumns; column++)
                {
                    var at = new Vector3(width * ((column + .5f) / lightColumns - .5f), H - .039f, depth * ((row + .5f) / lightRows - .5f));
                    Box(interior, "CeilingPanelFrame", at, new Vector3(1.20f, .032f, .31f), silver);
                    Box(interior, "CeilingPanelDiffuser", at + Vector3.down * .019f, new Vector3(1.15f, .011f, .266f), lamp);
                }
        }

        public static Transform ProjectOrOfficeRoom(Transform architecture, Transform roofs, string floorTag, string code, R bounds,
            string entrance, string korean, string english, bool glaze = false, bool doubleDoor = false, int tableCount = 1, float doorOffset = 0f, bool locked = false, bool frosted = false)
        {
            var shell = Room(architecture, roofs, floorTag, code, bounds, entrance, korean, english, glaze, doubleDoor, doorOffset: doorOffset, locked: locked, frosted: frosted);
            float cu = (bounds.u0 + bounds.u1) / 2f, cv = (bounds.v0 + bounds.v1) / 2f;
            float uSize = bounds.u1 - bounds.u0, vSize = bounds.v1 - bounds.v0;
            bool longAlongV = vSize >= uSize;
            float yaw = longAlongV ? 90f : 0f;
            var interior = Face(shell, "ProjectInterior", At(cu, cv), yaw);

            float longLen = Mathf.Max(uSize, vSize);
            float shortLen = Mathf.Min(uSize, vSize);
            int n = Mathf.Max(1, tableCount);
            for (int t = 0; t < n; t++)
            {
                float spanZ = longLen * ((t + .5f) / n - .5f);
                float tw = Mathf.Clamp(shortLen * .44f, .85f, 1.35f);
                float tl = Mathf.Clamp((longLen / n) - 1.4f, 1.15f, 2.4f);
                var grp = P.Group(interior, "ProjectTable_" + t);
                grp.localPosition = new Vector3(0, 0, spanZ);
                Box(grp, "Top", new Vector3(0, .74f, 0), new Vector3(tw, .045f, tl), chairOak, true);
                foreach (float sx in new[] { -tw / 2 + .06f, tw / 2 - .06f })
                    foreach (float sz in new[] { -tl / 2 + .06f, tl / 2 - .06f })
                        Box(grp, "Leg", new Vector3(sx, .37f, sz), new Vector3(.045f, .74f, .045f), black);
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -tl * .26f, tl * .26f })
                    {
                        var ch = P.Instance(grp, "BlueMeshChair", $"Chair_{sx}_{sz:F1}", new Vector3(sx * (tw / 2 + .32f), 0, sz));
                        ch.localRotation = Quaternion.Euler(0, sx < 0 ? 90f : -90f, 0);
                    }
            }
            var lightAt = new Vector3(0, H - .039f, 0);
            Box(interior, "CeilingPanelFrame", lightAt, new Vector3(1.20f, .032f, .31f), silver);
            Box(interior, "CeilingPanelDiffuser", lightAt + Vector3.down * .019f, new Vector3(1.15f, .011f, .266f), lamp);
            return shell;
        }

        public static Transform UtilityOrServerRoom(Transform architecture, Transform roofs, string floorTag, string code, R bounds,
            string entrance, string korean, string english, bool racks = true, bool locked = false, float doorOffset = 0f)
        {
            var shell = Room(architecture, roofs, floorTag, code, bounds, entrance, korean, english, false, doorOffset: doorOffset, locked: locked);
            float cu = (bounds.u0 + bounds.u1) / 2f, cv = (bounds.v0 + bounds.v1) / 2f;
            float uSize = bounds.u1 - bounds.u0, vSize = bounds.v1 - bounds.v0;
            string layout = string.IsNullOrEmpty(entrance) ? (uSize > vSize ? "u0" : "v0") : entrance;
            bool byV = layout[0] == 'v';
            float yaw = layout == "v0" ? -90 : layout == "v1" ? 90 : layout == "u0" ? 180 : 0;
            var interior = Face(shell, "UtilityInterior", At(cu, cv), yaw);
            float width = byV ? uSize : vSize;
            float depth = byV ? vSize : uSize;

            int count = Mathf.Clamp(Mathf.FloorToInt((width - .8f) / 1.05f), 1, 5);
            Material bodyMat = racks ? black : contGray;
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * .95f;
                float z = depth / 2f - .65f; // along rear wall opposite door
                Box(interior, "EquipCabinet_" + i, new Vector3(x, .95f, z), new Vector3(.75f, 1.90f, .65f), bodyMat, true);
                Box(interior, "EquipTrim_" + i, new Vector3(x, .95f, z - .34f), new Vector3(.62f, 1.65f, .02f), silver);
            }
            var lightAt = new Vector3(0, H - .039f, 0);
            Box(interior, "CeilingPanelFrame", lightAt, new Vector3(1.20f, .032f, .31f), silver);
            Box(interior, "CeilingPanelDiffuser", lightAt + Vector3.down * .019f, new Vector3(1.15f, .011f, .266f), lamp);
            return shell;
        }

        public static void Guard(Transform details, string n, Vector3 p, Vector3 size)
        {
            Box(details, n, p, size, white, true);
            Box(details, n + "Coping", p + Vector3.up * (size.y / 2 + .015f), new Vector3(size.x + .025f, .03f, size.z + .025f), silver);
        }

        public static void VoidGuard(Transform details, R r, bool skipU0 = false, bool skipU1 = false, bool skipV0 = false, bool skipV1 = false)
        {
            if (!skipU0) Guard(details, "VoidGuardU0", At(r.u0, (r.v0 + r.v1) / 2, .55f), new Vector3(r.v1 - r.v0, 1.1f, .13f));
            if (!skipU1) Guard(details, "VoidGuardU1", At(r.u1, (r.v0 + r.v1) / 2, .55f), new Vector3(r.v1 - r.v0, 1.1f, .13f));
            if (!skipV0) Guard(details, "VoidGuardV0", At((r.u0 + r.u1) / 2, r.v0, .55f), new Vector3(.13f, 1.1f, r.u1 - r.u0));
            if (!skipV1) Guard(details, "VoidGuardV1", At((r.u0 + r.u1) / 2, r.v1, .55f), new Vector3(.13f, 1.1f, r.u1 - r.u0));
        }

        public static void Slats(Transform roofs, R r, float height, string name)
        {
            var group = P.Group(roofs, "Navy_" + name);
            Rect(group, "Backing", r, height + .14f, .08f, black);
            // Smooth navy perimeter fascia frame + cleanly inset slats strictly above height+0.02 so walls never show sawtooth teeth.
            var inner = new R(r.u0 + .12f, r.v0 + .12f, r.u1 - .12f, r.v1 - .12f);
            if (inner.u1 <= inner.u0 || inner.v1 <= inner.v0) return;
            int idx = 0;
            for (float u = inner.u0 + .03f; u < inner.u1; u += .17f)
                Rect(group, "Slat_" + idx++, new R(u, inner.v0, Mathf.Min(u + .055f, inner.u1), inner.v1), height + .065f, .09f, navy);
        }

        public static void Downlight(Transform details, float u, float v, bool onNavy = false)
        {
            var g = P.Group(details, "CeilingFitting");
            g.localPosition = At(u, v, H - .025f);
            P.Cylinder(g, "Trim", Vector3.zero, new Vector3(.18f, .018f, .18f), onNavy ? black : silver, Quaternion.identity);
            P.Cylinder(g, "Diffuser", new Vector3(0, -.021f, 0), new Vector3(.139f, .008f, .139f), lamp, Quaternion.identity);
        }

        public static void FireExtinguisher(Transform details, float u, float v)
        {
            var g = P.Group(details, "FireExtinguisher");
            g.localPosition = At(u, v);
            Box(g, "Base", new Vector3(0, .025f, 0), new Vector3(.28f, .05f, .28f), red);
            P.Cylinder(g, "Bottle", new Vector3(0, .22f, 0), new Vector3(.15f, .20f, .15f), red, Quaternion.identity);
            P.Tube(g, "Hose", new Vector3(.06f, .42f, 0), new Vector3(.10f, .16f, 0), .02f, black);
            Box(g, "Handle", new Vector3(0, .45f, 0), new Vector3(.13f, .03f, .04f), black);
        }

        public static void ExitSign(Transform parent, Vector3 localPos, string text = "↑ EXIT")
        {
            Box(parent, "ExitSignBody", localPos, new Vector3(.27f, .21f, .065f), white);
            Box(parent, "ExitSignFace", localPos + new Vector3(0, 0, -.036f), new Vector3(.235f, .175f, .008f), green);
            Label(parent, "ExitSignText", text, localPos + new Vector3(0, 0, -.044f), new Vector2(.225f, .15f), Color.white, 58);
        }

        public static void MatchBasementRestrooms(GameObject basement, Transform architecture, string floorTag, string[] codes, R[] footprints, string[] wallFaces)
        {
            var sources = new[] { "NorthWC_South_Women", "NorthWC_West_Men", "WestWC_East_NorthWC", "WestWC_East_SouthWC" };
            for (int i = 0; i < codes.Length; i++)
            {
                var room = architecture.Find("Room" + codes[i]);
                var front = room.Find(wallFaces[i]);
                var old = front.Find("Door_" + codes[i]);
                var source = basement.transform.Find("PlanDoors/" + sources[i % sources.Length]);
                source.GetComponent<InteractiveDoor>().ResetDoor();
                var finish = basement.transform.Find("RoomsAndCores/" + (i < 2 ? "NorthWC" : "WestWC") + "/West/LowerWall").GetComponent<Renderer>().sharedMaterial;
                foreach (var r in room.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial == white) r.sharedMaterial = finish;
                var skirting = basement.transform.Find("RoomsAndCores/" + (i < 2 ? "NorthWC" : "WestWC") + "/West/Skirting").GetComponent<Renderer>().sharedMaterial;
                foreach (var r in room.GetComponentsInChildren<MeshRenderer>()) if (r.name.EndsWith("Skirting")) r.sharedMaterial = skirting;
                Rect(room, "RestroomGrayFloor", footprints[i], .004f, .008f, tile);
                var replacement = UnityEngine.Object.Instantiate(source.gameObject, front).transform;
                replacement.name = "Door_" + codes[i];
                replacement.localPosition = old.localPosition;
                replacement.localRotation = Quaternion.identity;
                replacement.localScale = Vector3.one;
                UnityEngine.Object.DestroyImmediate(old.gameObject);
                float dx = replacement.localPosition.x;
                foreach (int sign in new[] { -1, 1 })
                    Box(front, "RestroomReveal" + sign, new Vector3(dx + sign * .5125f, H / 2, .065f), new Vector3(.075f, H, .13f), finish, true);
                Box(front, "RestroomTransom", new Vector3(dx, (2.25f + H) / 2, .065f), new Vector3(1.1f, H - 2.25f, .13f), finish, true);
                var label = replacement.Find("RoomLabel").GetComponent<Text>();
                label.font = font;
                label.text = codes[i].EndsWith("-W") ? "여자 화장실" : "남자 화장실";
                var serial = new SerializedObject(replacement.GetComponent<InteractiveDoor>());
                serial.FindProperty("doorLabel").stringValue = floorTag + " " + label.text + " 문";
                serial.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        public static Transform CopyNorthElevatorHall(GameObject basement, Transform architecture, Transform roofs, Transform details, string floorTag, string displayCode, bool steelPanelsGrey = false)
        {
            var source = basement.transform.Find("CoreHalls/B112ElevatorHall");
            foreach (var d in source.GetComponentsInChildren<InteractiveDoor>(true)) d.ResetDoor();
            var g = UnityEngine.Object.Instantiate(source.gameObject, architecture).transform;
            g.name = "NorthElevatorHall";
            g.localPosition = At(10.5f, 25.5f);
            g.localRotation = Quaternion.Euler(0, 90, 0);
            g.localScale = Vector3.one;
            var concreteMat = AssetDatabase.LoadAssetAtPath<Material>(Mats + "B112ExposedConcrete.mat");
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
                if (r.sharedMaterial == concreteMat && !r.name.Contains("Floor")) r.sharedMaterial = white;
            if (steelPanelsGrey)
            {
                var svc = g.Find("ServicePanels");
                if (svc) TintSteelServicePanels(svc);
            }
            Wall(g, "CoreLeftConcrete", g.InverseTransformPoint(At(8, 21.95f)), 90, 7.1f, floorTag, solid: white);
            Wall(g, "CoreRightConcrete", g.InverseTransformPoint(At(13, 21.95f)), -90, 7.1f, floorTag, solid: white);
            Wall(g, "CoreRearConcrete", g.InverseTransformPoint(At(10.5f, 18.4f)), 180, 5, floorTag, solid: white);
            Rect(roofs, "NorthElevatorHallCeiling", new R(8, 18.4f, 13, 25.5f), H + .05f, .1f, white);
            Downlight(details, 10.5f, 24.3f);
            Downlight(details, 10.5f, 22.9f);
            var display = g.Find("PhotoElevatorDetails/PhotoFloorIndicator");
            foreach (Transform glyph in display) if (glyph.name.StartsWith("LED_")) glyph.gameObject.SetActive(false);
            Label(display, "FloorNumber", displayCode, new Vector3(.006f, 0, -.006f), new Vector2(.13f, .08f), Color.white, 65);
            var serial = new SerializedObject(g.GetComponent<InteractiveDoor>());
            serial.FindProperty("doorLabel").stringValue = floorTag + " 동쪽 엘리베이터 문";
            serial.ApplyModifiedPropertiesWithoutUndo();
            foreach (string n in new[] { "FrontLeftPier", "FrontRightPier" })
            {
                var pier = g.Find(n);
                pier.GetComponent<Renderer>().sharedMaterial = white;
                float side = n.Contains("Left") ? -1 : 1;
                pier.localPosition = new Vector3(side * 1.825f, H / 2, .06f);
                pier.localScale = new Vector3(1.35f, H, .12f);
                var col = g.Find(n + "Collision").GetComponent<BoxCollider>();
                col.center = pier.localPosition;
                col.size = pier.localScale;
                Box(g, n + "Skirting", new Vector3(side * 1.825f, .035f, -.006f), new Vector3(1.35f, .07f, .014f), black);
            }
            var liftLintel = g.Find("Lintel");
            if (liftLintel) liftLintel.GetComponent<Renderer>().sharedMaterial = white;
            return g;
        }

        public static void CopySouthElevatorAndStairwell(GameObject basement, Transform architecture, Transform details, string floorTag, string displayCode, bool buildCeiling = true, bool steelPanelsGrey = false, float pullCornerFrontBy = 0f)
        {
            var source = basement.transform.Find("CoreHalls/B109ElevatorHall");
            foreach (var d in source.GetComponentsInChildren<InteractiveDoor>(true)) d.ResetDoor();
            var hall = UnityEngine.Object.Instantiate(source.gameObject, architecture).transform;
            hall.name = "SouthElevatorHall";
            hall.localPosition = At(6, 59.4f);
            hall.localRotation = Quaternion.Euler(0, -90, 0);
            hall.localScale = Vector3.one;
            var finish = white;
            var westPhotoMat = AssetDatabase.LoadAssetAtPath<Material>(Mats + "WestLiftPhotoWhite.mat");
            foreach (var r in hall.GetComponentsInChildren<MeshRenderer>(true))
                if (westPhotoMat && r.sharedMaterial == westPhotoMat) r.sharedMaterial = white;
            if (steelPanelsGrey)
            {
                var svc = hall.Find("ServicePanels");
                if (svc) TintSteelServicePanels(svc);
            }
            const float depth = 5.976f, width = 4.32f;
            Box(hall, "CoreLeftWall", new Vector3(-width / 2 + .06f, H / 2, depth / 2), new Vector3(.12f, H, depth), finish, true);
            // Opposite wall (+width/2 = u=3.90, facing LeftWallElevator) opens at z=0.80 (v=60.20) into SouthStairwell on both 2F and 3F.
            Box(hall, "CoreRightFront", new Vector3(width / 2 - .06f, H / 2, .125f), new Vector3(.12f, H, .25f), finish, true);
            Box(hall, "CoreRightBack", new Vector3(width / 2 - .06f, H / 2, (1.35f + depth) / 2f), new Vector3(.12f, H, depth - 1.35f), finish, true);
            Box(hall, "CoreRightLintel", new Vector3(width / 2 - .06f, (2.30f + H) / 2f, .80f), new Vector3(.12f, H - 2.30f, 1.10f), finish, true);
            Box(hall, "CoreBackWall", new Vector3(0, H / 2, depth - .06f), new Vector3(width - .24f, H, .12f), finish, true);
            OpenWestHallFront(hall, finish, pullCornerFrontBy);
            Box(hall, "HallCeiling", new Vector3(0, H + .05f, depth / 2), new Vector3(width, .1f, depth), white);
            var display = hall.Find("LeftWallElevator/PhotoElevatorDetails/PhotoFloorIndicator");
            foreach (Transform glyph in display) if (glyph.name.StartsWith("LED_")) glyph.gameObject.SetActive(false);
            Label(display, "FloorNumber", displayCode, new Vector3(.006f, 0, -.006f), new Vector2(.13f, .08f), Color.white, 65);
            var leftDoor = hall.Find("LeftWallElevator").GetComponent<InteractiveDoor>();
            var serial = new SerializedObject(leftDoor);
            serial.FindProperty("doorLabel").stringValue = floorTag + " 서쪽 엘리베이터 문";
            serial.ApplyModifiedPropertiesWithoutUndo();

            Wall(architecture, "WestLiftRightFill", At(8.28f, 59.4f), -90, .24f, floorTag, solid: finish);
            Wall(architecture, "WestStairCloseV0", At(1.92f, 59.40f), -90, 3.84f, floorTag, solid: finish);
            Rect(details, "WestCoreGrayFloor", new R(3.6f, 59.4f, 8.4f, 66), -.045f, .08f, tile);
            Downlight(details, 6.4f, 60.4f);
            Downlight(details, 6.4f, 63.7f);

            var stair = P.Group(details, "SouthStairwell");
            stair.localPosition = At(3.90f, 60.20f);
            stair.localRotation = Quaternion.identity;
            var stairDoor = P.Group(stair, "StairDoor");
            Door(stairDoor, floorTag, "STAIR", "계단실", "Stair", 1.0f, addPlaque: true);
            ExitSign(stairDoor, new Vector3(0, 2.55f, -.035f));

            float sh = UpperStoreyRise - (buildCeiling ? .10f : .185f);
            Box(stair, "RightWall", new Vector3(-5.74f, sh / 2f, 1.98f), new Vector3(.12f, sh, 3.96f), white, true);
            Box(stair, "BackWall", new Vector3(-2.50f, sh / 2f, 3.90f), new Vector3(6.60f, sh, .12f), white, true);
            Box(stair, "HighEastWall", new Vector3(.74f, (H + sh) / 2f, 1.98f), new Vector3(.12f, sh - H, 3.96f), white, true);
            Box(stair, "HighFrontWall", new Vector3(-2.50f, (H + sh) / 2f, .00f), new Vector3(6.60f, sh - H, .12f), white, true);
            if (buildCeiling) Box(stair, "StairwellCeiling", new Vector3(-2.50f, sh + .05f, 1.98f), new Vector3(6.60f, .1f, 3.84f), white);
        }

        static void OpenWestHallFront(Transform hall, Material finish, float pullCornerFrontBy = 0f)
        {
            foreach (string name in new[] { "FrontLeftPier", "FrontRightPier", "Lintel" })
            {
                hall.Find(name).gameObject.SetActive(false);
                hall.Find(name + "Collision").gameObject.SetActive(false);
            }
            var sideWall = hall.Find("CoreLeftWall");
            var insetWall = hall.Find("LeftWallElevator/RecessedWallSurround/LeftWall");
            float left = sideWall.localPosition.x - sideWall.localScale.x / 2;
            var insetEdge = hall.InverseTransformPoint(insetWall.TransformPoint(new Vector3(-.5f, 0, -.5f)));
            float right = insetEdge.x;
            float depth = Mathf.Max(.12f, insetEdge.z + .012f);
            float frontZ = -pullCornerFrontBy;
            float totalDepth = depth + pullCornerFrontBy;
            Box(hall, "WestLiftCornerWall", new Vector3((left + right) / 2, H / 2, frontZ + totalDepth / 2), new Vector3(right - left, H, totalDepth), finish, true);
            Box(hall, "CornerSkirting", new Vector3((left + right) / 2, .0425f, frontZ - .006f), new Vector3(right - left, .085f, .012f), black);
            if (pullCornerFrontBy > 0f)
            {
                Box(hall, "CornerSideSkirting", new Vector3(right + .006f, .0425f, frontZ + totalDepth / 2), new Vector3(.012f, .085f, totalDepth), black);
                var placard = hall.Find("ReferencePlacard");
                if (placard)
                {
                    var lp = placard.localPosition;
                    placard.localPosition = new Vector3(lp.x, lp.y, lp.z - pullCornerFrontBy);
                }
            }
        }

        public static void BuildNorthStairwellShell(Transform details, string floorTag, R r, bool withCeiling = true)
        {
            var g = P.Group(details, "NorthStairwell");
            float enclosure = floorTag == "2F" ? UpperStoreyRise - .04f : 4.46f;
            Rect(g, "BackWall", new R(r.u0, r.v0, r.u1, r.v0 + .14f), enclosure / 2, enclosure, white, true);
            Rect(g, "LeftWall", new R(r.u0, r.v0, r.u0 + .14f, r.v1), enclosure / 2, enclosure, white, true);
            Rect(g, "RightWall", new R(r.u1 - .14f, r.v0, r.u1, r.v1), enclosure / 2, enclosure, white, true);
            Rect(g, "HighFrontWall", new R(r.u0, r.v1 - .07f, r.u1, r.v1 + .07f), (H + enclosure) / 2, enclosure - H, white, true);
            if (withCeiling) Rect(g, "StairwellCeiling", new R(r.u0, r.v0, r.u1, r.v1), enclosure + .05f, .1f, white);
            var f = Face(g, "StairDoor", At((r.u0 + r.u1) / 2, r.v1), 90);
            Door(f, floorTag, "STAIR", "계단실", "Stair", 1.0f);
            ExitSign(f, new Vector3(0, 2.55f, -.035f));
            Panel(f, "StairFrontLeft", -(r.u1 - r.u0) / 2, -.55f, false);
            Panel(f, "StairFrontRight", .55f, (r.u1 - r.u0) / 2, false);
        }

        public static void TintSteelServicePanels(Transform servicePanels)
        {
            foreach (var r in servicePanels.GetComponentsInChildren<MeshRenderer>(true))
            {
                string nm = r.gameObject.name;
                if (nm == "WhiteLeaf" || nm.StartsWith("Frame") || nm.StartsWith("WhiteFrame"))
                    r.sharedMaterial = steelDoor;
            }
        }

        public static void SteelServiceDoor(Transform parent, string name, Vector3 pos, float yaw, string code, string labelText, float width = 0.92f)
        {
            const float dh = 2.18f, bottom = .02f;
            var g = Face(parent, name, pos, yaw);
            float midY = bottom + dh / 2f;
            foreach (int s in new[] { -1, 1 })
                Box(g, "FrameStile" + s, new Vector3(s * (width / 2f + .022f), midY, -.008f), new Vector3(.044f, dh + .05f, .048f), steelDoor);
            Box(g, "FrameHeader", new Vector3(0, bottom + dh + .022f, -.008f), new Vector3(width + .088f, .044f, .048f), steelDoor);
            Box(g, "SteelLeaf", new Vector3(0, midY, -.010f), new Vector3(width, dh, .034f), steelDoor, true);
            foreach (float y in new[] { .89f, 1.03f })
            {
                P.Cylinder(g, "LockCyl_" + y, new Vector3(-width / 2f + .13f, y, -.032f), new Vector3(.040f, .014f, .040f), silver, Quaternion.Euler(90, 0, 0));
                Box(g, "LockSlot_" + y, new Vector3(-width / 2f + .13f, y, -.040f), new Vector3(.015f, .003f, .003f), black);
            }
            foreach (float y in new[] { .24f, 1.15f, 1.96f })
                P.Cylinder(g, "Hinge_" + y, new Vector3(width / 2f + .018f, y, -.024f), new Vector3(.022f, .075f, .022f), silver, Quaternion.identity);
            var sign = P.Group(g, "UtilityPlacard_" + code);
            sign.localPosition = new Vector3(0, 1.56f, -.030f);
            Box(sign, "Backing", Vector3.zero, new Vector3(.155f, .175f, .006f), navy);
            Box(sign, "YellowBar", new Vector3(0, .062f, -.004f), new Vector3(.136f, .028f, .003f), yellow);
            Label(sign, "Warning", "관계자 외 출입금지", new Vector3(0, .062f, -.006f), new Vector2(.132f, .025f), new Color(.06f, .07f, .10f), 26);
            Label(sign, "Title", labelText, new Vector3(0, -.018f, -.005f), new Vector2(.136f, .070f), Color.white, 42);
        }

        public static void Add3FCableRailing(Transform details, string name, Vector3 a, Vector3 b, bool skipStartPost = false, float barOffsetStep = 1.55f, bool addCollider = true)
        {
            var rg = P.Group(details, name);
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < .02f) return;
            Vector3 mid = (a + b) / 2f;
            rg.localPosition = mid;
            rg.localRotation = Quaternion.identity;
            bool sloped = Mathf.Abs(diff.y) > .02f;
            var barRot = Quaternion.LookRotation(diff.normalized);
            if (!sloped)
            {
                var curb = Box(rg, "FloorCurb", new Vector3(0, .022f, 0), new Vector3(.042f, .044f, len), black);
                curb.localRotation = barRot;
            }
            var top = Box(rg, "TopRail", new Vector3(0, 1.02f, 0), new Vector3(.032f, .028f, len), black);
            top.localRotation = barRot;
            foreach (float barY in new[] { .26f, .51f, .76f })
            {
                var cable = Box(rg, "Cable_" + barY, new Vector3(0, barY, 0), new Vector3(.011f, .011f, len), black);
                cable.localRotation = barRot;
            }
            int posts = Mathf.Max(1, Mathf.RoundToInt(len / barOffsetStep));
            for (int k = skipStartPost ? 1 : 0; k <= posts; k++)
                Box(rg, "Post_" + k, Vector3.Lerp(a, b, k / (float)posts) - mid + Vector3.up * .51f, new Vector3(.026f, 1.02f, .026f), black);
            if (addCollider)
            {
                var col = rg.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0, .55f, 0);
                Vector3 horiz = new Vector3(diff.x, 0, diff.z);
                if (!sloped && horiz.sqrMagnitude > .001f)
                {
                    rg.localRotation = Quaternion.LookRotation(horiz.normalized);
                    var inv = Quaternion.Inverse(rg.localRotation);
                    foreach (Transform ch in rg)
                    {
                        ch.localPosition = inv * ch.localPosition;
                        ch.localRotation = inv * ch.localRotation;
                    }
                    col.size = new Vector3(.13f, 1.10f, len);
                }
                else
                {
                    col.size = new Vector3(Mathf.Abs(diff.x) + .13f, Mathf.Abs(diff.y) + 1.10f, Mathf.Abs(diff.z) + .13f);
                }
                rg.gameObject.layer = obstacle;
            }
        }

        public static void AddStairRail(Transform parent, Vector3 start, Vector3 end)
        {
            var height = Vector3.up * .92f;
            P.Tube(parent, "Handrail", start + height, end + height, .037f, black);
            int posts = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start, end) / 1.40f));
            for (int i = 0; i <= posts; i++)
            {
                var foot = Vector3.Lerp(start, end, i / (float)posts);
                P.Tube(parent, "RailPost", foot, foot + height, .029f, black);
            }
        }

        public static void AddEscapePlanSign(Transform parent, string name, Vector3 pos, float yaw, string floorTitle)
        {
            var g = Face(parent, name, pos, yaw);
            Box(g, "MountBacking", new Vector3(0, 1.48f, -.010f), new Vector3(1.06f, .70f, .020f), black);
            Box(g, "HeaderBand", new Vector3(0, 1.76f, -.022f), new Vector3(1.02f, .11f, .006f), navy);
            Label(g, "HeaderText", "피난안내도  ESCAPE PLAN  컨버전스홀 " + floorTitle, new Vector3(0, 1.76f, -.028f), new Vector2(.96f, .09f), Color.white, 40, TextAnchor.MiddleLeft);
            Box(g, "Sheet", new Vector3(0, 1.42f, -.021f), new Vector3(1.00f, .54f, .004f), white);
            Box(g, "RouteHint", new Vector3(.18f, 1.44f, -.025f), new Vector3(.42f, .32f, .004f), green);
            Box(g, "PlanLegend", new Vector3(-.26f, 1.44f, -.025f), new Vector3(.34f, .36f, .004f), stone);
        }

        public static void AddVendingAndRecycling(GameObject basement, Transform details, Vector3 pos, float yaw, bool includeVending = true)
        {
            var src = basement.transform.Find("Landmarks/BluebellAmenities");
            if (!src) return;
            var group = P.Group(details, "FloorAmenities");
            group.localPosition = pos;
            group.localRotation = Quaternion.Euler(0, yaw, 0);
            if (includeVending)
            {
                var greenVm = UnityEngine.Object.Instantiate(src.Find("GreenVendingMachine").gameObject, group);
                greenVm.name = "GreenVendingMachine";
                greenVm.transform.localPosition = new Vector3(-1.3f, 0, 0);
                greenVm.transform.localRotation = Quaternion.identity;

                var whiteVm = UnityEngine.Object.Instantiate(src.Find("WhiteVendingMachine").gameObject, group);
                whiteVm.name = "WhiteVendingMachine";
                whiteVm.transform.localPosition = new Vector3(-0.15f, 0, 0);
                whiteVm.transform.localRotation = Quaternion.identity;
            }
            var bins = UnityEngine.Object.Instantiate(src.Find("WoodRecyclingStation").gameObject, group);
            bins.name = "WoodRecyclingStation";
            bins.transform.localPosition = new Vector3(includeVending ? 1.85f : 0f, 0, 0);
            bins.transform.localRotation = Quaternion.identity;
        }

        public static void AddArmchairRow(Transform parent, string name, float uStart, float v, float yaw, int count, float stepU = .78f)
        {
            var g = P.Group(parent, name);
            for (int i = 0; i < count; i++)
            {
                var c = Face(g, "Armchair" + i, At(uStart + i * stepU, v), yaw);
                Box(c, "Seat", new Vector3(0, .40f, 0), new Vector3(.56f, .10f, .54f), chairCream, true);
                Box(c, "Back", new Vector3(0, .64f, -.22f), new Vector3(.56f, .38f, .10f), chairCream);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(c, "Arm" + s, new Vector3(s * .29f, .54f, -.02f), new Vector3(.05f, .05f, .50f), chairOak);
                    Box(c, "LegF" + s, new Vector3(s * .29f, .27f, .21f), new Vector3(.045f, .54f, .045f), chairOak);
                    Box(c, "LegB" + s, new Vector3(s * .29f, .27f, -.24f), new Vector3(.045f, .54f, .045f), chairOak);
                }
            }
        }

        public static void AddRoundTableSet(Transform parent, string name, float u, float v)
        {
            var t = P.Group(parent, name);
            t.localPosition = At(u, v);
            P.Cylinder(t, "WhiteTop", new Vector3(0, .73f, 0), new Vector3(.90f, .018f, .90f), white, Quaternion.identity);
            P.Cylinder(t, "Pedestal", new Vector3(0, .37f, 0), new Vector3(.06f, .35f, .06f), silver, Quaternion.identity);
            P.Cylinder(t, "Base", new Vector3(0, .025f, 0), new Vector3(.49f, .018f, .49f), white, Quaternion.identity);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, .38f, 0);
            col.size = new Vector3(.90f, .76f, .90f);
            t.gameObject.layer = obstacle;
            for (int j = 0; j < 3; j++)
            {
                float angle = (j * 120) * Mathf.Deg2Rad;
                var ch = Face(t, "Chair" + j, new Vector3(.76f * Mathf.Cos(angle), 0, .76f * Mathf.Sin(angle)), 0);
                ch.localRotation = Quaternion.LookRotation(-ch.localPosition);
                Box(ch, "Seat", new Vector3(0, .42f, 0), new Vector3(.48f, .07f, .46f), j == 1 ? chairCream : black, true);
                Box(ch, "Back", new Vector3(0, .66f, -.20f), new Vector3(.48f, .36f, .07f), j == 1 ? chairCream : black);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(ch, "LegF" + s, new Vector3(s * .22f, .21f, .18f), new Vector3(.04f, .42f, .04f), chairOak);
                    Box(ch, "LegB" + s, new Vector3(s * .22f, .21f, -.18f), new Vector3(.04f, .42f, .04f), chairOak);
                }
            }
        }
    }
}
