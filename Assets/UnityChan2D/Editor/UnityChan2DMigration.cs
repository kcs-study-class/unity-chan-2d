// Unity 5.x 向け UnityChan2D デモを Unity 6 で動かすための移行ツール。
// メニュー「KTC/UnityChan2D/...」から実行する。
//  1. TMP Essential Resources を取り込む
//  2. タグ・レイヤー・Sorting Layer と Build Settings のシーン一覧を設定する
//  3. シーン内の GUIText (Unity 2019.3 で削除) を TextMeshPro (UGUI) に置き換える
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace KTC.UnityChan2D.EditorTools
{
    public static class UnityChan2DMigration
    {
        private const string MenuRoot = "KTC/UnityChan2D/";
        private const string SceneDir = "Assets/UnityChan2D/Demo/Scenes/";
        private const string FontPath = "Assets/UnityChan2D/Demo/Fonts/slkscrb.ttf";
        private const string FontAssetPath = "Assets/UnityChan2D/Demo/Fonts/slkscrb SDF.asset";
        private const string CanvasName = "HUD Canvas";

        private static readonly string[] DemoScenes =
        {
            SceneDir + "Start.unity",
            SceneDir + "Loading 1-1.unity",
            SceneDir + "Intro 1-1.unity",
            SceneDir + "World 1-1.unity",
        };

        // 旧 TagManager の Sorting Layer。シーンは uniqueID で参照するので値を変えない。
        private static readonly (string name, uint id)[] SortingLayers =
        {
            ("Coin", 3534837493u),
            ("Block", 2494971979u),
            ("UI", 4086813705u),
        };

        [MenuItem(MenuRoot + "1. TMP Essential Resources を取り込む")]
        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0)
            {
                Debug.Log("[UnityChan2DMigration] TMP Essential Resources は取り込み済みです。");
                return;
            }
            string package = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(package, false);
            Debug.Log("[UnityChan2DMigration] TMP Essential Resources を取り込みました。");
        }

        [MenuItem(MenuRoot + "2. タグ・レイヤー・ビルドシーンを設定する")]
        public static void ApplyProjectSettings()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

            var tags = tagManager.FindProperty("tags");
            AddUnique(tags, "DamageObject");

            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(8).stringValue = "Ground";
            layers.GetArrayElementAtIndex(9).stringValue = "Player";

            var sorting = tagManager.FindProperty("m_SortingLayers");
            foreach (var (name, id) in SortingLayers)
            {
                bool exists = false;
                for (int i = 0; i < sorting.arraySize; i++)
                {
                    if (sorting.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID").uintValue == id)
                    {
                        exists = true;
                        break;
                    }
                }
                if (exists) continue;
                sorting.InsertArrayElementAtIndex(sorting.arraySize);
                var e = sorting.GetArrayElementAtIndex(sorting.arraySize - 1);
                e.FindPropertyRelative("name").stringValue = name;
                e.FindPropertyRelative("uniqueID").uintValue = id;
                e.FindPropertyRelative("locked").boolValue = false;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();

            var scenes = DemoScenes.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!DemoScenes.Contains(s.path)) scenes.Add(s);
            }
            EditorBuildSettings.scenes = scenes.ToArray();

            // デモは新 Input System を使うので「Input System Package (New)」にする。反映には Editor の再起動が要る。
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var handler = player.FindProperty("activeInputHandler");
            bool needsRestart = handler != null && handler.intValue != 1;
            if (needsRestart)
            {
                handler.intValue = 1;
                player.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[UnityChan2DMigration] タグ・レイヤー・Sorting Layer・ビルドシーン・入力方式を設定しました。"
                      + (needsRestart ? " Active Input Handling を Input System Package (New) に変えたので Editor を再起動してください。" : ""));
        }

        [MenuItem(MenuRoot + "3. GUIText を TextMeshPro に置き換える")]
        public static void ConvertAllScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var font = GetOrCreateFontAsset();
            foreach (var path in DemoScenes)
            {
                ConvertScene(path, font);
            }
            Debug.Log("[UnityChan2DMigration] GUIText の置き換えが終わりました。");
        }

        private static void AddUnique(SerializedProperty array, string value)
        {
            for (int i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).stringValue == value) return;
            }
            array.InsertArrayElementAtIndex(array.arraySize);
            array.GetArrayElementAtIndex(array.arraySize - 1).stringValue = value;
        }

        private static TMP_FontAsset GetOrCreateFontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic);
            asset.name = Path.GetFileNameWithoutExtension(FontAssetPath);
            AssetDatabase.CreateAsset(asset, FontAssetPath);
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.atlasTextures[0].name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            // 本文の文字を先に焼いておく
            asset.TryAddCharacters("0123456789 -xXABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        // ---- シーン YAML の読み取り ----

        private class GuiTextData
        {
            public long fileId;
            public long gameObjectId;
            public string text = "";
            public int anchor;
            public int fontSize;
            public int fontStyle;
            public Color32 color = new Color32(255, 255, 255, 255);
            public Vector2 pixelOffset = Vector2.zero;
        }

        private class SceneYaml
        {
            public readonly Dictionary<long, string> goName = new Dictionary<long, string>();
            public readonly Dictionary<long, long> goTransform = new Dictionary<long, long>();
            public readonly Dictionary<long, long> trFather = new Dictionary<long, long>();
            public readonly Dictionary<long, long> trGameObject = new Dictionary<long, long>();
            public readonly Dictionary<long, Vector3> trLocalPos = new Dictionary<long, Vector3>();
            public readonly List<GuiTextData> guiTexts = new List<GuiTextData>();
            // script guid -> (field name -> referenced fileID)
            public readonly List<(string scriptGuid, Dictionary<string, long> refs)> behaviours = new List<(string, Dictionary<string, long>)>();
        }

        private static readonly Regex DocHeader = new Regex(@"^--- !u!(\d+) &(-?\d+)", RegexOptions.Multiline);

        private static SceneYaml ParseScene(string path)
        {
            string text = File.ReadAllText(path);
            var result = new SceneYaml();
            var headers = DocHeader.Matches(text);
            for (int h = 0; h < headers.Count; h++)
            {
                int start = headers[h].Index;
                int end = h + 1 < headers.Count ? headers[h + 1].Index : text.Length;
                string body = text.Substring(start, end - start);
                int classId = int.Parse(headers[h].Groups[1].Value);
                long id = long.Parse(headers[h].Groups[2].Value);
                switch (classId)
                {
                    case 1:
                        result.goName[id] = Field(body, "m_Name");
                        break;
                    case 4:
                        result.trGameObject[id] = Ref(body, "m_GameObject");
                        result.trFather[id] = Ref(body, "m_Father");
                        result.trLocalPos[id] = Vec3(body, "m_LocalPosition");
                        result.goTransform[result.trGameObject[id]] = id;
                        break;
                    case 132:
                        var g = new GuiTextData
                        {
                            fileId = id,
                            gameObjectId = Ref(body, "m_GameObject"),
                            text = Field(body, "m_Text"),
                            anchor = Int(body, "m_Anchor"),
                            fontSize = Int(body, "m_FontSize"),
                            fontStyle = Int(body, "m_FontStyle"),
                        };
                        var rgba = Regex.Match(body, @"rgba: (\d+)");
                        if (rgba.Success)
                        {
                            uint v = uint.Parse(rgba.Groups[1].Value);
                            g.color = new Color32((byte)(v & 0xFF), (byte)((v >> 8) & 0xFF), (byte)((v >> 16) & 0xFF), (byte)(v >> 24));
                        }
                        var off = Regex.Match(body, @"m_PixelOffset: \{x: (-?[\d.]+), y: (-?[\d.]+)\}");
                        if (off.Success)
                        {
                            g.pixelOffset = new Vector2(float.Parse(off.Groups[1].Value), float.Parse(off.Groups[2].Value));
                        }
                        result.guiTexts.Add(g);
                        break;
                    case 114:
                        var script = Regex.Match(body, @"m_Script: \{fileID: \d+, guid: ([0-9a-f]+)");
                        if (!script.Success) break;
                        var refs = new Dictionary<string, long>();
                        foreach (Match m in Regex.Matches(body, @"^  (\w+): \{fileID: (-?\d+)\}", RegexOptions.Multiline))
                        {
                            refs[m.Groups[1].Value] = long.Parse(m.Groups[2].Value);
                        }
                        result.behaviours.Add((script.Groups[1].Value, refs));
                        break;
                }
            }
            return result;
        }

        private static string Field(string body, string name)
        {
            var m = Regex.Match(body, "^  " + name + @": ?(.*)$", RegexOptions.Multiline);
            return m.Success ? m.Groups[1].Value.TrimEnd('\r') : "";
        }

        private static int Int(string body, string name)
        {
            int.TryParse(Field(body, name), out int v);
            return v;
        }

        private static long Ref(string body, string name)
        {
            var m = Regex.Match(body, "^  " + name + @": \{fileID: (-?\d+)", RegexOptions.Multiline);
            return m.Success ? long.Parse(m.Groups[1].Value) : 0;
        }

        private static Vector3 Vec3(string body, string name)
        {
            var m = Regex.Match(body, "^  " + name + @": \{x: (-?[\d.eE+-]+), y: (-?[\d.eE+-]+), z: (-?[\d.eE+-]+)\}", RegexOptions.Multiline);
            if (!m.Success) return Vector3.zero;
            return new Vector3(float.Parse(m.Groups[1].Value), float.Parse(m.Groups[2].Value), float.Parse(m.Groups[3].Value));
        }

        private static string HierarchyPath(SceneYaml y, long goId)
        {
            var names = new List<string>();
            long go = goId;
            int guard = 0;
            while (go != 0 && guard++ < 64)
            {
                names.Insert(0, y.goName.TryGetValue(go, out var n) ? n : "?");
                if (!y.goTransform.TryGetValue(go, out var tr)) break;
                long father = y.trFather.TryGetValue(tr, out var f) ? f : 0;
                go = father != 0 && y.trGameObject.TryGetValue(father, out var pg) ? pg : 0;
            }
            return string.Join("/", names);
        }

        private static string PathOf(Transform t)
        {
            var names = new List<string>();
            for (; t != null; t = t.parent) names.Insert(0, t.name);
            return string.Join("/", names);
        }

        // ---- 置き換え ----

        private static void ConvertScene(string scenePath, TMP_FontAsset font)
        {
            var yaml = ParseScene(scenePath);
            if (yaml.guiTexts.Count == 0)
            {
                Debug.Log($"[UnityChan2DMigration] {scenePath}: GUIText なし (変換済み?)");
                return;
            }

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
            var used = new HashSet<Transform>();

            var canvas = CreateCanvas();
            var converted = new Dictionary<long, TextMeshProUGUI>();

            foreach (var g in yaml.guiTexts)
            {
                string path = HierarchyPath(yaml, g.gameObjectId);
                Vector3 localPos = yaml.goTransform.TryGetValue(g.gameObjectId, out var trId) ? yaml.trLocalPos[trId] : Vector3.zero;
                var source = all.FirstOrDefault(t => !used.Contains(t) && PathOf(t) == path && Vector3.Distance(t.localPosition, localPos) < 0.0001f)
                             ?? all.FirstOrDefault(t => !used.Contains(t) && PathOf(t) == path);
                Vector3 viewport = source != null ? source.position : localPos;
                if (source != null) used.Add(source);

                var tmp = CreateText(canvas.transform, source != null ? source.name : path, g, viewport, font);
                converted[g.fileId] = tmp;

                // GUIText だけを持っていた空の GameObject は不要になるので消す
                if (source != null && source.childCount == 0 && source.GetComponents<Component>().Length == 1
                    && !PrefabUtility.IsPartOfPrefabInstance(source.gameObject))
                {
                    Object.DestroyImmediate(source.gameObject);
                }
            }

            RebindReferences(yaml, converted, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UnityChan2DMigration] {scenePath}: GUIText {converted.Count} 個を TextMeshPro に置き換えました。");
        }

        private static Canvas CreateCanvas()
        {
            var go = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            // 旧デモの Game ビュー (960x600 前後) で GUIText のピクセルサイズを想定した見た目に合わせる
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 600);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static readonly Vector2[] AnchorPivot =
        {
            new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f),
        };

        private static readonly TextAlignmentOptions[] AnchorAlign =
        {
            TextAlignmentOptions.TopLeft, TextAlignmentOptions.Top, TextAlignmentOptions.TopRight,
            TextAlignmentOptions.Left, TextAlignmentOptions.Center, TextAlignmentOptions.Right,
            TextAlignmentOptions.BottomLeft, TextAlignmentOptions.Bottom, TextAlignmentOptions.BottomRight,
        };

        private static TextMeshProUGUI CreateText(Transform parent, string name, GuiTextData g, Vector3 viewport, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            var anchor = new Vector2(viewport.x, viewport.y);
            int a = Mathf.Clamp(g.anchor, 0, 8);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = AnchorPivot[a];
            rt.anchoredPosition = g.pixelOffset;
            rt.sizeDelta = Vector2.zero;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = g.text;
            tmp.fontSize = g.fontSize > 0 ? g.fontSize : 16;
            tmp.color = g.color;
            tmp.alignment = AnchorAlign[a];
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.fontStyle = g.fontStyle switch
            {
                1 => FontStyles.Bold,
                2 => FontStyles.Italic,
                3 => FontStyles.Bold | FontStyles.Italic,
                _ => FontStyles.Normal,
            };
            return tmp;
        }

        private static void RebindReferences(SceneYaml yaml, Dictionary<long, TextMeshProUGUI> converted, UnityEngine.SceneManagement.Scene scene)
        {
            var behaviours = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(b => b != null).ToList();
            foreach (var (scriptGuid, refs) in yaml.behaviours)
            {
                var targets = refs.Where(kv => converted.ContainsKey(kv.Value)).ToList();
                if (targets.Count == 0) continue;

                string scriptPath = AssetDatabase.GUIDToAssetPath(scriptGuid);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath);
                var type = script != null ? script.GetClass() : null;
                if (type == null) continue;

                foreach (var b in behaviours.Where(b => b.GetType() == type))
                {
                    var so = new SerializedObject(b);
                    foreach (var kv in targets)
                    {
                        var prop = so.FindProperty(kv.Key);
                        if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                        {
                            prop.objectReferenceValue = converted[kv.Value];
                        }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }
}
