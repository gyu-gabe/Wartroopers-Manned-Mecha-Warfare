using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Wartroopers
{
    public enum WartrooperColorChannel { Primary, Secondary, Visor }

    public static class WartrooperPaintPresets
    {
        public static readonly string[] Groups = { "WT_Preset_Neutral", "WT_Preset_Military", "WT_Preset_Industrial", "WT_Preset_Ace", "WT_Preset_Sensor" };
        public static readonly string[][] Hex =
        {
            new[] { "F0F0EC", "B8BAB7", "6A6D70", "24272B" },
            new[] { "777A55", "56634B", "3E4A43", "B5A27A" },
            new[] { "4D5258", "627181", "8A6752", "C47A26" },
            new[] { "B92B32", "E8652D", "D9B52C", "315FD4" },
            new[] { "27CFE2", "42D66B", "B449D1", "7657E8" }
        };
    }

    public sealed class Dialog_WartrooperColorPicker : Window
    {
        private readonly WartrooperPawn wartrooper;
        private WartrooperColorChannel channel;
        private Color color;
        private string hex;
        private bool wheelDragging;
        private bool valueDragging;
        private float selectedHue;
        private float selectedSaturation;
        public override Vector2 InitialSize => new Vector2(520f, 420f);
        public WartrooperColorChannel SelectedChannel => channel;

        public Dialog_WartrooperColorPicker(WartrooperPawn wartrooper, WartrooperColorChannel channel)
        {
            this.wartrooper = wartrooper;
            this.channel = channel;
            color = ChannelColor(channel);
            hex = WartrooperHexColor.Format(color);
            RememberHue(color, true);
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            closeOnAccept = false;
        }

        private Color ChannelColor(WartrooperColorChannel selected) => selected == WartrooperColorChannel.Primary
            ? wartrooper.Livery.Primary : selected == WartrooperColorChannel.Secondary
                ? wartrooper.Livery.Secondary : wartrooper.Livery.Visor;

        public void SelectChannel(WartrooperColorChannel selected)
        {
            channel = selected;
            color = ChannelColor(selected);
            hex = WartrooperHexColor.Format(color);
            RememberHue(color, true);
        }

        private void RememberHue(Color chosen, bool resetOnBlack = false)
        {
            Color.RGBToHSV(chosen, out float hue, out float saturation, out float value);
            if (value > 0.0001f || resetOnBlack)
            {
                selectedHue = hue;
                selectedSaturation = saturation;
            }
        }

        protected override void SetInitialSizeAndPosition()
        {
            base.SetInitialSizeAndPosition();
            windowRect = WartrooperPopupPlacement.Beside(ITab_WartrooperVisual.CurrentScreenRect(), windowRect.size,
                UI.screenWidth, UI.screenHeight, 500f);
        }

        internal bool CommitHex()
        {
            if (!WartrooperHexColor.TryParse(hex, out Color entered)) return false;
            Apply(entered);
            return true;
        }

        internal void Apply(Color chosen)
        {
            if (wartrooper == null || wartrooper.Destroyed || wartrooper.Faction != Faction.OfPlayer) return;
            color = chosen;
            hex = WartrooperHexColor.Format(chosen);
            RememberHue(chosen);
            CompWartrooperLivery paint = wartrooper.Livery;
            paint.SetColors(channel == WartrooperColorChannel.Primary ? chosen : paint.Primary,
                channel == WartrooperColorChannel.Secondary ? chosen : paint.Secondary,
                channel == WartrooperColorChannel.Visor ? chosen : paint.Visor);
        }

        public override void DoWindowContents(Rect rect)
        {
            Widgets.Label(new Rect(12f, 3f, 280f, 26f), "WT_PaintTitle".Translate());
            if (Widgets.ButtonText(new Rect(rect.width - 86f, 3f, 78f, 27f), "WT_Done".Translate())) Close();
            for (int i = 0; i < 3; i++)
            {
                WartrooperColorChannel selected = (WartrooperColorChannel)i;
                Rect tab = new Rect(12f + i * 105f, 34f, 98f, 26f);
                if (Widgets.ButtonText(tab, ("WT_Paint_" + selected).Translate())) SelectChannel(selected);
                if (selected == channel)
                    Widgets.DrawBoxSolid(new Rect(tab.x + 4f, tab.yMax - 4f, tab.width - 8f, 3f),
                        new Color(0.18f, 0.8f, 0.9f));
            }
            Widgets.DrawBoxSolid(new Rect(10f, 65f, rect.width - 20f, 135f),
                new Color(0.12f, 0.16f, 0.19f, 0.5f));
            Color beforeWheel = color;
            Widgets.HSVColorWheel(new Rect(14f, 67f, 130f, 130f), ref color, ref wheelDragging);
            if (color != beforeWheel) Apply(color);
            Color.RGBToHSV(color, out _, out _, out float value);
            Rect valueBar = new Rect(158f, 68f, 24f, 128f);
            for (int strip = 0; strip < 32; strip++)
                Widgets.DrawBoxSolid(new Rect(valueBar.x, valueBar.y + strip * 4f, valueBar.width, 4f),
                    Color.HSVToRGB(selectedHue, selectedSaturation, 1f - strip / 31f));
            Widgets.DrawBox(valueBar);
            Widgets.DrawBoxSolid(new Rect(valueBar.x - 3f,
                valueBar.y + Mathf.Clamp((1f - value) * valueBar.height - 1f, 0f, valueBar.height - 3f),
                valueBar.width + 6f, 3f), Color.white);
            Event evt = Event.current;
            if (evt.type == EventType.MouseDown && evt.button == 0 && valueBar.Contains(evt.mousePosition))
                valueDragging = true;
            if (valueDragging && (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag))
            {
                Apply(Color.HSVToRGB(selectedHue, selectedSaturation,
                    1f - Mathf.Clamp01((evt.mousePosition.y - valueBar.y) / valueBar.height)));
                evt.Use();
            }
            if (evt.rawType == EventType.MouseUp) valueDragging = false;

            Rect current = new Rect(211f, 82f, 40f, 30f);
            Widgets.DrawBoxSolid(current, color);
            Widgets.DrawBox(current);
            GUI.SetNextControlName("WartrooperPaintHex");
            hex = Widgets.TextField(new Rect(260f, 82f, rect.width - 272f, 30f), hex);
            if (evt.type == EventType.KeyDown &&
                (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) &&
                GUI.GetNameOfFocusedControl() == "WartrooperPaintHex")
            {
                if (CommitHex()) GUI.FocusControl(null);
                evt.Use();
            }
            if (!WartrooperHexColor.TryParse(hex, out _))
                Widgets.Label(new Rect(211f, 115f, 248f, 20f), "WT_HexHint".Translate());
            if (Widgets.ButtonText(new Rect(211f, 149f, 70f, 27f), "WT_Copy".Translate()))
                GUIUtility.systemCopyBuffer = WartrooperHexColor.Format(color);
            if (Widgets.ButtonText(new Rect(290f, 149f, 70f, 27f), "WT_Paste".Translate()) &&
                WartrooperHexColor.TryParse(GUIUtility.systemCopyBuffer, out Color pasted)) Apply(pasted);
            if (Widgets.ButtonText(new Rect(369f, 149f, rect.width - 381f, 27f), "WT_Default".Translate()))
            {
                WartrooperChassisVisualExtension defaults = wartrooper.Livery.Defaults;
                Apply(channel == WartrooperColorChannel.Primary ? defaults?.defaultPrimary ?? Color.white :
                    channel == WartrooperColorChannel.Secondary ? defaults?.defaultSecondary ?? Color.white :
                    defaults?.defaultVisor ?? Color.white);
            }

            Widgets.DrawBoxSolid(new Rect(10f, 205f, rect.width - 20f, 102f),
                new Color(0.12f, 0.16f, 0.19f, 0.5f));
            for (int group = 0; group < WartrooperPaintPresets.Groups.Length; group++)
            {
                float y = 207f + group * 20f;
                Widgets.Label(new Rect(14f, y, 80f, 20f), WartrooperPaintPresets.Groups[group].Translate());
                for (int index = 0; index < 4; index++)
                {
                    string preset = WartrooperPaintPresets.Hex[group][index];
                    WartrooperHexColor.TryParse(preset, out Color sample);
                    Rect swatch = new Rect(98f + index * 92f, y + 1f, 82f, 17f);
                    Widgets.DrawBoxSolid(swatch, sample);
                    Widgets.DrawBox(swatch);
                    TooltipHandler.TipRegion(swatch, "#" + preset);
                    if (Widgets.ButtonInvisible(swatch)) Apply(sample);
                }
            }

            Widgets.DrawBoxSolid(new Rect(10f, 311f, rect.width - 20f, 70f),
                new Color(0.12f, 0.16f, 0.19f, 0.5f));
            Widgets.Label(new Rect(14f, 314f, 180f, 20f), "WT_Favorites".Translate());
            if (Widgets.ButtonText(new Rect(rect.width - 109f, 313f, 99f, 22f), "WT_SaveColor".Translate()))
            {
                WartrooperColorPreferences settings = WartroopersMod.Instance?.Colors;
                string favoriteHex = WartrooperHexColor.Format(color);
                if (settings != null && !settings.favorites.Contains(favoriteHex))
                {
                    if (settings.favorites.Count >= 12) settings.favorites.RemoveAt(0);
                    settings.favorites.Add(favoriteHex);
                    WartroopersMod.Instance.WriteSettings();
                }
            }
            var favorites = WartroopersMod.Instance?.Colors?.favorites;
            if (favorites != null)
                for (int i = 0; i < favorites.Count; i++)
                {
                    if (!WartrooperHexColor.TryParse(favorites[i], out Color favorite)) continue;
                    float x = 14f + (i % 6) * 77f, y = 339f + (i / 6) * 20f;
                    Rect swatch = new Rect(x, y, 52f, 18f);
                    Widgets.DrawBoxSolid(swatch, favorite);
                    Widgets.DrawBox(swatch);
                    TooltipHandler.TipRegion(swatch, favorites[i]);
                    if (Widgets.ButtonInvisible(swatch)) Apply(favorite);
                    if (Widgets.ButtonText(new Rect(x + 53f, y, 18f, 18f), "×"))
                    {
                        favorites.RemoveAt(i);
                        WartroopersMod.Instance.WriteSettings();
                        break;
                    }
                }
        }
    }

    [StaticConstructorOnStartup]
    internal static class WartrooperHealthTextures
    {
        internal static readonly Texture2D Bleeding =
            ContentFinder<Texture2D>.Get("UI/Icons/Medical/Bleeding");
    }

    // All measurements belong to this one tab; health and loadout values are
    // read again from the selected physical Wartrooper on every redraw.
    public sealed class ITab_WartrooperVisual : ITab
    {
        public const float TabWidth = 620f;
        public const float TabHeight = 520f;
        public const float SlotSize = 78f;
        public const float SlotCardWidth = 100f;
        public const float SlotCardTop = 53f;
        public const float PreviewSize = 170f;
        public const float RowHeight = 23f;
        private const float OuterMargin = 14f;
        private const float PilotHeight = 103f;
        private const float SlotStatusHeight = 20f;
        private const float HeaderHeight = 40f;
        private const float ColumnGap = 16f;
        private static Rect drawnBounds;
        private static int drawnAtFrame = -10;

        public ITab_WartrooperVisual()
        {
            labelKey = "WT_WartrooperTab";
            size = new Vector2(TabWidth, TabHeight);
        }

        public override bool IsVisible => SelPawn is WartrooperPawn;

        internal static Rect CurrentScreenRect()
        {
            if (Time.frameCount - drawnAtFrame <= 1) return drawnBounds;
            // Native fallback belongs to InspectTabBase rather than rebuilding
            // a presumed MainTabWindow_Inspect host and x coordinate here.
            return new ITab_WartrooperVisual().TabRect;
        }

        protected override void UpdateSize()
        {
            // InspectTabBase positions this tab PaneTopY - 30 - size.y.
            // Keep a small top margin at resolutions below the design height.
            size = new Vector2(TabWidth, Mathf.Min(TabHeight, Mathf.Max(0f, PaneTopY - 38f)));
        }

        protected override void FillTab()
        {
            WartrooperPawn wartrooper = SelPawn as WartrooperPawn;
            if (wartrooper == null) return;
            // Capture the geometry of the GUI group actually drawing this tab.
            // A host moving that group needs no named-mod bridge.
            drawnBounds = UI.GUIToScreenRect(new Rect(Vector2.zero, size));
            drawnAtFrame = Time.frameCount;
            WartrooperUiSnapshot data = WartrooperUiSnapshot.From(wartrooper);
            float rightX = size.x - OuterMargin - SlotCardWidth;
            float centerX = OuterMargin + SlotCardWidth + ColumnGap;
            float centerWidth = rightX - ColumnGap - centerX;
            float mainBottom = size.y - PilotHeight - 10f;
            float slotStep = (mainBottom - SlotCardTop) / 3f;
            float slotSize = Mathf.Min(SlotSize, slotStep - 41f);
            float previewSize = Mathf.Min(PreviewSize, mainBottom - 214f);
            float previewY = HeaderHeight + 14f;
            float conditionY = previewY + previewSize + 54f;

            DrawHeader(data);
            DrawSlot(wartrooper, WartrooperAddonCategory.Head, "WT_Category_Head".Translate(), OuterMargin, SlotCardTop, slotSize, slotStep, data.IsReadOnly);
            DrawSlot(wartrooper, WartrooperAddonCategory.Weapon, "WT_Category_Weapon".Translate(), OuterMargin, SlotCardTop + slotStep, slotSize, slotStep, data.IsReadOnly);
            DrawSlot(wartrooper, WartrooperAddonCategory.Utility, "WT_Category_Utility".Translate(), OuterMargin, SlotCardTop + slotStep * 2f, slotSize, slotStep, data.IsReadOnly);
            DrawSlot(wartrooper, WartrooperAddonCategory.Shoulder, "WT_Category_Shoulder".Translate(), rightX, SlotCardTop, slotSize, slotStep, data.IsReadOnly);
            DrawSlot(wartrooper, WartrooperAddonCategory.Offhand, "WT_Category_Offhand".Translate(), rightX, SlotCardTop + slotStep, slotSize, slotStep, data.IsReadOnly);
            DrawSlot(wartrooper, WartrooperAddonCategory.Power, "WT_Category_Power".Translate(), rightX, SlotCardTop + slotStep * 2f, slotSize, slotStep, data.IsReadOnly);
            DrawPreviewAndColors(data, centerX + 18f, previewY, previewSize);
            DrawStatus(data, centerX, previewY + previewSize + 7f, centerWidth);
            DrawWartrooperIssues(data, centerX, conditionY, centerWidth, mainBottom - conditionY - 3f);
            DrawPilot(data, mainBottom + 6f);
        }

        private static void DrawHeader(WartrooperUiSnapshot data)
        {
            Label(new Rect(18f, 5f, 430f, 30f), data.Wartrooper.LabelShortCap, GameFont.Medium);
            Label(new Rect(18f, 29f, 480f, 23f), data.Wartrooper.def.LabelCap);
            if (data.CanRename && Widgets.ButtonText(new Rect(TabWidth - 112f, 9f, 84f, 26f), "WT_Rename".Translate()))
                Find.WindowStack.Add(new Dialog_RenameWartrooper(data.Wartrooper));
        }

        private static void DrawPreviewAndColors(WartrooperUiSnapshot data, float x, float y, float previewSize)
        {
            Rect preview = new Rect(x, y, previewSize, previewSize);
            Widgets.DrawBoxSolid(preview, new Color(0.15f, 0.15f, 0.15f, 0.6f));
            // Keep the 3.5-world-unit machine inside its UI portrait camera.
            GUI.DrawTexture(preview, PortraitsCache.Get(data.Wartrooper, preview.size, Rot4.South,
                cameraZoom: data.Wartrooper.Livery?.Defaults?.portraitZoom ?? 0.43f), ScaleMode.ScaleToFit);
            Widgets.DrawBox(preview);
            TooltipHandler.TipRegion(preview, "WT_PreviewTip".Translate());
            float swatchX = x + previewSize + 16f;
            DrawSwatch(data.Wartrooper, WartrooperColorChannel.Primary, swatchX, y + 10f, data.IsReadOnly);
            DrawSwatch(data.Wartrooper, WartrooperColorChannel.Secondary, swatchX, y + 58f, data.IsReadOnly);
            DrawSwatch(data.Wartrooper, WartrooperColorChannel.Visor, swatchX, y + 106f, data.IsReadOnly);
            if (!data.IsReadOnly && Widgets.ButtonText(new Rect(swatchX, y + previewSize - 29f, 120f, 26f), "WT_ResetPaint".Translate()))
                data.Wartrooper.Livery.ResetColors();
        }

        private static void DrawSwatch(WartrooperPawn wartrooper, WartrooperColorChannel channel, float x, float y, bool readOnly)
        {
            Color color = channel == WartrooperColorChannel.Primary ? wartrooper.Livery.Primary :
                channel == WartrooperColorChannel.Secondary ? wartrooper.Livery.Secondary : wartrooper.Livery.Visor;
            Rect swatch = new Rect(x, y, 29f, 29f);
            Widgets.DrawBoxSolid(swatch, color);
            Widgets.DrawBox(swatch, 2);
            Label(new Rect(x + 35f, y + 3f, 105f, 23f), ("WT_Paint_" + channel).Translate());
            TooltipHandler.TipRegion(swatch, "WT_PaintColorTip".Translate(WartrooperText.Paint(channel),
                (readOnly ? "WT_ReadOnly" : "WT_ClickToEdit").Translate()));
            if (!readOnly && Widgets.ButtonInvisible(swatch))
                Find.WindowStack.Add(new Dialog_WartrooperColorPicker(wartrooper, channel));
        }

        public static Rect SlotBoxRect(float x, float y, float slotSize) =>
            new Rect(x + 10f, y + 21f, slotSize, slotSize);

        private static void DrawSlot(WartrooperPawn wartrooper, WartrooperAddonCategory category, string title,
            float x, float y, float slotSize, float slotStep, bool readOnly)
        {
            Thing installed = wartrooper.Service.Installed(category);
            WartrooperServiceOrder order = wartrooper.Service.OrderFor(category);
            bool active = order != null && ReferenceEquals(order, wartrooper.Service.ActiveOrder);
            Rect card = new Rect(x, y, SlotCardWidth, slotStep - 3f);
            Widgets.DrawBoxSolid(card, new Color(0.12f, 0.16f, 0.19f, 0.46f));
            Widgets.DrawBox(card);
            Label(new Rect(x + 8f, y + 2f, SlotCardWidth - 12f, 23f), title);
            Rect box = SlotBoxRect(x, y, slotSize);
            Widgets.DrawBoxSolid(box, new Color(0.14f, 0.14f, 0.14f, 0.8f));
            if (installed != null) DrawContainedIcon(box.ContractedBy(7f), installed, 1f);
            else if (order?.kind == WartrooperServiceOrderKind.Install && order.incoming != null)
                DrawContainedIcon(box.ContractedBy(7f), order.incoming, 0.42f);
            Widgets.DrawBox(box, 2);
            Widgets.DrawHighlightIfMouseover(box);
            string state = active ? "WT_Servicing".Translate() : order != null && wartrooper.Service.IsBlocked(order) ? "WT_Blocked".Translate() :
                order?.kind == WartrooperServiceOrderKind.Remove ? "WT_RemoveQueued".Translate() :
                order?.kind == WartrooperServiceOrderKind.Install ? (installed == null ? "WT_Queued".Translate() : "WT_Replacing".Translate()) :
                installed == null ? null : !wartrooper.Loadout.IsMountValid(installed) ? "WT_MountLost".Translate() :
                !wartrooper.Loadout.IsModulePowered(installed) && (CompWartrooperLoadout.Extension(installed)?.powerDraw ?? 0) > 0
                    ? "WT_UnpoweredLabel".Translate() : null;
            if (state != null)
            {
                Rect status = new Rect(x + 4f, box.yMax, SlotCardWidth - 8f, SlotStatusHeight);
                Label(status, state, GameFont.Tiny, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(status, state);
            }
            string tip = title + "\n" + "WT_InstalledTip".Translate(installed?.LabelCap ?? "WT_NoneLower".Translate());
            if (order != null) tip += "\n" + (active ? "WT_Servicing".Translate() : "WT_Queued".Translate()) + ": " + ("WT_OrderKind_" + order.kind).Translate() +
                (order.incoming == null ? "" : " " + order.incoming.LabelCap) +
                "\n" + "WT_ExpectedInstalledTip".Translate(order.expectedInstalled?.LabelCap ?? "WT_Empty".Translate());
            TooltipHandler.TipRegion(box, tip);
            // Keep the vanilla InfoCard corner outside both menu hitboxes.
            Rect info = new Rect(box.xMax - 27f, box.yMax - 27f, 25f, 25f);
            Rect upperHit = new Rect(box.x, box.y, box.width, box.height - 27f);
            Rect lowerHit = new Rect(box.x, box.yMax - 27f, box.width - 27f, 27f);
            if (!readOnly && (Widgets.ButtonInvisible(upperHit) || Widgets.ButtonInvisible(lowerHit)))
                Find.WindowStack.Add(new FloatMenu(SlotOptions(wartrooper, category)));
            if (installed != null) Widgets.InfoCardButton(info.x, info.y, installed);
        }

        private static void DrawContainedIcon(Rect inner, Thing thing, float alpha)
        {
            Texture texture = Widgets.GetIconFor(thing, inner.size, null, false,
                out _, out float angle, out _, out Color color, out Material material);
            if (texture == null || texture == BaseContent.BadTex) return;
            Color previous = GUI.color;
            GUI.color = color;
            float scale = Mathf.Abs(angle) > 1f ? 0.65f : 0.9f;
            Widgets.DrawTextureFitted(inner, texture, scale,
                new Vector2(texture.width, texture.height), new Rect(0f, 0f, 1f, 1f), angle, material, alpha);
            GUI.color = previous;
        }

        public static List<FloatMenuOption> SlotOptions(WartrooperPawn wartrooper, WartrooperAddonCategory category)
        {
            WartrooperServiceOrder order = wartrooper.Service.OrderFor(category);
            bool active = order != null && ReferenceEquals(order, wartrooper.Service.ActiveOrder);
            var options = new List<FloatMenuOption>();
            if (order != null)
                options.Add(new FloatMenuOption(active ? "WT_CancelActiveService".Translate() : "WT_CancelQueuedChange".Translate(),
                    () => wartrooper.Service.CancelOrder(category)));
            if (!active)
            {
                foreach (Thing candidate in wartrooper.Service.StoredCandidates(category))
                {
                    Thing exact = candidate;
                    options.Add(new FloatMenuOption("WT_InstallItem".Translate(exact.LabelCap),
                        () => wartrooper.Service.QueueInstall(category, exact)));
                }
                if (wartrooper.Service.Installed(category) != null)
                    options.Add(new FloatMenuOption("WT_RemoveInstalled".Translate(), () => wartrooper.Service.QueueRemove(category)));
            }
            if (options.Count == 0) options.Add(new FloatMenuOption("WT_NoStoredModules".Translate(), null));
            return options;
        }

        private static void DrawStatus(WartrooperUiSnapshot data, float x, float y, float width)
        {
            string contextual = data.IsDocked ? "WT_Docked".Translate() : data.ActiveService != null ? "WT_BeingServiced".Translate() :
                data.IsRecoverable ? "WT_RecoverableShort".Translate() : data.IsHackable ? "WT_HackableProgress".Translate(data.HackProgress.ToStringPercent()) : null;
            string state = "WT_StateLabel".Translate(("WT_State_" + data.OperationalState).Translate());
            if (contextual != null) state += "  ·  " + contextual;
            Label(new Rect(x, y, width, RowHeight), state);
            Label(new Rect(x, y + RowHeight, width, RowHeight),
                data.RawPower == data.AvailablePower ? "WT_PowerSummary".Translate(data.RequiredPower, data.AvailablePower) :
                    "WT_PowerSummaryCapped".Translate(data.RequiredPower, data.AvailablePower, data.RawPower));
        }

        private static void DrawWartrooperIssues(WartrooperUiSnapshot data, float x, float y, float width, float height)
        {
            Rect panel = new Rect(x, y, width, height);
            Widgets.DrawBoxSolid(panel, new Color(0.12f, 0.16f, 0.19f, 0.46f));
            Widgets.DrawBox(panel);
            Widgets.DrawHighlightIfMouseover(panel);
            if (Widgets.ButtonInvisible(panel))
                Find.WindowStack.Add(new Dialog_WartrooperPawnInfo(data.Wartrooper, false));
            DrawIssues(WartrooperHealthSummary.For(data.Wartrooper, true),
                new Rect(x + 8f, y + 4f, width - 16f, height - 8f));
        }

        private static void DrawPilot(WartrooperUiSnapshot data, float y)
        {
            if (data.Pilot == null)
            {
                Label(new Rect(20f, y + 10f, 250f, RowHeight), "WT_NoPilot".Translate());
                return;
            }
            Pawn pilot = data.Pilot;
            Rect portrait = new Rect(20f, y + 6f, 62f, 68f);
            Widgets.DrawBoxSolid(portrait, new Color(0.14f, 0.14f, 0.14f, 0.8f));
            GUI.DrawTexture(portrait.ContractedBy(4f), PortraitsCache.Get(pilot, portrait.size, Rot4.South,
                cameraZoom: 0.95f), ScaleMode.ScaleToFit);
            Widgets.DrawBox(portrait);
            Label(new Rect(95f, y + 3f, 175f, 21f), pilot.LabelShortCap);
            Label(new Rect(95f, y + 24f, 175f, 21f), pilot.Faction?.Name ?? "WT_NoFaction".Translate());
            Label(new Rect(95f, y + 45f, 175f, 21f), pilot.Dead ? "WT_Dead".Translate() : pilot.Downed ? "WT_Downed".Translate() :
                pilot.InMentalState ? pilot.MentalStateDef.LabelCap : "WT_Embarked".Translate());
            if (Widgets.ButtonText(new Rect(95f, y + 75f, 132f, 22f), "WT_Information".Translate()))
                OpenPilotInformation(pilot);
            Rect health = new Rect(282f, y + 1f, 324f, 100f);
            Widgets.DrawHighlightIfMouseover(health);
            if (Widgets.ButtonInvisible(health))
                Find.WindowStack.Add(new Dialog_WartrooperPawnInfo(pilot, true, WartrooperInfoPage.Health));
            DrawIssues(WartrooperHealthSummary.For(pilot, false), health.ContractedBy(4f));
        }

        public static Dialog_WartrooperPawnInfo OpenPilotInformation(Pawn pilot)
        {
            var dialog = new Dialog_WartrooperPawnInfo(pilot, true);
            Find.WindowStack.Add(dialog);
            return dialog;
        }

        private static void DrawIssues(List<WartrooperHealthIssue> issues, Rect area)
        {
            if (issues.Count == 0)
            {
                Label(new Rect(area.x, area.y, area.width, RowHeight), "WT_NoCriticalIssues".Translate());
                return;
            }
            int shown = 0;
            float used = 0f;
            while (shown < issues.Count)
            {
                float reserve = shown + 1 < issues.Count ? RowHeight : 0f;
                if (used + RowHeight + reserve > area.height) break;
                used += RowHeight;
                shown++;
            }
            float rowY = area.y;
            for (int index = 0; index < shown; index++)
            {
                DrawHealthRow(issues[index], new Rect(area.x, rowY, area.width, RowHeight));
                rowY += RowHeight;
            }
            if (issues.Count > shown)
            {
                Rect overflow = new Rect(area.x, rowY, area.width, RowHeight);
                Label(overflow, "WT_MoreIssues".Translate(issues.Count - shown));
            }
        }

        private static float IconWidth(WartrooperHealthIssue issue) =>
            (issue.Bleeding ? 19f : 0f) + (issue.StateIcon.HasValue ? 19f : 0f);

        private static void DrawHealthRow(WartrooperHealthIssue issue, Rect row)
        {
            float leftWidth = Mathf.Floor(row.width * 0.37f);
            float iconsWidth = IconWidth(issue);
            Rect left = new Rect(row.x, row.y, leftWidth - 4f, row.height);
            Rect right = new Rect(row.x + leftWidth, row.y,
                row.width - leftWidth - iconsWidth - 5f, row.height);
            Widgets.DrawHighlightIfMouseover(row);
            Label(left, issue.PartLabel, GameFont.Small, TextAnchor.UpperLeft, false, issue.PartColor);
            Label(right, issue.ConditionLabel, GameFont.Small, TextAnchor.UpperLeft, false, issue.ConditionColor);
            float iconX = row.xMax - iconsWidth;
            if (issue.Bleeding)
            {
                GUI.DrawTexture(new Rect(iconX, row.y + 2f, 16f, 16f), WartrooperHealthTextures.Bleeding);
                iconX += 19f;
            }
            if (issue.StateIcon.HasValue)
            {
                Color previous = GUI.color;
                GUI.color = issue.StateIcon.Color;
                GUI.DrawTexture(new Rect(iconX, row.y + 2f, 16f, 16f), issue.StateIcon.Texture);
                GUI.color = previous;
            }
            TooltipHandler.TipRegion(row, issue.Tooltip);
        }

        private static void Label(Rect rect, string value, GameFont font = GameFont.Small,
            TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false, Color? color = null)
        {
            GameFont previousFont = Text.Font;
            bool previousWrap = Text.WordWrap;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            Text.Font = font;
            Text.WordWrap = wrap;
            Text.Anchor = anchor;
            GUI.color = color ?? Color.white;
            if (!wrap) rect.height = Mathf.Max(rect.height, Text.LineHeight);
            Widgets.Label(rect, value);
            if (!wrap && Text.CalcSize(value).x > rect.width) TooltipHandler.TipRegion(rect, value);
            GUI.color = previousColor;
            Text.Anchor = previousAnchor;
            Text.WordWrap = previousWrap;
            Text.Font = previousFont;
        }
    }
}
