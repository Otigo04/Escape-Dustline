using System.Collections.Generic;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The control panel for loot, in German for Orhan: a tab per group, a box per container with its knobs and what it really
    // gives on the chosen map, next to the value without the panel. Everything is stored in Resources/LootControl.asset.
    public sealed class LootControlWindow : EditorWindow
    {
        const string Path = "Assets/_Project/Resources/LootControl.asset";
        const string ContainerFolder = "Assets/_Project/ScriptableObjects/Containers";

        static readonly string[] tabs = { "Kisten", "Schlüsselräume", "Events", "Gegner", "Hausbewohner", "Bosse" };
        static readonly string[] rarities = { "Gewöhnl.", "Ungew.", "Selten", "Episch", "Legendär", "Einzigartig" };

        sealed class Result
        {
            public LootPreview Now, Before;
        }

        readonly Dictionary<ContainerDefinition, Result> results = new Dictionary<ContainerDefinition, Result>();
        readonly HashSet<ContainerDefinition> open = new HashSet<ContainerDefinition>(), listed = new HashSet<ContainerDefinition>();
        SerializedObject panel;
        int tab, map;
        Vector2 scroll;

        [MenuItem("Dustline/Loot Control")]
        public static void Open() => GetWindow<LootControlWindow>("Loot Control").minSize = new Vector2(620f, 480f);

        // The file, with an entry for every container there is. Values that are there stay.
        public static LootControl Ensure()
        {
            var control = AssetDatabase.LoadAssetAtPath<LootControl>(Path);
            if (control == null)
            {
                control = CreateInstance<LootControl>();
                AssetDatabase.CreateAsset(control, Path);
            }
            var so = new SerializedObject(control);
            SerializedProperty kinds = so.FindProperty("kinds");
            foreach (ContainerDefinition box in Containers())
            {
                if (control.Of(box) != null)
                    continue;
                int at = kinds.arraySize++;
                SerializedProperty kind = kinds.GetArrayElementAtIndex(at);
                kind.FindPropertyRelative("container").objectReferenceValue = box;
                Neutral(kind.FindPropertyRelative("tuning"));
            }
            if (so.ApplyModifiedPropertiesWithoutUndo())
                AssetDatabase.SaveAssetIfDirty(control);
            return control;
        }

        public static IEnumerable<ContainerDefinition> Containers() =>
            AssetDatabase.FindAssets("t:ContainerDefinition", new[] { ContainerFolder }).Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p, System.StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<ContainerDefinition>).Where(c => c != null);

        static void Neutral(SerializedProperty tuning)
        {
            foreach (string name in new[] { "fill", "luck", "common", "uncommon", "rare", "epic", "legendary", "unique" })
                tuning.FindPropertyRelative(name).floatValue = 1f;
            tuning.FindPropertyRelative("more").floatValue = 0f;
        }

        void OnEnable()
        {
            panel = new SerializedObject(Ensure());
            Undo.undoRedoPerformed += Forget;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= Forget;
            if (panel != null && panel.targetObject != null)
                AssetDatabase.SaveAssetIfDirty(panel.targetObject);
        }

        void Forget()
        {
            results.Clear();
            Repaint();
        }

        void OnGUI()
        {
            if (panel == null || panel.targetObject == null)
                OnEnable();
            panel.Update();
            var control = (LootControl)panel.targetObject;
            var group = (LootGroup)tab;

            EditorGUILayout.HelpBox("Regler ziehen, unten steht sofort, was drin ist. Gilt ab der nächsten geöffneten Kiste, auch im Play Mode. Rückgängig: Cmd+Z.", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(panel.FindProperty("extraXpPercent"), new GUIContent("Mehr XP (Prozent)"));
            int before = tab;
            tab = GUILayout.Toolbar(tab, tabs);
            int mapBefore = map;
            map = EditorGUILayout.Popup("Vorschau für Karte", map, RaidMaps.All.Select(m => $"{m.Name}  (Beute-Stufe {LootLevels.For(m).Number})").ToArray());
            if (before != tab || mapBefore != map)
                results.Clear();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField($"Alle zusammen: {tabs[tab]}", EditorStyles.boldLabel);
                Knobs(panel.FindProperty(new[] { "crates", "locked", "events", "bodies", "home", "bosses" }[tab]));
            }

            SerializedProperty kinds = panel.FindProperty("kinds");
            for (int i = 0; i < kinds.arraySize; i++)
            {
                SerializedProperty kind = kinds.GetArrayElementAtIndex(i);
                var box = kind.FindPropertyRelative("container").objectReferenceValue as ContainerDefinition;
                if (box != null && LootControl.Belongs(box, group))
                    Box(control, group, box, kind.FindPropertyRelative("tuning"));
            }
            EditorGUILayout.EndScrollView();

            if (EditorGUI.EndChangeCheck() && panel.ApplyModifiedProperties())
                results.Clear();
        }

        void Box(LootControl control, LootGroup group, ContainerDefinition box, SerializedProperty tuning)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                Result result = ResultOf(control, group, box);
                string name = box.Trophy != null || LootControl.IsBody(box) ? box.name.Replace("Container_Corpse", "") : box.DisplayName;
                bool shown = EditorGUILayout.Foldout(open.Contains(box), $"{name}    Ø {result.Now.Things:0.0} Dinge, {result.Now.Worth:0} Münzen ({Change(result.Now.Worth, result.Before.Worth)})", true, EditorStyles.foldoutHeader);
                Toggle(open, box, shown);
                using (new EditorGUILayout.HorizontalScope())
                    for (int r = 0; r < rarities.Length; r++)
                        GUILayout.Label($"{rarities[r]}\n{Percent(result.Now.Rarities[r])}\nohne {Percent(result.Before.Rarities[r])}", EditorStyles.centeredGreyMiniLabel, GUILayout.MinWidth(60f), GUILayout.Height(40f));
                if (!shown)
                    return;
                Knobs(tuning);
                bool list = EditorGUILayout.Foldout(listed.Contains(box), "Was drin sein kann (Chance pro Öffnen)", true);
                Toggle(listed, box, list);
                if (list)
                    foreach ((ItemDefinition item, float chance) in result.Now.Items)
                        EditorGUILayout.LabelField($"{item.DisplayName}  ({rarities[Mathf.Min((int)item.Rarity, 5)]})", Percent(chance));
                if (GUILayout.Button("Beute-Tabelle öffnen", GUILayout.Width(160f)))
                    Selection.activeObject = box.Table;
            }
        }

        static void Knobs(SerializedProperty tuning)
        {
            void Slide(string name, string label) => EditorGUILayout.PropertyField(tuning.FindPropertyRelative(name), new GUIContent(label, tuning.FindPropertyRelative(name).tooltip));
            Slide("more", "Extra-Dinge");
            Slide("fill", "Wie voll");
            Slide("luck", "Glück");
            tuning.isExpanded = EditorGUILayout.Foldout(tuning.isExpanded, "Seltenheiten einzeln (1 = normal)", true);
            if (tuning.isExpanded)
            {
                // the header of the first field is for the plain inspector
                string[] names = { "common", "uncommon", "rare", "epic", "legendary", "unique" };
                for (int r = 0; r < names.Length; r++)
                {
                    SerializedProperty p = tuning.FindPropertyRelative(names[r]);
                    p.floatValue = EditorGUILayout.Slider(rarities[r], p.floatValue, 0f, 5f);
                }
            }
            if (GUILayout.Button("Zurücksetzen", GUILayout.Width(110f)))
                Neutral(tuning);
        }

        Result ResultOf(LootControl control, LootGroup group, ContainerDefinition box)
        {
            if (results.TryGetValue(box, out Result result))
                return result;
            LootLevel level = LootLevels.For(RaidMaps.All[Mathf.Clamp(map, 0, RaidMaps.All.Length - 1)]);
            result = new Result
            {
                Now = LootPreview.Of(box, group, level, control.Odds(box, LootPreview.SourceOf(group), group == LootGroup.Event), 600),
                Before = LootPreview.Of(box, group, level, null, 600)
            };
            return results[box] = result;
        }

        static void Toggle(HashSet<ContainerDefinition> set, ContainerDefinition box, bool on)
        {
            if (on)
                set.Add(box);
            else
                set.Remove(box);
        }

        static string Percent(float share) => share <= 0f ? "–" : share < 0.01f ? "<1 %" : $"{share * 100f:0} %";
        static string Change(float now, float before) => before <= 0f ? "neu" : $"{(now / before - 1f) * 100f:+0;-0;0} %";
    }
}
