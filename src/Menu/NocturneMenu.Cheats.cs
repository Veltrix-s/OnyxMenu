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
    private void CheatsPlayers(float x, ref float y, float w)
    {
        bool inMatch = ShipStatus.Instance != null;
        Color red = Ui.C(0.9f, 0.4f, 0.4f, 1f);

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int loopN = _roleClients.Count;

        Rect b = Card(x, ref y, w, NocturneText.T("Цикл смерти", "Murder loop"), inMatch ? 38f + (loopN > 0 ? loopN * 32f : 26f) : 26f, true);
        float by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 34f),
                NocturneText.T("Только хост, только для своих — в пабликах забанят.", "Host only, friends only: publics will ban you."), _muted);
            by += 38f;
            if (loopN == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            else
                for (int i = 0; i < _roleClients.Count; i++)
                    LoopRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
        }

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int killN = _roleClients.Count;

        b = Card(x, ref y, w, NocturneText.T("Мгновенный килл", "Instant kill"), inMatch ? 68f + (killN > 0 ? killN * 32f : 26f) : 26f, true);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 34f),
                NocturneText.T("Только хост, для своих. В пабликах — бан.", "Host only, friends only. Publics = ban."), _muted);
            by += 38f;
            float third = (b.m_Width - 8f) / 3f;
            if (SmallButton(Ui.R(b.m_XMin, by, third, 26f), NocturneText.T("ВСЕХ", "ALL"), red))
                NocturneToast.Push(NocturneText.T("Килл", "Kill"), NocturneKillTools.KillAll(0), 2f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(b.m_XMin + third + 4f, by, third, 26f), NocturneText.T("МИРНЫХ", "CREW"), Ui.C(0.92f, 0.62f, 0.30f, 1f)))
                NocturneToast.Push(NocturneText.T("Килл", "Kill"), NocturneKillTools.KillAll(1), 2f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(b.m_XMin + third * 2f + 8f, by, b.m_Width - third * 2f - 8f, 26f), NocturneText.T("ПРЕДОВ", "IMPS"), Ui.C(0.78f, 0.42f, 0.95f, 1f)))
                NocturneToast.Push(NocturneText.T("Килл", "Kill"), NocturneKillTools.KillAll(2), 2f, NocturneNotifyKind.Info);
            by += 30f;
            if (killN == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            else
                for (int i = 0; i < _roleClients.Count; i++)
                    KillRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
        }

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int vkN = _roleClients.Count;

        float vkkBody = vkN > 0 ? 88f + vkN * 32f : 54f;
        b = Card(x, ref y, w, NocturneText.T("Вент кик", "Vent kick"), inMatch ? vkkBody : 26f, true);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
                NocturneText.T("Вент-кик.", "Vent kick."), _muted);
            by += 28f;
            if (vkN == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            else
            {
                float vkSelw = (b.m_Width - 8f) / 2f;
                if (SmallButton(Ui.R(b.m_XMin, by, vkSelw, 24f), NocturneText.T("ВЫБРАТЬ ВСЕХ", "SELECT ALL"), NocturneStyle.Current.Accent))
                    NocturneVentKick.SelectAll();
                if (SmallButton(Ui.R(b.m_XMin + vkSelw + 8f, by, vkSelw, 24f), NocturneText.T("СНЯТЬ ВСЕ", "CLEAR ALL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                    NocturneVentKick.ClearSelection();
                by += 30f;
                if (_vkSel.Stale(NocturneVentKick.SelectedCount))
                    _vkSel.Text = NocturneText.T("КИК ПО ВЫБРАННЫМ", "KICK SELECTED") + (NocturneVentKick.SelectedCount > 0 ? $" ({NocturneVentKick.SelectedCount})" : "");
                if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), _vkSel.Text, Ui.C(0.95f, 0.5f, 0.25f, 1f)))
                    NocturneToast.Push(NocturneText.T("Вент кик", "Vent kick"), NocturneVentKick.KickSelected(), 2.4f, NocturneNotifyKind.Info);
                by += 30f;
                for (int i = 0; i < _roleClients.Count; i++)
                    VentKickRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
            }
        }

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int jailN = _roleClients.Count;

        float jailBody = jailN > 0 ? 88f + jailN * 32f : 82f;
        b = Card(x, ref y, w, NocturneText.T("Тюрьма", "Jail"), inMatch ? jailBody : 26f, true);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
                NocturneText.T("Держит отмеченных в комнате — выйдут, закинет обратно в вент.", "Keeps marked players in the room: leaving forces them back into a vent."), _muted);
            by += 28f;

            float jrNameW = b.m_Width - 60f;
            if (SmallButton(Ui.R(b.m_XMin, by, 26f, 24f), "◄", Ui.C(0.5f, 0.55f, 0.62f, 1f)))
                NocturneJail.CellStep(-1);
            Lab(Ui.R(b.m_XMin + 30f, by, jrNameW, 24f), NocturneJail.CellName(), _centerMuted);
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 26f, by, 26f, 24f), "►", Ui.C(0.5f, 0.55f, 0.62f, 1f)))
                NocturneJail.CellStep(1);
            by += 30f;

            if (jailN == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            else
            {
                float jSelw = (b.m_Width - 8f) / 2f;
                if (SmallButton(Ui.R(b.m_XMin, by, jSelw, 24f), NocturneText.T("ВЫБРАТЬ ВСЕХ", "SELECT ALL"), NocturneStyle.Current.Accent))
                    NocturneJail.SelectAll();
                if (SmallButton(Ui.R(b.m_XMin + jSelw + 8f, by, jSelw, 24f), NocturneText.T("СНЯТЬ ВСЕ", "CLEAR ALL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                    NocturneJail.ClearTargets();
                by += 30f;
                for (int i = 0; i < _roleClients.Count; i++)
                    JailRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
            }
        }

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int blN = _roleClients.Count;

        float blBody = blN > 0 ? 88f + blN * 32f : 54f;
        b = Card(x, ref y, w, NocturneText.T("Слепота / фулбрайт", "Blind / fullbright"), inMatch ? blBody : 26f);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
                NocturneText.T("Тьма или слепящий свет. Только хост.", "Darkness or blinding light. Host only."), _muted);
            by += 28f;
            if (blN == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            else
            {
                float blSelw = (b.m_Width - 8f) / 2f;
                if (SmallButton(Ui.R(b.m_XMin, by, blSelw, 24f), NocturneText.T("ВЫБРАТЬ ВСЕХ", "SELECT ALL"), NocturneStyle.Current.Accent))
                    NocturneBlind.SelectAll();
                if (SmallButton(Ui.R(b.m_XMin + blSelw + 8f, by, blSelw, 24f), NocturneText.T("СНЯТЬ ВСЕ", "CLEAR ALL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                    NocturneBlind.ClearSelection();
                by += 30f;
                if (_blindSel.Stale(NocturneBlind.SelectedCount))
                    _blindSel.Text = NocturneText.T("ОСЛЕПИТЬ ВЫБРАННЫХ", "BLIND SELECTED") + (NocturneBlind.SelectedCount > 0 ? $" ({NocturneBlind.SelectedCount})" : "");
                float blActw = (b.m_Width - 8f) / 2f;
                if (SmallButton(Ui.R(b.m_XMin, by, blActw, 24f), _blindSel.Text, Ui.C(0.4f, 0.42f, 0.48f, 1f)))
                    NocturneToast.Push(NocturneText.T("Свет", "Vision"), NocturneBlind.BlindSelected(), 2.2f, NocturneNotifyKind.Info);
                if (SmallButton(Ui.R(b.m_XMin + blActw + 8f, by, blActw, 24f), NocturneText.T("ВЕРНУТЬ ВЫБРАННЫМ", "RESTORE SELECTED"), NocturneStyle.Current.Accent))
                    NocturneToast.Push(NocturneText.T("Свет", "Vision"), NocturneBlind.RestoreSelected(), 2.2f, NocturneNotifyKind.Info);
                by += 30f;
                for (int i = 0; i < _roleClients.Count; i++)
                    BlindRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
            }
        }

        b = Card(x, ref y, w, NocturneText.T("Хост-тролль", "Host tricks"), 3f * RowH + 44f);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только хост, в матче.", "Host only, in match."), _muted);
        by += 24f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Фейк-цвет при морфе", "Fake color on morph"), NocturneConfig.FakeMorphColor);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Глушить камеры смотрящим", "Jam watchers' cameras"), NocturneConfig.CameraJam);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спам голосов (в собрании)", "Vote spam (in meeting)"), NocturneConfig.VoteSpam);

        _roleClients.Clear();
        CollectOthers(_roleClients);
        b = Card(x, ref y, w, NocturneText.T("Фантом", "Phantom"), RowH + 26f, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дым-бомба (спам исчезновения)", "Smoke bomb (vanish spam)"), NocturneConfig.SmokeSpam);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Только Фантом, в матче. Облако дыма у всех.", "Phantom only, in match. Smoke cloud for everyone."), _muted);

        int petN = _roleClients.Count;
        b = Card(x, ref y, w, NocturneText.T("Пет-рука", "Pet hand"), 28f + 26f + 30f + 30f + 30f + 30f + (petN > 0 ? petN * 32f : 0f), true);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Джойстик, WASD, роспись мышью, ГЛАДИТЬ (стоя) или СЛЕДОМ (на ходу).", "Joystick, WASD, mouse paint, PET (standing) or FOLLOW (while moving)."), _muted);
        by += 26f;
        float ptw2 = (b.m_Width - 8f) / 2f;
        bool petMan = NocturnePet.On && NocturnePet.Manual;
        if (SmallButton(Ui.R(b.m_XMin, by, ptw2, 24f), petMan ? NocturneText.T("РУЧНОЙ: ВКЛ", "MANUAL: ON") : NocturneText.T("РУЧНОЙ ДЖОЙСТИК", "MANUAL JOYSTICK"), petMan ? NocturneStyle.Current.Accent : Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), NocturnePet.ToggleManual(), 2f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(b.m_XMin + ptw2 + 8f, by, ptw2, 24f), NocturneText.T("СТОП", "STOP"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturnePet.Stop();
        by += 30f;
        bool petKeys = NocturnePet.Detached;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), petKeys ? NocturneText.T("WASD + КАМЕРА: ВКЛ", "WASD + CAMERA: ON") : NocturneText.T("WASD + КАМЕРА НА ПЕТЕ", "WASD + CAMERA ON PET"), petKeys ? NocturneStyle.Current.Accent : Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), NocturnePet.ToggleKeys(), 2.5f, NocturneNotifyKind.Info);
        by += 30f;
        bool petPaint = NocturnePet.On && NocturnePet.Paint;
        if (SmallButton(Ui.R(b.m_XMin, by, ptw2, 24f), petPaint ? NocturneText.T("РОСПИСЬ: ВКЛ", "PAINT: ON") : NocturneText.T("РОСПИСЬ", "PAINT"), petPaint ? NocturneStyle.Current.Accent : Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), NocturnePet.TogglePaint(), 2.5f, NocturneNotifyKind.Info);
        if (_paintClear.Stale(NocturnePet.PaintCount))
            _paintClear.Text = NocturneText.T("ОЧИСТИТЬ", "CLEAR") + $" ({NocturnePet.PaintCount})";
        if (SmallButton(Ui.R(b.m_XMin + ptw2 + 8f, by, ptw2, 24f), _paintClear.Text, Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), NocturnePet.ClearPaint(), 2f, NocturneNotifyKind.Info);
        by += 30f;
        float rNameW = b.m_Width - 60f;
        if (SmallButton(Ui.R(b.m_XMin, by, 26f, 24f), "◄", Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturnePet.RoomStep(-1);
        Lab(Ui.R(b.m_XMin + 30f, by, rNameW, 24f), NocturnePet.RoomName(), _centerMuted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 26f, by, 26f, 24f), "►", Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturnePet.RoomStep(1);
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("ЗАЛИТЬ КОМНАТУ ПЕТОМ", "FILL ROOM WITH PET"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), NocturnePet.FillRoom(), 2.5f, NocturneNotifyKind.Info);
        by += 30f;
        for (int i = 0; i < _roleClients.Count; i++)
            PetRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);

        string[] frameSystems = NocturneText.IsRussian ? FrameSysRu : FrameSysEn;
        SystemTypes[] frameSystemValues = FrameSysVals;
        _roleClients.Clear();
        CollectOthers(_roleClients);
        int frameCount = _roleClients.Count;

        b = Card(x, ref y, w, NocturneText.T("Подстава саботажа", "Frame sabotage"), inMatch ? 132f + (frameCount > 0 ? frameCount * 32f : RowH) : 26f, true);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 34f),
                NocturneText.T("Работает против игроков в матчах, где у хоста мод с античитом.", "Works against players in matches where the host runs a mod with an anticheat."), _muted);
            by += 38f;
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Система", "System"), frameSystems[_frameSystemIdx]))
                _frameSystemIdx = (_frameSystemIdx + 1) % frameSystems.Length;
            _frameValue = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Значение", "Value"), _frameValue, 0, 200, "");
            if (frameCount == 0)
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
            else
                for (int i = 0; i < _roleClients.Count; i++)
                    FrameSabotageRow(b.m_XMin, ref by, b.m_Width, _roleClients[i], frameSystemValues[_frameSystemIdx]);
        }

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int tpCount = _roleClients.Count;
        b = Card(x, ref y, w, NocturneText.T("Телепорт к игроку", "Teleport to player"), 24f + (tpCount > 0 ? tpCount * 32f : 26f), true);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Прыжок к выбранному или идти за ним.", "Snap to the selected player or follow them."), _muted);
        by += 24f;
        if (tpCount == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
        else
            for (int i = 0; i < _roleClients.Count; i++)
                TpRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);

        b = Card(x, ref y, w, "Blackout", 30f, true);
        by = b.m_YMin;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), "BLACKOUT" + St(Blackout.Armed), FunCol(Blackout.Armed)))
            FunToast(Blackout.Toggle());
        if (!Nullstorm.Blocked)
        {
            b = Card(x, ref y, w, "Nullstorm", 34f, true);
            by = b.m_YMin;
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("НУЛЛШТОРМ", "NULLSTORM"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                Nullstorm.Trigger();
        }
        b = Card(x, ref y, w, NocturneText.T("Яйца (хост)", "Eggs (host)"), 5f * 30f + 24f, true);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("В игре; в лобби — только с «Мод протокол +25». На офиц. сервере может кикнуть.", "In game; in the lobby only with Mod Protocol +25. May kick on official servers."), _muted);
        by += 24f;
        float cw2 = (b.m_Width - 10f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, cw2, 26f), NocturneText.T("ВСЕ В ЯЙЦА", "ALL TO EGGS"), NocturneStyle.Current.Accent))
            FunToast(NocturneLobbyPranks.MassMorphToEgg());
        if (SmallButton(Ui.R(b.m_XMin + cw2 + 10f, by, cw2, 26f), NocturneText.T("МОРФ В ВЫБРАННОГО", "MORPH TO TARGET"), NocturneStyle.Current.Accent))
            FunToast(NocturneLobbyPranks.MorphAllIntoSelected());
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, cw2, 26f), NocturneText.T("РАДУГА", "RAINBOW") + St(NocturneLobbyPranks.RainbowActive), FunCol(NocturneLobbyPranks.RainbowActive)))
            FunToast(NocturneLobbyPranks.ToggleRainbow());
        if (SmallButton(Ui.R(b.m_XMin + cw2 + 10f, by, cw2, 26f), NocturneText.T("ЦИКЛ КОСМЕТИКИ", "COSMETIC CYCLE") + St(NocturneLobbyPranks.SkinCycleActive), FunCol(NocturneLobbyPranks.SkinCycleActive)))
            FunToast(NocturneLobbyPranks.ToggleSkinCycle());
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, cw2, 26f), NocturneText.T("ТАКТ: ", "BEAT: ") + NocturneLobbyPranks.SyncName(), NocturneStyle.Current.Accent))
            FunToast(NocturneLobbyPranks.ToggleSync());
        if (SmallButton(Ui.R(b.m_XMin + cw2 + 10f, by, cw2, 26f), NocturneText.T("РАЗМЕР: ", "SIZE: ") + NocturneLobbyPranks.ScaleName(), NocturneStyle.Current.Accent))
            FunToast(NocturneLobbyPranks.CycleScale());
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, cw2, 26f), NocturneText.T("ДВИЖЕНИЕ: ", "MOTION: ") + NocturneLobbyPranks.SpinName(), NocturneStyle.Current.Accent))
            FunToast(NocturneLobbyPranks.CycleSpin());
        if (SmallButton(Ui.R(b.m_XMin + cw2 + 10f, by, cw2, 26f), NocturneText.T("АНИМАЦИЯ: ", "ANIM: ") + NocturneLobbyPranks.AnimName(), NocturneStyle.Current.Accent))
            FunToast(NocturneLobbyPranks.CycleAnim());
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("СБРОС ОБЛИКА", "RESET LOOK"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            FunToast(NocturneLobbyPranks.ResetAppearance());
    }

    private void CheatsSelf(float x, ref float y, float w)
    {
        Rect b = Card(x, ref y, w, NocturneText.T("Фантом: тихий уход", "Phantom: silent vanish"), 28f + 26f + RowH);
        float by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
            NocturneText.T("Дым исчезновения уходит за карту — не видно, где ты пропал.", "Vanish smoke goes off-map, nobody sees where you vanished."), _muted);
        by += 26f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скрывать точку исчезновения", "Hide vanish point"), NocturneConfig.PhantomNoVanish);

        bool reach = NocturneConfig.BuffKillReach.Value;
        b = Card(x, ref y, w, NocturneText.T("Бафы ролей", "Role buffs"), RowH * 39f + 286f + (reach ? 54f : 4f));
        by = b.m_YMin;

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Общее", "General"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без кулдаунов", "No cooldowns"), NocturneConfig.BuffNoCd);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ходить внутри вента", "Move inside vent"), NocturneConfig.BuffVentWalk);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лестницы/зиплайн без кд", "No ladder/zipline cd"), NocturneConfig.BuffMapCd);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авторепорт за мирных", "Crewmate auto-report"), NocturneConfig.BuffCrewAutoReport);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Импостер", "Impostor"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дальность убийства", "Kill reach"), NocturneConfig.BuffKillReach);
        if (reach)
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Радиус", "Radius"), NocturneConfig.BuffKillDist, 1f, 12f, "0.0");
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Убивать кого угодно", "Kill anyone"), NocturneConfig.BuffKillAny);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Аура убийства", "Kill aura"), NocturneConfig.BuffKillAura);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авто-вент после килла", "Auto-vent after kill"), NocturneConfig.AutoVentKill);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тело в вент (хост)", "Body to vent (host)"), NocturneConfig.BodyToVent);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кулдаун убийства 0 (хост)", "Kill cooldown 0 (host)"), NocturneConfig.BuffNoKillCd);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Венты любой ролью", "Vents with any role"), NocturneConfig.BuffVentAny);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вент-сеть (прыжок в любой вент)", "Vent network (hop any vent)"), NocturneConfig.VentNetwork);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Таски предом", "Tasks as impostor"), NocturneConfig.BuffImpTasks);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авто-репорт своих киллов", "Auto-report own kills"), NocturneConfig.BuffAutoReport);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Саботаж из вента", "Sabotage from vent"), NocturneConfig.BuffVentSab);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оборотень", "Shapeshifter"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вечная маскировка", "Endless shapeshift"), NocturneConfig.BuffSsForever);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без анимации", "No animation"), NocturneConfig.BuffSsQuiet);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Морф в мёртвых", "Shapeshift into dead"), NocturneConfig.BuffSsDead);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Фантом", "Phantom"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Убийство в невидимости", "Kill while vanished"), NocturneConfig.BuffVanishKill);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вечная невидимость", "Endless invisibility"), NocturneConfig.BuffPhVanish);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть невидимого", "See vanished"), NocturneConfig.SeePhantoms);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Инженер", "Engineer"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вечный вент", "Endless vent"), NocturneConfig.BuffEngVent);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без кулдауна", "No cooldown"), NocturneConfig.BuffEngCd);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Безлимит входов в вент (прятки)", "Unlimited vent entries (Hide & Seek)"), NocturneConfig.HnsUnlimitedVents);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Учёный", "Scientist"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вечная батарея", "Endless battery"), NocturneConfig.BuffSciBat);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без кулдауна", "No cooldown"), NocturneConfig.BuffSciCd);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Следопыт", "Tracker"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Любая дистанция", "Any range"), NocturneConfig.BuffTrackReach);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без кулдауна", "No cooldown"), NocturneConfig.BuffTrackCd);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вечное слежение", "Endless tracking"), NocturneConfig.BuffTrackTime);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Точка на карте без задержки", "Live map dot"), NocturneConfig.BuffTrackLive);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Детектив", "Detective"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Любая дистанция", "Any range"), NocturneConfig.BuffDetReach);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Допрос без кулдауна", "Interrogate without cooldown"), NocturneConfig.BuffDetCd);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Судья", "Judge"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Переголосование без заданий", "Overrule without tasks"), NocturneConfig.BuffJudgeNoTasks);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Инфлюэнсер", "Spirit Guide"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Перекрут без кулдауна", "Reroll without cooldown"), NocturneConfig.BuffSgFresh);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Работать при саботаже связи", "Works through comms sabotage"), NocturneConfig.BuffSgComms);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Любая дистанция", "Any range"), NocturneConfig.BuffSgReach);

        Sub(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ангел", "Guardian Angel"));
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть щит", "See shield"), NocturneConfig.SeeProtections);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Щит без кулдауна", "Shield without cooldown"), NocturneConfig.BuffGaCd);

        SpiritPhotoCard(x, ref y, w);

        bool creach = NocturneConfig.ConsoleReach.Value;
        bool air = NocturneConfig.AirshipSpawn.Value;
        b = Card(x, ref y, w, NocturneText.T("Мирный: помощь", "Crew: assist"), 5f * RowH + (creach ? 50f : 0f) + (air ? 50f : 0f) + 8f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Чинить саботаж сразу", "Auto-fix sabotage"), NocturneConfig.SabAutoFix);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Открытые шлюзы (Полюс, Мира)", "Skip decontamination"), NocturneConfig.SkipDecon);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дальность консолей", "Console reach"), NocturneConfig.ConsoleReach);
        if (creach)
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дистанция", "Distance"), NocturneConfig.ConsoleDist, 1f, 15f, "0.0");
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Свой спавн на Airship", "Pick Airship spawn"), NocturneConfig.AirshipSpawn);
        if (air)
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Точка спавна", "Spawn point"), NocturneConfig.AirshipSpawnId, 0, 6);

        b = Card(x, ref y, w, NocturneText.T("Выживание", "Survival"), 3f * RowH + 132f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Бессмертие (God Mode)", "God Mode"), NocturneConfig.GodMode);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Не убить (фейк-вент). От голосования не спасает.", "Can't be killed (fake vent). Not vs vote-out."), _muted);
        by += 24f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Невидимость", "Invisibility"), NocturneConfig.Invisible);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Для других уезжаешь за карту. Взаимодействий/килла нет. ⚠ античит.", "You warp off-map for others. No interaction/kill. ⚠ anti-cheat."), _muted);
        by += 24f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дымок Фантома", "Phantom poof"), NocturneConfig.InvisiblePoof);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Хлопок и звук как у Фантома. Роль не нужна, видишь только ты.", "Phantom-style poof and sound. No role needed, only you see it."), _muted);
        by += 24f;
        float phw = (b.m_Width - 6f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, phw, 24f), NocturneText.T("ФАНТОМ В ЛОББИ (ХОСТ)", "PHANTOM IN LOBBY (HOST)"), NocturneStyle.Current.Accent))
            LobbyPhantom.Vanish();
        if (SmallButton(Ui.R(b.m_XMin + phw + 6f, by, phw, 24f), NocturneText.T("ВЕРНУТЬСЯ (ХОСТ)", "APPEAR (HOST)"), Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            LobbyPhantom.Appear();
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("ОСТАВИТЬ ТЕЛО (ХОСТ)", "LEAVE A BODY (HOST)"), NocturneStyle.Current.Accent))
            Corpses.Drop();

        bool lc = NocturneConfig.LagComp.Value;
        bool lcj = lc && NocturneConfig.LagCompJitter.Value;
        float lch = RowH + 40f + (lc ? 2f * RowH + (lcj ? 100f : 0f) : 0f);
        b = Card(x, ref y, w, NocturneText.T("Мираж", "Mirage"), lch);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Включить", "Enable"), NocturneConfig.LagComp);
        if (lc)
        {
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Стоп-кадр (замер для других)", "Freeze frame (frozen to others)"), NocturneConfig.LagCompFreeze);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мерцание (рваный сигнал)", "Flicker (broken signal)"), NocturneConfig.LagCompJitter);
            if (lcj)
            {
                SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мерцание мин (кадры)", "Flicker min (frames)"), NocturneConfig.LagCompJitterMin, 1, 30);
                SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мерцание макс (кадры)", "Flicker max (frames)"), NocturneConfig.LagCompJitterMax, 1, 30);
            }
        }
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 40f), NocturneText.T("Только для других — у себя двигаешься нормально. ⚠ палит античит.", "Others only, you move normally. ⚠ anti-cheat risk."), _muted);

        bool spd = NocturneConfig.SpeedMod.Value;
        b = Card(x, ref y, w, NocturneText.T("Движение", "Movement"), 2f * RowH + 22f + (spd ? 50f : 0f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Своя скорость", "Custom speed"), NocturneConfig.SpeedMod);
        if (spd)
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Множитель", "Multiplier"), NocturneConfig.SpeedMult, 0f, 3f, "0.0");
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Инверт управления", "Invert controls"), NocturneConfig.InvertControls);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Клиентское. Большие значения палит античит.", "Client-side. High values trip anti-cheat."), _muted);

        bool sd = NocturneConfig.SelfDrag.Value;
        bool sds = sd && NocturneConfig.SelfDragSmooth.Value;
        b = Card(x, ref y, w, NocturneText.T("Мышь и призрак", "Mouse & ghost"), 4f * RowH + 52f + (sd ? RowH : 0f) + (sds ? RowH : 0f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Телепорт по ПКМ", "Teleport on RMB"), NocturneConfig.MouseTeleport);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Выбор мышью + ресайз колёсиком", "Mouse select + wheel resize"), NocturneConfig.MouseSelect);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тащить себя (ЛКМ)", "Drag self (LMB)"), NocturneConfig.SelfDrag);
        if (sd)
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("— плавно (скольжение)", "- smooth glide"), NocturneConfig.SelfDragSmooth);
        if (sds)
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скорость", "Speed"), NocturneConfig.SelfDragSpeed, 2f, 14f, "0.0");
        bool gaBefore = NocturneConfig.GhostAfterStart.Value;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Призрак после старта", "Ghost after start"), NocturneConfig.GhostAfterStart);
        if (NocturneConfig.GhostAfterStart.Value && !gaBefore)
            NocturneConfig.GameMaster.Value = false;
        if (SmallButton(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 26f), NocturneText.T("СУИЦИД (ПРЕД)", "SUICIDE (IMPOSTOR)"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Суицид", "Suicide"), Patches.GhostStart.Now(), 2.5f, NocturneNotifyKind.Warning);
        by += 30f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Настоящая смерть, только за преда и при готовом кд.", "Real death, impostor only, needs kill cooldown ready."), _muted);

        bool achOn = NocturneConfig.UnlockAllAchievements.Value;
        b = Card(x, ref y, w, NocturneText.T("Достижения", "Achievements"), RowH + 24f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Открыть все достижения", "Unlock all achievements"), NocturneConfig.UnlockAllAchievements);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Только Steam, назад не откатить.", "Steam only, can't be undone."), _muted);
        if (!achOn && NocturneConfig.UnlockAllAchievements.Value && AchievementManager.InstanceExists)
            Patches.AchievementUnlock.All(AchievementManager.Instance);
    }
}
