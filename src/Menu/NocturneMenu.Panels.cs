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
    private void CheatsMeetings(float x, ref float y, float w)
    {
        bool inMatch = ShipStatus.Instance != null;

        Rect mb = Card(x, ref y, w, NocturneText.T("Собрания", "Meetings"), 2f * RowH + 2f * 30f + 6f);
        float mby = mb.m_YMin;
        Toggle(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Спам-собрания", "Spam meetings"), NocturneConfig.NukeGame);
        Toggle(mb.m_XMin, ref mby, mb.m_Width, NocturneText.T("Голосовать во время обсуждения", "Vote during discussion"), NocturneConfig.EarlyVote);
        mby += 4f;
        if (SmallButton(Ui.R(mb.m_XMin, mby, mb.m_Width, 26f), NocturneText.T("НАБРАТЬ СОБРАНИЕ", "CALL MEETING"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Собрание", "Meeting"), NocturneMeetingTools.CallMeeting(), 2f, NocturneNotifyKind.Info);
        mby += 30f;
        float mbHalf = (mb.m_Width - 8f) / 2f;
        if (SmallButton(Ui.R(mb.m_XMin, mby, mbHalf, 26f), NocturneText.T("ЗАКРЫТЬ ГОЛОСОВАНИЕ", "CLOSE VOTING"), Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneToast.Push(NocturneText.T("Голосование", "Voting"), NocturneMeetingTools.CloseVoting(), 2f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(mb.m_XMin + mbHalf + 8f, mby, mbHalf, 26f), NocturneText.T("ЗАКРЫТЬ СОБРАНИЕ", "CLOSE MEETING"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Собрание", "Meeting"), NocturneMeetingTools.CloseMeeting(), 2f, NocturneNotifyKind.Info);


        Rect b;
        float by;
        List<string> pend = NocturneJudgeOverrule.Lines;
        int jTotal = NocturneJudgeOverrule.Total;
        float jBody = RowH + 24f + (pend.Count > 0 ? pend.Count * 20f + 4f : 22f) + 30f + (jTotal > 0 ? 22f : 0f);
        b = Card(x, ref y, w, NocturneText.T("Судья: оверрул", "Judge: overrule"), jBody);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Следить за оверрулами", "Watch overrules"), NocturneConfig.JudgeWatch);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f),
            NocturneText.T("Очередь видит хост — цель судьи до удара молотка.", "The host sees the queue: the judge's target before the gavel."), _muted);
        by += 24f;
        if (pend.Count == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Оверрулов нет.", "No overrules."), _muted);
            by += 22f;
        }
        else
        {
            for (int i = 0; i < pend.Count; i++)
            {
                Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), pend[i], _rowName);
                by += 20f;
            }
            by += 4f;
        }
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("СБРОСИТЬ ОЧЕРЕДЬ (ХОСТ)", "CLEAR QUEUE (HOST)"), Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneToast.Push(NocturneText.T("Судья", "Judge"), NocturneJudgeOverrule.ClearAll(), 2f, NocturneNotifyKind.Info);
        by += 30f;
        if (jTotal > 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 20f), NocturneText.T("Оверрулов за матч: ", "Overrules this match: ") + jTotal, _muted);

        b = Card(x, ref y, w, NocturneText.T("Собрание: свободный ход", "Meeting: free roam"), inMatch ? 28f + 26f + 30f : 26f);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
                NocturneText.T("Закрыть собрание у себя — ходишь, пока у других идёт.", "Close the meeting locally, roam while others are stuck."), _muted);
            by += 26f;
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("ВЫЙТИ И ХОДИТЬ", "EXIT & ROAM"), NocturneStyle.Current.Accent))
                NocturneToast.Push(NocturneText.T("Собрание", "Meeting"), NocturneMeetingRoam.Roam(), 2.5f, NocturneNotifyKind.Info);
        }
    }

    private void CheatsMap(float x, ref float y, float w)
    {
        bool inMatch = ShipStatus.Instance != null;
        int mapId = NocturneNav.CurrentMapId();
        bool fungle = mapId == 5;
        bool hasO2 = mapId == 0 || mapId == 1 || mapId == 3;
        Color acc = NocturneStyle.Current.Accent;
        Color red = Ui.C(0.9f, 0.4f, 0.4f, 1f);
        float cw;

        bool ptOn = inMatch && Platform.OnMap;
        Rect b = Card(x, ref y, w, NocturneText.T("Платформа (Airship)", "Platform (Airship)"), ptOn ? 58f + RowH : 26f);
        float by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else if (!Platform.OnMap)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Платформы на этой карте нет.", "No platform on this map."), _muted);
        else
        {
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Разблокировать (прятки)", "Unlock (hide & seek)"), NocturneConfig.PlatformUnlock);
            string state = Platform.IsLeft ? NocturneText.T("слева", "left") : NocturneText.T("справа", "right");
            if (Platform.Locked)
                state += NocturneText.T(" · заблокирована", " · locked");
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Сейчас: ", "Now: ") + state, _muted);
            by += 28f;
            float ptw = (b.m_Width - 16f) / 3f;
            if (SmallButton(Ui.R(b.m_XMin, by, ptw, 24f), NocturneText.T("◀ ВЛЕВО", "◀ LEFT"), NocturneStyle.Current.Accent))
                NocturneToast.Push(NocturneText.T("Платформа", "Platform"), Platform.Move(true), 2f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(b.m_XMin + ptw + 8f, by, ptw, 24f), NocturneText.T("ПЕРЕКЛЮЧИТЬ", "TOGGLE"), NocturneStyle.Current.Accent))
                NocturneToast.Push(NocturneText.T("Платформа", "Platform"), Platform.Toggle(), 2f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(b.m_XMin + 2f * ptw + 16f, by, ptw, 24f), NocturneText.T("ВПРАВО ▶", "RIGHT ▶"), NocturneStyle.Current.Accent))
                NocturneToast.Push(NocturneText.T("Платформа", "Platform"), Platform.Move(false), 2f, NocturneNotifyKind.Info);
        }

        b = Card(x, ref y, w, NocturneText.T("Двери", "Doors"), inMatch ? 30f * 2f + RowH + 6f : 26f);
        by = b.m_YMin;
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            cw = (b.m_Width - 10f) / 2f;
            if (SmallButton(Ui.R(b.m_XMin, by, cw, 26f), NocturneText.T("ЗАКРЫТЬ ВСЕ", "CLOSE ALL"), acc))
                NocturneDoors.CloseAll();
            if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("ОТКРЫТЬ ВСЕ", "OPEN ALL"), acc))
                NocturneDoors.OpenAll();
            by += 30f;
            if (SmallButton(Ui.R(b.m_XMin, by, cw, 26f), NocturneText.T("ЗАПИНИТЬ ВСЕ", "PIN ALL"), acc))
                NocturneDoors.PinAll();
            if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("СНЯТЬ ПИНЫ", "UNPIN"), red))
                NocturneDoors.UnpinAll();
            by += 30f;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авто-открытие (без миниигры)", "Auto-open (no minigame)"), NocturneConfig.DoorKeepOpen);
        }

        DrawElectricalMaze(x, ref y, w);

        float sabBody = 30f * 4f + RowH * 3f + 4f + (fungle ? 2f * RowH : 0f);
        b = Card(x, ref y, w, NocturneText.T("Саботаж", "Sabotage"), (inMatch ? sabBody : 26f) + RowH);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Обход саботажа связи", "Bypass comms sabotage"), NocturneConfig.CommsBypass);
        if (!inMatch)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In match only."), _muted);
        else
        {
            cw = (b.m_Width - 10f) / 2f;
            string mainLbl = mapId == 2 ? NocturneText.T("СЕЙСМИКА", "SEISMIC") : mapId == 4 ? NocturneText.T("КРУШЕНИЕ", "CRASH") : NocturneText.T("РЕАКТОР", "REACTOR");
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("ПОЧИНИТЬ ВСЁ", "FIX ALL"), Ui.C(0.30f, 0.72f, 0.40f, 1f)))
                NocturneSabotage.Fix();
            by += 30f;
            if (SmallButton(Ui.R(b.m_XMin, by, cw, 26f), NocturneText.T("САБОТАЖ ВСЕГО", "SABOTAGE ALL"), red))
                NocturneSabotage.All();
            if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("СЛУЧАЙНЫЙ", "RANDOM"), acc))
                NocturneSabotage.Random();
            by += 30f;
            if (SmallButton(Ui.R(b.m_XMin, by, cw, 26f), mainLbl, acc))
                NocturneSabotage.Main();
            if (SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("СВЯЗЬ", "COMMS"), acc))
                NocturneSabotage.Comms();
            by += 30f;
            if (!fungle && SmallButton(Ui.R(b.m_XMin, by, hasO2 ? cw : b.m_Width, 26f), NocturneText.T("СВЕТ", "LIGHTS"), acc))
                NocturneSabotage.Lights();
            if (hasO2 && SmallButton(Ui.R(b.m_XMin + cw + 10f, by, cw, 26f), NocturneText.T("КИСЛОРОД", "OXYGEN"), acc))
                NocturneSabotage.Oxygen();
            if (!fungle || hasO2)
                by += 30f;
            if (fungle && SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("ГРИБЫ (MIXUP)", "MUSHROOM MIXUP"), acc))
            {
                NocturneSabotage.Mush();
            }
            if (fungle)
                by += 30f;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спам главного саботажа", "Spam main sabotage"), NocturneConfig.SabSpamReactor);
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Мульти-саботаж (пред, не хост)", "Multi sabotage (impostor, non-host)"), NocturneConfig.MultiSabotage);
            if (!fungle)
                Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Держать свет выключенным", "Keep lights off"), NocturneConfig.SabAutoLights);
            if (fungle)
            {
                Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Бесконечные грибы", "Infinite mushroom"), NocturneConfig.SabInfMushroom);
                Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Иммунитет к перемешиванию", "Mixup immunity"), NocturneConfig.MushroomImmune);
                Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Настоящие ники при перемешивании", "Real names during mixup"), NocturneConfig.MixupNames);
            }
        }
    }

    private void CheatsChat(float x, ref float y, float w)
    {
        Rect b = Card(x, ref y, w, NocturneText.T("Отправить в чат", "Chat sender"), 4f * RowH + 50f);
        float by = b.m_YMin;
        _chatSend = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 26f), _chatSend ?? "", "chatSend");
        NocturneChatSender.Message = _chatSend ?? "";
        by += 32f;
        float chHalf = (b.m_Width - 10f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, chHalf, 26f), NocturneText.T("ОТПРАВИТЬ", "SEND"), NocturneStyle.Current.Accent))
            NocturneChatSender.SendNow();
        if (SmallButton(Ui.R(b.m_XMin + chHalf + 10f, by, chHalf, 26f), NocturneChatSender.Spamming ? NocturneText.T("СПАМ: ВКЛ", "SPAM: ON") : NocturneText.T("СПАМ: ВЫКЛ", "SPAM: OFF"), NocturneChatSender.Spamming ? Ui.C(0.9f, 0.4f, 0.4f, 1f) : NocturneStyle.Current.Accent))
            NocturneChatSender.Spamming = !NocturneChatSender.Spamming;
        by += 30f;
        bool floodReady = NocturneChatSender.FloodReady;
        int floodLeft = Ui.CeilToInt(NocturneChatSender.FloodCooldownLeft);
        if (!floodReady && _floodWait.Stale(floodLeft))
            _floodWait.Text = NocturneText.T("ОСТЫВАЕТ ", "COOLDOWN ") + floodLeft + "с";
        string floodLabel = floodReady ? NocturneText.T("ЗАТОПИТЬ ЧАТ", "FLOOD CHAT") : _floodWait.Text;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width - 4f, 26f), floodLabel, floodReady ? Ui.C(0.9f, 0.4f, 0.4f, 1f) : NocturneStyle.Current.Button) && floodReady)
            NocturneToast.Push(NocturneText.T("Чат", "Chat"), NocturneChatSender.Flood(), 2f, NocturneNotifyKind.Warning);
        by += 30f;
        Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Задержка (с)", "Delay (s)"), NocturneConfig.ChatSpamDelay, 1.5f, 10f, "0.0");
        by += 22f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), NocturneText.T("Чат в лобби/митинге. Малая задержка — кик за флуд.", "Chat in lobby/meeting. Low delay: flood kick."), _muted);

        if (!NocturneConfig.ModProtocol.Value)
        {
            if (_textFocus is "qcChain" or "qcTemplate" or "qcTemplateB")
                _textFocus = null;

            string locked = NocturneText.T("Требуется «Мод протокол +25».", "Requires Mod Protocol +25.");
            b = Card(x, ref y, w, NocturneText.T("Цепочка Quick Chat", "Quick Chat chain"), RowH);
            Lab(Ui.R(b.m_XMin + 2f, b.m_YMin, b.m_Width - 2f, RowH), locked, _muted);
            b = Card(x, ref y, w, NocturneText.T("Шаблон Quick Chat (с игроком)", "Quick Chat template (with player)"), RowH);
            Lab(Ui.R(b.m_XMin + 2f, b.m_YMin, b.m_Width - 2f, RowH), locked, _muted);
            return;
        }

        const int qcCols = 5;
        int qcRows = Ui.CeilToInt(NocturneQuickChatChain.KnownSubs.Length / (float)qcCols);
        float qcListHeight = _qcWordListOpen ? qcRows * 30f + 4f : 0f;
        b = Card(x, ref y, w, NocturneText.T("Цепочка Quick Chat", "Quick Chat chain"), 5f * RowH + 34f + qcListHeight);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f),
            NocturneText.T("Через запятую.", "Comma-separated."), _muted);
        by += 24f;
        _qcChain = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 26f), _qcChain ?? "", "qcChain");
        by += 32f;
        float qcHalf = (b.m_Width - 8f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, qcHalf, 26f), _qcWordListOpen ? NocturneText.T("СПИСОК СЛОВ ▴", "WORD LIST ▴") : NocturneText.T("СПИСОК СЛОВ ▾", "WORD LIST ▾"), NocturneStyle.Current.Accent))
            _qcWordListOpen = !_qcWordListOpen;
        if (SmallButton(Ui.R(b.m_XMin + qcHalf + 8f, by, qcHalf, 26f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            _qcChain = "";
        by += 30f;
        if (_qcWordListOpen)
        {
            float qcCellW = (b.m_Width - (qcCols - 1) * 4f) / qcCols;
            if (_qcWords == null || _qcWords.Length != NocturneQuickChatChain.KnownSubs.Length)
            {
                _qcWords = new string[NocturneQuickChatChain.KnownSubs.Length];
                for (int i = 0; i < _qcWords.Length; i++)
                    _qcWords[i] = NocturneQuickChatChain.KnownSubs[i].ToString();
            }
            for (int i = 0; i < NocturneQuickChatChain.KnownSubs.Length; i++)
            {
                int col = i % qcCols;
                int row = i / qcCols;
                int wordId = NocturneQuickChatChain.KnownSubs[i];
                if (SmallButton(Ui.R(b.m_XMin + col * (qcCellW + 4f), by + row * 30f, qcCellW, 26f), _qcWords[i], Ui.C(0.36f, 0.39f, 0.47f, 1f)))
                {
                    _qcChain = string.IsNullOrWhiteSpace(_qcChain) ? $"{NocturneQuickChatChain.KnownRoot},{wordId}" : $"{_qcChain},{wordId}";
                    _qcWordListOpen = false;
                }
            }
            by += qcRows * 30f + 4f;
        }
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), _qcDupSelf ? NocturneText.T("СЕБЕ КОПИЮ: ВКЛ", "COPY TO SELF: ON") : NocturneText.T("СЕБЕ КОПИЮ: ВЫКЛ", "COPY TO SELF: OFF"), _qcDupSelf ? NocturneStyle.Current.Accent : Ui.C(0.36f, 0.39f, 0.47f, 1f)))
            _qcDupSelf = !_qcDupSelf;
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("ОТПРАВИТЬ ЦЕПОЧКОЙ", "SEND CHAIN"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Quick Chat", "Quick Chat"), NocturneQuickChatChain.SendFromText(_qcChain, _qcDupSelf), 2.2f, NocturneNotifyKind.Info);

        b = Card(x, ref y, w, NocturneText.T("Шаблон Quick Chat (с игроком)", "Quick Chat template (with player)"), 6f * RowH + 66f);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 38f),
            NocturneText.T("ID корневой фразы-шаблона (например, обвинение). Игрок A берётся по ЛКМ-выбору.",
                "Template root phrase id (e.g. an accusation). Player A is whoever is LMB-selected."), _muted);
        by += 40f;
        _qcTemplate = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 26f), _qcTemplate ?? "", "qcTemplate");
        by += 32f;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 38f),
            NocturneText.T("ID игрока B (необязательно, для шаблонов на двоих — например, «A видел B в венте»).",
                "Player B id (optional, for two-player templates, e.g. \"A saw B vent\")."), _muted);
        by += 40f;
        _qcTemplateB = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 26f), _qcTemplateB ?? "", "qcTemplateB");
        by += 32f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), _qcDupSelf ? NocturneText.T("СЕБЕ КОПИЮ: ВКЛ", "COPY TO SELF: ON") : NocturneText.T("СЕБЕ КОПИЮ: ВЫКЛ", "COPY TO SELF: OFF"), _qcDupSelf ? NocturneStyle.Current.Accent : Ui.C(0.36f, 0.39f, 0.47f, 1f)))
            _qcDupSelf = !_qcDupSelf;
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), NocturneText.T("ОТПРАВИТЬ НА ВЫБРАННОГО", "SEND ON SELECTED"), NocturneStyle.Current.Accent))
        {
            PlayerControl playerB = PlayerByIdText(_qcTemplateB);
            string result = playerB != null
                ? NocturneQuickChatChain.SendTemplateFromText(_qcTemplate, _qcDupSelf, NocturneMouseTools.Selected, playerB)
                : NocturneQuickChatChain.SendTemplateFromText(_qcTemplate, _qcDupSelf, NocturneMouseTools.Selected);
            NocturneToast.Push(NocturneText.T("Quick Chat", "Quick Chat"), result, 2.2f, NocturneNotifyKind.Info);
        }
    }

    private void DrawPlayers(float x, ref float y, float w)
    {
        SubBar(x, ref y, w, PlayersSubsRu, PlayersSubsEn);

        Grp(1);
        Rect b = Card(x, ref y, w, NocturneText.T("Роли и инфо", "Roles & info"), (NocturneConfig.RevealVotes.Value ? 9f : 8f) * RowH, true);
        float by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Показывать роли всех", "Reveal all roles"), NocturneConfig.RevealRoles);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Движущийся градиент ролей", "Moving role gradient"), NocturneConfig.RoleGradient);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Инфо над игроками (лобби)", "Info above players (lobby)"), NocturneConfig.VisualPlayerInfoNames);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("ID над игроками", "Player id above names"), NocturneConfig.ShowPlayerIds);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Френдкод над игроками", "Friend code above names"), NocturneConfig.ShowPlayerFc);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Ники в прятках", "Names in Hide and Seek"), NocturneConfig.ForceNamesInHns);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Раскрыть Оборотня", "Unmask shapeshifter"), NocturneConfig.UnmaskShapeshifter);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Голоса на собрании", "Votes in meeting"), NocturneConfig.RevealVotes);
        if (NocturneConfig.RevealVotes.Value)
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Раскрывать анонимные", "De-anonymize voters"), NocturneConfig.RevealAnonVotes);

        _roleClients.Clear();
        CollectPlayers(_roleClients);
        float rbBody = 30f + (_roleClients.Count > 0 ? _roleClients.Count * 32f : 26f);
        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Форс ролей (хост)", "Force roles (host)"), rbBody, true);
        by = b.m_YMin;
        if (!Utils.Host)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только хост. Роли выдаются на старте матча.", "Host only. Roles apply on match start."), _muted);
        else if (_roleClients.Count == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет игроков в лобби.", "No players in lobby."), _muted);
        else
        {
            if (_forceStat.Stale(NocturneForceRoles.Count))
                _forceStat.Text = $"{NocturneText.T("Назначено", "Assigned")}: <b>{NocturneForceRoles.Count}</b>   {NocturneText.T("выдача на старте", "applied on start")}";
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 110f, 24f), _forceStat.Text, _muted);
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 96f, by, 92f, 24f), NocturneText.T("СБРОС", "CLEAR"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                NocturneForceRoles.Clear();
            by += 30f;
            for (int i = 0; i < _roleClients.Count; i++)
                RoleRow(b.m_XMin, ref by, b.m_Width, _roleClients[i]);
        }

        _immPlayers.Clear();
        CollectPlayers(_immPlayers);
        bool immReady = ShipStatus.Instance != null && LobbyBehaviour.Instance == null;
        int ventCount = NocturneVentTp.VentCount();
        float autoH = immReady ? 2f * RowH + (NocturneConfig.VentTpAuto.Value ? 50f : 0f) : 0f;
        float immBody = 30f + (immReady ? 30f : 0f) + (immReady && _immPlayers.Count > 0 ? 60f : 0f) + autoH + (immReady && _immPlayers.Count > 0 ? _immPlayers.Count * 32f : 26f);
        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Действия на игроках", "Player actions"), immBody, true);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Работает вне хоста. Нужен ванильный хост.", "Works off-host. Needs a vanilla host."), _muted);
        by += 28f;
        if (!immReady)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Только в матче.", "In-match only."), _muted);
        else if (_immPlayers.Count == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет игроков.", "No players."), _muted);
        else
        {
            int vt = ventCount > 0 ? ((NocturneVentTp.Vent % ventCount) + ventCount) % ventCount : 0;
            NocturneVentTp.Vent = vt;
            if (_ventStat.Stale(Pack(ventCount > 0 ? vt : -1, NocturneVentTp.MarkedCount)))
                _ventStat.Text = NocturneText.T("Вент для ТП: ", "TP vent: ") + (ventCount > 0 ? vt.ToString() : "-") + $"   {NocturneText.T("отмечено", "marked")}: {NocturneVentTp.MarkedCount}";
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 200f, 24f), _ventStat.Text, _muted);
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 116f, by, 34f, 24f), "◂", NocturneStyle.Current.Accent) && ventCount > 0)
                NocturneVentTp.Vent = (vt - 1 + ventCount) % ventCount;
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 40f, by, 34f, 24f), "▸", NocturneStyle.Current.Accent) && ventCount > 0)
                NocturneVentTp.Vent = (vt + 1) % ventCount;
            by += 30f;
            float selw = (b.m_Width - 8f) / 2f;
            if (SmallButton(Ui.R(b.m_XMin, by, selw, 24f), NocturneText.T("ВЫБРАТЬ ВСЕХ", "SELECT ALL"), NocturneStyle.Current.Accent))
                NocturneVentTp.MarkAll();
            if (SmallButton(Ui.R(b.m_XMin + selw + 8f, by, selw, 24f), NocturneText.T("СНЯТЬ ВСЕ", "CLEAR ALL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                NocturneVentTp.ClearMarks();
            by += 30f;
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("ВЫКИНУТЬ ВСЕХ ИЗ ВЕНТОВ", "KICK EVERYONE FROM VENTS"), Ui.C(0.78f, 0.42f, 0.95f, 1f)))
                NocturneToast.Push(NocturneText.T("Венты", "Vents"), NocturneVentTp.KickAllFromVents(), 2.2f, NocturneNotifyKind.Info);
            by += 30f;
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авто-раскидывание отмеченных", "Auto-scatter marked"), NocturneConfig.VentTpAuto);
            if (NocturneConfig.VentTpAuto.Value)
                Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Интервал", "Interval"), NocturneConfig.VentTpAutoDelay, 0.3f, 10f, "0.0");
            Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сбор на предателя (килл/морф/невидимость)", "Rally to impostor (kill/morph/vanish)"), NocturneConfig.ImpTrap);
            for (int i = 0; i < _immPlayers.Count; i++)
                ImmortalRow(b.m_XMin, ref by, b.m_Width, _immPlayers[i], vt);
        }

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Оживление и ноклип (хост)", "Revive and noclip (host)"), 30f + (_immPlayers.Count > 0 ? _immPlayers.Count * 32f : 26f), true);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Экспериментально: возможны эффекты призрака.", "Experimental: ghost effects may remain."), _muted);
        by += 30f;
        if (_immPlayers.Count == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет игроков.", "No players."), _muted);
        else
            for (int i = 0; i < _immPlayers.Count; i++)
                RemoteLifeRow(b.m_XMin, ref by, b.m_Width, _immPlayers[i]);

        Grp(2);
        ShieldCard(x, ref y, w);

        Grp(2);
        b = Card(x, ref y, w, NocturneText.T("Морф (хост)", "Morph (host)"), 2f * RowH + 22f, true);
        by = b.m_YMin;
        float mw2 = (b.m_Width - 8f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, mw2, 24f), NocturneText.T("ВЫБР. → В МЕНЯ", "SELECTED → ME"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Морф", "Morph"), NocturneMorph.Into(NocturneMouseTools.Selected, PlayerControl.LocalPlayer), 2f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(b.m_XMin + mw2 + 8f, by, mw2, 24f), NocturneText.T("ВСЕХ → В ВЫБР.", "ALL → SELECTED"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Морф", "Morph"), NocturneMorph.IntoAll(NocturneMouseTools.Selected), 2f, NocturneNotifyKind.Info);
        by += 30f;
        if (SmallButton(Ui.R(b.m_XMin, by, mw2, 24f), NocturneText.T("ВСЕХ → В МЕНЯ", "ALL → ME"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Морф", "Morph"), NocturneMorph.IntoAll(PlayerControl.LocalPlayer), 2f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(b.m_XMin + mw2 + 8f, by, mw2, 24f), NocturneText.T("СБРОС МОРФА", "REVERT ALL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Морф", "Morph"), NocturneMorph.RevertAll(), 2f, NocturneNotifyKind.Info);

        InnerNetClient net = GuardNet();
        _guardClients.Clear();
        CollectClients(_guardClients);
        float listBody = _guardClients.Count > 0 ? _guardClients.Count * (RowH + 6f) : 28f;
        Grp(1);
        b = Card(x, ref y, w, NocturneText.T("Игроки в лобби", "Players in lobby"), listBody, true);
        by = b.m_YMin;
        if (_guardClients.Count == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 26f), NocturneText.T("Зайди в лобби как хост.", "Join a lobby as host."), _muted);
        else
            for (int i = 0; i < _guardClients.Count; i++)
                PlayerRow(b.m_XMin, ref by, b.m_Width, net, _guardClients[i]);

        Grp(0);
        int savedCols = LaySuspend(ref y);
        PlayerCard(x, ref y, w);
        LayResume(savedCols, y);
    }

    private void DrawNet(float x, ref float y, float w)
    {
        NetStats();

        Rect b = Card(x, ref y, w, NocturneText.T("Соединение", "Connection"), 4f * 30f);
        float by = b.m_YMin;
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Пинг", "Ping"), _netPing);
        InfoRow(b.m_XMin, ref by, b.m_Width, "FPS", NumInt(FpsKey, NocturneHud.CurrentFps));
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Сервер", "Server"), _netServer);
        InfoRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Лобби", "Lobby"), _netLobby ? NocturneText.T("в лобби", "in lobby") : NocturneText.T("нет", "no"));

        RegionPing.Sync();
        RegionPing.Row[] regions = RegionPing.Rows;
        float regionBody = 34f + (regions.Length > 0 ? regions.Length * 30f : 26f) + 6f;
        b = Card(x, ref y, w, NocturneText.T("Регионы", "Regions"), regionBody);
        by = b.m_YMin;
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 118f, 26f), RegionPing.Status(), _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 112f, by, 112f, 26f), NocturneText.T("ПИНГ", "PING"), NocturneStyle.Current.Accent))
            RegionPing.Run();
        by += 32f;
        if (regions.Length == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Список регионов ещё не загружен.", "Region list is not loaded yet."), _muted);
        for (int i = 0; i < regions.Length; i++)
        {
            RegionPing.Row row = regions[i];
            Color rc = row.Current ? NocturneStyle.Current.Accent : Ui.C(0.36f, 0.39f, 0.47f, 1f);
            if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 26f), RegionPing.Label(row), rc))
                RegionPing.Select(row.Region);
            by += 30f;
        }

        bool brOn = NocturneConfig.GlichRoomCycle.Value;
        b = Card(x, ref y, w, NocturneText.T("Баг-комнаты", "Glich Rooms"), 3f * RowH + 34f + (brOn ? 76f : 26f));
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Крутить цикл", "Run cycle"), NocturneConfig.GlichRoomCycle);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Поиск: новая комната каждый круг", "Hunt: new room each cycle"), NocturneConfig.GlichRoomHunt);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Писать найденные в файл", "Log found rooms"), NocturneConfig.GlichRoomLog);

        Lab(Ui.R(b.m_XMin + 2f, by, 118f, 26f), NocturneText.T("Хвосты кодов", "Code endings"), _rowLabel);
        NocturneConfig.GlichRoomTargets.Value = CustomText(Ui.R(b.m_XMin + 122f, by, b.m_Width - 124f, 26f), NocturneConfig.GlichRoomTargets.Value ?? "", "bugTails");
        by += 32f;

        if (brOn)
        {
            Slider(b.m_XMin, ref by, b.m_Width, NocturneText.T("Пауза", "Delay"), NocturneConfig.GlichRoomDelay, 1f, 10f, "0.0");
            if (_glitchLine == null || NocturneStyle.Now - _glitchAt > 0.25f)
            {
                _glitchAt = NocturneStyle.Now;
                _glitchLine = $"{NocturneGlichRooms.Stage}   {NocturneText.T("кругов", "runs")}: <b>{NocturneGlichRooms.Runs}</b>   {NocturneText.T("ур.", "lvl")}: <b>{NocturneGlichRooms.Was}→{NocturneGlichRooms.Lvl}</b>   {NocturneText.T("найдено", "found")}: <b>{NocturneGlichRooms.Hits}</b>";
            }
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 22f), _glitchLine, _muted);
        }
        else
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто = судить по уровню. Nocturne/GlichRooms.txt", "Empty = judge by level. Nocturne/GlichRooms.txt"), _muted);

        bool platName = NocturneConfig.SpoofPlatformNameEnabled.Value;
        float spoofBody = 10f * RowH + 54f + (NocturneConfig.SpoofLevelEnabled.Value ? 50f : 0f) + (NocturneConfig.SpoofFriendCodeEnabled.Value ? 30f : 0f) + (platName ? 30f : 0f);
        b = Card(x, ref y, w, NocturneText.T("Спуф", "Spoof"), spoofBody, true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спуф GUID", "GUID spoof"), NocturneConfig.SpoofModRegistrationEnabled);
        int registration = Ui.Clamp(NocturneConfig.SpoofModRegistration.Value, 0, 4);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Регистрация мода", "Mod registration"), Patches.ModRegistrationSpoof.Name(registration)))
            NocturneConfig.SpoofModRegistration.Value = (registration + 1) % 5;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спуф платформы", "Spoof platform"), NocturneConfig.SpoofPlatformEnabled);
        int pi = Ui.Clamp(NocturneConfig.SpoofPlatformIndex.Value, 0, PlatNames.Length - 1);
        if (CycleRow(b.m_XMin, ref by, b.m_Width, NocturneText.T("Платформа", "Platform"), PlatNames[pi]))
            NocturneConfig.SpoofPlatformIndex.Value = (pi + 1) % PlatNames.Length;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спуф имени платформы", "Spoof platform name"), NocturneConfig.SpoofPlatformNameEnabled);
        if (platName)
        {
            NocturneConfig.SpoofPlatformNameValue.Value = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 4f, 26f), NocturneConfig.SpoofPlatformNameValue.Value ?? "", "platName", 64);
            by += 30f;
        }
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спуф уровня", "Spoof level"), NocturneConfig.SpoofLevelEnabled);
        if (NocturneConfig.SpoofLevelEnabled.Value)
            SliderInt(b.m_XMin, ref by, b.m_Width, NocturneText.T("Уровень", "Level"), NocturneConfig.SpoofLevelValue, 1, 9999);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спуф Device ID", "Spoof Device ID"), NocturneConfig.SpoofDeviceId);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Режим гостя", "Guest mode"), NocturneConfig.GuestMode);
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Применяется при запуске. Новый гость, только быстрый чат.", "Applied on start. A new guest, Quick Chat only."), _muted);
        by += 24f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Спуф ФК", "Spoof friend code"), NocturneConfig.SpoofFriendCodeEnabled);
        if (NocturneConfig.SpoofFriendCodeEnabled.Value)
        {
            Color grey = Ui.C(0.5f, 0.55f, 0.62f, 1f);

            _fcText = CustomText(Ui.R(b.m_XMin + 2f, by, b.m_Width - 190f, 26f), _fcText ?? NocturneConfig.SpoofFriendCodeValue.Value ?? "", "fcSpoof", int.MaxValue);
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 184f, by + 1f, 86f, 24f), NocturneText.T("ЗАДАТЬ", "SET"), NocturneStyle.Current.Accent))
                NocturneConfig.SpoofFriendCodeValue.Value = (_fcText ?? "").Trim();
            if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 92f, by + 1f, 88f, 24f), NocturneText.T("РАНДОМ", "RANDOM"), grey))
            {
                _fcText = Patches.NocturneFcSpoof.Random();
                NocturneConfig.SpoofFriendCodeValue.Value = _fcText;
            }

            by += 30f;
        }
        if (SmallButton(Ui.R(b.m_XMin, by, b.m_Width, 24f), NocturneText.T("РАНДОМ ОБРАЗА", "RANDOM OUTFIT"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Образ", "Outfit"), NocturneOutfits.Randomize(PlayerControl.LocalPlayer), 2f, NocturneNotifyKind.Info);
        by += 30f;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Рандом → сохранять в профиль", "Random → save to profile"), NocturneConfig.RandomOutfitSave);

        bool srvOn = NocturneConfig.CustomServerEnabled.Value;
        b = Card(x, ref y, w, NocturneText.T("Кастом сервер", "Custom server"), 2f * RowH + (srvOn ? 2f * 30f + 40f : 0f), true);
        by = b.m_YMin;
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Создавать лобби на кастом сервере", "Host lobbies on a custom server"), NocturneConfig.CustomServerEnabled);
        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Авто-выбор сервера по пингу", "Auto-pick server by ping"), NocturneConfig.AutoServerPick);
        if (srvOn)
        {
            Lab(Ui.R(b.m_XMin + 12f, by, 60f, 26f), "IP", _rowLabel);
            _srvIp = Patches.CustomServer.SetIp(CustomText(Ui.R(b.m_XMin + 72f, by, b.m_Width - 74f, 26f), _textFocus == "customServerIp" ? _srvIp ?? "" : NocturneConfig.CustomServerIp.Value ?? "", "customServerIp", 21));
            by += 30f;
            Lab(Ui.R(b.m_XMin + 12f, by, 60f, 26f), NocturneText.T("Порт", "Port"), _rowLabel);
            _srvPort = Patches.CustomServer.SetPort(CustomText(Ui.R(b.m_XMin + 72f, by, b.m_Width - 74f, 26f), _textFocus == "customServerPort" ? _srvPort ?? "" : NocturneConfig.CustomServerPort.Value.ToString(), "customServerPort", 5));
            by += 30f;
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 36f), Patches.CustomServer.Valid(NocturneConfig.CustomServerIp.Value)
                ? NocturneText.T("Лобби создаётся на этом сервере, заход в чужие не меняется. Адреса видны в браузере лобби.", "New lobbies go to this server; joining is unchanged. Addresses show in the lobby browser.")
                : NocturneText.T("Нужен адрес вида 1.2.3.4, можно вставить 1.2.3.4:22023. Пока он неверен, всё как обычно.", "Needs an address like 1.2.3.4; pasting 1.2.3.4:22023 works. Until valid, all is as usual."), _muted);
        }
    }
}

