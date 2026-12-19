using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using magus.ui;
using static magus.editor.UiFactory;

namespace magus.editor
{
    /// <summary>
    /// Magus > UI > Build Combat HUD: builds Addressables/UI/Views/UICombatHudView.prefab from
    /// Docs/Mockups/hud.html, with the sprites from tools/art/hud_art.py. Rerun it after changing the
    /// mockup or the sprites; it replaces the prefab, so hand edits to the prefab are lost (change
    /// this file instead, or stop using the command and edit the prefab from then on).
    /// </summary>
    public static class CombatHudBuilder
    {
        private const string PrefabPath = "Assets/Magus/Addressables/UI/Views/UICombatHudView.prefab";
        private const string WorldFolder = "Assets/Magus/Art/UI/World/";

        private static TMP_FontAsset _display;
        private static TMP_FontAsset _body;
        private static Material _displayInk;
        private static Material _bodyInk;

        [MenuItem("Magus/UI/Build Combat HUD")]
        public static void Build()
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                PrepareSprites();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            _display = ArtImport.Font("MagusDisplay SDF", "Assets/Magus/Fonts/KOMIKAX_.ttf");
            _body = ArtImport.Font("MagusBody SDF", "Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            _displayInk = ArtImport.InkMaterial(_display, "MagusDisplay Ink", 0.22f, UiTheme.Ink);
            _bodyInk = ArtImport.InkMaterial(_body, "MagusBody Ink", 0.22f, UiTheme.Ink);

            var root = BuildHud();
            ArtImport.EnsureFolder("Assets/Magus/Addressables/UI/Views/");
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath, out bool saved);
            Object.DestroyImmediate(root.gameObject);
            AssetDatabase.SaveAssets();

