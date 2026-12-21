using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using BepInEx.Configuration;
using Il2CppInterop.Runtime.Attributes;
using InnerNet;
using UnityEngine;

namespace Nocturne;

public sealed partial class NocturneMenu
{
    private void DrawVisual(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, VisualSubsRu, VisualSubsEn);

        Grp(1);
        Rect b = Card(x, ref y, w, NocturneText.T("Косметика", "Cosmetics"), 6f * RowH + 6f + (NocturneConfig.SeasonDecor.Value ? 28f : 0f), true);
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Разблокировать косметику", "Unlock cosmetics"), NocturneConfig.FreeCosmetics);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прятать косметику в матче", "Hide cosmetics in match"), NocturneConfig.HideCosmeticsInMatch);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Одинаковые цвета (хост)", "Duplicate colors (host)"), NocturneConfig.AllowDuplicateColors);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Классический вид (тела, трупы, убийства)", "Classic look (bodies, corpses, kills)"), NocturneConfig.ClassicBody);
        int ka = Ui.Clamp(NocturneConfig.KillAnimStyle.Value, 0, 7);
        string[] kaDisp = NocturneText.IsRussian ? KillAnimRu : KillAnimEn;
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Килл-анимация", "Kill animation"), kaDisp[ka]))
            NocturneConfig.KillAnimStyle.Value = (ka + 1) % kaDisp.Length;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сезонный декор круглый год", "Seasonal decor year-round"), NocturneConfig.SeasonDecor);
        if (NocturneConfig.SeasonDecor.Value)
        {
            int mask = NocturneConfig.SeasonDecorMask.Value;
            float cw = (b.m_Width - 4f) / 2f;
            for (int i = 0; i < 2; i++)
            {
                bool on = (mask & (1 << i)) != 0;
                int seen = Patches.NocturneSeasonDecor.Seen(i);
                string lbl = NocturneText.T(Patches.NocturneSeasonDecor.Ru[i], Patches.NocturneSeasonDecor.En[i]);
                if (seen > 0)
                    lbl += " " + seen;
                if (SmallButton(Ui.R(b.m_XMin + i * (cw + 4f), by, cw, 24f), lbl, on ? NocturneStyle.Current.Accent : Ui.C(0.36f, 0.39f, 0.47f, 1f)))
                    NocturneConfig.SeasonDecorMask.Value = mask ^ (1 << i);
            }
            by += 28f;
        }

        Grp(1);
        DrawSnipe(x, ref y, w);
        Grp(1);
        DrawColorAll(x, ref y, w);
        Grp(1);
        DrawCycler(x, ref y, w);

        float camBody = 4f * RowH
            + (NocturneConfig.VisualFreeCamera.Value ? 50f : 0f)
            + (NocturneConfig.VisualCameraZoom.Value ? RowH : 0f)
            + (NocturneConfig.WorldTilt.Value ? 50f : 0f);
        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Камера", "Camera"), camBody);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Свободная камера (WASD)", "Free camera (WASD)"), NocturneConfig.VisualFreeCamera);
        if (NocturneConfig.VisualFreeCamera.Value)
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скорость камеры", "Camera speed"), NocturneConfig.VisualFreeCameraSpeed, 4, 30);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Зум колёсиком (безлимит)", "Wheel zoom (unlimited)"), NocturneConfig.VisualCameraZoom);
        if (NocturneConfig.VisualCameraZoom.Value)
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Держать зум на тасках", "Keep zoom during tasks"), NocturneConfig.ZoomDuringTasks);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ноклип", "No-clip"), NocturneConfig.VisualNoClip);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Наклон мира — ты прямо (только у тебя)", "World tilt: you stay upright (only you)"), NocturneConfig.WorldTilt);
        if (NocturneConfig.WorldTilt.Value)
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Угол наклона", "Tilt angle"), NocturneConfig.WorldTiltAngle, -180f, 180f, "0");

        float espH = 9f * RowH
            + (NocturneConfig.ViperTimer.Value ? 52f : 0f)
            + (NocturneConfig.EspBoxes.Value ? 5f * RowH + 24f : 0f)
            + (NocturneConfig.EspSideColors.Value ? 3f * RowH : 0f)
            + (NocturneConfig.NeonOutline.Value ? RowH : 0f)
            + (NocturneConfig.OverheadChat.Value ? RowH + 52f : 0f);
        Grp(0);
        b = Card(x, ref y, w, "ESP", espH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Боксы сквозь стены", "Boxes through walls"), NocturneConfig.EspBoxes);
        if (NocturneConfig.EspBoxes.Value)
        {
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ник и дистанция", "Name and distance"), NocturneConfig.EspNames);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать мёртвых", "Show dead players"), NocturneConfig.EspDead);
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Кого показывать:", "Who to show:"), _muted);
            by += 24f;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Предатели (пред, оборотень, фантом, гадюка)", "Impostors (imp, shifter, phantom, viper)"), NocturneConfig.EspSeeImps);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ангел-хранитель", "Guardian angel"), NocturneConfig.EspSeeAngels);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мирные (и все роли мирных)", "Crewmates (and all crew roles)"), NocturneConfig.EspSeeCrew);
        }
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Трейсеры до игроков", "Tracers to players"), NocturneConfig.Tracers);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Трейсеры к телам", "Tracers to bodies"), NocturneConfig.TracerBodies);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Стрелки к таскам", "Task arrows"), NocturneConfig.TaskArrows);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цвет ESP по сторонам", "ESP color by side"), NocturneConfig.EspSideColors);
        if (NocturneConfig.EspSideColors.Value)
        {
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мирные", "Crewmates"), NocturneTracers.SideName(NocturneConfig.EspCrewColor.Value)))
                NocturneConfig.EspCrewColor.Value = (NocturneConfig.EspCrewColor.Value + 1) % NocturneTracers.SideCount;
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Предатели", "Impostors"), NocturneTracers.SideName(NocturneConfig.EspImpColor.Value)))
                NocturneConfig.EspImpColor.Value = (NocturneConfig.EspImpColor.Value + 1) % NocturneTracers.SideCount;
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мёртвое тело", "Dead body"), NocturneTracers.SideName(NocturneConfig.EspDeadColor.Value)))
                NocturneConfig.EspDeadColor.Value = (NocturneConfig.EspDeadColor.Value + 1) % NocturneTracers.SideCount;
        }
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("КД килла над убийцами", "Kill CD over killers"), NocturneConfig.KillTimers);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Растворение тел гадюки", "Viper body dissolve timer"), NocturneConfig.ViperTimer);
        if (NocturneConfig.ViperTimer.Value)
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер таймера, %", "Timer size, %"), NocturneConfig.ViperTimerSize, 60, 200);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сообщения над игроками", "Chat above players"), NocturneConfig.OverheadChat);
        if (NocturneConfig.OverheadChat.Value)
        {
            string[] ocWhere = NocturneText.IsRussian ? OcWhereRu : OcWhereEn;
            int ocw = Ui.Clamp(NocturneConfig.OverheadChatWhere.Value, 0, 2);
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать", "Show in"), ocWhere[ocw]))
                NocturneConfig.OverheadChatWhere.Value = (ocw + 1) % 3;
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Держать сообщение", "Message time"), NocturneConfig.OverheadChatTime, 2, 15);
        }
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Неон-обводка игроков", "Neon outline"), NocturneConfig.NeonOutline);
        if (NocturneConfig.NeonOutline.Value)
        {
            string[] noModes = NocturneText.IsRussian ? NoModesRu : NoModesEn;
            int nm = Ui.Clamp(NocturneConfig.NeonOutlineMode.Value, 0, 2);
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цвет обводки", "Outline color"), noModes[nm]))
                NocturneConfig.NeonOutlineMode.Value = (nm + 1) % 3;
        }

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Обзор", "Vision"), 3f * RowH + 22f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть игроков в вентах", "See players in vents"), NocturneConfig.SeeVents);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть призраков", "See ghosts"), NocturneConfig.SeeGhosts);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Wallhack (без тьмы)", "Wallhack (no darkness)"), NocturneConfig.Wallhack);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Убирает завесу обзора — видно всю карту и всех.", "Removes the vision veil: see the whole map and everyone."), _muted);

        Grp(0);
        bool tcol = NocturneConfig.TaskListColor.Value;
        b = Card(x, ref y, w, NocturneText.T("Панель заданий", "Task panel"), RowH + (tcol ? 44f + 2f * 50f + 12f : 0f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Красить список заданий", "Color the task list"), NocturneConfig.TaskListColor);
        if (tcol)
        {
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · задания", "Hue · tasks"), NocturneConfig.TaskColorH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · задания", "Saturation · tasks"), NocturneConfig.TaskColorS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · задания", "Brightness · tasks"), NocturneConfig.TaskColorV, 0f, 1f, "0.00");
        }

        Grp(0);
        bool rings = NocturneConfig.RangeRings.Value;
        b = Card(x, ref y, w, NocturneText.T("Кольца дальности", "Range rings"), RowH + (rings ? 4f * RowH + 52f : 0f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кольца вокруг себя", "Rings around you"), NocturneConfig.RangeRings);
        if (rings)
        {
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дистанция убийства (пред)", "Kill distance (killer)"), NocturneConfig.RingKill);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Радиус репорта", "Report radius"), NocturneConfig.RingReport);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Радиус вента", "Vent radius"), NocturneConfig.RingVent);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Подсветка целей в зоне (пред)", "Mark targets in range (killer)"), NocturneConfig.RingMarks);
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность, %", "Opacity, %"), NocturneConfig.RingOpacity, 30, 100);
        }

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Карта", "Map"), RowH + 26f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Dleks (перевёрнутый Skeld)", "Dleks (mirrored Skeld)"), NocturneConfig.Dleks);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Локально, применится на следующей карте.", "Local, applies on next map load."), _muted);

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Радар (миникарта)", "Radar (minimap)"), 5f * RowH + 130f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать радар", "Show radar"), NocturneConfig.Radar);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тела на радаре", "Bodies on radar"), NocturneConfig.RadarBodies);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Телепорт по ПКМ на радаре", "Right-click radar to teleport"), NocturneConfig.RadarTeleport);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кнопки дверей (пред)", "Door buttons (impostor)"), NocturneConfig.RadarDoors);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Пульс вокруг тебя", "Pulse around you"), NocturneConfig.RadarFx);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер, %", "Size, %"), NocturneConfig.RadarSize, 60, 400);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность, %", "Opacity, %"), NocturneConfig.RadarOpacity, 30, 100);
        by += 4f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Двигать — ЛКМ, размер — угол радара, замок закрепляет.", "Drag to move, corner to resize, lock pins it."), _muted);

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Разбор матча (карта)", "Match review (map)"), RowH * 3f + 24f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Окно разбора", "Review window"), NocturneConfig.ReplayView);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Чистить после собрания", "Clear after meeting"), NocturneConfig.ReplayClearAfterMeeting);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Открыть разбор", "Open review"), NocturneConfig.ReplayKey);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Пути + события на карте. Виден и в лобби после раунда.", "Paths + events on a map. Visible in the lobby after a round."), _muted);

        Grp(2);
        bool ant = NocturneConfig.AntWalk.Value;
        b = Card(x, ref y, w, NocturneText.T("Анимации (на себе)", "Animations (self)"), 7f * 28f + 24f + RowH * (ant ? 4f : 2f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лунная походка", "Moonwalk"), NocturneConfig.WalkNoAnim);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Муравьиный шаг", "Ant walk"), NocturneConfig.AntWalk);
        if (ant)
        {
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Шаг между рывками", "Step between twitches"), NocturneConfig.AntWalkStep, 0.1f, 1.2f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Длина рывка", "Twitch length"), NocturneConfig.AntWalkTwitch, 0.03f, 0.15f, "0.00");
        }
        Color anac = NocturneStyle.Current.Accent;
        Color anon = Ui.C(0.32f, 0.78f, 0.45f, 1f);
        float anbw = (b.m_Width - 6f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("Бег на месте (видно всем)", "Run in place (visible to all)"), NocturneAnimations.RunInPlace ? anon : anac))
            NocturneAnimations.ToggleRunInPlace();
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, anbw, 24f), NocturneText.T("Лезть ↑", "Climb ↑"), NocturneAnimations.Active(NocturneAnim.ClimbUp) ? anon : anac))
            NocturneAnimations.Toggle(NocturneAnim.ClimbUp);
        if (SmallButton(Ui.R(b.m_XMin + anbw + 6f, by, anbw, 24f), NocturneText.T("Лезть ↓", "Climb ↓"), NocturneAnimations.Active(NocturneAnim.ClimbDown) ? anon : anac))
            NocturneAnimations.Toggle(NocturneAnim.ClimbDown);
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, anbw, 24f), NocturneText.T("В люк", "Enter vent"), NocturneAnimations.Active(NocturneAnim.EnterVent) ? anon : anac))
            NocturneAnimations.Toggle(NocturneAnim.EnterVent);
        if (SmallButton(Ui.R(b.m_XMin + anbw + 6f, by, anbw, 24f), NocturneText.T("Из люка", "Exit vent"), NocturneAnimations.Active(NocturneAnim.ExitVent) ? anon : anac))
            NocturneAnimations.Toggle(NocturneAnim.ExitVent);
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, anbw, 24f), NocturneText.T("Прыжок", "Jump"), NocturneAnimations.Active(NocturneAnim.Jump) ? anon : anac))
            NocturneAnimations.Toggle(NocturneAnim.Jump);
        if (SmallButton(Ui.R(b.m_XMin + anbw + 6f, by, anbw, 24f), NocturneText.T("Спавн", "Spawn"), NocturneAnimations.Active(NocturneAnim.Spawn) ? anon : anac))
            NocturneAnimations.Toggle(NocturneAnim.Spawn);
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, anbw, 24f), NocturneText.T("Туман вкл", "Fog on"), anac))
            NocturneAnimations.MushroomIn();
        if (SmallButton(Ui.R(b.m_XMin + anbw + 6f, by, anbw, 24f), NocturneText.T("Туман выкл", "Fog off"), anac))
            NocturneAnimations.MushroomOut();
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, anbw, 24f), NocturneText.T("Вспышка", "Alert flash"), anac))
            NocturneAnimations.AlertFlash();
        if (SmallButton(Ui.R(b.m_XMin + anbw + 6f, by, anbw, 24f), NocturneText.T("Звук митинга", "Meeting sting"), anac))
            NocturneAnimations.MeetingSting();
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, anbw, 24f), NocturneText.T("Звук выброса", "Eject sfx"), anac))
            NocturneAnimations.EjectSfx();
        if (SmallButton(Ui.R(b.m_XMin + anbw + 6f, by, anbw, 24f), NocturneText.T("Сброс", "Reset"), Ui.C(0.85f, 0.32f, 0.32f, 1f)))
            NocturneAnimations.ResetAll();
        by += 28f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Тумблеры держат позу, «Сброс» вернёт норму. Для роликов.", "Toggles hold the pose, 'Reset' restores. For clips."), _muted);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Лаборатория анимаций", "Animation lab"), 48f + 26f);
        if (ActionRow(b, NocturneIcon.Bolt, NocturneText.T("Тест-сцена игры", "Game test scene"), AnimLab.Inside ? NocturneText.T("Выйти", "Leave") : NocturneText.T("Открыть", "Open")))
            AnimLab.Toggle();
        Lab(Ui.R(b.m_XMin + 2f, b.m_YMin + 48f, b.m_Width - 4f, 22f), NocturneText.T("Убийства, выброс, митинг, питомцы, цвета. Вход из главного меню.", "Kills, eject, meeting, pets, colors. Enter from the main menu."), _muted);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Стелс", "Stealth"), RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скрыть MOD-штамп", "Hide MOD stamp"), NocturneConfig.HideModStamp);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Пропуск анимаций", "Skip animations"), RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Интро «Shhh»", "'Shhh' intro"), NocturneConfig.SkipShhh);

        Grp(1);
        _roleClients.Clear();
        CollectOthers(_roleClients);
        int outfitN = _roleClients.Count;
        bool picking = _outfitPickSlot >= 0;
        float pickH = picking ? (24f + (outfitN > 0 ? outfitN * 32f : 26f) + 28f) : 0f;
        b = Card(x, ref y, w, NocturneText.T("Избранные образы", "Favorite outfits"), 4f * 30f + 60f + pickH, true);
        by = b.m_YMin;
        for (int i = 0; i < 4; i++)
            FavoriteRow(b.m_XMin, ref by, b.m_Width, i);
        if (picking)
        {
            if (_pickSlot.Stale(_outfitPickSlot))
                _pickSlot.Text = NocturneText.T($"Взять образ в слот {_outfitPickSlot + 1}:", $"Copy outfit into slot {_outfitPickSlot + 1}:");
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), _pickSlot.Text, _muted);
            by += 24f;
            if (outfitN == 0)
            {
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
                by += 26f;
            }
            else
            {
                for (int i = 0; i < _roleClients.Count; i++)
                    OutfitPickRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
            }
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("ЗАКРЫТЬ СПИСОК", "CLOSE LIST"), Ui.C(0.5f, 0.55f, 0.62f, 1f)))
                _outfitPickSlot = -1;
            by += 28f;
        }
        float cwHalf = (b.m_Width - 8f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, cwHalf, 24f), NocturneText.T("ОБРАЗ ВЫБР. → МНЕ", "OUTFIT → ME"), NocturneStyle.Current.Accent))
        {
            string cap = NocturneOutfits.Capture(NocturneMouseTools.Selected);
            NocturneToast.Push(NocturneText.T("Образ", "Outfit"), cap.Length > 0 && NocturneOutfits.Apply(PlayerControl.LocalPlayer, cap) ? NocturneText.T("скопирован", "copied") : NocturneText.T("нет цели", "no target"), 2f, NocturneNotifyKind.Info);
        }
        if (SmallButton(Ui.R(b.m_XMin + cwHalf + 8f, by, cwHalf, 24f), NocturneText.T("МОРФ В ВЫБР. (хост)", "MORPH INTO (host)"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Морф", "Morph"), NocturneMorph.Into(PlayerControl.LocalPlayer, NocturneMouseTools.Selected), 2.2f, NocturneNotifyKind.Info);
        by += 28f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("«ВЫБР.» — выбрать из списка. Кнопки снизу — цель мышью.", "'SEL.': pick from list. Buttons below use mouse target."), _muted);

        Grp(1);
        _roleClients.Clear();
        CollectOthers(_roleClients);
        int qoN = _roleClients.Count;
        bool borrowed = NocturneOutfitApplier.Borrowed;
        float qoBody = 2f * RowH + 24f + (qoN > 0 ? qoN * 32f : 26f) + (borrowed ? 28f : 0f);
        b = Card(x, ref y, w, NocturneText.T("Быстрый образ", "Quick outfit"), qoBody);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сброс после матча", "Reset after match"), NocturneConfig.QuickOutfitResetMatch);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сброс после выхода из лобби", "Reset after leaving lobby"), NocturneConfig.QuickOutfitResetLobby);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Взять образ игрока на себя (временно):", "Borrow a player's outfit (temporary):"), _muted);
        by += 24f;
        if (qoN == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            by += 26f;
        }
        else
        {
            for (int i = 0; i < _roleClients.Count; i++)
                QuickOutfitRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
        }
        if (borrowed)
        {
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("ВЕРНУТЬ СВОЙ ОБРАЗ", "RESTORE MY OUTFIT"), NocturneStyle.Current.Accent))
                NocturneOutfitApplier.Restore();
            by += 28f;
        }

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Режим тела", "Body mode"), RowH);
        by = b.m_YMin;
        string[] bmVals = BmVals;
        string[] bmDisp = NocturneText.IsRussian ? BmDispRu : BmDispEn;
        int bi = Ui.Max(0, Array.IndexOf(bmVals, NocturneConfig.BodyMode.Value));
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Стиль тела", "Body style"), bmDisp[bi]))
            NocturneConfig.BodyMode.Value = bmVals[(bi + 1) % bmVals.Length];

        Grp(1);
        int nci = NocturneNameColor.Clamp(NocturneConfig.NameColorStyle.Value);
        bool ownStyle = NocturneNameColor.IsCustom(nci);
        b = Card(x, ref y, w, NocturneText.T("Цветной ник", "Colored name"), ownStyle ? 6f * RowH + 288f : 4f * RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Включить цветной ник", "Enable colored name"), NocturneConfig.NameColor);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Стиль", "Style"), NocturneNameColor.StyleName(nci)))
            NocturneConfig.NameColorStyle.Value = NocturneNameColor.Next(nci);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Анимация", "Animation"), NocturneConfig.NameColorAnimated);
        int nspd = NocturneConfig.NameColorSpeed == null ? 1 : NocturneConfig.NameColorSpeed.Value;
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скорость анимации", "Animation speed"), NocturneNameColor.SpeedName(nspd)))
            NocturneConfig.NameColorSpeed.Value = (nspd + 1) % 3;
        if (ownStyle)
        {
            int kind = NocturneConfig.NameColorKind.Value;
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Эффект", "Effect"), NocturneNameColor.KindName(kind)))
                NocturneConfig.NameColorKind.Value = NocturneNameColor.NextKind(kind);
            ColorChips(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цвета", "Colors"),
                Color.HSVToRGB(NocturneConfig.NameColorAH.Value, NocturneConfig.NameColorAS.Value, NocturneConfig.NameColorAV.Value),
                Color.HSVToRGB(NocturneConfig.NameColorBH.Value, NocturneConfig.NameColorBS.Value, NocturneConfig.NameColorBV.Value));
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · цвет 1", "Hue · color 1"), NocturneConfig.NameColorAH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · цвет 1", "Saturation · color 1"), NocturneConfig.NameColorAS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · цвет 1", "Brightness · color 1"), NocturneConfig.NameColorAV, 0f, 1f, "0.00");
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · цвет 2", "Hue · color 2"), NocturneConfig.NameColorBH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · цвет 2", "Saturation · color 2"), NocturneConfig.NameColorBS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · цвет 2", "Brightness · color 2"), NocturneConfig.NameColorBV, 0f, 1f, "0.00");
        }

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Экраны роли и победы", "Role and victory screens"), 6f * RowH + 88f + 4f * SliderHeight + (NocturneConfig.IntroRoleAnim.Value ? RowH : 0f) + 8f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Красить название роли", "Recolor the role name"), NocturneConfig.IntroRoleColor);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Красить фон интро", "Recolor intro background"), NocturneConfig.IntroBgColor);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Красить экран победы", "Recolor the victory screen"), NocturneConfig.EndRoleColor);
        int skinCount = IntroStyle.All.Count;
        if (skinCount > 0)
        {
            IntroStyle.Pick = Ui.Clamp(IntroStyle.Pick, 0, skinCount - 1);
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Роль", "Role"), IntroStyle.Name(IntroStyle.Current())))
                IntroStyle.Pick = (IntroStyle.Pick + 1) % skinCount;
            IntroStyle.Skin skin = IntroStyle.Current();
            ColorChips(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цвета", "Colors"),
                Color.HSVToRGB(skin.TextH.Value, skin.TextS.Value, skin.TextV.Value),
                Color.HSVToRGB(skin.BgH.Value, skin.BgS.Value, skin.BgV.Value));
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · буквы", "Hue · letters"), skin.TextH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · буквы", "Saturation · letters"), skin.TextS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · буквы", "Brightness · letters"), skin.TextV, 0f, 1f, "0.00");
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · фон", "Hue · background"), skin.BgH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · фон", "Saturation · background"), skin.BgS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · фон", "Brightness · background"), skin.BgV, 0f, 1f, "0.00");
        }

        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Переливание", "Color flow"), NocturneConfig.IntroRoleAnim);
        if (NocturneConfig.IntroRoleAnim.Value)
        {
            int isp = Ui.Clamp(NocturneConfig.IntroRoleSpeed.Value, 0, 2);
            string ispName = isp == 0 ? NocturneText.T("Медленно", "Slow") : (isp == 1 ? NocturneText.T("Обычно", "Normal") : NocturneText.T("Быстро", "Fast"));
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скорость переливания", "Flow speed"), ispName))
                NocturneConfig.IntroRoleSpeed.Value = (isp + 1) % 3;
        }

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Оформление ника", "Name look"), 5f * RowH + 5f * 50f + 22f);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Работает вместе с цветным ником.", "Works together with the colored name."), _muted);
        by += 22f;
        int nameFont = NocturneConfig.NameFont.Value;
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Шрифт", "Font"), TextFonts.Title(nameFont)))
            NocturneConfig.NameFont.Value = TextFonts.Next(nameFont);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Жирный", "Bold"), NocturneConfig.NameBold);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Курсив", "Italic"), NocturneConfig.NameItalic);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Подчёркнутый", "Underline"), NocturneConfig.NameUnderline);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Зачёркнутый", "Strikethrough"), NocturneConfig.NameStrike);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер ника, %", "Name size, %"), NocturneConfig.NameSize, 50, 200);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность ника, %", "Name opacity, %"), NocturneConfig.NameOpacity, 20, 100);
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Разрядка букв", "Letter spacing"), NocturneConfig.NameSpacing, -0.2f, 0.6f, "0.00");
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сдвиг по высоте", "Vertical offset"), NocturneConfig.NameRaise, -0.5f, 0.5f, "0.00");
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Наклон букв, °", "Letter tilt, °"), NocturneConfig.NameTilt, -45, 45);
    }
}
