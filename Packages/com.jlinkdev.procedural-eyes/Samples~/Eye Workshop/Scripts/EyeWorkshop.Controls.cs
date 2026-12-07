using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JLink.Eyes.Workshop
{
    public sealed partial class EyeWorkshop
    {
        VisualElement root, side, viewport, panel, overlay, tray;
        ScrollView scroll;
        Label notice;
        Button undoButton, redoButton;
        readonly List<Button> tabs = new List<Button>();
        readonly List<Button> cards = new List<Button>();
        static readonly List<string> HumanColorwayLabels = new List<string>
            { "Slate Blue", "Gray-Green", "Deep Brown", "Amber", "Hazel", "Chestnut" };
        static readonly List<string> HumanColorwayLabelsWithCustom = new List<string>(HumanColorwayLabels) { "Custom" };
        Action syncRoam, syncDepth;
        int tab = 2;
        bool extraGaze;

        void BuildInterface()
        {
            root = Box(document.rootVisualElement, "eye-workshop");
            root.AddToClassList("workshop");
            root.EnableInClassList("local-controls", !studioStyle);
            if (layout) root.styleSheets.Add(layout);
            if (studioStyle) { root.styleSheets.Add(studioStyle); root.AddToClassList("sample-studio"); }
            if (identityStyle) root.styleSheets.Add(identityStyle);
            side = Box(root, "sidebar");
            if (identity) identity.CloneTree(side);
            if (!identityStyle)
            {
                var symbol = side.Q<Label>(className: "sample-symbol");
                if (symbol != null)
                {
                    symbol.text = "◉";
                    symbol.AddToClassList("fallback-symbol");
                }
            }
            var tabRow = Box(side, "tabs");
            foreach (string title in new[] { "Form", "Iris", "Gaze" })
            {
                int index = tabs.Count;
                tabs.Add(ActionButton(tabRow, title, "Tab" + title, () => {
                    if (tab == index) return;
                    tab = index;
                    RefreshPanel();
                    scroll.scrollOffset = Vector2.zero;
                }));
            }
            scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("inspector");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            side.Add(scroll);
            panel = scroll.contentContainer;
            var footer = Box(side, "footer");
            notice = Text(footer, "", "notice");
            notice.style.display = DisplayStyle.None;
            var history = Box(footer, "row");
            undoButton = ActionButton(history, "Undo", "Undo", () => Restore(undo, redo), "action-undo");
            redoButton = ActionButton(history, "Redo", "Redo", () => Restore(redo, undo), "action-redo");
            var keep = ActionButton(footer, "Keep a copy", "KeepCopy", () => {
                copies.Add(state.design.Clone());
                ShowNotice("Kept copy " + copies.Count + " · open it in Form");
                if (tab == 0) RefreshPanel();
            }, "action-keep-a-copy");
            keep.AddToClassList("primary");
            ActionButton(footer, "Save design", "SaveDesign", SaveDesign, "action-save-design");

            var work = Box(root, "work-area");
            viewport = Box(work, "viewport");
            viewport.name = "EyeViewport";
            overlay = Box(viewport, "guide-overlay");
            overlay.pickingMode = PickingMode.Ignore;
            overlay.generateVisualContent += DrawGuide;
            var tools = Box(viewport, "view-tools");
            ActionButton(tools, "Fit", "Fit", () => { zoom = 1; RefreshCamera(); }, "action-fit");
            ActionButton(tools, "Front", "Front", () => { yaw = pitch = 0; RefreshCamera(); }, "action-front");
            var guide = ActionButton(tools, "Guides", "Guides", () => {
                guides = !guides;
                trailCount = 0;
                root.Q<Button>("Guides").EnableInClassList("chosen", guides);
                overlay.MarkDirtyRepaint();
            }, "action-guides");
            guide.EnableInClassList("chosen", guides);
            var display = Box(viewport, "display-tools");
            var lighting = ActionButton(display, "☀", "Lighting", () => {
                dimLight = !dimLight;
                studioLight.intensity = studioIntensity * (dimLight ? .48f : 1);
                studioLight.transform.localRotation = Quaternion.Euler(dimLight ? 14 : 35, dimLight ? 148 : 220, 0);
            }, "action-lighting");
            lighting.tooltip = "Change studio lighting";
            ActionButton(display, "□", "Focus", () => {
                focus = !focus;
                root.EnableInClassList("focus-view", focus);
            }, "action-focus").tooltip = "Expand or restore the viewport";

            if (shelfTemplate) shelfTemplate.CloneTree(work);
            tray = work.Q("preset-cards") ?? Box(work, "studio-shelf");
            foreach (EyeSpecies species in Enum.GetValues(typeof(EyeSpecies)))
            {
                var preset = species;
                var card = ActionButton(tray, "", "Preset" + species, () => SelectDesign(EyeSettings.Preset(preset)), "preset");
                int index = (int)species;
                if (presetPreviews != null && index < presetPreviews.Length)
                    card.Add(new Image { image = presetPreviews[index], scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore });
                Text(card, species.ToString(), "preset-title").pickingMode = PickingMode.Ignore;
                cards.Add(card);
            }
            BindViewport();
            root.RegisterCallback<KeyDownEvent>(e => {
                if (!(e.ctrlKey || e.commandKey) || (e.keyCode != KeyCode.Z && e.keyCode != KeyCode.Y)) return;
                bool forward = e.shiftKey || e.keyCode == KeyCode.Y;
                Restore(forward ? redo : undo, forward ? undo : redo);
                e.StopPropagation();
            });
        }

        void SelectDesign(EyeSettings design)
        {
            float previousSize = view.orthographicSize;
            Edit(() => state.design = design.Clone(), ApplyDesign);
            if (previousSize > 0 && view.orthographicSize > 0)
            {
                zoom *= previousSize / view.orthographicSize;
                RefreshCamera();
            }
            RefreshPanel();
        }

        void RefreshPanel()
        {
            EndGesture();
            panel.Clear();
            syncRoam = syncDepth = null;
            for (int i = 0; i < tabs.Count; i++) tabs[i].EnableInClassList("chosen", i == tab);
            for (int i = 0; i < cards.Count; i++) cards[i].EnableInClassList("active-preset", i == (int)state.design.species);
            if (tab == 0) FormPanel();
            else if (tab == 1) IrisPanel();
            else GazePanel();
            UpdateHistoryButtons();
        }

        void FormPanel()
        {
            Section("Eye group");
            CountControl();
            Slider(panel, "Eye spacing", "Spacing", .55f, 2.6f, state.spacing, v => state.spacing = v, ApplyDesign);
            Section("Globe");
            var d = state.design;
            Slider(panel, "Diameter", "EyeSize", .4f, 1.6f, d.size, v => d.size = v, ApplyDesign);
            Slider(panel, "Width", "EyeWidth", .5f, 1.5f, d.width, v => d.width = v, ApplyDesign);
            Slider(panel, "Height", "EyeHeight", .5f, 1.5f, d.height, v => d.height = v, ApplyDesign);
            Slider(panel, "Depth", "EyeDepth", .5f, 1.5f, d.depth, v => d.depth = v, ApplyDesign);
            if (d.species != EyeSpecies.Dragonfly)
                Fraction(panel, "Corneal curvature", "Cornea", d.corneaBulge, v => d.corneaBulge = v);
            Section("Design shelf");
            for (int i = 0; i < copies.Count; i++)
            {
                EyeSettings copy = copies[i];
                string label = "Copy " + (i + 1) + " · " + copy.species + " · " + copy.seed;
                ActionButton(panel, label, "Copy" + i, () => SelectDesign(copy), "design-entry").tooltip = label;
            }
            SavedDesignControls();
        }

        void CountControl()
        {
            var row = Box(panel, "small-row");
            Text(row, "Linked eyes", "parameter");
            var field = new IntegerField { name = "LinkedEyes", value = state.count, isDelayed = true };
            row.Add(field);
            field.RegisterValueChangedCallback(e => {
                int count = Mathf.Clamp(e.newValue, 1, 8);
                field.SetValueWithoutNotify(count);
                Edit(() => state.count = count, ApplyDesign);
            });
        }

        void IrisPanel()
        {
            EyeSettings d = state.design;
            bool compound = d.species == EyeSpecies.Dragonfly;
            if (compound)
            {
                Section("Compound surface");
                ColorControl("Facet color", d.facetColor, c => d.facetColor = c);
                ColorControl("Accent color", d.accentColor, c => d.accentColor = c);
                Fraction(panel, "Facet size", "FacetSize", d.facetSize, v => d.facetSize = v);
                Fraction(panel, "Facet highlights", "FacetHighlight", d.facetHighlight, v => d.facetHighlight = v);
                Toggle(panel, "Pseudopupil", "Pseudopupil", d.pseudopupil, v => d.pseudopupil = v, ApplyDesign);
            }
            else
            {
                Section("Iris");
                IrisColors(d);
                Slider(panel, "Iris diameter (%)", "IrisDiameter", 15, 98, d.irisDiameter * 100, v => d.irisDiameter = v / 100, ApplyDesign);
                Fraction(panel, "Radial fibers", "Fibers", d.fibers, v => d.fibers = v);
                Fraction(panel, "Flecks", "Flecks", d.flecks, v => d.flecks = v);
                Fraction(panel, "Outer rim", "Rim", d.limbalRing, v => d.limbalRing = v);
                if (d.species == EyeSpecies.Human)
                {
                    Section("Human iris structure");
                    Fraction(panel, "Crypt relief", "CryptRelief", d.cryptRelief, v => d.cryptRelief = v)
                        .tooltip = "Change the depth of the openings in the iris tissue.";
                    Fraction(panel, "Contraction furrows", "ContractionFurrows", d.contractionFurrows, v => d.contractionFurrows = v)
                        .tooltip = "Change the strength of curved folds in the outer iris.";
                    Fraction(panel, "Collarette prominence", "CollaretteProminence", d.collaretteProminence, v => d.collaretteProminence = v)
                        .tooltip = "Change the relief of the irregular ridge around the pupillary zone.";
                    Fraction(panel, "Central pigmentation", "CentralPigmentation", d.centralPigmentation, v => d.centralPigmentation = v)
                        .tooltip = "Change the amount of accent pigment near the pupil.";
                }
                Section("Sclera");
                ColorControl("Sclera color", d.scleraColor, c => d.scleraColor = c);
                Fraction(panel, "Vein density", "Veins", d.veins, v => d.veins = v);
                Section("Aperture");
                Dropdown(panel, "Constricted shape", "PupilShape", new List<string> { "Round", "Vertical slit", "W-shaped", "Star" },
                    (int)d.pupilShape, index => d.pupilShape = (PupilShape)index, ApplyDesign);
                Dropdown(panel, "Dilated shape", "DilatedShape", new List<string> { "Round", "Vertical slit", "W-shaped", "Star" },
                    (int)d.dilatedPupilShape, index => d.dilatedPupilShape = (PupilShape)index, ApplyDesign);
                var minimum = Fraction(panel, "Smallest pupil", "MinPupil", d.minPupil, v => d.minPupil = Mathf.Min(v,d.maxPupil));
                var maximum = Fraction(panel, "Largest pupil", "MaxPupil", d.maxPupil, v => d.maxPupil = Mathf.Max(v,d.minPupil));
                minimum.RegisterValueChangedCallback(_ => minimum.SetValueWithoutNotify(d.minPupil * 100));
                maximum.RegisterValueChangedCallback(_ => maximum.SetValueWithoutNotify(d.maxPupil * 100));
                Fraction(panel, "Emission", "Emission", d.emission, v => d.emission = v);
            }
            Section("Individual");
            var seedRow = Box(panel, "small-row");
            Text(seedRow, d.species == EyeSpecies.Human ? "Person seed" : "Marking seed", "parameter");
            var seed = new IntegerField { name = "IndividualSeed", value = d.seed, isDelayed = true };
            if (d.species == EyeSpecies.Human)
                seed.tooltip = "Both eyes share this person's tissue traits. Their eye indices give them different markings.";
            seedRow.Add(seed);
            seed.RegisterValueChangedCallback(e => Edit(() => d.seed = e.newValue, ApplyDesign));
            Toggle(panel, "Lock palette", "LockPalette", d.lockPalette, v => d.lockPalette = v, null);
            if (compound) Toggle(panel, "Lock facets", "LockFacets", d.lockFacets, v => d.lockFacets = v, null);
            else Toggle(panel, "Lock pupil", "LockPupil", d.lockPupil, v => d.lockPupil = v, null);
            ActionButton(panel, "New individual", "NewIndividual", () => {
                Edit(() => d.NewIndividual(unchecked(d.seed * 1664525 + 1013904223)), ApplyDesign);
                RefreshPanel();
            });
        }

        void GazePanel()
        {
            Section("Eye group");
            CountControl();
            Section("Tracking");
            Toggle roam = null;
            Dropdown(panel, "Target", "Target", new List<string> { "Moving bead", "Rest pose" }, state.track ? 0 : 1,
                index => state.track = index == 0, () => { ApplyGaze(); roam.SetEnabled(state.track); });
            roam = Toggle(panel, "Auto roam", "AutoRoam", state.roam, SetRoam, ApplyGaze);
            roam.SetEnabled(state.track);
            syncRoam = () => roam.SetValueWithoutNotify(state.roam);
            Slider(panel, "Turn speed (°/s)", "TurnSpeed", 0, 360, state.turnSpeed, v => state.turnSpeed = v, ApplyGaze);
            if (state.design.species != EyeSpecies.Dragonfly)
            {
                Section("Pupil");
                var dilation = Slider(panel, "Dilation (%)", "Dilation", 0, 100, state.dilation * 100, v => state.dilation = v / 100, ApplyGaze);
                void ShowManualDilation() => dilation.style.display = state.pupilMode == EyePupilMode.Manual ? DisplayStyle.Flex : DisplayStyle.None;
                ShowManualDilation();
                Dropdown(panel, "Response", "PupilResponse", new List<string> { "Manual", "Target distance", "Bead brightness" },
                    (int)state.pupilMode, index => state.pupilMode = (EyePupilMode)index, () => { ApplyGaze(); ShowManualDilation(); });
            }
            var details = new Foldout { text = "Target and motion", value = extraGaze };
            details.AddToClassList("fold");
            panel.Add(details);
            details.RegisterValueChangedCallback(e => extraGaze = e.newValue);
            var depth = Slider(details, "Target depth", "TargetDepth", .25f, 5f, state.targetDepth, v => state.targetDepth = v, ApplyGaze);
            syncDepth = () => depth.SetValueWithoutNotify(state.targetDepth);
            Slider(details, "Bead brightness (%)", "Brightness", 0, 100, state.brightness * 100, v => state.brightness = v / 100, ApplyGaze);
            Slider(details, "Smoothing (s)", "Smoothing", 0, .6f, state.smoothing, v => state.smoothing = v, ApplyGaze);
            Slider(details, "Horizontal limit (°)", "YawLimit", 0, 180, state.horizontal, v => state.horizontal = v, ApplyGaze);
            Slider(details, "Vertical limit (°)", "PitchLimit", 0, 90, state.vertical, v => state.vertical = v, ApplyGaze);
            if (state.design.species != EyeSpecies.Dragonfly)
                Slider(details, "Pupil response speed", "ResponseSpeed", 0, 5, state.responseSpeed, v => state.responseSpeed = v, ApplyGaze);
            Text(details, "Drag the bead to hold it still. Drag empty space to orbit. Scroll to zoom.", "description");
        }

        void IrisColors(EyeSettings design)
        {
            DropdownField field = null;
            if (design.species == EyeSpecies.Human)
            {
                var row = Box(panel, "small-row");
                Text(row, "Palette", "parameter");
                field = new DropdownField { name = "HumanColorway", tooltip = "Set the iris and accent colors together." };
                row.Add(field);
            }
            bool syncing = false;
            void Sync()
            {
                if (field == null) return;
                syncing = true;
                bool named = design.TryGetHumanColorway(out var colorway);
                field.choices = named ? HumanColorwayLabels : HumanColorwayLabelsWithCustom;
                field.SetValueWithoutNotify(named ? HumanColorwayLabels[(int)colorway] : "Custom");
                syncing = false;
            }
            var showIris = ColorControl("Iris color", design.irisColor, c => design.irisColor = c, "IrisColorHex", Sync);
            var showAccent = ColorControl("Accent color", design.accentColor, c => design.accentColor = c, "AccentColorHex", Sync);
            if (field == null) return;
            Sync();
            field.RegisterValueChangedCallback(e => {
                if (syncing) return;
                int index = HumanColorwayLabels.IndexOf(e.newValue);
                if (index < 0) return;
                Edit(() => design.ApplyHumanColorway((HumanIrisColorway)index), ApplyDesign);
                showIris(design.irisColor);
                showAccent(design.accentColor);
                Sync();
            });
        }

        Action<Color> ColorControl(string label, Color color, Action<Color> set, string fieldName = null, Action colorChanged = null)
        {
            var row = Box(panel, "small-row");
            Text(row, label, "parameter");
            var field = new TextField { value = ColorUtility.ToHtmlStringRGB(color), isDelayed = true, maxLength = 7 };
            if (fieldName != null) field.name = fieldName;
            field.AddToClassList("color-hex");
            field.tooltip = label + " (RGB hex)";
            row.Add(field);
            var choices = Box(panel, "swatches");
            var palette = new Color[] { color, new Color(.51f, .32f, .15f), new Color(.24f, .49f, .36f),
                new Color(.27f, .52f, .69f), new Color(.66f,.36f,.76f), new Color(.91f, .87f, .80f) };
            for (int i = 0; i < palette.Length; i++)
            {
                int index = i;
                var swatch = new Button(() => Choose(palette[index])) { tooltip = "#" + ColorUtility.ToHtmlStringRGB(palette[i]) };
                swatch.style.backgroundColor = palette[i];
                choices.Add(swatch);
            }
            field.RegisterValueChangedCallback(e => {
                if (!ColorUtility.TryParseHtmlString("#" + e.newValue.Trim().TrimStart('#'), out Color next))
                {
                    field.SetValueWithoutNotify(ColorUtility.ToHtmlStringRGB(color));
                    return;
                }
                Choose(next);
            });
            void ShowColor(Color value)
            {
                color = value;
                string hex = ColorUtility.ToHtmlStringRGB(value);
                field.SetValueWithoutNotify(hex);
                int selected = Array.FindIndex(palette, 1, c => ColorUtility.ToHtmlStringRGB(c) == hex);
                if (selected < 0)
                {
                    selected = 0;
                    palette[0] = value;
                    choices[0].style.backgroundColor = value;
                    choices[0].tooltip = "#" + hex;
                }
                for (int i = 0; i < palette.Length; i++) choices[i].EnableInClassList("active-color", i == selected);
            }
            void Choose(Color value)
            {
                Edit(() => set(value), ApplyDesign);
                ShowColor(value);
                colorChanged?.Invoke();
            }
            ShowColor(color);
            return ShowColor;
        }

        Slider Fraction(VisualElement parent, string title, string name, float value, Action<float> setter)
        {
            return Slider(parent, title + " (%)", name, 0, 100, value * 100, v => setter(v / 100), ApplyDesign);
        }

        Slider Slider(VisualElement parent, string label, string name, float low, float high, float value,
            Action<float> change, Action apply)
        {
            var slider = sliderTemplate ? sliderTemplate.Instantiate().Q<Slider>() : null;
            if (slider == null)
            {
                slider = new Slider { showInputField = true };
                slider.AddToClassList("fallback-slider");
            }
            slider.label = label;
            slider.name = name;
            slider.lowValue = low;
            slider.highValue = high;
            slider.SetValueWithoutNotify(value);
            parent.Add(slider);
            slider.RegisterCallback<PointerDownEvent>(_ => BeginGesture(), TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerUpEvent>(_ => EndGesture(), TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => EndGesture());
            slider.RegisterValueChangedCallback(e => Edit(() => change(e.newValue), apply));
            return slider;
        }

        void Dropdown(VisualElement parent, string label, string name, List<string> options, int selected, Action<int> change, Action apply)
        {
            var row = Box(parent, "small-row");
            Text(row, label, "parameter");
            var field = new DropdownField(options, selected) { name = name };
            row.Add(field);
            field.RegisterValueChangedCallback(e => Edit(() => change(options.IndexOf(e.newValue)), apply));
        }

        Toggle Toggle(VisualElement parent, string title, string name, bool selected, Action<bool> change, Action apply)
        {
            var field = new Toggle(title) { value = selected, name = name };
            parent.Add(field);
            field.RegisterValueChangedCallback(e => Edit(() => change(e.newValue), apply));
            return field;
        }

        void Section(string title) => Text(panel, title, "section");
        static VisualElement Box(VisualElement parent, string style)
        {
            var child = new VisualElement();
            child.AddToClassList(style);
            parent.Add(child);
            return child;
        }

        static Label Text(VisualElement parent, string value, string style)
        {
            var label = new Label(value);
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        static Button ActionButton(VisualElement parent, string label, string name, Action action, string style = null)
        {
            var button = new Button(action) { text = label, name = name };
            if (style != null) button.AddToClassList(style);
            parent.Add(button);
            return button;
        }

        void ShowNotice(string value)
        {
            notice.text = value;
            notice.style.display = DisplayStyle.Flex;
        }

        void UpdateHistoryButtons()
        {
            undoButton?.SetEnabled(undo.Count > 0);
            redoButton?.SetEnabled(redo.Count > 0);
        }
    }
}
