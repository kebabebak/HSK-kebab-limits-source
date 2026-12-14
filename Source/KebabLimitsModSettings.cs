using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace HSKKebabLimits
{
    /// <summary>
    /// Mod settings and UI for HSK kebab limits storage limits, ejection, multistack, filter list display, and slider options.
    ///
    /// Настройки мода и UI для лимитов хранилища HSK kebab limits, выброса, мультистака, отображения списка фильтра и ползунка.
    /// </summary>
    public class KebabLimitsModSettings : ModSettings
    {
        public const float DefaultDisplayLogFactor = 3f;
        public const int DefaultMaxStackSliderLimit = 5000;
        public const float DefaultHighlightColorPosition = 0.2f;
        public const float DefaultRaisedLimitHighlightColorPosition = 0.6f;
        public const int DefaultDelayedZoneEjectHours = 1;
        public const int DefaultDelayHardEjectionHours = 1;
        public const int DelayHardEjectionHoursMin = 1;
        public const int DelayHardEjectionHoursMax = 12;

        public static bool EnableHardEjection;
        public static bool DelayHardEjectionAfterLimitChange;
        public static int DelayHardEjectionHours = DefaultDelayHardEjectionHours;
        public static string DelayHardEjectionHours_Buffer;
        public static float DisplayLogFactor = DefaultDisplayLogFactor;
        public static FloatRange DisplayLogExample = FloatRange.ZeroToOne;
        public static int GlobalMultistackMode;
        public static bool PercentageMode;
        public static bool GlobalSimilarStackEnabled = true;
        public static bool AllowPerItemAboveSlider;
        public static bool SeparateRaisedLimitHighlightColor;
        public static bool AddFilterDisplaySettings;
        public static int ExpandFilterCategoriesMode;
        public static bool EnableLogging;
        public static bool EnableNegativeSolveCache = true;
        public static int ZoneWideCascadeEjectMode;
        public static int DelayedZoneEjectHours = DefaultDelayedZoneEjectHours;
        public static int MaxStackSliderLimit = DefaultMaxStackSliderLimit;
        public static string MaxStackSliderLimit_Buffer;
        public static string DisplayLogFactor_Buffer;
        public static float HighlightColorPosition = DefaultHighlightColorPosition;
        public static float RaisedLimitHighlightColorPosition = DefaultRaisedLimitHighlightColorPosition;

        public static Color HighlightColor => LimitHighlight.SampleColor(HighlightColorPosition);

        private const float SettingsCheckboxRowHeight = 32f;
        private const float SettingsCheckboxRowGap = 2f;
        private const float SettingsListingCanvasHeight = 4000f;
        private const float SettingsScrollBarWidth = 16f;
        private const float NumericFieldWidthFraction = 0.25f;
        private const float NumericFieldHeight = 24f;
        private const float DisplayLogFactorMin = 1f;
        private const float DisplayLogFactorMax = 8f;
        private const int MaxStackSliderLimitMax = 10000000;
        private const int MaxStackSliderLimitMaxDigits = 8;
        private const float SettingResetButtonWidth = 80f;
        private const float SettingResetButtonGap = 4f;

        private Vector2 settingsScrollPosition;
        private float settingsScrollContentHeight = 600f;

        private static readonly Color ModeDigitActiveColor = new Color(0.25f, 0.9f, 0.25f);
        private static readonly Color ModeDigitInactiveColor = Color.white;
        private static readonly Color ModeDigitDisabledColor = Color.white;
        private static readonly Color SettingsRowSeparatorColor = new Color(0.55f, 0.55f, 0.55f, 0.8f);
        private const float NonDefaultUnderlineThickness = 1f;
        private static readonly Color NonDefaultUnderlineColor = new Color(0.45f, 0.78f, 1f);
        private static readonly Color SettingsDisabledVeilColor = new Color(0f, 0f, 0f, 0.45f);

        /// <summary>
        /// Draws a thin horizontal separator between rows in the mod settings panel.
        /// </summary>
        private static void DrawSettingsRowSeparator(Listing_Standard listing, float fullWidth)
        {
            Rect lineRect = listing.GetRect(1f);
            lineRect.x = 0f;
            lineRect.width = fullWidth;
            if (Event.current.type == EventType.Repaint)
            {
                Color previousColor = GUI.color;
                GUI.color = SettingsRowSeparatorColor;
                GUI.DrawTexture(lineRect, BaseContent.WhiteTex);
                GUI.color = previousColor;
            }
        }

        /// <summary>
        /// Draws a centered reset button that restores all mod settings to defaults after confirmation.
        /// </summary>
        private void DrawResetSettingsButton(Listing_Standard listing, float fullWidth)
        {
            const float buttonHeight = 30f;
            const float buttonWidth = 220f;
            Rect row = listing.GetRect(buttonHeight);
            Rect buttonRect = new Rect(row.x + (fullWidth - buttonWidth) / 2f, row.y, buttonWidth, buttonHeight);
            if (Widgets.ButtonText(buttonRect, "ResetSettings".Translate()))
            {
                Find.WindowStack.Add(new Dialog_MessageBox(
                    "ResetSettingsConfirm".Translate(),
                    "Confirm".Translate(),
                    ResetToDefaults,
                    "Cancel".Translate(),
                    null,
                    "ResetSettings".Translate(),
                    buttonADestructive: true));
            }

            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Restores all kebab limits mod settings to their default values and persists the change.
        /// </summary>
        public void ResetToDefaults()
        {
            bool hadNegativeCache = EnableNegativeSolveCache;

            EnableHardEjection = false;
            DelayHardEjectionAfterLimitChange = false;
            DelayHardEjectionHours = DefaultDelayHardEjectionHours;
            DelayHardEjectionHours_Buffer = null;
            DisplayLogFactor = DefaultDisplayLogFactor;
            DisplayLogExample = FloatRange.ZeroToOne;
            GlobalMultistackMode = 0;
            PercentageMode = false;
            GlobalSimilarStackEnabled = true;
            AllowPerItemAboveSlider = false;
            SeparateRaisedLimitHighlightColor = false;
            AddFilterDisplaySettings = false;
            ExpandFilterCategoriesMode = 0;
            EnableLogging = false;
            EnableNegativeSolveCache = true;
            ZoneWideCascadeEjectMode = 0;
            DelayedZoneEjectHours = DefaultDelayedZoneEjectHours;
            MaxStackSliderLimit = DefaultMaxStackSliderLimit;
            MaxStackSliderLimit_Buffer = null;
            DisplayLogFactor_Buffer = null;
            HighlightColorPosition = DefaultHighlightColorPosition;
            RaisedLimitHighlightColorPosition = DefaultRaisedLimitHighlightColorPosition;

            if (hadNegativeCache)
            {
                CapacityQueryCache.ClearAllNegative();
            }

            LogarithmicStackScale.InvalidateAndRefresh();
            Write();
        }

        /// <summary>
        /// Draws a labeled checkbox row. A missing dependency veils the whole row and ignores clicks.
        ///
        /// Рисует строку с подписью и галочкой. Нет зависимости - вся строка затемнена и не принимает клики.
        /// </summary>
        private static void DrawSettingsCheckboxRow(Listing_Standard listing, string label, ref bool value,
            bool defaultValue, string tooltip = null, bool dependencyAvailable = true)
        {
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !dependencyAvailable);
            string tip = MissingDependencyTip(tooltip, dependencyAvailable);
            if (!tip.NullOrEmpty())
            {
                if (dependencyAvailable && Mouse.IsOver(row))
                {
                    Widgets.DrawHighlight(row);
                }

                TooltipHandler.TipRegion(row, tip);
            }

            bool shown = value;
            Widgets.CheckboxLabeled(row, label, ref shown, disabled: !dependencyAvailable);
            if (dependencyAvailable)
            {
                value = shown;
            }

            if (value != defaultValue)
            {
                DrawNonDefaultTextUnderline(row, label, TextAnchor.MiddleLeft);
            }

            DrawDisabledSettingsRowVeil(row, !dependencyAvailable);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Prefixes a settings tooltip when the control's game member was not found.
        ///
        /// Дописывает тултип настройки, если её член игры не найден.
        /// </summary>
        private static string MissingDependencyTip(string tooltip, bool dependencyAvailable)
        {
            if (dependencyAvailable)
            {
                return tooltip;
            }

            string missing = "KebabLimits.MissingDependenciesTooltip".Translate();
            return tooltip.NullOrEmpty() ? missing : missing + "\n\n" + tooltip;
        }

        static readonly List<Rect> alwaysInteractiveRects = new List<Rect>();

        /// <summary>
        /// Drops magnifier and copy rects from the previous Repaint before this one records new ones.
        ///
        /// Сбрасывает прямоугольники лупы и копирования с прошлого Repaint перед записью новых.
        /// </summary>
        private static void ClearAlwaysInteractiveRects()
        {
            if (Event.current.type == EventType.Repaint)
            {
                alwaysInteractiveRects.Clear();
            }
        }

        /// <summary>
        /// Remembers a magnifier or copy rect. Those buttons stay clickable under a veil.
        ///
        /// Запоминает прямоугольник лупы или копирования. Эти кнопки остаются кликабельными под пеленой.
        /// </summary>
        private static void NoteAlwaysInteractiveRect(Rect rect)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0.5f || rect.height <= 0.5f)
            {
                return;
            }

            alwaysInteractiveRects.Add(rect);
        }

        static bool MouseOverAlwaysInteractiveRect()
        {
            for (int i = 0; i < alwaysInteractiveRects.Count; i++)
            {
                if (Mouse.IsOver(alwaysInteractiveRects[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Veil and input block are one contract: a veiled rect does not take clicks, and a
        /// non-interactive rect is veiled. Only MouseDown, MouseUp, and MouseDrag are consumed,
        /// so TipRegion tooltips still work. Magnifier and copy rects noted on Repaint stay clickable.
        /// CheckboxLabeled still toggles after the event is used, so a veiled checkbox is also drawn disabled.
        ///
        /// Затемнение и блок ввода - одна связка: затемнённый прямоугольник не принимает клики,
        /// а невосприимчивый прямоугольник затемнён. Поглощаются только MouseDown, MouseUp и
        /// MouseDrag, поэтому тултипы TipRegion работают. Прямоугольники лупы и копирования,
        /// отмеченные на Repaint, остаются кликабельными.
        /// CheckboxLabeled после поглощения события всё равно переключается, поэтому затемнённый чекбокс рисуется недоступным.
        /// </summary>
        private static void BlockDisabledSettingsRowInput(Rect row, bool disabled)
        {
            if (!disabled || !Mouse.IsOver(row) || MouseOverAlwaysInteractiveRect())
            {
                return;
            }

            Event current = Event.current;
            if (current.type == EventType.MouseDown || current.type == EventType.MouseUp ||
                current.type == EventType.MouseDrag)
            {
                current.Use();
            }
        }

        /// <summary>
        /// Visual half of the veil and input-block contract. Does not consume mouse events.
        ///
        /// Визуальная половина связки затемнения и блока ввода. События мыши не поглощает.
        /// </summary>
        private static void DrawDisabledSettingsRowVeil(Rect row, bool disabled)
        {
            if (!disabled || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Color previous = GUI.color;
            GUI.color = SettingsDisabledVeilColor;
            GUI.DrawTexture(row, BaseContent.WhiteTex);
            GUI.color = previous;
        }

        /// <summary>
        /// Light-blue underline under a setting label when the value differs from default.
        ///
        /// Голубая линия под текстом настройки, если значение отличается от дефолта.
        /// </summary>
        private static void DrawNonDefaultTextUnderline(Rect row, string text, TextAnchor anchor)
        {
            if (Event.current.type != EventType.Repaint || text.NullOrEmpty())
            {
                return;
            }

            Vector2 size = Text.CalcSize(text);
            float x;
            if (anchor == TextAnchor.MiddleCenter || anchor == TextAnchor.UpperCenter ||
                anchor == TextAnchor.LowerCenter)
            {
                x = row.x + (row.width - size.x) / 2f;
            }
            else
            {
                x = row.x;
            }

            float y = row.yMax - NonDefaultUnderlineThickness - 3f;
            Color previous = GUI.color;
            GUI.color = NonDefaultUnderlineColor;
            GUI.DrawTexture(new Rect(x, y, size.x, NonDefaultUnderlineThickness), BaseContent.WhiteTex);
            GUI.color = previous;
        }

        /// <summary>
        /// Returns true when a float setting differs from its default beyond slider rounding noise.
        ///
        /// Возвращает true, если float-настройка отличается от дефолта с учётом погрешности ползунка.
        /// </summary>
        private static bool IsNonDefaultFloat(float value, float defaultValue)
        {
            return !Mathf.Approximately(value, defaultValue);
        }

        private static Rect CalcNumericFieldRect(Rect row, Rect rightHalf)
        {
            float fieldWidth = rightHalf.width * NumericFieldWidthFraction;
            return new Rect(
                rightHalf.xMax - fieldWidth,
                row.y + (row.height - NumericFieldHeight) / 2f,
                fieldWidth,
                NumericFieldHeight);
        }

        /// <summary>
        /// Clamps max slider ceiling input to the allowed digit count and value range.
        ///
        /// Ограничивает ввод потолка ползунка по числу цифр и допустимому диапазону.
        /// </summary>
        private static void ClampMaxStackSliderLimitInput()
        {
            if (!MaxStackSliderLimit_Buffer.NullOrEmpty() &&
                MaxStackSliderLimit_Buffer.Length > MaxStackSliderLimitMaxDigits)
            {
                MaxStackSliderLimit_Buffer =
                    MaxStackSliderLimit_Buffer.Substring(0, MaxStackSliderLimitMaxDigits);
            }

            if (MaxStackSliderLimit > MaxStackSliderLimitMax)
            {
                MaxStackSliderLimit = MaxStackSliderLimitMax;
            }
            else if (MaxStackSliderLimit < 0)
            {
                MaxStackSliderLimit = 0;
            }
        }

        /// <summary>
        /// Clamps delayed hard-ejection hours to the allowed whole-hour range.
        ///
        /// Ограничивает часы отложенного принудительного сброса допустимым целым диапазоном.
        /// </summary>
        private static void ClampDelayHardEjectionHoursInput()
        {
            if (!DelayHardEjectionHours_Buffer.NullOrEmpty() && DelayHardEjectionHours_Buffer.Length > 2)
            {
                DelayHardEjectionHours_Buffer = DelayHardEjectionHours_Buffer.Substring(0, 2);
            }

            if (DelayHardEjectionHours > DelayHardEjectionHoursMax)
            {
                DelayHardEjectionHours = DelayHardEjectionHoursMax;
            }
            else if (DelayHardEjectionHours < DelayHardEjectionHoursMin)
            {
                DelayHardEjectionHours = DelayHardEjectionHoursMin;
            }
        }

        /// <summary>
        /// Draws the slider scale modifier row. The tooltip highlight fills the row up to the numeric field.
        ///
        /// Рисует строку модификатора шкалы. Подсветка тултипа заполняет строку до числового поля.
        /// </summary>
        private void DrawDisplayLogFactorRow(Listing_Standard listing)
        {
            bool available = !LimitsAvailability.IsBlocked(LimitsAvailability.Slider);
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !available);
            Rect fieldRect = CalcNumericFieldRect(row, row.RightHalf());
            Rect labelRect = new Rect(row.x, row.y, Mathf.Max(0f, fieldRect.x - row.x), row.height);
            string label = "DisplayLogFactor".Translate();
            string tooltip = MissingDependencyTip("DisplayLogFactorInfo".Translate(), available);

            if (!tooltip.NullOrEmpty())
            {
                if (available && Mouse.IsOver(labelRect))
                {
                    Widgets.DrawHighlight(labelRect);
                }

                TooltipHandler.TipRegion(available ? labelRect : row, tooltip);
            }

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = previousAnchor;

            if (IsNonDefaultFloat(DisplayLogFactor, DefaultDisplayLogFactor))
            {
                DrawNonDefaultTextUnderline(labelRect, label, TextAnchor.MiddleLeft);
            }

            float previous = DisplayLogFactor;
            string previousBuffer = DisplayLogFactor_Buffer;
            bool guiWasEnabled = GUI.enabled;
            if (!available)
            {
                GUI.enabled = false;
            }

            Widgets.TextFieldNumeric(fieldRect, ref DisplayLogFactor, ref DisplayLogFactor_Buffer,
                DisplayLogFactorMin, DisplayLogFactorMax);
            GUI.enabled = guiWasEnabled;
            if (!available)
            {
                DisplayLogFactor = previous;
                DisplayLogFactor_Buffer = previousBuffer;
                DrawDisabledSettingsRowVeil(row, true);
                listing.Gap(SettingsCheckboxRowGap);
                return;
            }

            if (DisplayLogFactor < DisplayLogFactorMin)
            {
                DisplayLogFactor = DisplayLogFactorMin;
            }
            else if (DisplayLogFactor > DisplayLogFactorMax)
            {
                DisplayLogFactor = DisplayLogFactorMax;
            }

            DisplayLogFactor = Mathf.Round(DisplayLogFactor * 10f) / 10f;
            if (!Mathf.Approximately(previous, DisplayLogFactor))
            {
                LogarithmicStackScale.InvalidateAndRefresh();
            }

            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws the maximum stockpile limit slider ceiling numeric input row.
        /// </summary>
        private void DrawMaxStackSliderLimitRow(Listing_Standard listing)
        {
            bool available = !LimitsAvailability.IsBlocked(LimitsAvailability.Slider);
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !available);
            if (!available)
            {
                TooltipHandler.TipRegion(row, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            Rect labelRect = row.LeftHalf();
            Rect fieldRect = CalcNumericFieldRect(row, row.RightHalf());
            string label = "LimitSliderMaxValue".Translate();

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = previousAnchor;

            if (MaxStackSliderLimit != DefaultMaxStackSliderLimit)
            {
                DrawNonDefaultTextUnderline(labelRect, label, TextAnchor.MiddleLeft);
            }

            int previousMax = MaxStackSliderLimit;
            string previousBuffer = MaxStackSliderLimit_Buffer;
            bool guiWasEnabled = GUI.enabled;
            if (!available)
            {
                GUI.enabled = false;
            }

            Widgets.TextFieldNumeric(fieldRect, ref MaxStackSliderLimit, ref MaxStackSliderLimit_Buffer, 0f,
                MaxStackSliderLimitMax);
            GUI.enabled = guiWasEnabled;
            if (!available)
            {
                MaxStackSliderLimit = previousMax;
                MaxStackSliderLimit_Buffer = previousBuffer;
                DrawDisabledSettingsRowVeil(row, true);
                listing.Gap(SettingsCheckboxRowGap);
                return;
            }

            ClampMaxStackSliderLimitInput();

            if (previousMax != MaxStackSliderLimit)
            {
                LogarithmicStackScale.InvalidateAndRefresh();
            }

            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws the modified-limit highlight color label with a per-setting reset button.
        /// </summary>
        private void DrawModifiedHighlightColorHeader(Listing_Standard listing, bool available)
        {
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !available);
            if (!available)
            {
                TooltipHandler.TipRegion(row, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            string label = "ModifiedHighlightColorLabel".Translate();
            Rect resetRect = new Rect(
                row.xMax - SettingResetButtonWidth,
                row.y + (row.height - NumericFieldHeight) / 2f,
                SettingResetButtonWidth,
                NumericFieldHeight);
            Rect labelRect = row;
            labelRect.width = resetRect.xMin - SettingResetButtonGap - row.x;

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = previousAnchor;

            if (IsNonDefaultFloat(HighlightColorPosition, DefaultHighlightColorPosition))
            {
                DrawNonDefaultTextUnderline(labelRect, label, TextAnchor.MiddleLeft);
            }

            if (available)
            {
                DrawSettingResetButton(resetRect, label, ResetHighlightColor);
            }
            else
            {
                Widgets.ButtonText(resetRect, "ResetSetting".Translate(), drawBackground: true,
                    doMouseoverSound: false, active: false);
            }

            DrawDisabledSettingsRowVeil(row, !available);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws the raised-limit color label. The row ignores the cursor when a separate color is not in use.
        ///
        /// Рисует подпись цвета повышенного лимита. Строка не принимает курсор, пока отдельный цвет не используется.
        /// </summary>
        private void DrawRaisedLimitHighlightColorHeader(Listing_Standard listing, bool interactive)
        {
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !interactive);
            if (LimitsAvailability.IsBlocked(LimitsAvailability.Slider)
                || LimitsAvailability.IsBlocked(LimitsAvailability.PerItem))
            {
                TooltipHandler.TipRegion(row, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            string label = "RaisedLimitHighlightColorLabel".Translate();
            Rect resetRect = new Rect(
                row.xMax - SettingResetButtonWidth,
                row.y + (row.height - NumericFieldHeight) / 2f,
                SettingResetButtonWidth,
                NumericFieldHeight);
            Rect labelRect = row;
            labelRect.width = resetRect.xMin - SettingResetButtonGap - row.x;

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = previousAnchor;

            if (IsNonDefaultFloat(RaisedLimitHighlightColorPosition, DefaultRaisedLimitHighlightColorPosition))
            {
                DrawNonDefaultTextUnderline(labelRect, label, TextAnchor.MiddleLeft);
            }

            if (interactive)
            {
                DrawSettingResetButton(resetRect, label, ResetRaisedLimitHighlightColor);
            }
            else
            {
                Widgets.ButtonText(resetRect, "ResetSetting".Translate(), drawBackground: true, doMouseoverSound: false, active: false);
            }

            DrawDisabledSettingsRowVeil(row, !interactive);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws the raised-limit color checkbox. Until per-item limits may exceed the storage slider, CheckboxLabeled is drawn disabled and the row is veiled.
        ///
        /// Рисует чекбокс отдельного цвета повышенного лимита. Пока лимит предмета не может быть выше ползунка склада, чекбокс рисуется недоступным и строка затемнена.
        /// </summary>
        private void DrawSeparateRaisedLimitColorRow(Listing_Standard listing)
        {
            bool dependencyAvailable = !LimitsAvailability.IsBlocked(LimitsAvailability.PerItem);
            bool interactive = AllowPerItemAboveSlider && dependencyAvailable;
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !interactive);
            string label = "SeparateRaisedLimitHighlightColor".Translate();
            string tooltip = MissingDependencyTip(
                "SeparateRaisedLimitHighlightColorTooltip".Translate(),
                dependencyAvailable);
            if (!tooltip.NullOrEmpty())
            {
                if (interactive && Mouse.IsOver(row))
                {
                    Widgets.DrawHighlight(row);
                }

                TooltipHandler.TipRegion(row, tooltip);
            }

            Widgets.CheckboxLabeled(row, label, ref SeparateRaisedLimitHighlightColor, disabled: !interactive);
            if (SeparateRaisedLimitHighlightColor)
            {
                DrawNonDefaultTextUnderline(row, label, TextAnchor.MiddleLeft);
            }

            DrawDisabledSettingsRowVeil(row, !interactive);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws one highlight-color gradient. The slider does not move when the row is inactive.
        ///
        /// Рисует одну разноцветную полосу. Ползунок не сдвигается, пока строка неактивна.
        /// </summary>
        private static void DrawHighlightColorSlider(Listing_Standard listing, ref float position, Color thumbColor,
            bool interactive, bool missingDependency = false)
        {
            Rect gradientRect = listing.GetRect(24f);
            BlockDisabledSettingsRowInput(gradientRect, !interactive);
            if (missingDependency)
            {
                TooltipHandler.TipRegion(gradientRect, "KebabLimits.MissingDependenciesTooltip".Translate());
            }
            LimitHighlight.DrawGradient(gradientRect);
            if (interactive)
            {
                position = Widgets.HorizontalSlider(gradientRect, position, 0f, 1f, false, null, null, null, -1f);
            }

            if (Event.current.type == EventType.Repaint)
            {
                LimitHighlight.DrawGradient(gradientRect);
                float thumbX = gradientRect.x + gradientRect.width * position;
                Rect thumb = new Rect(thumbX - 3f, gradientRect.y - 2f, 6f, gradientRect.height + 4f);
                GUI.color = thumbColor;
                GUI.DrawTexture(thumb, BaseContent.WhiteTex);
                GUI.color = Color.black;
                Widgets.DrawBox(thumb, 1);
                GUI.color = Color.white;
            }

            DrawDisabledSettingsRowVeil(gradientRect, !interactive);
        }

        /// <summary>
        /// Resets the modified-limit highlight color slider to its default position.
        ///
        /// Возвращает ползунок цвета изменённых лимитов в положение по умолчанию.
        /// </summary>
        private static void ResetHighlightColor()
        {
            HighlightColorPosition = DefaultHighlightColorPosition;
        }

        /// <summary>
        /// Resets the raised-limit highlight color slider to the blue opposite of the default modified-limit color.
        ///
        /// Возвращает ползунок цвета повышенного лимита к синему, противоположному цвету изменённых лимитов по умолчанию.
        /// </summary>
        private static void ResetRaisedLimitHighlightColor()
        {
            RaisedLimitHighlightColorPosition = DefaultRaisedLimitHighlightColorPosition;
        }

        /// <summary>
        /// Draws a compact reset button with confirmation for a single settings row.
        /// </summary>
        private void DrawSettingResetButton(Rect rect, string settingLabel, Action resetAction)
        {
            if (Widgets.ButtonText(rect, "ResetSetting".Translate()))
            {
                Find.WindowStack.Add(new Dialog_MessageBox(
                    "ResetSettingConfirm".Translate(settingLabel.Named("SETTING")),
                    "Confirm".Translate(),
                    () =>
                    {
                        resetAction();
                        Write();
                    },
                    "Cancel".Translate(),
                    null,
                    "ResetSetting".Translate(),
                    buttonADestructive: true));
            }
        }

        /// <summary>
        /// Updates zone-wide cascade eject mode and logs the change when logging is enabled.
        /// </summary>
            private static void SetZoneWideCascadeEjectMode(int newMode)
        {
            if (!EnableHardEjection || ZoneWideCascadeEjectMode == newMode)
            {
                return;
            }

            int previousMode = ZoneWideCascadeEjectMode;
            ZoneWideCascadeEjectMode = newMode;
            if (newMode == 0)
            {
                KebabLimitsLog.Message("[HSK kebab limits] Storage-wide cascade eject disabled (cross).");
            }
            else
            {
                KebabLimitsLog.Message(
                    $"[HSK kebab limits] Storage-wide cascade eject mode {newMode} enabled (previous: {previousMode}).");
            }
        }

        /// <summary>
        /// Updates expand-categories mode and logs the change when logging is enabled.
        ///
        /// Обновляет режим разворачивания категорий и пишет в лог, если логирование включено.
        /// </summary>
        private static void SetExpandFilterCategoriesMode(int newMode)
        {
            if (ExpandFilterCategoriesMode == newMode)
            {
                return;
            }

            int previousMode = ExpandFilterCategoriesMode;
            ExpandFilterCategoriesMode = newMode;
            if (newMode == 0)
            {
                KebabLimitsLog.Message("[HSK kebab limits] Expand categories disabled (cross).");
            }
            else
            {
                KebabLimitsLog.Message(
                    $"[HSK kebab limits] Expand categories mode {newMode} enabled (previous: {previousMode}).");
            }
        }

        /// <summary>
        /// Updates global multistack mode and logs the change when logging is enabled.
        /// </summary>
        private static void SetGlobalMultistackMode(int newMode)
        {
            if (GlobalMultistackMode == newMode)
            {
                return;
            }

            int previousMode = GlobalMultistackMode;
            GlobalMultistackMode = newMode;
            if (newMode == 0)
            {
                KebabLimitsLog.Message("[HSK kebab limits] Multistack disabled (cross).");
            }
            else
            {
                KebabLimitsLog.Message(
                    $"[HSK kebab limits] Multistack mode {newMode} enabled (previous: {previousMode}).");
            }
        }

        /// <summary>
        /// Updates delayed overflow eject delay and logs the change when logging is enabled.
        /// </summary>
        private static void SetDelayedZoneEjectHours(int newHours)
        {
            if (DelayedZoneEjectHours == newHours)
            {
                return;
            }

            int previousHours = DelayedZoneEjectHours;
            DelayedZoneEjectHours = newHours;
            if (newHours <= 0)
            {
                KebabLimitsLog.Message(
                    $"[HSK kebab limits] Delayed stockpile overflow eject disabled (previous: {previousHours}h).");
            }
            else
            {
                KebabLimitsLog.Message(
                    $"[HSK kebab limits] Delayed stockpile overflow eject set to {newHours} game hours (previous: {previousHours}h).");
            }
        }

        /// <summary>
        /// Draws a vertically centered settings row label with optional tooltip and non-default underline.
        /// </summary>
        private static void DrawSettingsRowLabel(Rect row, string label, string tooltip = null,
            bool underlineNonDefault = false)
        {
            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(row, tooltip);
            }

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(row, label);
            Text.Anchor = previousAnchor;

            if (underlineNonDefault)
            {
                DrawNonDefaultTextUnderline(row, label, TextAnchor.MiddleLeft);
            }
        }

        /// <summary>
        /// Draws the delayed hard-ejection hours row. The numeric field stays when hard ejection is off, so the number does not move.
        ///
        /// Рисует строку отложенного принудительного сброса. Поле часов остаётся, когда принудительный сброс выключен, поэтому число не сдвигается.
        /// </summary>
        private void DrawDelayHardEjectionRow(Listing_Standard listing)
        {
            const float checkboxSize = 24f;
            const float checkboxGap = 4f;
            bool dependencyAvailable = !LimitsAvailability.IsBlocked(LimitsAvailability.Place);
            bool interactive = EnableHardEjection && dependencyAvailable;
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !interactive);

            Rect checkboxRect = new Rect(
                row.xMax - checkboxSize,
                row.y + (row.height - checkboxSize) / 2f,
                checkboxSize,
                checkboxSize);
            Rect controlsHost = new Rect(row.x, row.y, Mathf.Max(0f, row.width - checkboxSize - checkboxGap),
                row.height);
            Rect fieldRect = CalcNumericFieldRect(row, controlsHost.RightHalf());
            Rect labelRect = new Rect(row.x, row.y, Mathf.Max(0f, fieldRect.x - row.x - checkboxGap), row.height);
            string label = "DelayHardEjectionAfterLimitChange".Translate();
            string tooltip = MissingDependencyTip(
                "DelayHardEjectionAfterLimitChangeTooltip".Translate(),
                dependencyAvailable);

            if (!tooltip.NullOrEmpty())
            {
                if (interactive && Mouse.IsOver(labelRect))
                {
                    Widgets.DrawHighlight(labelRect);
                }

                TooltipHandler.TipRegion(interactive ? labelRect : row, tooltip);
            }

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = previousAnchor;

            if (DelayHardEjectionAfterLimitChange || DelayHardEjectionHours != DefaultDelayHardEjectionHours)
            {
                DrawNonDefaultTextUnderline(labelRect, label, TextAnchor.MiddleLeft);
            }

            int previousHours = DelayHardEjectionHours;
            string previousBuffer = DelayHardEjectionHours_Buffer;
            bool guiWasEnabled = GUI.enabled;
            if (!interactive)
            {
                GUI.enabled = false;
            }

            Widgets.TextFieldNumeric(fieldRect, ref DelayHardEjectionHours, ref DelayHardEjectionHours_Buffer,
                DelayHardEjectionHoursMin, DelayHardEjectionHoursMax);
            GUI.enabled = guiWasEnabled;
            if (interactive)
            {
                ClampDelayHardEjectionHoursInput();
                if (previousHours != DelayHardEjectionHours)
                {
                    KebabLimitsLog.Message(
                        $"[HSK kebab limits] Delayed hard ejection after limit change set to {DelayHardEjectionHours} game hours (previous: {previousHours}h).");
                }

                bool previousDelay = DelayHardEjectionAfterLimitChange;
                Widgets.Checkbox(new Vector2(checkboxRect.x, checkboxRect.y), ref DelayHardEjectionAfterLimitChange,
                    checkboxSize);
                if (previousDelay != DelayHardEjectionAfterLimitChange)
                {
                    KebabLimitsLog.Message(DelayHardEjectionAfterLimitChange
                        ? $"[HSK kebab limits] Delayed hard ejection after limit change enabled ({DelayHardEjectionHours}h)."
                        : "[HSK kebab limits] Delayed hard ejection after limit change disabled.");
                }
            }
            else
            {
                DelayHardEjectionHours = previousHours;
                DelayHardEjectionHours_Buffer = previousBuffer;
                GUI.DrawTexture(checkboxRect,
                    DelayHardEjectionAfterLimitChange ? Widgets.CheckboxOnTex : Widgets.CheckboxOffTex);
            }

            DrawDisabledSettingsRowVeil(row, !interactive);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws the expand-categories mode selector; the row ignores the cursor and is veiled when display settings are off.
        ///
        /// Рисует выбор режима «развернуть категории»; строка не принимает курсор и затемнена, если настройки отображения выключены.
        /// </summary>
        private void DrawExpandFilterCategoriesRow(Listing_Standard listing)
        {
            const float controlSize = 24f;
            const float digitGap = 4f;
            const int controlCount = 3;
            float controlsWidth = controlCount * controlSize + (controlCount - 1) * digitGap;
            bool dependencyAvailable = !LimitsAvailability.IsBlocked(LimitsAvailability.FilterDisplay)
                && !LimitsAvailability.IsBlocked(LimitsAvailability.ExpandCategories);
            bool interactive = AddFilterDisplaySettings && dependencyAvailable;

            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !interactive);

            Rect labelRect = row;
            labelRect.width = Mathf.Max(0f, row.width - controlsWidth);
            DrawSettingsRowLabel(labelRect, "ExpandFilterCategories".Translate(),
                dependencyAvailable ? null : "KebabLimits.MissingDependenciesTooltip".Translate(),
                underlineNonDefault: ExpandFilterCategoriesMode != 0);

            float controlY = row.y + (row.height - controlSize) / 2f;
            float x = row.xMax - controlSize;
            Rect crossRect = new Rect(x, controlY, controlSize, controlSize);
            if (dependencyAvailable)
            {
                TooltipHandler.TipRegion(crossRect, "ExpandFilterCategoriesModeDisabledTooltip".Translate());
            }
            if (interactive && Widgets.ButtonImage(crossRect, Widgets.CheckboxOffTex))
            {
                SetExpandFilterCategoriesMode(0);
            }
            else if (!interactive)
            {
                GUI.DrawTexture(crossRect, Widgets.CheckboxOffTex);
            }

            x -= digitGap + controlSize;
            DrawExpandFilterCategoriesDigit(new Rect(x, controlY, controlSize, controlSize), 2, interactive,
                dependencyAvailable);
            x -= digitGap + controlSize;
            DrawExpandFilterCategoriesDigit(new Rect(x, controlY, controlSize, controlSize), 1, interactive,
                dependencyAvailable);
            if (!dependencyAvailable)
            {
                TooltipHandler.TipRegion(row, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            DrawDisabledSettingsRowVeil(row, !interactive);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws one selectable digit button for an expand-categories mode preset.
        ///
        /// Рисует одну кнопку-цифру пресета режима разворачивания категорий.
        /// </summary>
        private void DrawExpandFilterCategoriesDigit(Rect rect, int mode, bool interactive, bool showModeTooltip)
        {
            string tooltipKey = mode == 1
                ? "ExpandFilterCategoriesModePerStorageTooltip"
                : "ExpandFilterCategoriesModeGlobalTooltip";
            if (showModeTooltip)
            {
                TooltipHandler.TipRegion(rect, tooltipKey.Translate());
            }
            if (interactive && Mouse.IsOver(rect))
            {
                Widgets.DrawHighlight(rect);
            }

            if (interactive && Widgets.ButtonInvisible(rect))
            {
                SetExpandFilterCategoriesMode(mode);
            }

            bool active = ExpandFilterCategoriesMode == mode;
            if (active)
            {
                DrawInnerBoxBorder(rect, 2f, ModeDigitActiveColor);
            }

            Color digitColor = ExpandFilterCategoriesMode == 0
                ? ModeDigitDisabledColor
                : active ? ModeDigitActiveColor : ModeDigitInactiveColor;

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            Text.Font = GameFont.Medium;
            GUIStyle labelStyle = new GUIStyle(Text.CurFontStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            GUI.color = digitColor;
            GUI.Label(rect, mode.ToString(), labelStyle);
            GUI.color = previousColor;
            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
        }

        /// <summary>
        /// Draws the zone-wide cascade eject mode selector with off and numbered mode buttons.
        /// </summary>
        private void DrawZoneWideCascadeEjectRow(Listing_Standard listing)
        {
            const float controlSize = 24f;
            const float digitGap = 4f;
            bool dependencyAvailable = !LimitsAvailability.IsBlocked(LimitsAvailability.Place);
            bool interactive = EnableHardEjection && dependencyAvailable;
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !interactive);
            DrawSettingsRowLabel(row, "ZoneWideCascadeEject".Translate(),
                dependencyAvailable ? null : "KebabLimits.MissingDependenciesTooltip".Translate(),
                underlineNonDefault: ZoneWideCascadeEjectMode != 0);

            float controlY = row.y + (row.height - controlSize) / 2f;
            float x = row.xMax - controlSize;
            Rect crossRect = new Rect(x, controlY, controlSize, controlSize);
            if (dependencyAvailable)
            {
                TooltipHandler.TipRegion(crossRect, "ZoneWideCascadeEjectDisabledTooltip".Translate());
            }
            if (interactive && Widgets.ButtonImage(crossRect, Widgets.CheckboxOffTex))
            {
                SetZoneWideCascadeEjectMode(0);
            }
            else if (!interactive)
            {
                GUI.DrawTexture(crossRect, Widgets.CheckboxOffTex);
            }

            x -= digitGap + controlSize;
            for (int mode = 3; mode >= 1; mode--)
            {
                Rect digitRect = new Rect(x, controlY, controlSize, controlSize);
                DrawZoneWideCascadeEjectDigit(digitRect, mode, interactive, dependencyAvailable);
                x -= digitGap + controlSize;
            }

            if (!dependencyAvailable)
            {
                TooltipHandler.TipRegion(row, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            DrawDisabledSettingsRowVeil(row, !interactive);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws one selectable digit button for a cascade eject mode.
        /// </summary>
        private void DrawZoneWideCascadeEjectDigit(Rect rect, int mode, bool interactive, bool showModeTooltip)
        {
            string tooltipKey = "ZoneWideCascadeEjectMode" + mode + "Tooltip";
            if (showModeTooltip)
            {
                TooltipHandler.TipRegion(rect, tooltipKey.Translate());
            }
            if (interactive && Mouse.IsOver(rect))
            {
                Widgets.DrawHighlight(rect);
            }

            if (interactive && Widgets.ButtonInvisible(rect))
            {
                SetZoneWideCascadeEjectMode(mode);
            }

            bool active = ZoneWideCascadeEjectMode == mode;
            if (active)
            {
                DrawInnerBoxBorder(rect, 2f, ModeDigitActiveColor);
            }

            Color digitColor = ZoneWideCascadeEjectMode == 0
                ? ModeDigitDisabledColor
                : active ? ModeDigitActiveColor : ModeDigitInactiveColor;

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            Text.Font = GameFont.Medium;
            GUIStyle labelStyle = new GUIStyle(Text.CurFontStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            GUI.color = digitColor;
            GUI.Label(rect, mode.ToString(), labelStyle);
            GUI.color = previousColor;
            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
        }

        /// <summary>
        /// Draws the delayed zone overflow eject delay selector with off and hour presets.
        /// </summary>
        private void DrawDelayedZoneEjectRow(Listing_Standard listing)
        {
            const float controlSize = 24f;
            const float digitGap = 4f;
            bool available = !LimitsAvailability.IsBlocked(LimitsAvailability.Place);
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !available);
            DrawSettingsRowLabel(row, "DelayedZoneOverflowEject".Translate(),
                available ? null : "KebabLimits.MissingDependenciesTooltip".Translate(),
                underlineNonDefault: DelayedZoneEjectHours != DefaultDelayedZoneEjectHours);

            float controlY = row.y + (row.height - controlSize) / 2f;
            float x = row.xMax - controlSize;
            Rect crossRect = new Rect(x, controlY, controlSize, controlSize);
            TooltipHandler.TipRegion(crossRect, "DelayedZoneOverflowEjectDisabledTooltip".Translate());
            if (available && Widgets.ButtonImage(crossRect, Widgets.CheckboxOffTex))
            {
                SetDelayedZoneEjectHours(0);
            }
            else if (!available)
            {
                GUI.DrawTexture(crossRect, Widgets.CheckboxOffTex);
            }

            x -= digitGap + controlSize;
            DrawDelayedZoneEjectDigit(new Rect(x, controlY, controlSize, controlSize), 12, available);
            x -= digitGap + controlSize;
            DrawDelayedZoneEjectDigit(new Rect(x, controlY, controlSize, controlSize), 6, available);
            x -= digitGap + controlSize;
            DrawDelayedZoneEjectDigit(new Rect(x, controlY, controlSize, controlSize), 1, available);

            DrawDisabledSettingsRowVeil(row, !available);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws one selectable hour preset for delayed overflow ejection. The font steps
        /// down until the digits fit inside the square.
        ///
        /// Рисует одну кнопку часов для отложенного сброса. Шрифт уменьшается, пока цифры
        /// не помещаются в квадрат.
        /// </summary>
        private void DrawDelayedZoneEjectDigit(Rect rect, int hours, bool available)
        {
            if (available)
            {
                TooltipHandler.TipRegion(rect, "DelayedZoneOverflowEjectModeTooltip".Translate(hours.Named("HOURS")));
            }

            if (available && Mouse.IsOver(rect))
            {
                Widgets.DrawHighlight(rect);
            }

            if (available && Widgets.ButtonInvisible(rect))
            {
                SetDelayedZoneEjectHours(hours);
            }

            bool active = DelayedZoneEjectHours == hours;
            if (active)
            {
                DrawInnerBoxBorder(rect, 2f, ModeDigitActiveColor);
            }

            Color digitColor = DelayedZoneEjectHours <= 0
                ? ModeDigitDisabledColor
                : active ? ModeDigitActiveColor : ModeDigitInactiveColor;

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            string text = hours.ToString();
            GameFont[] fonts = { GameFont.Medium, GameFont.Small, GameFont.Tiny };
            GUIStyle labelStyle = null;
            float innerWidth = rect.width - 4f;
            for (int i = 0; i < fonts.Length; i++)
            {
                Text.Font = fonts[i];
                labelStyle = new GUIStyle(Text.CurFontStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip
                };
                if (i == fonts.Length - 1 || labelStyle.CalcSize(new GUIContent(text)).x <= innerWidth)
                {
                    break;
                }
            }

            GUI.color = digitColor;
            GUI.Label(rect, text, labelStyle);
            GUI.color = previousColor;
            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
        }

        /// <summary>
        /// Draws an inset border around a settings control to mark the active selection.
        /// </summary>
        private static void DrawInnerBoxBorder(Rect rect, float thickness, Color color)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            Color previousColor = GUI.color;
            GUI.color = color;
            Texture2D tex = BaseContent.WhiteTex;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), tex);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), tex);
            float innerHeight = rect.height - thickness * 2f;
            GUI.DrawTexture(new Rect(rect.x, rect.y + thickness, thickness, innerHeight), tex);
            GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y + thickness, thickness, innerHeight), tex);
            GUI.color = previousColor;
        }

        /// <summary>
        /// Draws the multistack mode selector with a label and off / global / per-storage digit buttons.
        /// </summary>
        private void DrawMultistackModeRow(Listing_Standard listing)
        {
            const float controlSize = 24f;
            const float digitGap = 4f;
            const int controlCount = 3;
            float controlsWidth = controlCount * controlSize + (controlCount - 1) * digitGap;

            bool available = !LimitsAvailability.IsBlocked(LimitsAvailability.Store);
            Rect row = listing.GetRect(SettingsCheckboxRowHeight);
            BlockDisabledSettingsRowInput(row, !available);
            Rect labelRect = row;
            labelRect.width = Mathf.Max(0f, row.width - controlsWidth);

            string multistackTooltip = MissingDependencyTip("MultistackInfo".Translate(), available);
            if (!multistackTooltip.NullOrEmpty())
            {
                if (available && Mouse.IsOver(labelRect))
                {
                    Widgets.DrawHighlight(labelRect);
                }

                TooltipHandler.TipRegion(available ? labelRect : row, multistackTooltip);
            }

            DrawSettingsRowLabel(labelRect, "Multistack".Translate(),
                underlineNonDefault: GlobalMultistackMode != 0);

            float controlY = row.y + (row.height - controlSize) / 2f;
            float x = row.xMax - controlSize;
            Rect crossRect = new Rect(x, controlY, controlSize, controlSize);
            TooltipHandler.TipRegion(crossRect, "MultistackModeDisabledTooltip".Translate());
            if (available && Widgets.ButtonImage(crossRect, Widgets.CheckboxOffTex))
            {
                SetGlobalMultistackMode(0);
            }
            else if (!available)
            {
                GUI.DrawTexture(crossRect, Widgets.CheckboxOffTex);
            }

            x -= digitGap + controlSize;
            DrawMultistackModeDigit(new Rect(x, controlY, controlSize, controlSize), 2, available);
            x -= digitGap + controlSize;
            DrawMultistackModeDigit(new Rect(x, controlY, controlSize, controlSize), 1, available);

            DrawDisabledSettingsRowVeil(row, !available);
            listing.Gap(SettingsCheckboxRowGap);
        }

        /// <summary>
        /// Draws one selectable digit button for a multistack mode preset.
        /// </summary>
        private void DrawMultistackModeDigit(Rect rect, int mode, bool available)
        {
            string tooltipKey = mode == 1
                ? "MultistackModeEnabledGlobalTooltip"
                : "MultistackModeEnabledPerStorageTooltip";
            if (available)
            {
                TooltipHandler.TipRegion(rect, tooltipKey.Translate());
            }

            if (available && Mouse.IsOver(rect))
            {
                Widgets.DrawHighlight(rect);
            }

            if (available && Widgets.ButtonInvisible(rect))
            {
                SetGlobalMultistackMode(mode);
            }

            bool active = GlobalMultistackMode == mode;
            if (active)
            {
                DrawInnerBoxBorder(rect, 2f, ModeDigitActiveColor);
            }

            Color digitColor = GlobalMultistackMode == 0
                ? ModeDigitDisabledColor
                : active ? ModeDigitActiveColor : ModeDigitInactiveColor;

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            Text.Font = GameFont.Medium;
            GUIStyle labelStyle = new GUIStyle(Text.CurFontStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            GUI.color = digitColor;
            GUI.Label(rect, mode.ToString(), labelStyle);
            GUI.color = previousColor;
            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
        }

        /// <summary>
        /// Renders the full scrollable HSK kebab limits mod settings window.
        /// </summary>
        public void DrawSettings(Rect inRect)
        {
            ClearAlwaysInteractiveRects();
            float viewWidth = inRect.width - SettingsScrollBarWidth;
            float scrollHeight = Mathf.Max(settingsScrollContentHeight, inRect.height);
            Rect viewRect = new Rect(0f, 0f, viewWidth, scrollHeight);
            Widgets.BeginScrollView(inRect, ref settingsScrollPosition, viewRect);

            Listing_Standard listing = new Listing_Standard();
            Color previousColor = GUI.color;
            listing.ColumnWidth = viewWidth;
            listing.Begin(new Rect(0f, 0f, viewWidth, SettingsListingCanvasHeight));
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            DrawResetSettingsButton(listing, viewWidth);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawSettingsCheckboxRow(listing, "EnableLogging".Translate(), ref EnableLogging, defaultValue: false);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawSettingsCheckboxRow(listing, "PercentageMode".Translate(), ref PercentageMode, defaultValue: false,
                dependencyAvailable: !LimitsAvailability.IsBlocked(LimitsAvailability.Slider));
            DrawSettingsRowSeparator(listing, viewWidth);
            bool similarBefore = GlobalSimilarStackEnabled;
            DrawSettingsCheckboxRow(listing, "EnableSimilarStackLimits".Translate(), ref GlobalSimilarStackEnabled,
                defaultValue: true, "EnableSimilarStackLimitsTooltip".Translate(),
                !LimitsAvailability.IsBlocked(LimitsAvailability.Store));
            if (!similarBefore && GlobalSimilarStackEnabled)
            {
                // Profiles with SimilarStackCountRaw=-1 become storage-wide again - clamp overrides.
                StockpileProfileStore.ClampAllProfilesToModeCap();
            }

            DrawSettingsRowSeparator(listing, viewWidth);
            bool negativeCacheBefore = EnableNegativeSolveCache;
            DrawSettingsCheckboxRow(listing, "EnableNegativeSolveCache".Translate(), ref EnableNegativeSolveCache,
                defaultValue: true, "EnableNegativeSolveCacheTooltip".Translate(),
                !LimitsAvailability.IsBlocked(LimitsAvailability.Store));
            if (negativeCacheBefore && !EnableNegativeSolveCache)
            {
                CapacityQueryCache.ClearAllNegative();
            }

            DrawSettingsRowSeparator(listing, viewWidth);
            DrawSettingsCheckboxRow(listing, "EnableHardEjection".Translate(), ref EnableHardEjection,
                defaultValue: false, "EnableHardEjectionTooltip".Translate(),
                !LimitsAvailability.IsBlocked(LimitsAvailability.Place));
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawDelayHardEjectionRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawZoneWideCascadeEjectRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawDelayedZoneEjectRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawMultistackModeRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawSettingsCheckboxRow(listing, "AddFilterDisplaySettings".Translate(), ref AddFilterDisplaySettings,
                defaultValue: false, "AddFilterDisplaySettingsTooltip".Translate(),
                !LimitsAvailability.IsBlocked(LimitsAvailability.FilterDisplay));
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawExpandFilterCategoriesRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            bool allowAboveBefore = AllowPerItemAboveSlider;
            DrawSettingsCheckboxRow(listing, "AllowPerItemAboveSlider".Translate(), ref AllowPerItemAboveSlider,
                defaultValue: false, "AllowPerItemAboveSliderTooltip".Translate(),
                !LimitsAvailability.IsBlocked(LimitsAvailability.PerItem));
            if (allowAboveBefore && !AllowPerItemAboveSlider)
            {
                StockpileProfileStore.ClampAllProfilesToModeCap();
            }

            DrawSettingsRowSeparator(listing, viewWidth);
            DrawSeparateRaisedLimitColorRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawDisplayLogFactorRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            DrawMaxStackSliderLimitRow(listing);
            DrawSettingsRowSeparator(listing, viewWidth);
            listing.Gap(15f);

            bool sliderAvailable = !LimitsAvailability.IsBlocked(LimitsAvailability.Slider);
            listing.Label("DisplayLogFactorExample".Translate());
            FloatRange previewRange = DisplayLogExample;
            Rect previewRect = listing.GetRect(28f);
            BlockDisabledSettingsRowInput(previewRect, !sliderAvailable);
            if (!sliderAvailable)
            {
                TooltipHandler.TipRegion(previewRect, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            Widgets.FloatRange(previewRect, 182356235, ref previewRange, 0f, 1f,
                StockpileFilterSliderRow.FormatLimitLabel(previewRange.min, previewRange.max), ToStringStyle.Integer, 0f,
                GameFont.Tiny, Color.white);
            LimitHighlight.DrawRangeBarOverlay(previewRect, previewRange);
            DisplayLogExample = sliderAvailable ? previewRange : DisplayLogExample;
            DrawDisabledSettingsRowVeil(previewRect, !sliderAvailable);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperCenter;
            GUI.color = Color.white;
            listing.Label("DisplayLogFactorExampleNote".Translate());
            GUI.color = previousColor;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            DrawSettingsRowSeparator(listing, viewWidth);
            DrawModifiedHighlightColorHeader(listing, sliderAvailable);
            DrawHighlightColorSlider(listing, ref HighlightColorPosition, HighlightColor, sliderAvailable,
                missingDependency: !sliderAvailable);
            listing.Gap((SettingsCheckboxRowHeight - Text.LineHeight) * 0.5f);
            DrawSettingsRowSeparator(listing, viewWidth);
            bool raisedColorInteractive = sliderAvailable
                && !LimitsAvailability.IsBlocked(LimitsAvailability.PerItem)
                && AllowPerItemAboveSlider
                && SeparateRaisedLimitHighlightColor;
            DrawRaisedLimitHighlightColorHeader(listing, raisedColorInteractive);
            bool raisedColorMissing = !sliderAvailable
                || LimitsAvailability.IsBlocked(LimitsAvailability.PerItem);
            DrawHighlightColorSlider(listing, ref RaisedLimitHighlightColorPosition,
                LimitHighlight.SampleColor(RaisedLimitHighlightColorPosition), raisedColorInteractive,
                missingDependency: raisedColorMissing);

            listing.Gap(24f);
            Rect refreshRect = listing.GetRect(28f);
            BlockDisabledSettingsRowInput(refreshRect, !sliderAvailable);
            if (!sliderAvailable)
            {
                TooltipHandler.TipRegion(refreshRect, "KebabLimits.MissingDependenciesTooltip".Translate());
            }

            if (sliderAvailable && Widgets.ButtonText(refreshRect, "PressIfStackSizeChangedRuntime".Translate()))
            {
                LogarithmicStackScale.InvalidateAndRefresh();
            }
            else if (!sliderAvailable)
            {
                Widgets.ButtonText(refreshRect, "PressIfStackSizeChangedRuntime".Translate(),
                    drawBackground: true, doMouseoverSound: false, active: false);
            }

            DrawDisabledSettingsRowVeil(refreshRect, !sliderAvailable);

            listing.End();
            Widgets.EndScrollView();

            float measured = listing.CurHeight + SettingsCheckboxRowGap;
            if (measured > 1f)
            {
                settingsScrollContentHeight = Mathf.Max(measured, inRect.height);
            }
        }

        /// <summary>
        /// Persists mod settings to and from save data and the config file.
        /// </summary>
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref EnableHardEjection, "EnableHardEjection", defaultValue: false, forceSave: true);
            Scribe_Values.Look(ref DelayHardEjectionAfterLimitChange, "DelayHardEjectionAfterLimitChange",
                defaultValue: false, forceSave: true);
            Scribe_Values.Look(ref DelayHardEjectionHours, "DelayHardEjectionHours", DefaultDelayHardEjectionHours,
                forceSave: true);
            ClampDelayHardEjectionHoursInput();
            Scribe_Values.Look(ref DisplayLogFactor, "DisplayLogFactor", DefaultDisplayLogFactor, forceSave: true);
            Scribe_Values.Look(ref GlobalMultistackMode, "GlobalMultistackMode", 0, forceSave: true);
            Scribe_Values.Look(ref PercentageMode, "PercentageMode", defaultValue: false, forceSave: true);
            Scribe_Values.Look(ref GlobalSimilarStackEnabled, "GlobalSimilarStackEnabled", defaultValue: true,
                forceSave: true);
            Scribe_Values.Look(ref AllowPerItemAboveSlider, "AllowPerItemAboveSlider", defaultValue: false,
                forceSave: true);
            Scribe_Values.Look(ref SeparateRaisedLimitHighlightColor, "SeparateRaisedLimitHighlightColor",
                defaultValue: false, forceSave: true);
            Scribe_Values.Look(ref AddFilterDisplaySettings, "AddFilterDisplaySettings", defaultValue: false,
                forceSave: true);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Scribe_Values.Look(ref ExpandFilterCategoriesMode, "ExpandFilterCategoriesMode", 0, forceSave: true);
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                int loadedMode = -1;
                Scribe_Values.Look(ref loadedMode, "ExpandFilterCategoriesMode", -1);
                if (loadedMode < 0)
                {
                    bool oldExpand = false;
                    Scribe_Values.Look(ref oldExpand, "ExpandFilterCategories", defaultValue: false);
                    ExpandFilterCategoriesMode = oldExpand ? 2 : 0;
                }
                else if (loadedMode > 2)
                {
                    ExpandFilterCategoriesMode = 0;
                }
                else
                {
                    ExpandFilterCategoriesMode = loadedMode;
                }
            }
            Scribe_Values.Look(ref EnableLogging, "EnableLogging", defaultValue: false);
            Scribe_Values.Look(ref EnableNegativeSolveCache, "EnableNegativeSolveCache", defaultValue: true);
            Scribe_Values.Look(ref ZoneWideCascadeEjectMode, "ZoneWideCascadeEjectMode", 0);
            Scribe_Values.Look(ref DelayedZoneEjectHours, "DelayedZoneEjectHours", DefaultDelayedZoneEjectHours);
            Scribe_Values.Look(ref MaxStackSliderLimit, "MaxStackSliderLimit", DefaultMaxStackSliderLimit);
            Scribe_Values.Look(ref HighlightColorPosition, "HighlightColorPosition", DefaultHighlightColorPosition);
            Scribe_Values.Look(ref RaisedLimitHighlightColorPosition, "RaisedLimitHighlightColorPosition",
                DefaultRaisedLimitHighlightColorPosition);
        }
    }
}
