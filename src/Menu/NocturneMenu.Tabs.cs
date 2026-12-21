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
    private void DrawLobbyTab(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, LobbySubsRu, LobbySubsEn);

        Grp(0);
        Rect b = Card(x, ref y, w, NocturneText.T("Старт", "Start"), 4f * RowH);
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Разблок. кнопку Старт", "Unlock Start button"), NocturneConfig.AlwaysUnlockStartButton);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Старт по Enter", "Start on Enter"), NocturneConfig.QuickStartOnEnter);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мгновенный старт (Enter)", "Instant start (Enter)"), NocturneConfig.InstantStartOnEnter);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авто-возврат в лобби", "Auto-return to lobby"), NocturneConfig.AutoReturnLobbyAfterMatch);

        Grp(0);
        bool hostFilter = NocturneConfig.LobbySearchHostEnabled.Value;
        b = Card(x, ref y, w, NocturneText.T("Прочее", "Misc"), 4f * RowH + (hostFilter ? 56f : 0f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сенсорная кнопка меню", "Touch menu button"), NocturneConfig.MenuButton);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Отключить музыку лобби", "Mute lobby music"), NocturneConfig.MuteLobbyMusic);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Расширенный браузер лобби", "Rich lobby browser"), NocturneConfig.RichLobbyRows);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Фильтр по нику хоста", "Filter by host name"), NocturneConfig.LobbySearchHostEnabled);
        if (hostFilter && NocturneConfig.LobbySearchHostEnabled.Value)
        {
            _lobbySearch = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 92f, 26f), _lobbySearch ?? NocturneConfig.LobbySearchHost.Value ?? "", "lobbySearch");
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 88f, by + 1f, 86f, 24f), NocturneText.T("ПОИСК", "SEARCH"), NocturneStyle.Current.Accent))
                NocturneConfig.LobbySearchHost.Value = (_lobbySearch ?? "").Trim();
            by += 30f;
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Фильтр браузера по нику хоста. Пусто — все лобби.", "Browser filter by host name. Empty = all lobbies."), _muted);
        }
        else if (_textFocus == "lobbySearch")
        {
            _textFocus = null;
        }

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Автохост", "Auto-host"), 7f * RowH + 100f, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Включить автохост", "Enable auto-host"), NocturneConfig.AutoHostEnabled);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мгновенный старт", "Instant start"), NocturneConfig.AutoHostInstantStart);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Возврат в лобби после матча", "Return to lobby after match"), NocturneConfig.AutoHostReturnAfterMatch);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ждать загрузку игроков", "Wait for players to load"), NocturneConfig.AutoHostWaitLoadedPlayers);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Форс в последнюю минуту", "Force in last minute"), NocturneConfig.AutoHostForceLastMinute);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Уведомления автохоста", "Auto-host notifications"), NocturneConfig.AutoHostNotifications);
        bool gmBefore = NocturneConfig.GameMaster.Value;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мастер игры", "Game master"), NocturneConfig.GameMaster);
        if (NocturneConfig.GameMaster.Value && !gmBefore)
            NocturneConfig.GhostAfterStart.Value = false;
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Минимум игроков", "Min players"), NocturneConfig.AutoHostMinPlayers, 1, 15);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Задержка старта, с", "Start delay, s"), NocturneConfig.AutoHostStartDelaySeconds, 0, 180);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Манекены (хост)", "Dummies (host)"), 4f * RowH + 40f, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Включить манекенов", "Enable dummies"), NocturneConfig.DummyEnabled);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Делают таски", "Do tasks"), NocturneConfig.DummyDoTasks);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Чинят саботаж", "Fix sabotage"), NocturneConfig.DummyFixSabotage);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Репорт тел + чат + голос", "Report bodies + chat + vote"), NocturneConfig.DummyReportBodies);
        if (_dummyKey.Stale(Pack((int)NocturneConfig.DummyKey.Value, NocturneKeys.Mod(NocturneConfig.DummyKey))))
            _dummyKey.Text = $"{NocturneText.T("Клавиша спавна", "Spawn key")}: <b>{KeyName(NocturneConfig.DummyKey)}</b>";
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 160f, 24f), _dummyKey.Text, _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 150f, by, 148f, 24f), NocturneText.T("СПАВН МАНЕКЕНА", "SPAWN DUMMY"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Манекен", "Dummy"), NocturneDummies.SpawnNow(), 2.5f, NocturneNotifyKind.Info);

        bool seekersOn = NocturneConfig.HideAndSeekTwoSeekers.Value;
        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Геймплей лобби", "Lobby gameplay"), 7f * RowH + 6f + (seekersOn ? RowH : 0f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без условий победы", "No win conditions"), NocturneConfig.NoWinConditions);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кастом сикеры (прятки)", "Custom seekers (hide & seek)"), NocturneConfig.HideAndSeekTwoSeekers);
        if (seekersOn)
        {
            int sc = NocturneConfig.SeekerCount.Value;
            int nsc = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сикеров", "Seekers"), sc, 1, 15, "");
            if (nsc != sc)
                NocturneConfig.SeekerCount.Value = nsc;
        }
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Пред без форы (прятки)", "Seeker: skip head start"), NocturneConfig.SeekerInstantStart);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("4 импостера (≥9 игроков)", "4 impostors (≥9 players)"), NocturneConfig.FourImpostors);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Снять лимиты настроек", "Unlock option limits"), NocturneConfig.LooseHostOptions);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Шаг настроек 0.1", "Option step 0.1"), NocturneConfig.ForceMinValues);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Копировать код при дисконнекте", "Copy code on disconnect"), NocturneConfig.CopyCodeOnDisconnect);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Фейк-карта (хост)", "Fake map (host)"), RowH + 30f);
        by = b.m_YMin;
        string[] fmNames = MapsFull;
        int fmi = Ui.Clamp(NocturneConfig.FakeMapId.Value, 0, fmNames.Length - 1);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Карта", "Map"), fmNames[fmi]))
            NocturneConfig.FakeMapId.Value = (fmi + 1) % fmNames.Length;
        bool fmOn = NocturneFakeMap.Active;
        if (SmallButton(Ui.R(b.m_XMin + 2f, by, 176f, 24f), fmOn ? NocturneText.T("ВЫКЛ ФЕЙК-КАРТУ", "FAKE MAP OFF") : NocturneText.T("ВКЛ ФЕЙК-КАРТУ", "FAKE MAP ON"), fmOn ? Ui.C(0.9f, 0.4f, 0.4f, 1f) : NocturneStyle.Current.Accent))
        {
            if (fmOn)
                NocturneFakeMap.DisableAndRestoreLobby();
            else
                NocturneFakeMap.Enable(NocturneConfig.FakeMapId.Value);
        }

        int wt = Ui.Clamp(NocturneConfig.LobbyWeather.Value, 0, WeatherRu.Length - 1);
        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Оформление лобби", "Lobby appearance"), 6f * RowH + 12f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тёмная тема лобби", "Dark lobby theme"), NocturneConfig.LobbyTheme);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Своя картинка в главном меню", "Own main menu picture"), NocturneConfig.MainMenuArt);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Убрать летающих персонажей в меню", "Hide flying crewmates in menu"), NocturneConfig.HideMenuFloaters);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Анимация панели", "Panel animation"), NocturneConfig.LobbyAnims);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Анимация кнопки старта", "Start button animation"), NocturneConfig.LobbyStartAnim);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кастом кнопка Старт", "Custom Start button"), NocturneConfig.StartBtnGlass);

        Grp(0);
        int wrows = (WeatherRu.Length + 2) / 3;
        b = Card(x, ref y, w, NocturneText.T("Погода лобби", "Lobby weather"), wrows * 28f + 6f + 24f + 34f + (wt > 0 ? 50f : 0f));
        by = b.m_YMin;
        string[] wNames = NocturneText.IsRussian ? WeatherRu : WeatherEn;

        float wcw = (b.m_Width - 8f) / 3f;
        for (int i = 0; i < wNames.Length; i++)
        {
            var wr = Ui.R(b.m_XMin + i % 3 * (wcw + 4f), by + i / 3 * 28f, wcw, 24f);
            if (SmallButton(wr, wNames[i], i == wt ? NocturneStyle.Current.Accent : Ui.C(0.36f, 0.39f, 0.47f, 1f)))
                NocturneConfig.LobbyWeather.Value = i;
        }
        by += wrows * 28f + 6f;
        if (wt > 0)
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Плотность", "Density"), NocturneConfig.LobbySnowAmount, 10, 400);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Погода в матче", "Weather during match"), NocturneConfig.LobbyWeatherGame);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Погоду видишь только ты.", "Only you see the weather."), _muted);

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Тетрис из клонов", "Clone Tetris"), 62f);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("J/L — движение, I — поворот, K — вниз, пробел — сброс", "J/L move, I rotate, K soft drop, Space hard drop"), _muted);
        by += 28f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), CloneTetris.Active ? NocturneText.T("ОСТАНОВИТЬ ТЕТРИС", "STOP TETRIS") : NocturneText.T("НАЧАТЬ ТЕТРИС", "START TETRIS"), NocturneStyle.Current.Accent))
            NocturneToast.Push("Clone Tetris", CloneTetris.Toggle(), 3f, NocturneNotifyKind.Info);
        LobbyHistoryCard(x, ref y, w);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Клоны лобби", "Lobby clones"), 6f * RowH + 482f + (NocturneConfig.CloneFormationAnim.Value ? 50f : 0f), true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Режим клонов (ЛКМ=спавн, ПКМ=удал.)", "Clone mode (LMB=spawn, RMB=remove)"), NocturneConfig.LobbyCloneMode);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Клон-тень", "Shadow clone"), NocturneConfig.LobbyCloneShadow);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Клоны-охрана (кружат)", "Guard clones (orbit)"), NocturneConfig.LobbyCloneGuard);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Клоны бродят", "Clones wander"), NocturneConfig.LobbyCloneDrift);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Макс. клонов", "Max clones"), NocturneConfig.LobbyCloneMax, 1, 2000);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Клонов за клик", "Clones per click"), NocturneConfig.LobbyCloneSpawnCount, 1, 20);
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Радиус охраны", "Guard radius"), NocturneConfig.LobbyCloneGuardRadius, 1f, 8f, "0.0");
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Масштаб клонов", "Clone scale"), NocturneConfig.LobbyCloneScale, 0.4f, 2f, "0.00");
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цвет (-1 = свой)", "Color (-1 = own)"), NocturneConfig.LobbyCloneColorId, -1, 17);

        string[] formNames = NocturneText.IsRussian ? FormNamesRu : FormNamesEn;
        int cfi = Ui.Clamp(NocturneConfig.CloneFormation.Value, 0, formNames.Length - 1);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Формация", "Formation"), formNames[cfi]))
            NocturneConfig.CloneFormation.Value = (cfi + 1) % formNames.Length;
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер формации", "Formation size"), NocturneConfig.CloneFormationScale, 0.3f, 3f, "0.00");
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Копии формации", "Formation copies"), NocturneConfig.LobbyCloneFormationCopies, 1, 5);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Живые формации", "Living formations"), NocturneConfig.CloneFormationAnim);
        if (NocturneConfig.CloneFormationAnim.Value)
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скорость движения", "Motion speed"), NocturneConfig.CloneFormationAnimSpeed, 0.2f, 3f, "0.0");
        if (SmallButton(Ui.R(b.m_XMin + 2f, by, 132f, 24f), NocturneText.T("ПОСТРОИТЬ", "BUILD"), NocturneStyle.Current.Accent))
            NocturneLobbyClones.Instance?.BuildFormation(cfi);
        if (SmallButton(Ui.R(b.m_XMin + 142f, by, 120f, 24f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneLobbyClones.Instance?.ClearAll();
        by += 32f;

        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Голые клоны (портрет красит по зонам)", "Bare clones (portrait tints by zone)"), NocturneConfig.CloneNaked);
        if (SmallButton(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 24f), NocturneText.T("Я ИЗ КЛОНОВ", "ME FROM CLONES"), Ui.C(0.78f, 0.42f, 0.95f, 1f)))
            NocturneLobbyClones.Instance?.BuildSelf();
        by += 32f;

        _cloneText = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 168f, 26f), _cloneText ?? "", "cloneText");
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 160f, by + 1f, 158f, 24f), NocturneText.T("ТЕКСТ ИЗ КЛОНОВ", "TEXT FROM CLONES"), NocturneStyle.Current.Accent))
            NocturneLobbyClones.Instance?.BuildText(_cloneText);

        bool ncReady = NocturneTwins.Ready();
        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Сетевые клоны", "Networked clones"), (ncReady ? 4f * RowH + 240f : 26f) + 32f, true);
        by = b.m_YMin;
        if (!ncReady)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только хост в лобби или матче.", "Host in lobby or match only."), _muted);
            by += 26f;
        }
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Копии тебя, видят все. Убираются на старте.", "Copies of you, everyone sees. Cleared on start."), _muted);
            by += 26f;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Режим клика (ЛКМ=спавн, ПКМ=удал.)", "Click mode (LMB=spawn, RMB=remove)"), NocturneConfig.NetCloneMode);

            PlayerControl nsrc = NetSrc();
            bool mine = nsrc == null || nsrc == PlayerControl.LocalPlayer;
            string sname = mine ? NocturneText.T("Я", "Me") : (nsrc.Data != null ? nsrc.Data.PlayerName : "?");
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Внешность", "Look like"), sname))
                NextNetSrc();
            if (!mine && !NocturneStyle.Lite)
            {
                float chipWidth = Ui.Max(34f, LabWidth(sname, _valueClip, 2) + 18f);
                chipWidth = Ui.Min(chipWidth, 150f);
                DrawColorDot(Ui.R(b.m_XMin + b.m_Width - 24f - chipWidth - 18f, by - RowH + (RowH - 4f - 12f) / 2f, 12f, 12f), nsrc.Data != null && nsrc.Data.DefaultOutfit != null ? nsrc.Data.DefaultOutfit.ColorId : 0);
            }

            int ncf = Ui.Clamp(NocturneConfig.CloneFormation.Value, 0, formNames.Length - 1);
            if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Формация", "Formation"), formNames[ncf]))
                NocturneConfig.CloneFormation.Value = (ncf + 1) % formNames.Length;
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер формации", "Formation size"), NocturneConfig.CloneFormationScale, 0.3f, 3f, "0.00");
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Клонов", "Clones"), NocturneConfig.NetCloneCount, 1, 2000);
            by += 4f;
            float ncw = (b.m_Width - 10f) / 2f;
            if (SmallButton(Ui.R(b.m_XMin, by, ncw, 26f), mine ? NocturneText.T("КЛОН СЕБЯ", "CLONE SELF") : NocturneText.T("КЛОН ЕГО", "CLONE THEM"), NocturneStyle.Current.Accent))
                NocturneToast.Push(NocturneText.T("Клоны", "Clones"), NocturneTwins.CloneOf(nsrc), 2.5f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(b.m_XMin + ncw + 10f, by, ncw, 26f), NocturneText.T("ФОРМАЦИЯ", "FORMATION"), Ui.C(0.4f, 0.75f, 1f, 1f)))
                NocturneToast.Push(NocturneText.T("Клоны", "Clones"), NocturneTwins.Formation(ncf, NocturneConfig.NetCloneCount.Value, nsrc), 2.5f, NocturneNotifyKind.Info);
            by += 32f;
            _netText = CustomText(Ui.R(b.m_XMin, by, b.m_Width - 132f, 26f), _netText ?? "", "netCloneText");
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 128f, by + 1f, 128f, 24f), NocturneText.T("ТЕКСТ ИЗ КЛОНОВ", "TEXT FROM CLONES"), Ui.C(0.4f, 0.75f, 1f, 1f)))
                NocturneToast.Push(NocturneText.T("Клоны", "Clones"), NocturneTwins.Text(_netText, nsrc), 2.5f, NocturneNotifyKind.Info);
            by += 32f;
            if (_twinStat.Stale(((long)NocturneTwins.Count << 42) | ((long)NocturneTwins.Queued << 21) | (long)NocturneTwins.Figures))
            {
                string ncInfo = $"{NocturneText.T("Клонов", "Clones")}: <b>{NocturneTwins.Count}</b>";
                if (NocturneTwins.Queued > 0)
                    ncInfo += $"   {NocturneText.T("в очереди", "queued")}: <b>{NocturneTwins.Queued}</b>";
                if (NocturneTwins.Figures > 0)
                    ncInfo += $"   {NocturneText.T("фигур", "figures")}: <b>{NocturneTwins.Figures}</b>";
                _twinStat.Text = ncInfo;
            }
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), _twinStat.Text, _muted);
            by += 26f;
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), CloneDrive.Active ? NocturneText.T("ОТПУСТИТЬ КЛОНА", "RELEASE CLONE") : NocturneText.T("УПРАВЛЯТЬ ПОСЛЕДНИМ КЛОНОМ", "DRIVE LAST CLONE"), NocturneStyle.Current.Accent))
                NocturneToast.Push(NocturneText.T("Клоны", "Clones"), CloneDrive.Toggle(NocturneTwins.LastClone()), 2.5f, NocturneNotifyKind.Info);
            by += 32f;
            float ncw2 = (b.m_Width - 10f) / 2f;
            if (SmallButton(Ui.R(b.m_XMin, by, ncw2, 26f), NocturneText.T("УБРАТЬ ПОСЛЕДНЮЮ", "REMOVE LAST"), Ui.C(0.92f, 0.62f, 0.30f, 1f)))
                NocturneToast.Push(NocturneText.T("Клоны", "Clones"), NocturneTwins.DropLast(), 2f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(b.m_XMin + ncw2 + 10f, by, ncw2, 26f), NocturneText.T("УБРАТЬ ВСЕХ", "CLEAR ALL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                NocturneTwins.ClearAll();
            by += 32f;
        }

        float lbw = (b.m_Width - 10f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, lbw, 26f), NocturneText.T("РАЗРУШИТЬ ЛОББИ", "DESTROY LOBBY"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Лобби", "Lobby"), NocturneLobbyTools.DestroyLobby(), 2.5f, NocturneNotifyKind.Warning);
        if (SmallButton(Ui.R(b.m_XMin + lbw + 10f, by, lbw, 26f), NocturneText.T("СОЗДАТЬ ЛОББИ", "CREATE LOBBY"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Лобби", "Lobby"), NocturneLobbyTools.CreateLobby(), 2.5f, NocturneNotifyKind.Success);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Спавнер карты (хост)", "Map spawner (host)"), 2f * RowH + 6f);
        by = b.m_YMin;
        string[] mapNames = MapsAlt;
        int ms = Ui.Clamp(_mapSel, 0, 5);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Карта", "Map"), mapNames[ms]))
            _mapSel = (ms + 1) % 6;
        float mcw = (b.m_Width - 10f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, mcw, 26f), NocturneText.T("УБРАТЬ КАРТУ", "DESPAWN MAP"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Карта", "Map"), NocturneLobbyTools.DespawnMap(), 2.5f, NocturneNotifyKind.Warning);
        if (SmallButton(Ui.R(b.m_XMin + mcw + 10f, by, mcw, 26f), NocturneText.T("СПАВН КАРТЫ", "SPAWN MAP"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Карта", "Map"), NocturneLobbyTools.SpawnMap(ms), 2.5f, NocturneNotifyKind.Success);

        IReadOnlyList<NocturneColorReservations.Entry> res = NocturneColorReservations.All();
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Резерв цветов", "Color reservations"), 2f * RowH + (res.Count > 0 ? res.Count * 30f : 26f), true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Закреплять цвет (хост)", "Reserve color (host)"), NocturneConfig.ColorReservationsEnabled);
        if (SmallButton(Ui.R(b.m_XMin + 2f, by, 260f, 24f), NocturneText.T("ЗАРЕЗЕРВИРОВАТЬ ВЫБРАННОГО", "RESERVE SELECTED"), NocturneStyle.Current.Accent))
            ReserveSelectedColor();
        by += 30f;
        if (res.Count == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто. Выбор игрока — ЛКМ (нужен «Выбор мышью»).", "Empty. Select a player with LMB (needs Mouse select)."), _muted);
        else
            for (int i = 0; i < res.Count; i++)
            {
                NocturneColorReservations.Entry en = res[i];
                var rr = Ui.R(b.m_XMin, by, b.m_Width, 28f);
                HoverFill(rr);
                DrawColorDot(Ui.R(rr.m_XMin + 6f, rr.m_YMin + 8f, 12f, 12f), en.ColorId);
                if (NocturneStyle.Painting)
                {
                    if (!RowLine(en, 0, out string line))
                        _rowLines[(en, 0)] = line = $"<b>{en.Name}</b>   <color=#8A94AC><size=11>{en.Fc}</size></color>";
                    Lab(Ui.R(rr.m_XMin + 26f, rr.m_YMin, rr.m_Width - 66f, rr.m_Height), line, _rowName);
                }
                if (SmallButton(Ui.R(Ui.Right(rr) - 38f, rr.m_YMin + 3f, 34f, 22f), "✕", Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                {
                    if (!NocturneColorReservations.Remove(en.Fc))
                        NocturneToast.Push(NocturneText.T("Резерв цвета", "Color reserve"), NocturneText.T("Не удалось сохранить удаление.", "Could not save the removal."), 3f, NocturneNotifyKind.Warning);
                    break;
                }
                by += 30f;
            }
    }

    private void DrawHostTab(float x, ref float y, float w)
    {
        bool hostReady = NocturneLobbySettings.Ready();
        if (hostReady)
            SubBar(x, ref y, w, NocturneLobbySettings.IsHideAndSeek ? HostHideAndSeekSubsRu : HostSubsRu,
                NocturneLobbySettings.IsHideAndSeek ? HostHideAndSeekSubsEn : HostSubsEn);
        else
            _subTab[_tab] = 0;

        Grp(0);
        Rect rb = Card(x, ref y, w, NocturneText.T("Власть хоста", "Host powers"), 38f + RowH * 6f + 40f);
        float rby = rb.m_YMin;
        Lab(Ui.R(rb.m_XMin + 2f, rby, rb.m_Width - 2f, 34f),
            NocturneText.T("Только хост, для своей катки.", "Host only, for your own game."), _muted);
        rby += 38f;
        Toggle(rb.m_XMin, ref rby, rb.m_Width, NocturneText.T("Автопродление лобби", "Auto-extend lobby"), NocturneConfig.ExtendLobbyTimer);
        Toggle(rb.m_XMin, ref rby, rb.m_Width, NocturneText.T("Меня нельзя выгнать", "Immune to voting"), NocturneConfig.VoteImmune);
        Toggle(rb.m_XMin, ref rby, rb.m_Width, NocturneText.T("Без репортов и собраний", "No reports & meetings"), NocturneConfig.NoReports);
        Toggle(rb.m_XMin, ref rby, rb.m_Width, NocturneText.T("Мод протокол +25", "Mod Protocol +25"), NocturneConfig.ModProtocol);
        Lab(Ui.R(rb.m_XMin + 2f, rby, rb.m_Width - 2f, 36f),
            NocturneText.T("Версия игры +25 и логика мод-хоста. Включай до создания лобби.", "Game version +25 and modded-host logic. Enable before creating a lobby."), _muted);
        rby += 40f;
        Toggle(rb.m_XMin, ref rby, rb.m_Width, NocturneText.T("Разрешить гостям /nickcolor", "Allow guests to use /nickcolor"), NocturneConfig.GuestNameColorCmd);
        string[] ventModes = NocturneText.IsRussian ? VentModesRu : VentModesEn;

        int vm = Ui.Clamp(NocturneConfig.VentMode.Value, 0, 3);
        if (CycleRow(rb.m_XMin, ref rby, rb.m_Width, NocturneText.T("Кто может вентить", "Who may vent"), ventModes[vm]))
            NocturneConfig.VentMode.Value = (vm + 1) % 4;

        Rect sb = Card(x, ref y, w, NocturneText.T("Правила саботажей", "Sabotage rules"), 7f * RowH + 34f);
        float sby = sb.m_YMin;
        Lab(Ui.R(sb.m_XMin + 2f, sby, sb.m_Width - 2f, 28f),
            NocturneText.T("Запрет запуска действует, когда ты хост.", "Launch blocks apply when you host."), _muted);
        sby += 34f;
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить свет", "Block lights"), NocturneConfig.BlockLights);
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить реактор", "Block reactor"), NocturneConfig.BlockReactor);
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить сейсмику (Полюс)", "Block seismic (Polus)"), NocturneConfig.BlockLaboratory);
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить кислород", "Block oxygen"), NocturneConfig.BlockOxygen);
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить связь", "Block comms"), NocturneConfig.BlockComms);
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить крушение (Airship)", "Block crash (Airship)"), NocturneConfig.BlockHeli);
        Toggle(sb.m_XMin, ref sby, sb.m_Width, NocturneText.T("Запретить грибы (Fungle)", "Block mushrooms (Fungle)"), NocturneConfig.BlockMushroom);

        if (!hostReady)
        {
            Rect hb = Card(x, ref y, w, NocturneText.T("Правила лобби", "Lobby rules"), RowH + 24f);
            Lab(Ui.R(hb.m_XMin + 4f, hb.m_YMin, hb.m_Width - 8f, 44f),
                NocturneText.T("Доступно только хосту в лобби. Создай комнату и стань хостом.",
                           "Host in lobby or match only. Create a room and become host."), _muted);
            return;
        }

        Grp(0);
        DrawPresets(x, ref y, w);

        if (NocturneLobbySettings.IsHideAndSeek)
        {
            DrawHideAndSeekSettings(x, ref y, w);
            return;
        }
        Grp(1);
        Rect b = Card(x, ref y, w, NocturneText.T("Основное", "Basics"), 2f * RowH + 302f);
        float by = b.m_YMin;

        string[] maps = MapsShort;
        int mp = Ui.Clamp(NocturneLobbySettings.Map(), 0, 5);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Карта", "Map"), maps[mp]))
            NocturneLobbySettings.SetMap((mp + 1) % 6);

        int pl = NocturneLobbySettings.Players();
        int nPl = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Игроки", "Players"), pl, 4, 15, "");
        if (nPl != pl)
            NocturneLobbySettings.SetPlayers(nPl);

        int im = NocturneLobbySettings.Imps();
        int nIm = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Импостеры", "Impostors"), im, 1, 3, "");
        if (nIm != im)
            NocturneLobbySettings.SetImps(nIm);

        float kc = NocturneLobbySettings.KillCd();
        float nKc = SliderFloatVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кулдаун убийства", "Kill cooldown"), kc, 0f, 60f, 0.1f, "0.0", NocturneText.T("с", "s"));
        if (Ui.Abs(nKc - kc) > 0.001f)
            NocturneLobbySettings.SetKillCd(nKc);

        string[] dists = NocturneText.IsRussian ? DistsRu : DistsEn;
        int kd = Ui.Clamp(NocturneLobbySettings.KillDist(), 0, 2);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дистанция убийств", "Kill distance"), dists[kd]))
            NocturneLobbySettings.SetKillDist((kd + 1) % 3);

        int sp = Ui.RoundToInt(NocturneLobbySettings.Speed() * 100f);
        int nSp = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Скорость", "Speed"), sp, 25, 300, "%");
        if (nSp != sp)
            NocturneLobbySettings.SetSpeed(nSp / 100f);

        int cv = Ui.RoundToInt(NocturneLobbySettings.CrewVis() * 100f);
        int nCv = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Обзор мирных", "Crew vision"), cv, 25, 500, "%");
        if (nCv != cv)
            NocturneLobbySettings.SetCrewVis(nCv / 100f);

        int iv = Ui.RoundToInt(NocturneLobbySettings.ImpVis() * 100f);
        int nIv = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Обзор предов", "Impostor vision"), iv, 25, 500, "%");
        if (nIv != iv)
            NocturneLobbySettings.SetImpVis(nIv / 100f);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Собрания и голосование", "Meetings & voting"), 2f * RowH + 210f);
        by = b.m_YMin;

        int me = NocturneLobbySettings.Meetings();
        int nMe = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Экстренных собраний", "Emergency meetings"), me, 0, 15, "");
        if (nMe != me)
            NocturneLobbySettings.SetMeetings(nMe);

        int mc = NocturneLobbySettings.MeetingCd();
        int nMc = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("КД собрания", "Meeting cd"), mc, 0, 60, NocturneText.T("с", "s"));
        if (nMc != mc)
            NocturneLobbySettings.SetMeetingCd(nMc);

        int di = NocturneLobbySettings.Discuss();
        int nDi = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Обсуждение", "Discussion"), di, 0, 120, NocturneText.T("с", "s"));
        if (nDi != di)
            NocturneLobbySettings.SetDiscuss(nDi);

        int vo = NocturneLobbySettings.Voting();
        int nVo = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Голосование", "Voting"), vo, 0, 300, NocturneText.T("с", "s"));
        if (nVo != vo)
            NocturneLobbySettings.SetVoting(nVo);

        bool an = NocturneLobbySettings.Anon();
        bool nAn = ToggleVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Анонимные голоса", "Anonymous votes"), an);
        if (nAn != an)
            NocturneLobbySettings.SetAnon(nAn);

        bool cf = NocturneLobbySettings.Confirm();
        bool nCf = ToggleVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Подтверждать выброс", "Confirm ejects"), cf);
        if (nCf != cf)
            NocturneLobbySettings.SetConfirm(nCf);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Задания", "Tasks"), RowH + 194f);
        by = b.m_YMin;

        string[] taskBars = NocturneText.IsRussian ? TaskBarsRu : TaskBarsEn;
        int tb = Ui.Clamp(NocturneLobbySettings.TaskBar(), 0, 2);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Шкала заданий", "Task bar"), taskBars[tb]))
            NocturneLobbySettings.SetTaskBar((tb + 1) % 3);

        int co = NocturneLobbySettings.Common();
        int nCo = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Общие задания", "Common tasks"), co, 0, 8, "");
        if (nCo != co)
            NocturneLobbySettings.SetCommon(nCo);

        int lo = NocturneLobbySettings.Long();
        int nLo = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Длинные задания", "Long tasks"), lo, 0, 8, "");
        if (nLo != lo)
            NocturneLobbySettings.SetLong(nLo);

        int sh = NocturneLobbySettings.Short();
        int nSh = SliderIntVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Короткие задания", "Short tasks"), sh, 0, 12, "");
        if (nSh != sh)
            NocturneLobbySettings.SetShort(nSh);

        bool vi = NocturneLobbySettings.Visual();
        bool nVi = ToggleVal(b.m_XMin, ref by, b.m_Width, NocturneText.T("Визуальные задания", "Visual tasks"), vi);
        if (nVi != vi)
            NocturneLobbySettings.SetVisual(nVi);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Вечный КД ролей", "Eternal role cooldown"), RowH + 50f);
        if (!Hid(b))
        {
            by = b.m_YMin;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Держать КД полным", "Keep cooldowns topped up"), NocturneConfig.RoleCdLock);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Интервал, сек", "Interval, sec"), NocturneConfig.RoleCdLockStep, 0.5f, 10f, "0.0");
        }

        float rolesBody = 24f + HostRoles.Length * RowH;
        foreach (RoleDef d in HostRoles)
            if (_roleOpen.Contains((int)d.Role))
                rolesBody += d.DetailH;
        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Роли (кол-во/шанс)", "Roles (count/chance)"), rolesBody, true);
        if (Hid(b))
            return;
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + b.m_Width - 190f, by, 76f, 20f), NocturneText.T("Кол-во", "Count"), _centerMuted);
        Lab(Ui.R(b.m_XMin + b.m_Width - 100f, by, 96f, 20f), NocturneText.T("Шанс", "Chance"), _centerMuted);
        by += 24f;
        Color crew = Ui.C(0.42f, 0.80f, 0.72f, 1f);
        Color imp = Ui.C(0.92f, 0.38f, 0.38f, 1f);
        foreach (RoleDef d in HostRoles)
        {
            bool open = RoleRow(b.m_XMin, ref by, b.m_Width, d, d.Imp ? imp : crew);
            if (open)
                DrawRoleDetails(b.m_XMin, ref by, b.m_Width, d.Role);
        }
    }

    private void DrawGuard(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, GuardSubsRu, GuardSubsEn);

        Grp(0);
        float accessH = 3f * RowH + 62f;
        if (NocturneConfig.AccessFcGuardEnabled.Value)
            accessH += RowH;
        Rect b = Card(x, ref y, w, NocturneText.T("Списки доступа", "Access lists"), accessH, true);
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Бан-лист (кик по заходу)", "Ban list (kick on join)"), NocturneConfig.AccessBanEnabled);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Только вайтлист", "Whitelist only"), NocturneConfig.AccessWhitelistOnly);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Невалидный FriendCode", "Invalid FriendCode"), NocturneConfig.AccessFcGuardEnabled);
        if (NocturneConfig.AccessFcGuardEnabled.Value)
            ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Действие", "Action"), NocturneConfig.AccessFcGuardAction, KickBanVals, KickBanDisp);
        if (_banStat.Stale(Pack(NocturneAccess.BanCount, NocturneAccess.WhiteCount)))
            _banStat.Text = $"{NocturneText.T("Бан", "Ban")}: <b>{NocturneAccess.BanCount}</b>   {NocturneText.T("Вайт", "White")}: <b>{NocturneAccess.WhiteCount}</b>";
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width * 0.5f, 26f), _banStat.Text, _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 174f, by + 1f, 82f, 24f), NocturneText.T("ОЧ. БАН", "CLR BAN"), Ui.C(0.9f, 0.36f, 0.36f, 1f)))
            NocturneAccess.ClearBans();
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 86f, by + 1f, 82f, 24f), NocturneText.T("ОЧ. ВАЙТ", "CLR WHITE"), NocturneStyle.Current.Accent))
            NocturneAccess.ClearWhites();
        by += 32f;
        if (SmallButton(Ui.R(b.m_XMin + 2f, by, 112f, 24f), NocturneText.T("ИМПОРТ TXT", "IMPORT TXT"), NocturneStyle.Current.Accent))
            NocturneAccess.ImportTxt();
        Lab(Ui.R(b.m_XMin + 122f, by, b.m_Width - 122f, 24f), "Among Us/Nocturne/BanList.txt · WhiteList.txt", _muted);

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Ник-бан и история", "Nick ban & history"), 4f * RowH + 62f, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ник-бан (кик по нику)", "Nick ban (kick by name)"), NocturneConfig.AccessNickBanEnabled);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("История ников по FriendCode", "Nick history by FriendCode"), NocturneConfig.NameHistory);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Уведомлять о знакомых", "Notify about known players"), NocturneConfig.NotifyKnownPlayer);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать заход ботов", "Show bot joins"), NocturneConfig.ShowBotJoins);
        _nickText = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 168f, 26f), _nickText ?? "", "nickBan");
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 160f, by + 1f, 158f, 24f), NocturneText.T("＋ НИК В БАН", "＋ NICK TO BAN"), NocturneStyle.Current.Accent) && !string.IsNullOrWhiteSpace(_nickText))
        {
            NocturneAccess.AddNickBan(_nickText);
            _nickText = "";
        }
        by += 32f;
        if (_nickStat.Stale(NocturneAccess.NickBanCount))
            _nickStat.Text = $"{NocturneText.T("Ников", "Nicks")}: <b>{NocturneAccess.NickBanCount}</b>";
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width * 0.5f, 26f), _nickStat.Text, _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 96f, by + 1f, 92f, 24f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), Ui.C(0.9f, 0.36f, 0.36f, 1f)))
            NocturneAccess.ClearNickBans();

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Платформ-бан", "Platform ban"), 2f * RowH + 32f, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Бан по имени платформы", "Ban by platform name"), NocturneConfig.AccessPlatformBanEnabled);
        _platformText = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 168f, 26f), _platformText ?? "", "platformBan");
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 160f, by + 1f, 158f, 24f), NocturneText.T("＋ В БАН", "＋ TO BAN"), NocturneStyle.Current.Accent) && !string.IsNullOrWhiteSpace(_platformText))
        {
            NocturneAccess.AddPlatformBan(_platformText);
            _platformText = "";
        }
        by += 32f;
        if (_platStat.Stale(NocturneAccess.PlatformBanCount))
            _platStat.Text = $"{NocturneText.T("Платформ", "Platforms")}: <b>{NocturneAccess.PlatformBanCount}</b>";
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width * 0.5f, 26f), _platStat.Text, _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 96f, by + 1f, 92f, 24f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), Ui.C(0.9f, 0.36f, 0.36f, 1f)))
            NocturneAccess.ClearPlatformBans();

        Grp(0);
        ListCard(x, ref y, w, NocturneText.T("Бан-лист", "Ban list"), NocturneAccess.BanEntries, NocturneAccess.RemoveBan);
        Grp(0);
        ListCard(x, ref y, w, NocturneText.T("Вайтлист", "Whitelist"), NocturneAccess.WhiteEntries, NocturneAccess.RemoveWhite);
        Grp(0);
        RecentPlayersCard(x, ref y, w);
        Grp(0);
        NickListCard(x, ref y, w);
        Grp(0);
        PlatformListCard(x, ref y, w);
        Grp(0);
        RecentCard(x, ref y, w);

        float lvlBody = 2f * RowH
            + (NocturneConfig.MinLevelEnabled.Value ? 50f + RowH : 0f)
            + (NocturneConfig.MaxLevelEnabled.Value ? 50f + RowH : 0f);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Уровень", "Level"), lvlBody);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на низкий уровень", "React to low level"), NocturneConfig.MinLevelEnabled);
        if (NocturneConfig.MinLevelEnabled.Value)
        {
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мин. уровень", "Min level"), NocturneConfig.MinLevel, 1, 500);
            ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Действие", "Action"), NocturneConfig.MinLevelAction, KickBanVals, KickBanDisp);
        }
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на высокий уровень", "React to high level"), NocturneConfig.MaxLevelEnabled);
        if (NocturneConfig.MaxLevelEnabled.Value)
        {
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Макс. уровень", "Max level"), NocturneConfig.MaxLevel, 1, 999);
            ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Действие", "Action"), NocturneConfig.MaxLevelAction, KickBanVals, KickBanDisp);
        }

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Соединение", "Connection"), RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Форс DTLS (шифрование)", "Force DTLS (encryption)"), NocturneConfig.ForceDtls);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Спам-собраниями", "Meeting spam"), 3f * RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Блокировать спам собраниями", "Block meeting spam"), NocturneConfig.BlockMeetingSpam);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Секунд после старта", "Seconds after start"), NocturneConfig.MeetingSpamGrace, 0, 30);
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на отправителя", "React to sender"), NocturneConfig.MeetingSpamAction, VoteVals, VoteDisp);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Античит RPC (хост)", "RPC anticheat (host)"), 2f * RowH + 42f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ловить невозможные RPC", "Catch impossible RPCs"), NocturneConfig.RpcGuard);
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на читера", "React to cheater"), NocturneConfig.RpcGuardAction, VoteVals, VoteDisp);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Саботаж мирным, вент без права и через систему, скан/анимация импостером, репорт/двери в H&S.", "Crew sabotage, illegal vent (both paths), impostor scan/anim, report/doors in H&S."), _muted);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Защита KICK HOST", "KICK HOST guard"), RowH + 42f);
        by = b.m_YMin;
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на отправителя", "React to sender"), NocturneConfig.ShapeshiftBurstAction, WarnKickBanVals, WarnKickBanDisp);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Серия из 4 RPC превращения на себя за 0,8 с. Подтверждённая серия блокируется; кик и бан доступны хосту.", "Four self-shapeshift RPCs in 0.8 s. The burst is blocked; kick and ban are host-only."), _muted);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Анти-бан", "Anti-ban"), 2f * RowH + 42f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("На хосте: банить отправителя", "As host: punish sender"), NocturneConfig.AntiBanHost);
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция", "Action"), NocturneConfig.AntiBanHostAction, VoteVals, VoteDisp);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Гасит краш-бан (vent-kick) пакет. Вне хоста работает всегда.", "Kills the crash-ban (vent-kick) packet. Off-host it is always on."), _muted);

        Grp(2);
        bool afk = NocturneConfig.AfkGuardEnabled.Value;
        bool afkWarn = NocturneConfig.AfkNotifications.Value;
        b = Card(x, ref y, w, NocturneText.T("AFK-контроль (хост)", "AFK guard (host)"), RowH + (afk ? 50f + RowH + (afkWarn ? 50f : 0f) + RowH : 0f) + 42f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на AFK в матче", "React to AFK players"), NocturneConfig.AfkGuardEnabled);
        if (afk)
        {
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без движения, с", "Idle timeout, s"), NocturneConfig.AfkTimeoutSeconds, 60, 1800);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Предупреждать заранее", "Warn before action"), NocturneConfig.AfkNotifications);
            if (afkWarn)
                SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Предупреждение за, с", "Warning lead, s"), NocturneConfig.AfkWarningSeconds, 0, 120);
            ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Действие", "Action"), NocturneConfig.AfkAction, KickBanVals, KickBanDisp);
        }
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Только хост, в матче. Вайтлист, мёртвых и сидящих в венте не трогает.", "Host only, in a match. Skips the whitelist, the dead and vent campers."), _muted);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Перезаходы (хост)", "Rejoins (host)"), RowH + 42f);
        by = b.m_YMin;
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на перезаходы", "React to rejoins"), NocturneConfig.RejoinAction, VoteVals, VoteDisp);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Вышел и вернулся больше 5 раз за 1 мин. Вайтлист не трогает. Варн для пробы.", "Left and came back more than 5 times in 1 min. Skips the whitelist. Warn to test."), _muted);

        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Цвета", "Colors"), RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кик Fortegreen", "Kick Fortegreen"), NocturneConfig.KickFortegreen);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Анти-флуд", "Anti-flood"), RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Блок чат-флуда (Nullstorm)", "Block chat floods (Nullstorm)"), NocturneConfig.BlockChatFlood);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Анти-деспавн", "Anti-despawn"), 2f * RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Блок чужого деспавна (Blackout)", "Block foreign despawn (Blackout)"), NocturneConfig.BlockDespawn);
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Реакция на деспавн", "React to despawn"), NocturneConfig.BlockDespawnAction, VoteVals, VoteDisp);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Анти-форс", "Anti-force"), 2f * RowH + 38f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Блок форс-ТП (вент, SnapTo)", "Block forced TP (vent, SnapTo)"), NocturneConfig.VentTpProtect);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Глотать вент-пакеты (гость)", "Drop vent packets (guest)"), NocturneConfig.BlockVentPackets);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Режет чужие попытки выбивать и телепортировать тебя.", "Drops others' attempts to boot or teleport you."), _muted);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Модерация", "Moderation"), RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Кик/бан в матче (хост)", "Kick/ban in match (host)"), NocturneConfig.UnlockMatchKickBan);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Детект входящих", "Join detect"), 4f * RowH + 38f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать платформу/ур./raw", "Show platform/lvl/raw"), NocturneConfig.JoinDetect);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть своих (Nocturne)", "See other Nocturne users"), NocturneConfig.ModHandshake);
        ActionCycle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Юзеры ChocooMenu", "ChocooMenu users"), NocturneConfig.GuardChocooAction, VoteVals, VoteDisp);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Автобан SlopMenuCrew", "Auto-ban SlopMenuCrew"), NocturneConfig.GuardCrewBan);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), NocturneText.T("Тост при заходе; ⚠ на подозрит. raw-имя. Кик и бан юзеров этих меню только у хоста.", "Toast on join; ⚠ on suspicious raw name. Kick and ban of these menus' users work as host only."), _muted);
    }

    private void DrawQoL(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, QolSubsRu, QolSubsEn);

        Grp(0);
        Rect b = Card(x, ref y, w, NocturneText.T("Отображение", "Display"), 8f * RowH + 108f);
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Счётчик FPS", "FPS counter"), NocturneConfig.ShowFps);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Хост под FPS", "Host under FPS"), NocturneConfig.ShowHostLine);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Таймер лобби", "Lobby timer"), NocturneConfig.ShowLobbyTimer);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тень под нижней строкой", "Shadow under the info line"), NocturneConfig.TrackerShade);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Уведомления", "Notifications"), NocturneConfig.Toasts);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ванильные уведы карточками", "Game notices as cards"), NocturneConfig.VanillaToasts);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Колокольчик истории (лобби)", "History bell (lobby)"), NocturneConfig.BellButton);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лок FPS на 30", "Lock FPS to 30"), NocturneConfig.FpsLock30);
        FpsSlider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лимит FPS (при анлоке)", "FPS limit (unlocked)"), NocturneConfig.FpsCap);
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Масштаб HUD", "HUD scale"), NocturneConfig.HudScale, 0.6f, 2f, "0.00");

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Активные функции", "Active functions"), RowH + 130f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Список на экране", "On-screen list"), NocturneConfig.HudActive);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер, %", "Size, %"), NocturneConfig.HudActiveSize, 60, 180);
        SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность фона, %", "Background opacity, %"), NocturneConfig.HudActiveOpacity, 30, 100);
        by += 4f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Двигать — ЛКМ по списку, пока меню открыто.", "Drag the list with LMB while the menu is open."), _muted);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Чат", "Chat"), 12f * RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Анимации чата", "Chat animations"), NocturneConfig.ChatAnimations);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цветной чат (теги)", "Colored chat (tags)"), NocturneConfig.ChatColorTags);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Инфо над пузырями (ур./платформа)", "Info above bubbles (lvl/platform)"), NocturneConfig.ChatBubbleSenderInfo);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Время под сообщением", "Timestamp under message"), NocturneConfig.ChatTimestamps);
        int chatFont = NocturneConfig.ChatFont.Value;
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Шрифт сообщений", "Message font"), TextFonts.Title(chatFont)))
            NocturneConfig.ChatFont.Value = TextFonts.Next(chatFont);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тёмный чат под тему", "Dark chat theme"), NocturneConfig.DarkChatTheme);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Чат всегда виден", "Chat always visible"), NocturneConfig.VisualAlwaysShowChat);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть чат мёртвых", "See dead chat"), NocturneConfig.GhostChat);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без лимита длины", "No length limit"), NocturneConfig.UnlimitedChatLength);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Без задержки чата", "No chat cooldown"), NocturneConfig.SkipChatCooldown);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Окно чата (перетаскиваемое)", "Chat window (draggable)"), NocturneConfig.ChatWindow);
        Grp(1);
        bool chatOwn = NocturneConfig.ChatColors.Value;
        b = Card(x, ref y, w, NocturneText.T("Цвета чата", "Chat colors"), chatOwn ? 2f * RowH + 338f : RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Свои цвета сообщений", "Custom message colors"), NocturneConfig.ChatColors);
        if (chatOwn)
        {
            Color bubble = Patches.ChatThemeStyler.OwnBg();
            bubble.a = NocturneConfig.ChatBgOpacity.Value / 100f;
            ColorChips(b.m_XMin, ref by, b.m_Width, NocturneText.T("Фон и текст", "Background and text"), bubble, Patches.ChatThemeStyler.OwnText());
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · фон", "Hue · background"), NocturneConfig.ChatBgH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · фон", "Saturation · background"), NocturneConfig.ChatBgS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · фон", "Brightness · background"), NocturneConfig.ChatBgV, 0f, 1f, "0.00");
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность фона, %", "Background opacity, %"), NocturneConfig.ChatBgOpacity, 20, 100);
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · текст", "Hue · text"), NocturneConfig.ChatTextH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · текст", "Saturation · text"), NocturneConfig.ChatTextS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · текст", "Brightness · text"), NocturneConfig.ChatTextV, 0f, 1f, "0.00");
        }
        Grp(1);
        bool chatChrome = NocturneConfig.ChatChrome.Value;
        b = Card(x, ref y, w, NocturneText.T("Окно и кнопки чата", "Chat window and buttons"), chatChrome ? 3f * RowH + 504f : 2f * RowH + 22f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Тёмные кнопки: HUD, чат, лобби, друзья, аккаунт, новости", "Dark buttons: HUD, chat, lobby, friends, account, news"), NocturneConfig.ChatBtnArt);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("При наведении кнопки берут цвет темы меню.", "Buttons take the menu theme color on hover."), _muted);
        by += 22f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Свои цвета окна и кнопок", "Custom window and button colors"), NocturneConfig.ChatChrome);
        if (chatChrome)
        {
            Color window = Patches.ChatThemeStyler.WindowColor();
            window.a = NocturneConfig.ChatWinOpacity.Value / 100f;
            ColorChips(b.m_XMin, ref by, b.m_Width, NocturneText.T("Окно, отправить, значки", "Window, send, buttons"), window, Patches.ChatThemeStyler.SendColor(), Patches.ChatThemeStyler.ButtonColor());
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · окно", "Hue · window"), NocturneConfig.ChatWinH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · окно", "Saturation · window"), NocturneConfig.ChatWinS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · окно", "Brightness · window"), NocturneConfig.ChatWinV, 0f, 1f, "0.00");
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность окна, %", "Window opacity, %"), NocturneConfig.ChatWinOpacity, 20, 100);
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · отправить", "Hue · send"), NocturneConfig.ChatSendH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · отправить", "Saturation · send"), NocturneConfig.ChatSendS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · отправить", "Brightness · send"), NocturneConfig.ChatSendV, 0f, 1f, "0.00");
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок · значки", "Hue · buttons"), NocturneConfig.ChatBtnH);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность · значки", "Saturation · buttons"), NocturneConfig.ChatBtnS, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость · значки", "Brightness · buttons"), NocturneConfig.ChatBtnV, 0f, 1f, "0.00");
        }
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Лог и фильтр чата", "Chat log & filter"), 6f * RowH + 46f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лог чата в файл", "Log chat to file"), NocturneConfig.ChatLog);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цензура бан-слов", "Censor banned words"), NocturneConfig.BanWords);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Команда /xmas (хост)", "/xmas command (host)"), NocturneConfig.ChatCmdXmas);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Колор-команды /c /color", "Color commands /c /color"), NocturneConfig.ColorCmd);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать кто вписал", "Notify who used it"), NocturneConfig.ColorCmdNotify);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Хост красит любого, не-хост — себя. Пример: /c red", "Host colors anyone, non-host colors self. e.g. /c red"), _muted);
        by += 22f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Команды хоста (/kick /role /start…)", "Host commands (/kick /role /start…)"), NocturneConfig.ChatCmds);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Пиши /help в чат — список команд.", "Type /help in chat for the list."), _muted);

        bool ev = NocturneConfig.EventNotify.Value;
        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Уведомления о событиях", "Event notifications"), (ev ? 8f : 2f) * RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать уведомления", "Show notifications"), NocturneConfig.EventNotify);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Консоль событий (окно)", "Event console (window)"), NocturneConfig.EventConsole);
        if (ev)
        {
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Дублировать в чат", "Also in chat"), NocturneConfig.EventNotifyChat);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Саботаж", "Sabotage"), NocturneConfig.NotifySabotage);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Убийства", "Kills"), NocturneConfig.NotifyKill);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Собрания", "Meetings"), NocturneConfig.NotifyMeeting);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Изгнания", "Ejections"), NocturneConfig.NotifyEject);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Защита (блоки)", "Guard (blocks)"), NocturneConfig.SecurityNotify);
        }

        _roleClients.Clear();
        CollectOthers(_roleClients);
        int wsCount = _roleClients.Count;
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Шепот", "Whisper"), 26f + (wsCount > 0 ? wsCount * 32f : 26f), true);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Или в чате: /w [ник или ID] сообщение", "Or in chat: /w [name or ID] message"), _muted);
        by += 26f;
        if (wsCount == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет других игроков.", "No other players."), _muted);
        else
            for (int i = 0; i < _roleClients.Count; i++)
                WhisperRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
    }

    private void DrawSettings(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, SettingsSubsRu, SettingsSubsEn);

        float gw = CardW(w) - 56f;
        float gridH = ThemeGridHeight(gw);
        float scaleH = 100f + RowH;
        float accentExtra = RowH + (NocturneConfig.AccentCustom.Value ? 44f + 2f * 50f + 6f : 0f);
        Grp(0);
        Rect b = Card(x, ref y, w, NocturneText.T("Интерфейс", "Interface"), 5f * RowH + scaleH + 30f + gridH + accentExtra);
        float by = b.m_YMin;
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Язык", "Language"), NocturneText.LangName))
            NocturneText.Toggle();
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лёгкий режим (для слабых ПК)", "Lite mode (weak PCs)"), NocturneConfig.LiteMenu);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ванильный стиль (без кастом-эффектов)", "Vanilla look (no custom effects)"), NocturneConfig.VanillaStyle);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Свои текстуры интерфейса", "Own UI textures"), NocturneConfig.OwnTextures);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Затемнение фона при открытом меню", "Darken background behind menu"), NocturneConfig.MenuVeil);
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Прозрачность окна", "Window opacity"), NocturneConfig.MenuOpacity, 0.45f, 1f, "0.00");
        int mc = Ui.Clamp(NocturneConfig.MenuColumns.Value, 0, 3);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Колонки карточек", "Card columns"), mc == 0 ? NocturneText.T("авто", "auto") : NumInt(NocturneConfig.MenuColumns, mc)))
            NocturneConfig.MenuColumns.Value = (mc + 1) % 4;
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Масштаб меню (1.00 — авто)", "Menu scale (1.00 = auto)"), NocturneConfig.MenuScale, 0.7f, 1.8f, "0.00");
        Lab(Ui.R(b.m_XMin + 12f, by, b.m_Width - 24f, 20f), NocturneText.T("Тема (акцент)", "Theme (accent)"), _muted);
        by += 24f;
        ThemeSwatches(b.m_XMin + 10f, by, b.m_Width - 20f);
        by += gridH + 8f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Свой акцент (по оттенку)", "Custom accent (hue)"), NocturneConfig.AccentCustom);
        if (NocturneConfig.AccentCustom.Value)
        {
            HueRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оттенок акцента", "Accent hue"), NocturneConfig.AccentHue);
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Насыщенность", "Saturation"), NocturneConfig.AccentSat, 0f, 1f, "0.00");
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Яркость", "Brightness"), NocturneConfig.AccentVal, 0.35f, 1f, "0.00");
        }

        Grp(0);
        Rect wp = Card(x, ref y, w, NocturneText.T("Свои обои главного меню", "Own main menu wallpaper"), 2f * 48f + 26f);
        if (ActionRow(wp, NocturneIcon.Folder, NocturneText.T("Папка с картинкой", "Picture folder"), NocturneText.T("Открыть", "Open")))
            OpenWallpaperDir();
        if (ActionRow(Ui.R(wp.m_XMin, wp.m_YMin + 48f, wp.m_Width, 44f), NocturneIcon.Tune, NocturneText.T("Применить картинку", "Apply picture"), NocturneText.T("Обновить", "Reload")))
            ReloadWallpaper();
        Lab(Ui.R(wp.m_XMin + 2f, wp.m_YMin + 96f, wp.m_Width - 4f, 22f),
            NocturneText.T("Картинка: png, jpg. Живые обои: mp4, webm, m4v.", "Picture: png, jpg. Live: mp4, webm, m4v."), _muted);

        Grp(0);
        float mbExtra = NocturneConfig.MenuBg.Value ? 2f * 50f + 2f * RowH + 2f * 48f : 0f;
        Rect mb = Card(x, ref y, w, NocturneText.T("Фон окна мода", "Mod window background"), RowH + mbExtra + 26f);
        float mby = mb.m_YMin;
        Toggle(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Своя картинка за меню", "Own picture behind menu"), NocturneConfig.MenuBg);
        if (NocturneConfig.MenuBg.Value)
        {
            Slider(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Прозрачность", "Opacity"), NocturneConfig.MenuBgAlpha, 0.05f, 1f, "0.00");
            Slider(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Затемнение по краям", "Edge darkening"), NocturneConfig.MenuScrim, 0f, 1f, "0.00");
            Toggle(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Параллакс от курсора", "Cursor parallax"), NocturneConfig.MenuParallax);
            Toggle(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Акцент из картинки", "Accent from picture"), NocturneConfig.AccentFromBg);
            if (ActionRow(Ui.R(mb.m_XMin, mby, mb.m_Width, 44f), NocturneIcon.Folder, NocturneText.T("Папка фона меню", "Menu background folder"), NocturneText.T("Открыть", "Open")))
                OpenMenuBgDir();
            mby += 48f;
            if (ActionRow(Ui.R(mb.m_XMin, mby, mb.m_Width, 44f), NocturneIcon.Tune, NocturneText.T("Применить картинку", "Apply picture"), NocturneText.T("Обновить", "Reload")))
                ReloadMenuBg();
            mby += 48f;
        }
        Lab(Ui.R(mb.m_XMin + 2f, mby, mb.m_Width - 4f, 22f),
            NocturneText.T("png или jpg — рисуется за содержимым меню.", "png or jpg, drawn behind the menu content."), _muted);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Горячие клавиши", "Hotkeys"), 10f * RowH + 24f);
        by = b.m_YMin;
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Меню", "Menu"), NocturneConfig.MenuKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Код лобби", "Lobby code"), NocturneConfig.CopyCodeKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Завершить матч", "End match"), NocturneConfig.EndMatchKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Досчитать голоса", "Tally votes"), NocturneConfig.CloseVotingKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Закрыть собрание", "Close meeting"), NocturneConfig.CloseMeetingKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Радиал (удержание)", "Radial (hold)"), NocturneConfig.RadialKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Консоль событий", "Event console"), NocturneConfig.EventConsoleKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Окно чата", "Chat window"), NocturneConfig.ChatWindowKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Обычный чат", "Game chat"), NocturneConfig.OpenChatKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спам чата", "Chat spam"), NocturneConfig.ChatSpamKey);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Клик — назначить: клавиша, мышь, Ctrl/Alt/Shift. ПКМ — сброс, Esc — отмена.", "Click to set: key, mouse button, Ctrl/Alt/Shift. RMB clears, Esc cancels."), _muted);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Клавиши читов", "Cheat keys"), 9f * RowH);
        by = b.m_YMin;
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("God Mode", "God Mode"), NocturneConfig.GodModeKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мираж", "Mirage"), NocturneConfig.MirageKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Невидимость", "Invisibility"), NocturneConfig.InvisibleKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ноклип", "No-clip"), NocturneConfig.NoClipKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Зум", "Zoom"), NocturneConfig.ZoomKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Выбрать всех (вент кик)", "Select all (vent kick)"), NocturneConfig.VentKickSelectKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вент кик", "Vent kick"), NocturneConfig.VentKickKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Саботаж всего", "Sabotage all"), NocturneConfig.SabotageKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Закрыть двери", "Close doors"), NocturneConfig.DoorsKey);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Призраки и лобби", "Ghosts & lobby"), 13f * RowH + 22f, true);
        by = b.m_YMin;
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Фантом в лобби (хост)", "Phantom in lobby (host)"), NocturneConfig.PhantomKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Оставить тело (хост)", "Leave a body (host)"), NocturneConfig.CorpseKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Призрак после старта", "Ghost after start"), NocturneConfig.GhostKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Суицид (пред)", "Suicide (impostor)"), NocturneConfig.GhostNowKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("ТП отмеченных в люк", "TP marked to vent"), NocturneConfig.VentTpKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сменить люк", "Cycle vent"), NocturneConfig.VentCycleKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Видеть призраков", "See ghosts"), NocturneConfig.SeeGhostsKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спавн лобби (хост)", "Spawn lobby (host)"), NocturneConfig.SpawnLobbyKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Деспавн лобби (хост)", "Despawn lobby (host)"), NocturneConfig.DespawnLobbyKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Выйти из лобби", "Leave lobby"), NocturneConfig.LeaveLobbyKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Выйти сразу", "Quit instantly"), NocturneConfig.QuickExitKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Вернуться в комнату", "Return to room"), NocturneConfig.RejoinLastKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Перезайти сразу", "Rejoin at once"), NocturneConfig.ReconnectKey);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Выйти из лобби: двойное нажатие за 3 с.", "Leave lobby: press twice within 3s."), _muted);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Яйца (хост)", "Eggs (host)"), 9f * RowH, true);
        by = b.m_YMin;
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Все в яйца", "All to eggs"), NocturneConfig.FunEggKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Морф в выбранного", "Morph to target"), NocturneConfig.FunMorphKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Радуга", "Rainbow"), NocturneConfig.FunRainbowKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Цикл косметики", "Cosmetic cycle"), NocturneConfig.FunSkinCycleKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Такт", "Beat"), NocturneConfig.FunBeatKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Размер", "Size"), NocturneConfig.FunSizeKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Движение", "Motion"), NocturneConfig.FunMotionKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Анимация", "Animation"), NocturneConfig.FunAnimKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сброс облика", "Reset look"), NocturneConfig.FunResetKey);
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Плеер", "Player"), 9f * RowH + 6f);
        by = b.m_YMin;
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Открыть плеер", "Open player"), NocturneConfig.MusicToggleKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Предыдущий трек", "Previous track"), NocturneConfig.MusicPrevKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Следующий трек", "Next track"), NocturneConfig.MusicNextKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Играть / Пауза", "Play / Pause"), NocturneConfig.MusicPlayPauseKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Стоп", "Stop"), NocturneConfig.MusicStopKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Громкость +", "Volume up"), NocturneConfig.MusicVolumeUpKey);
        KeyRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Громкость -", "Volume down"), NocturneConfig.MusicVolumeDownKey);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Обложки из интернета", "Online covers"), NocturneConfig.MusicOnlineCovers);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Windows media (Spotify, браузер)", "Windows media (Spotify, browser)"), NocturneConfig.MusicWindows);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Аккаунт / штрафы", "Account / penalties"), 3f * RowH + 6f, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сбросить штраф за выход", "Clear disconnect penalty"), NocturneConfig.ClearDisconnectPenalty);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Гостю доп. функции", "Guest extra features"), NocturneConfig.RemoveGuestLimits);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Игнор. ограничения", "Ignore restrictions"), NocturneConfig.RemoveMinorLimits);

        Grp(0);
        b = Card(x, ref y, w, NocturneText.T("Приватность", "Privacy"), RowH + 26f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Блок телеметрии / данных", "Block telemetry / data"), NocturneConfig.BlockTelemetry);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Применяется при запуске игры.", "Applied on game start."), _muted);

        Grp(2);
        b = Card(x, ref y, w, "Discord", RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Статус Nocturne в Discord", "Nocturne activity in Discord"), NocturneConfig.DiscordPresence);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Диагностика", "Diagnostics"), 2f * RowH + 26f);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Профайлер (время мода в лог)", "Profiler (mod CPU time to log)"), NocturneConfig.Profiler);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ошибки мода в лог", "Mod errors to log"), NocturneConfig.ErrorLog);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("[Prof] раз в 10 с, [Err] на каждую новую ошибку.", "[Prof] every 10 s, [Err] on each new error."), _muted);
    }
}