            magus.addressables.AddressableAutoSetting.ApplyAutoAddressing();
            Debug.Log(saved
                ? $"[CombatHudBuilder] Built {PrefabPath} (address UI/Views/UICombatHudView)."
                : "[CombatHudBuilder] Saving the prefab failed.");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        // Sprites, with 9-slice borders (in pixels: 2 per mockup pixel) for the stretchy ones.
        private static void PrepareSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Magus/Art/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (path.Contains("/Fonts/"))
                {
                    continue;
                }
                if (name.StartsWith("world_"))
                {
                    ArtImport.Texture(path, repeat: false);
                    continue;
                }
                ArtImport.Sprite(name, Border(name));
            }
        }

        private static int Border(string name)
        {
            switch (name)
            {
                case "panel": return 34;
                case "bar_frame": return 24;
                case "bar_fill": return 16;
                case "bar_shine": return 10;
                case "keycap": return 22;
                default: return 0;
            }
        }

        private static Sprite S(string name) => ArtImport.Sprite(name, Border(name));

        private static RectTransform BuildHud()
        {
            var root = NewRect("UICombatHudView", null);
            Stretch(root);
            var view = root.gameObject.AddComponent<UICombatHudView>();
            var content = Stretched("Content", root);
            Set(view, "_root", content.gameObject);

            // World-space rings and telegraphs (their own scene root at runtime).
            var world = NewRect("World", content).gameObject.AddComponent<CombatWorldVisuals>();
            Set(world, "_targetRingMaterial", WorldMaterial("mat_target_ring", "world_target_ring", 0f));
            Set(world, "_telegraphMaterial", WorldMaterial("mat_telegraph", "world_telegraph", 0f));
            Set(world, "_wardMaterial", WorldMaterial("mat_ward", null, 1.3f));
            Set(view, "_world", world);

            // Layers under the panels: markers, then words.
            var markers = Stretched("EnemyMarkers", content);
            var markerLayer = markers.gameObject.AddComponent<EnemyMarkerLayer>();
            Set(markerLayer, "_template", BuildMarker(markers));
            Set(view, "_markers", markerLayer);

            var words = Stretched("Words", content);
            var wordLayer = words.gameObject.AddComponent<CombatWordLayer>();
            var wordTemplate = Centered("Word", words, new Vector2(700, 100));
            Set(wordLayer, "_template", AddText(wordTemplate, "PERFECT", _display, _displayInk, UiTheme.Word, Color.white));
            Set(view, "_words", wordLayer);

            BuildRoomPanel(content, view);
            BuildAether(content, view);
            BuildHealth(content, view);
            BuildActionBar(content, view);
            BuildHints(content);

            var so = new SerializedObject(view);
            var icons = so.FindProperty("_icons");
            (string id, string sprite)[] table =
            {
                ("spell_mote", "icon_mote"),
                ("spell_fireball_01", "icon_fireball"),
                ("spell_waterjet_01", "icon_waterjet"),
                ("spell_bubble", "icon_bubble"),
            };
            icons.arraySize = table.Length;
            for (int i = 0; i < table.Length; i++)
            {
                var e = icons.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("SpellId").stringValue = table[i].id;
                e.FindPropertyRelative("Icon").objectReferenceValue = S(table[i].sprite);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(view, "_dodgeIcon", S("icon_dodge"));
            return root;
        }

        private static Material WorldMaterial(string name, string texture, float fresnel)
        {
            var material = ArtImport.ShaderMaterial(WorldFolder + name + ".mat", "Magus/Unlit Transparent");
            material.SetTexture("_BaseMap", texture != null ? ArtImport.Texture(ArtImport.UiArt + texture + ".png", repeat: false) : null);
            material.SetFloat("_FresnelStrength", fresnel);
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- Top left: the room (sandbox: its keys) ----
        private static void BuildRoomPanel(Transform parent, UICombatHudView view)
        {
            var panel = Anchored("Room", parent, new Vector2(0, 1), new Vector2(32, -28), new Vector2(330, 88));
            AddImage(panel, S("panel"), Color.white);
            var title = Anchored("Title", panel, new Vector2(0, 1), new Vector2(22, -12), new Vector2(300, 36));
            Set(view, "_roomTitle", AddText(title, "ROOM 3 / 7", _display, _displayInk, UiTheme.Heading, UiTheme.Cream, TextAlignmentOptions.Left));
            var sub = Anchored("Subtitle", panel, new Vector2(0, 1), new Vector2(23, -52), new Vector2(300, 26));
            Set(view, "_roomSubtitle", AddText(sub, "Ashfen", _body, _bodyInk, UiTheme.Label, UiTheme.Cream, TextAlignmentOptions.Left, bold: true));
        }

        // ---- Top right: Aether ----
        private static void BuildAether(Transform parent, UICombatHudView view)
        {
            var panel = Anchored("Aether", parent, new Vector2(1, 1), new Vector2(-32, -28), new Vector2(160, 62));
            AddImage(panel, S("panel"), Color.white);
            AddImage(Anchored("Icon", panel, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(36, 36)), S("aether"), Color.white);
            var value = Anchored("Value", panel, new Vector2(0, 0.5f), new Vector2(62, 1), new Vector2(90, 40));
            Set(view, "_aether", AddText(value, "142", _display, _displayInk, UiTheme.Heading, UiTheme.Cream, TextAlignmentOptions.Left));
        }

        // ---- Bottom left: HP ----
        private static void BuildHealth(Transform parent, UICombatHudView view)
        {
            var group = Anchored("Health", parent, new Vector2(0, 0), new Vector2(40, 44), new Vector2(440, 64));
            var bars = group.gameObject.AddComponent<HealthBarView>();
            AddText(Anchored("Label", group, new Vector2(0, 1), new Vector2(2, 0), new Vector2(80, 28)), "HP", _display, _displayInk, UiTheme.Key, UiTheme.Cream, TextAlignmentOptions.Left);

            var frame = Anchored("Frame", group, new Vector2(0, 0), Vector2.zero, new Vector2(440, 36));
            AddImage(frame, S("bar_frame"), Color.white);
            var track = Stretched("Track", frame, 4f);
            var chip = Stretched("Chip", track);
            AddImage(chip, S("bar_fill"), UiTheme.HpChip);
            var fill = Stretched("Fill", track);
            AddImage(fill, S("bar_fill"), UiTheme.Hp);
            var shine = Stretched("Shine", fill);
            shine.offsetMin = new Vector2(3, 14);
            shine.offsetMax = new Vector2(-3, -3);
            AddImage(shine, S("bar_shine"), Color.white);
            var value = Anchored("Value", frame, new Vector2(1, 0.5f), new Vector2(-12, 1), new Vector2(200, 32));
            Set(bars, "_fill", fill);
            Set(bars, "_chip", chip);
            Set(bars, "_value", AddText(value, "76 / 100", _display, _displayInk, UiTheme.Value, UiTheme.Cream, TextAlignmentOptions.Right));
            Set(view, "_health", bars);
        }

        // ---- Bottom center: Resonance and the slots ----
        private static void BuildActionBar(Transform parent, UICombatHudView view)
        {
            const float big = 112f, small = 72f, gap = 28f;
            float width = small * 2 + big * 3 + gap * 4;
            var bar = Anchored("ActionBar", parent, new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(width, 240));

            // Slots sit on a line 34 above the bar's bottom; names go under them.
            float x = -width / 2f;
            CombatSlotView Place(string name, float size, float bottom)
            {
                var slot = BuildSlot(name, bar, size);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0f);
                slot.pivot = new Vector2(0.5f, 0f);
                slot.anchoredPosition = new Vector2(x + size / 2f, bottom);
                x += size + gap;
                return slot.GetComponent<CombatSlotView>();
            }
            var mote = Place("Mote", small, 34 + (big - small) / 2f);
            var q = Place("SlotQ", big, 34);
            var e = Place("SlotE", big, 34);
            var r = Place("SlotR", big, 34);
            var dodge = Place("Dodge", small, 34 + (big - small) / 2f);
            Set(view, "_mote", mote);
            SetArray(view, "_prepared", q, e, r);
            Set(view, "_dodge", dodge);

            // Dodge's key cap says SPACE: wider, smaller type.
            var cap = (RectTransform)dodge.transform.Find("KeyCap");
            cap.sizeDelta = new Vector2(76, 30);
            cap.anchoredPosition = new Vector2(-14, 10);
            var capText = cap.GetComponentInChildren<TMP_Text>();
            capText.fontSize = 15f;

            // Resonance gems above the prepared slots, and the word when they're full.
            var pips = Anchored("Resonance", bar, new Vector2(0.5f, 0), new Vector2(0, 34 + big + 22), new Vector2(3 * 34 + 2 * 14, 34), new Vector2(0.5f, 0));
            var resonance = pips.gameObject.AddComponent<ResonanceView>();
            var gems = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                var gem = Anchored($"Pip{i}", pips, new Vector2(0, 0.5f), new Vector2(i * 48, 0), new Vector2(34, 34));
                gems[i] = AddImage(gem, S("pip_resonance_empty"), Color.white);
            }
            SetArray(resonance, "_pips", gems);
            Set(resonance, "_full", S("pip_resonance_full"));
            Set(resonance, "_empty", S("pip_resonance_empty"));
            Set(view, "_resonance", resonance);

            var empowered = Anchored("Empowered", bar, new Vector2(0.5f, 0), new Vector2(0, 34 + big + 60), new Vector2(300, 30), new Vector2(0.5f, 0));
            var label = AddText(empowered, "EMPOWERED", _display, _displayInk, UiTheme.Key, UiTheme.Gold);
            label.characterSpacing = 6f;
            label.enabled = false;
            Set(view, "_empoweredLabel", label);
        }

        private static RectTransform BuildSlot(string name, Transform parent, float size)
        {
            var slot = NewRect(name, parent);
            slot.sizeDelta = new Vector2(size, size);
            var view = slot.gameObject.AddComponent<CombatSlotView>();
            float k = size / 112f;

            var glow = Centered("Glow", slot, new Vector2(160, 160) * k);
            var glowImage = AddImage(glow, S("frame_offense_glow"), UiTheme.Gold);
            glowImage.enabled = false;
            var fill = AddImage(Stretched("Fill", slot), S("frame_offense_fill"), UiTheme.InkSoft);
            var icon = AddImage(Centered("Icon", slot, new Vector2(80, 80) * k, new Vector2(0, -2 * k)), null, Color.white);
            icon.preserveAspect = true;
            var sweep = AddRadial(Stretched("Sweep", slot), S("frame_offense_fill"), UiTheme.CooldownShade);
            sweep.enabled = false;
            var line = AddImage(Stretched("Line", slot), S("frame_offense_line"), Color.white);
            var cooldown = AddText(Stretched("Cooldown", slot), "1.6", _display, _displayInk, Mathf.Round(UiTheme.Cooldown * k), Color.white);
            cooldown.enabled = false;

            var cap = Anchored("KeyCap", slot, new Vector2(0, 1), new Vector2(-8, 8), new Vector2(34, 34));
            AddImage(cap, S("keycap"), Color.white);
            var key = AddText(Stretched("Key", cap), "Q", _display, null, UiTheme.Key, UiTheme.Ink);
            key.rectTransform.anchoredPosition = new Vector2(0, 1);

            var label = Anchored("Name", slot, new Vector2(0.5f, 0), new Vector2(0, -8), new Vector2(size + 70, 24), new Vector2(0.5f, 1));
            var nameText = AddText(label, name, _body, _bodyInk, UiTheme.Label, UiTheme.Cream, bold: true);

            Set(view, "_glow", glowImage);
            Set(view, "_fill", fill);
            Set(view, "_icon", icon);
            Set(view, "_sweep", sweep);
            Set(view, "_line", line);
            Set(view, "_cooldown", cooldown);
            Set(view, "_keyCap", cap.gameObject);
            Set(view, "_key", key);
            Set(view, "_name", nameText);
            SetArray(view, "_fillByKind", S("frame_offense_fill"), S("frame_defense_fill"), S("frame_support_fill"));
            SetArray(view, "_lineByKind", S("frame_offense_line"), S("frame_defense_line"), S("frame_support_line"));
            SetArray(view, "_glowByKind", S("frame_offense_glow"), S("frame_defense_glow"), S("frame_support_glow"));
            return slot;
        }

        // ---- Bottom right: the keys that aren't on the bar ----
        private static void BuildHints(Transform parent)
        {
            var hints = Anchored("Hints", parent, new Vector2(1, 0), new Vector2(-36, 40), new Vector2(320, 56));
            var text = AddText(hints, "Tab  switch target\nF  interact", _body, _bodyInk, UiTheme.Small, UiTheme.Cream, TextAlignmentOptions.BottomRight, bold: true);
            text.lineSpacing = 12f;
            text.alpha = 0.9f;
        }

        // ---- Over each enemy ----
        private static EnemyMarkerView BuildMarker(Transform layer)
        {
            // Pivot at the bottom middle: the layer puts that point above the enemy's head.
            var marker = Anchored("Marker", layer, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 160), new Vector2(0.5f, 0));
            marker.gameObject.AddComponent<CanvasGroup>();
            var view = marker.gameObject.AddComponent<EnemyMarkerView>();

            // HP bar at the bottom.
            var hp = Anchored("Hp", marker, new Vector2(0.5f, 0), Vector2.zero, new Vector2(96, 14), new Vector2(0.5f, 0));
            AddImage(hp, S("bar_frame"), Color.white).pixelsPerUnitMultiplier = 2f;
            var track = Stretched("Track", hp, 3f);
            var fill = Stretched("Fill", track);
            AddImage(fill, S("bar_fill"), UiTheme.Hp).pixelsPerUnitMultiplier = 2f;

            // Statuses and Poise pips above it.
            var row = Anchored("Row", marker, new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(140, 26), new Vector2(0.5f, 0));
            var group = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 4;
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = group.childControlHeight = false;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            var statuses = new Object[4];
            for (int i = 0; i < statuses.Length; i++)
            {
                var icon = NewRect($"Status{i}", row);
                icon.sizeDelta = new Vector2(26, 26);
                statuses[i] = AddImage(icon, S("status_burning"), Color.white);
                icon.gameObject.SetActive(false);
            }
            var poise = new Object[3];
            for (int i = 0; i < poise.Length; i++)
            {
                var pip = NewRect($"Poise{i}", row);
                pip.sizeDelta = new Vector2(16, 16);
                poise[i] = AddImage(pip, S("pip_poise"), UiTheme.Gold);
                pip.gameObject.SetActive(false);
            }

            // The intent: its ring, the shape, its name.
            var intent = Anchored("Intent", marker, new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(96, 112), new Vector2(0.5f, 0));
            var name = Anchored("Name", intent, new Vector2(0.5f, 0), Vector2.zero, new Vector2(200, 22), new Vector2(0.5f, 0));
            var nameText = AddText(name, "Lunge", _body, _bodyInk, UiTheme.Small, UiTheme.Cream, bold: true);
            var ringRoot = Anchored("Ring", intent, new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(92, 92), new Vector2(0.5f, 0));
            AddImage(Stretched("Track", ringRoot), S("ring_track"), Color.white);
            var ring = AddRadial(Stretched("Fill", ringRoot), S("ring"), UiTheme.Element(magus.battle.ElementType.Fire));
            var glyph = AddImage(Centered("Glyph", ringRoot, new Vector2(56, 56)), S("glyph_sword"), Color.white);
            intent.localScale = Vector3.one;

            var staggered = Anchored("Staggered", marker, new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(220, 30), new Vector2(0.5f, 0));
            AddText(staggered, "STAGGERED", _display, _displayInk, UiTheme.Key, UiTheme.Gold);
            staggered.gameObject.SetActive(false);

            Set(view, "_intentRoot", intent.gameObject);
            Set(view, "_ring", ring);
            Set(view, "_glyph", glyph);
            Set(view, "_intentName", nameText);
            SetArray(view, "_statusIcons", statuses);
            SetArray(view, "_poisePips", poise);
            Set(view, "_hpFill", fill);
            Set(view, "_staggered", staggered.gameObject);
            SetArray(view, "_glyphs", S("glyph_sword"), S("glyph_shield"), S("glyph_spiral"));
            SetArray(view, "_statusByElement", S("status_burning"), S("status_wet"), S("status_swept"), S("status_rooted"));
            return view;
        }
    }
}
