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
    [HideFromIl2Cpp]
    private void DrawColorDot(Rect r, PlayerControl pc, int round = 6)
    {
        if (!NocturneStyle.Painting)
            return;
        if (!_dotIds.TryGetValue(pc.PlayerId, out int id))
        {
            id = pc.Data != null && pc.Data.DefaultOutfit != null ? pc.Data.DefaultOutfit.ColorId : 0;
            _dotIds[pc.PlayerId] = id;
        }
        DrawColorDot(r, id, round);
    }

    private void DrawColorDot(Rect r, int colorId, int round = 6)
    {
        if (!NocturneStyle.Painting)
            return;

        if (_dotCols == null)
        {
            if (Palette.PlayerColors != null)
            {
                _dotCols = new Color[Palette.PlayerColors.Length];
                for (int i = 0; i < _dotCols.Length; i++)
                {
                    Color32 c32 = Palette.PlayerColors[i];
                    _dotCols[i] = Ui.C(c32.r / 255f, c32.g / 255f, c32.b / 255f, 1f);
                }
            }
        }

        Color c = _dotCols != null && colorId >= 0 && colorId < _dotCols.Length
            ? _dotCols[colorId]
            : Ui.C(0.5f, 0.5f, 0.5f, 1f);
        NocturneStyle.FillRounded(r, c, round);
        NocturneStyle.StrokeRounded(r, Pane.A(Ui.White, 0.3f), round, 1);
    }

    private void PlayerRow(float x, ref float y, float w, InnerNetClient net, ClientData c)
    {
        if (Cull(y, RowH + 2f))
        {
            y += RowH + 6f;
            return;
        }
        var r = Ui.R(x, y, w, RowH + 2f);
        HoverFill(r);
        if (NocturneStyle.Painting)
        {
            Lab(Ui.R(r.m_XMin + 10f, r.m_YMin, r.m_Width - 200f, r.m_Height), ClientLine(c), _rowName);
        }
        float cy = r.m_YMin + (r.m_Height - 24f) / 2f;
        string mfc = NocturneColorReservations.Fc(c.Character);
        bool muted = NocturneMuteList.IsMuted(mfc);
        if (SmallButton(Ui.R(Ui.Right(r) - 188f, cy, 44f, 24f), NocturneText.T("МУТ", "MUTE"), muted ? Ui.C(0.9f, 0.4f, 0.4f, 1f) : Ui.C(0.5f, 0.55f, 0.62f, 1f)))
            NocturneMuteList.Toggle(mfc);
        if (SmallButton(Ui.R(Ui.Right(r) - 142f, cy, 44f, 24f), NocturneText.T("НИК", "NICK"), Ui.C(0.86f, 0.5f, 0.28f, 1f)))
            NocturneAccess.NickBanClient(net, c);
        if (SmallButton(Ui.R(Ui.Right(r) - 96f, cy, 44f, 24f), NocturneText.T("БАН", "BAN"), Ui.C(0.9f, 0.36f, 0.36f, 1f)))
            NocturneAccess.BanClient(net, c);
        if (SmallButton(Ui.R(Ui.Right(r) - 50f, cy, 44f, 24f), NocturneText.T("ВАЙТ", "WHITE"), NocturneStyle.Current.Accent))
            NocturneAccess.WhiteClient(c);
        y += RowH + 6f;
    }

    private void NickListCard(float x, ref float y, float w)
    {
        IReadOnlyList<string> nicks = NocturneAccess.NickBanEntries;
        float body = nicks.Count > 0 ? nicks.Count * 30f : 26f;
        Rect b = Card(x, ref y, w, NocturneText.T("Ник-бан список", "Nick ban list"), body, true, nicks.Count);
        if (Hid(b))
            return;
        float by = b.m_YMin;
        if (nicks.Count == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто.", "Empty."), _muted);
            return;
        }

        for (int i = 0; i < nicks.Count; i++)
        {
            if (RowCull(ref by, 28f, 30f))
                continue;
            var r = Ui.R(b.m_XMin, by, b.m_Width, 28f);
            HoverFill(r);
            if (NocturneStyle.Painting)
            {
                if (!RowLine(nicks[i], 0, out string line))
                    _rowLines[(nicks[i], 0)] = line = "<b>" + nicks[i] + "</b>";
                Lab(Ui.R(r.m_XMin + 8f, r.m_YMin, r.m_Width - 46f, r.m_Height), line, _rowName);
            }
            if (SmallButton(Ui.R(Ui.Right(r) - 38f, r.m_YMin + 3f, 34f, 22f), "✕", Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            {
                NocturneAccess.RemoveNickBan(nicks[i]);
                break;
            }
            by += 30f;
        }
    }

    private void RecentCard(float x, ref float y, float w)
    {
        IReadOnlyList<RecentEntry> recent = NocturneRecent.Entries;
        float body = 30f + (recent.Count > 0 ? recent.Count * 46f : 26f);
        Rect b = Card(x, ref y, w, NocturneText.T("Кто уходил", "Who left"), body, true, recent.Count);
        if (Hid(b))
            return;
        float by = b.m_YMin;

        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 96f, by, 92f, 24f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), Ui.C(0.9f, 0.36f, 0.36f, 1f)))
            NocturneRecent.Clear();
        by += 30f;

        if (recent.Count == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто.", "Empty."), _muted);
            return;
        }

        for (int i = 0; i < recent.Count; i++)
        {
            if (RowCull(ref by, 44f, 46f))
                continue;
            RecentEntry e = recent[i];
            var r = Ui.R(b.m_XMin, by, b.m_Width, 44f);
            HoverFill(r);
            float lw = r.m_Width - 162f;
            Lab(Ui.R(r.m_XMin + 8f, r.m_YMin + 1f, lw, 22f), e.Title, _rowName);
            Lab(Ui.R(r.m_XMin + 8f, r.m_YMin + 21f, lw, 20f), e.Info, _rowInfo);

            if (SmallButton(Ui.R(Ui.Right(r) - 144f, r.m_YMin + 10f, 66f, 24f), NocturneText.T("БАН", "BAN"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
                NocturneAccess.AddBan(e.Name, e.Fc, e.Puid);
            if (SmallButton(Ui.R(Ui.Right(r) - 74f, r.m_YMin + 10f, 70f, 24f), NocturneText.T("НИК-БАН", "NICK"), NocturneStyle.Current.Accent))
                NocturneAccess.AddNickBan(e.Name);
            by += 46f;
        }
    }

    private void PlatformListCard(float x, ref float y, float w)
    {
        IReadOnlyList<string> plats = NocturneAccess.PlatformBanEntries;
        float body = plats.Count > 0 ? plats.Count * 30f : 26f;
        Rect b = Card(x, ref y, w, NocturneText.T("Платформ-бан список", "Platform ban list"), body, true, plats.Count);
        if (Hid(b))
            return;
        float by = b.m_YMin;
        if (plats.Count == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто.", "Empty."), _muted);
            return;
        }

        for (int i = 0; i < plats.Count; i++)
        {
            if (RowCull(ref by, 28f, 30f))
                continue;
            var r = Ui.R(b.m_XMin, by, b.m_Width, 28f);
            HoverFill(r);
            if (NocturneStyle.Painting)
            {
                if (!RowLine(plats[i], 0, out string line))
                    _rowLines[(plats[i], 0)] = line = "<b>" + plats[i] + "</b>";
                Lab(Ui.R(r.m_XMin + 8f, r.m_YMin, r.m_Width - 46f, r.m_Height), line, _rowName);
            }
            if (SmallButton(Ui.R(Ui.Right(r) - 38f, r.m_YMin + 3f, 34f, 22f), "✕", Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            {
                NocturneAccess.RemovePlatformBan(plats[i]);
                break;
            }
            by += 30f;
        }
    }

    [HideFromIl2Cpp]
    private void ListCard(float x, ref float y, float w, string title, IReadOnlyList<AccessEntry> entries, Action<string> onRemove)
    {
        float body = entries.Count > 0 ? entries.Count * 30f : 26f;
        Rect b = Card(x, ref y, w, title, body, true, entries.Count);
        if (Hid(b))
            return;
        float by = b.m_YMin;
        if (entries.Count == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто.", "Empty."), _muted);
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (RowCull(ref by, 28f, 30f))
                continue;
            AccessEntry e = entries[i];
            var r = Ui.R(b.m_XMin, by, b.m_Width, 28f);
            HoverFill(r);
            if (!RowLine(e, 0, out string line))
            {
                string name = string.IsNullOrEmpty(e.Name) ? (string.IsNullOrEmpty(e.Code) ? NocturneText.T("гость", "guest") : e.Code) : e.Name;
                _rowLines[(e, 0)] = line = $"<b>{name}</b>   <color=#8A94AC><size=11>{EntrySub(e)}</size></color>";
            }
            Lab(Ui.R(r.m_XMin + 8f, r.m_YMin, r.m_Width - 46f, r.m_Height), line, _rowName);
            if (SmallButton(Ui.R(Ui.Right(r) - 38f, r.m_YMin + 3f, 34f, 22f), "✕", Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            {
                onRemove(string.IsNullOrEmpty(e.Code) ? e.Puid : e.Code);
                break;
            }
            by += 30f;
        }
    }

    private void RecentPlayersCard(float x, ref float y, float w)
    {
        List<RecentRow> rows = NocturneRecentPlayers.Rows;
        float body = 26f + (rows.Count > 0 ? rows.Count * 30f : 26f);
        Rect b = Card(x, ref y, w, NocturneText.T("Недавние игроки", "Recent players"), body, true, rows.Count);
        if (Hid(b))
            return;
        float by = b.m_YMin;

        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 100f, 24f),
            NocturneText.T("Кого игра запомнила по прошлым лобби — с ФК и PUID.", "Whom the game remembers from past lobbies, with FC and PUID."), _muted);
        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 96f, by + 1f, 92f, 24f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), Ui.C(0.9f, 0.36f, 0.36f, 1f)))
            NocturneRecentPlayers.Clear();
        by += 26f;

        if (rows.Count == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто — сыграй хотя бы одно лобби.", "Empty. Play at least one lobby."), _muted);
            return;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            RecentRow e = rows[i];
            if (RowCull(ref by, 28f, 30f))
                continue;
            var r = Ui.R(b.m_XMin, by, b.m_Width, 28f);
            HoverFill(r);
            if (!RowLine(e, 0, out string line))
                _rowLines[(e, 0)] = line = $"<b>{e.Name}</b>   <color=#8A94AC><size=11>{e.Code}</size></color>";
            Lab(Ui.R(r.m_XMin + 8f, r.m_YMin, r.m_Width - 198f, r.m_Height), line, _rowName);

            bool banned = NocturneAccess.IsBanned(e.Code, e.Puid);
            bool white = NocturneAccess.IsWhite(e.Code, e.Puid);
            if (SmallButton(Ui.R(Ui.Right(r) - 182f, r.m_YMin + 3f, 88f, 22f), banned ? NocturneText.T("В БАНЕ ✓", "BANNED ✓") : NocturneText.T("В БАН", "BAN"), banned ? Ui.C(0.5f, 0.5f, 0.58f, 1f) : Ui.C(0.9f, 0.4f, 0.4f, 1f)) && !banned)
                NocturneRecentPlayers.Ban(e);
            if (SmallButton(Ui.R(Ui.Right(r) - 90f, r.m_YMin + 3f, 88f, 22f), white ? NocturneText.T("В ВАЙТЕ ✓", "WHITE ✓") : NocturneText.T("В ВАЙТ", "WHITE"), white ? Ui.C(0.5f, 0.5f, 0.58f, 1f) : NocturneStyle.Current.Accent) && !white)
                NocturneRecentPlayers.White(e);
            by += 30f;
        }
    }

    private static string EntrySub(AccessEntry e)
    {
        string s = string.Empty;
        if (!string.IsNullOrEmpty(e.Code))
            s = e.Code;
        if (!string.IsNullOrEmpty(e.Puid))
        {
            string pu = e.Puid.Length > 14 ? e.Puid.Substring(0, 14) + "…" : e.Puid;
            s = s.Length > 0 ? s + " · PUID " + pu : "PUID " + pu;
        }
        return s;
    }

    [HideFromIl2Cpp]
    private void ActionCycle(float x, ref float y, float w, string label, ConfigEntry<string> entry, string[] vals, string[] disp)
    {
        string fk = FavKey(entry);
        var cit = FavReg(fk, FavKind.Cycle);
        if (cit != null)
        {
            cit.Label = label;
            cit.S = entry;
            cit.Vals = vals;
            cit.Disp = disp;
        }
        FavRow(Ui.R(x, y, w, RowH - 4f), fk);
        int i = Ui.Max(0, Array.IndexOf(vals, entry.Value));
        if (CycleRow(x, ref y, w, label, disp[i]))
            entry.Value = vals[(i + 1) % vals.Length];
    }

    [HideFromIl2Cpp]
    private void CollectClients(List<ClientData> into)
    {
        InnerNetClient net = GuardNet();
        if (net == null || net.allClients == null)
            return;
        var e = net.allClients.GetEnumerator();
        while (e.MoveNext())
        {
            ClientData c = e.Current;
            if (c != null && c.Id >= 0 && c.Id != net.ClientId)
                into.Add(c);
        }
    }

    private PlayerControl NetSrc()
    {
        if (_netSrc == 255)
            return PlayerControl.LocalPlayer;
        _netPick.Clear();
        CollectPlayers(_netPick);
        for (int i = 0; i < _netPick.Count; i++)
            if (_netPick[i].PlayerId == _netSrc)
                return _netPick[i];
        _netSrc = 255;
        return PlayerControl.LocalPlayer;
    }

    private void NextNetSrc()
    {
        _netPick.Clear();
        CollectPlayers(_netPick);
        _netPick.RemoveAll((p => p == PlayerControl.LocalPlayer));
        if (_netPick.Count == 0)
        {
            _netSrc = 255;
            return;
        }
        if (_netSrc == 255)
        {
            _netSrc = _netPick[0].PlayerId;
            return;
        }
        int i = _netPick.FindIndex((p => p.PlayerId == _netSrc));
        _netSrc = i < 0 || i + 1 >= _netPick.Count ? (byte)255 : _netPick[i + 1].PlayerId;
    }

    [HideFromIl2Cpp]
    private void PcRefresh()
    {
        int pass = NocturneStyle.Pass;
        if (pass == _pcPass)
            return;

        _pcPass = pass;
        _pcCache.Clear();
        _pcOthers.Clear();
        ClientData host = AmongUsClient.Instance != null ? AmongUsClient.Instance.GetHost() : null;
        PlayerControl hpc = host != null ? host.Character : null;
        _hostId = hpc != null ? hpc.PlayerId : -1;
        if (PlayerControl.AllPlayerControls == null)
            return;
        PlayerControl me = PlayerControl.LocalPlayer;
        int total = PlayerControl.AllPlayerControls.Count;

        for (int i = 0; i < total; i++)
        {
            PlayerControl pc = PlayerControl.AllPlayerControls[i];

            if (pc == null || pc.Data == null || pc.Data.Disconnected)
                continue;
            _pcCache.Add(pc);
            if (pc != me)
                _pcOthers.Add(pc);
        }
    }

    [HideFromIl2Cpp]
    private void CollectPlayers(List<PlayerControl> into)
    {
        PcRefresh();
        for (int i = 0; i < _pcCache.Count; i++)
            into.Add(_pcCache[i]);
    }

    [HideFromIl2Cpp]
    private void CollectOthers(List<PlayerControl> into)
    {
        PcRefresh();
        for (int i = 0; i < _pcOthers.Count; i++)
            into.Add(_pcOthers[i]);
    }

    private void WhisperRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 120f, r.m_Height), NameOf(pc), _rowName);
        if (SmallButton(Ui.R(Ui.Right(r) - 100f, r.m_YMin + 3f, 96f, 24f), NocturneText.T("ШЕПНУТЬ", "WHISPER"), Ui.C(0.55f, 0.7f, 1f, 1f)))
            NocturneWhisper.Prefill(pc.PlayerId.ToString());
        y += 32f;
    }

    private void TpRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        float tw = VoteW(r.m_Width);
        float gw = AutoW(r.m_Width) + 6f;
        Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, Ui.Max(24f, r.m_Width - 40f - gw - tw), r.m_Height), NameOf(pc), _rowName);
        if (SmallButton(Ui.R(Ui.Right(r) - tw - gw - 8f, r.m_YMin + 3f, gw, 24f), NocturneText.T("К НЕМУ", "GO"), Ui.C(0.5f, 0.78f, 0.92f, 1f)))
            TpTo(pc);
        bool follow = NocturneFollow.IsTarget(pc.PlayerId);
        if (SmallButton(Ui.R(Ui.Right(r) - tw - 4f, r.m_YMin + 3f, tw, 24f), follow ? NocturneText.T("СТОП", "STOP") : NocturneText.T("ИДТИ ЗА", "FOLLOW"), follow ? Ui.C(0.9f, 0.4f, 0.4f, 1f) : Ui.C(0.55f, 0.7f, 1f, 1f)))
            NocturneToast.Push(NocturneText.T("Слежка", "Follow"), NocturneFollow.Toggle(pc), 2f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private static void TpTo(PlayerControl pc)
    {
        PlayerControl me = PlayerControl.LocalPlayer;
        if (pc == null || me == null || me.NetTransform == null)
            return;
        me.NetTransform.RpcSnapTo(pc.GetTruePosition());
    }


    private void LoopRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, TagDead);
            Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 130f, r.m_Height), nm, _rowName);
        }

        bool run = NocturneLobbyPranks.LoopTarget == pc.PlayerId && NocturneLobbyPranks.LoopLeft > 0;
        string lbl = run ? NocturneText.T("СТОП ", "STOP ") + NocturneLobbyPranks.LoopLeft : NocturneText.T("УБИТЬ ×20", "KILL ×20");
        if (SmallButton(Ui.R(Ui.Right(r) - 110f, r.m_YMin + 3f, 106f, 24f), lbl, run ? Ui.C(0.9f, 0.4f, 0.4f, 1f) : Ui.C(0.78f, 0.42f, 0.95f, 1f)))
            NocturneToast.Push(NocturneText.T("Цикл смерти", "Murder loop"), NocturneLobbyPranks.MurderLoop(pc, 20), 2f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void KillRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, TagDead);
            Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 322f, r.m_Height), nm, _rowName);
        }
        if (SmallButton(Ui.R(Ui.Right(r) - 316f, r.m_YMin + 3f, 62f, 24f), NocturneText.T("КИЛЛ", "KILL"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Килл", "Kill"), NocturneKillTools.KillOne(pc), 2f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(Ui.Right(r) - 250f, r.m_YMin + 3f, 62f, 24f), NocturneText.T("ТЕЛЕ", "TELE"), Ui.C(0.78f, 0.42f, 0.95f, 1f)))
            NocturneToast.Push(NocturneText.T("Телекилл", "Telekill"), NocturneKillTools.Telekill(pc), 2f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(Ui.Right(r) - 184f, r.m_YMin + 3f, 78f, 24f), NocturneText.T("ЭНДЕР", "ENDER"), Ui.C(0.35f, 0.75f, 0.55f, 1f)))
            NocturneToast.Push(NocturneText.T("Эндермен", "Enderman"), NocturneEnderman.Kill(pc), 2.5f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(Ui.Right(r) - 102f, r.m_YMin + 3f, 98f, 24f), NocturneText.T("ВЫГНАТЬ", "EJECT"), Ui.C(0.5f, 0.78f, 0.92f, 1f)))
            NocturneToast.Push(NocturneText.T("Эжект", "Eject"), NocturneMeetingTools.Eject(pc), 2f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void FrameSabotageRow(float x, ref float y, float w, PlayerControl pc, SystemTypes system)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc);
            Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 120f, r.m_Height), nm, _rowName);
        }
        if (SmallButton(Ui.R(Ui.Right(r) - 90f, r.m_YMin + 3f, 86f, 24f), NocturneText.T("ПОДСТАВИТЬ", "FRAME"), Ui.C(0.85f, 0.45f, 0.2f, 1f)))
            NocturneToast.Push(NocturneText.T("Подстава", "Frame"), NocturneFrameSabotage.Send(pc, system, (byte)_frameValue), 2.4f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void ShieldCard(float x, ref float y, float w)
    {
        bool ready = Utils.Host && Utils.InGame;
        _shieldPlayers.Clear();
        CollectPlayers(_shieldPlayers);
        int n = ready ? _shieldPlayers.Count : 0;

        Rect b = Card(x, ref y, w, NocturneText.T("Щит игрокам (хост)", "Shield players (host)"),
            ready ? 28f + 30f + RowH + (n > 0 ? n * 32f : 26f) : 26f, true);
        float by = b.m_YMin;

        if (!ready)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
                Utils.Host ? NocturneText.T("Только в матче.", "In match only.") : NocturneText.T("Только хост.", "Host only."), _muted);
            return;
        }

        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f),
            NocturneText.T("Щит Ангела: не убить, пока держится.", "Angel shield: unkillable while held."), _muted);
        by += 28f;

        float half = (b.m_Width - 8f) / 2f;
        if (SmallButton(Ui.R(b.m_XMin, by, half, 26f), NocturneText.T("ЩИТ ВСЕМ", "SHIELD ALL"), Ui.C(0.35f, 0.75f, 0.55f, 1f)))
            NocturneToast.Push(NocturneText.T("Щит", "Shield"), NocturneShield.GiveAll(), 2.2f, NocturneNotifyKind.Success);
        if (SmallButton(Ui.R(b.m_XMin + half + 8f, by, half, 26f), NocturneText.T("СНЯТЬ ОТМЕТКИ", "CLEAR MARKS"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneShield.ClearMarks();
        by += 30f;

        Toggle(b.m_XMin, ref by, b.m_Width, NocturneText.T("Держать щит на всех", "Keep everyone shielded"), NocturneConfig.ShieldAll);

        if (n == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет игроков.", "No players."), _muted);
            return;
        }

        for (int i = 0; i < n; i++)
            ShieldRow(b.m_XMin, ref by, b.m_Width, _shieldPlayers[i]);
    }

    private void ShieldRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        bool sel = NocturneShield.IsMarked(pc.PlayerId);
        var box = Ui.R(r.m_XMin + 24f, r.m_YMin + 5f, 20f, 20f);
        NocturneStyle.FillRounded(box, sel ? NocturneStyle.Current.Accent : Pane.A(Ui.Black, 0.25f), 5);
        if (sel)
            Lab(box, "✔", _star);
        NocturneStyle.StrokeRounded(box, Pane.A(Ui.White, 0.14f), 5, 1);
        if (Btn(box))
            NocturneShield.ToggleMark(pc.PlayerId);

        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, IsHost(pc) ? TagHost : 0);
            Lab(Ui.R(r.m_XMin + 50f, r.m_YMin, r.m_Width - 140f, r.m_Height), nm, _rowName);
        }
        if (SmallButton(Ui.R(Ui.Right(r) - 90f, r.m_YMin + 3f, 86f, 24f), NocturneText.T("ЩИТ", "SHIELD"), Ui.C(0.35f, 0.75f, 0.55f, 1f)))
            NocturneToast.Push(NocturneText.T("Щит", "Shield"), NocturneShield.Give(pc), 2.2f, NocturneNotifyKind.Success);
        y += 32f;
    }

    private void VentKickRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        bool sel = NocturneVentKick.IsSelected(pc.PlayerId);
        var box = Ui.R(r.m_XMin + 24f, r.m_YMin + 5f, 20f, 20f);
        NocturneStyle.FillRounded(box, sel ? NocturneStyle.Current.Accent : Pane.A(Ui.Black, 0.25f), 5);
        if (sel)
            Lab(box, "✔", _star);
        NocturneStyle.StrokeRounded(box, Pane.A(Ui.White, 0.14f), 5, 1);
        if (Btn(box))
            NocturneVentKick.ToggleSelect(pc.PlayerId);

        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, IsHost(pc) ? TagHost : 0);
            Lab(Ui.R(r.m_XMin + 50f, r.m_YMin, r.m_Width - 140f, r.m_Height), nm, _rowName);
        }
        if (SmallButton(Ui.R(Ui.Right(r) - 90f, r.m_YMin + 3f, 86f, 24f), NocturneText.T("КИК", "KICK"), Ui.C(0.95f, 0.5f, 0.25f, 1f)))
            NocturneToast.Push(NocturneText.T("Вент кик", "Vent kick"), NocturneVentKick.Kick(pc), 2.4f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void JailRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        bool sel = NocturneJail.IsTarget(pc.PlayerId);
        var box = Ui.R(r.m_XMin + 24f, r.m_YMin + 5f, 20f, 20f);
        NocturneStyle.FillRounded(box, sel ? NocturneStyle.Current.Accent : Pane.A(Ui.Black, 0.25f), 5);
        if (sel)
            Lab(box, "✔", _star);
        NocturneStyle.StrokeRounded(box, Pane.A(Ui.White, 0.14f), 5, 1);
        if (Btn(box))
            NocturneJail.ToggleTarget(pc.PlayerId);

        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, IsHost(pc) ? TagHost : 0);
            Lab(Ui.R(r.m_XMin + 50f, r.m_YMin, r.m_Width - 50f, r.m_Height), nm, _rowName);
        }
        y += 32f;
    }

    private void BlindRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        bool sel = NocturneBlind.IsSelected(pc.PlayerId);
        var box = Ui.R(r.m_XMin + 24f, r.m_YMin + 5f, 20f, 20f);
        NocturneStyle.FillRounded(box, sel ? NocturneStyle.Current.Accent : Pane.A(Ui.Black, 0.25f), 5);
        if (sel)
            Lab(box, "✔", _star);
        NocturneStyle.StrokeRounded(box, Pane.A(Ui.White, 0.14f), 5, 1);
        if (Btn(box))
            NocturneBlind.ToggleSelect(pc.PlayerId);

        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, IsHost(pc) ? TagHost : 0);
            Lab(Ui.R(r.m_XMin + 50f, r.m_YMin, r.m_Width - 140f, r.m_Height), nm, _rowName);
        }

        Color sc = NocturneBlind.IsDark(pc.PlayerId) ? Ui.C(0.4f, 0.42f, 0.48f, 1f) : NocturneBlind.IsBright(pc.PlayerId) ? Ui.C(0.95f, 0.85f, 0.35f, 1f) : Ui.C(0.5f, 0.55f, 0.62f, 1f);
        if (SmallButton(Ui.R(Ui.Right(r) - 90f, r.m_YMin + 3f, 86f, 24f), NocturneBlind.StateName(pc.PlayerId), sc))
            NocturneToast.Push(NocturneText.T("Свет", "Vision"), NocturneBlind.Cycle(pc), 2.2f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void PetRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, IsHost(pc) ? TagHost : 0);
            Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 222f, r.m_Height), nm, _rowName);
        }

        bool fol = NocturnePet.IsFollow(pc.PlayerId);
        Color fc = fol ? Ui.C(0.4f, 0.7f, 0.95f, 1f) : Ui.C(0.5f, 0.55f, 0.62f, 1f);
        if (SmallButton(Ui.R(Ui.Right(r) - 190f, r.m_YMin + 3f, 92f, 24f), fol ? NocturneText.T("СЛЕДОМ ✓", "FOLLOW ✓") : NocturneText.T("СЛЕДОМ", "FOLLOW"), fc))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), fol ? NocturnePet.Stop2() : NocturnePet.Chase(pc), 2f, NocturneNotifyKind.Info);

        bool on = NocturnePet.IsTarget(pc.PlayerId);
        Color c = on ? Ui.C(0.4f, 0.7f, 0.95f, 1f) : NocturneStyle.Current.Accent;
        if (SmallButton(Ui.R(Ui.Right(r) - 94f, r.m_YMin + 3f, 90f, 24f), on ? NocturneText.T("ГЛАЖУ ✓", "PETTING ✓") : NocturneText.T("ГЛАДИТЬ", "PET"), c))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), on ? NocturnePet.Stop2() : NocturnePet.Grab(pc), 2f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void TaskRow(float x, ref float y, float w, PlayerControl pc)
    {
        bool stack = w < TaskStackW;
        float h = stack ? 52f : 30f;
        if (RowCull(ref y, h, TaskRowStep(w)))
            return;
        var r = Ui.R(x, y, w, h);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        float bw = stack ? (r.m_Width - 8f) / 3f : 78f;
        float bx = stack ? r.m_XMin : Ui.Right(r) - 3f * bw - 8f;
        float bt = stack ? r.m_YMin + 26f : r.m_YMin + 3f;

        if (NocturneStyle.Painting)
        {
            string nm = NameOf(pc, IsHost(pc) ? TagHost : 0);
            Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, stack ? r.m_Width - 30f : bx - r.m_XMin - 30f, stack ? 24f : r.m_Height), nm, _rowName);
        }

        if (SmallButton(Ui.R(bx, bt, bw, 24f), NocturneText.T("ОБНУЛИТЬ", "CLEAR"), Ui.C(0.9f, 0.4f, 0.4f, 1f)))
            NocturneToast.Push(NocturneText.T("Задания", "Tasks"), TaskTools.Clear(pc), 2.5f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(bx + bw + 4f, bt, bw, 24f), NocturneText.T("НОРМА", "NORMAL"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Задания", "Tasks"), TaskTools.Normal(pc), 2.5f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(bx + 2f * (bw + 4f), bt, bw, 24f), NocturneText.T("ЗАВАЛИТЬ", "FLOOD"), Ui.C(0.95f, 0.5f, 0.25f, 1f)))
            NocturneToast.Push(NocturneText.T("Задания", "Tasks"), TaskTools.Flood(pc), 2.5f, NocturneNotifyKind.Info);
        y += TaskRowStep(w);
    }

    private bool IsHost(PlayerControl pc)
    {
        PcRefresh();
        return _hostId >= 0 && pc.PlayerId == _hostId;
    }

    private void RemoteLifeRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f)) return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 200f, r.m_Height), NameOf(pc), _rowName);
        if (SmallButton(Ui.R(Ui.Right(r) - 174f, r.m_YMin + 3f, 84f, 24f), NocturneText.T("ОЖИВИТЬ", "REVIVE"), NocturneStyle.Current.Accent))
            NocturneToast.Push("Revive", NocturneRemoteLife.Revive(pc), 3f, NocturneNotifyKind.Info);
        if (SmallButton(Ui.R(Ui.Right(r) - 88f, r.m_YMin + 3f, 84f, 24f), NocturneText.T("НОКЛИП", "NOCLIP"), NocturneStyle.Current.Accent))
            NocturneToast.Push("Noclip", NocturneRemoteLife.NoClip(pc), 3f, NocturneNotifyKind.Info);
        y += 32f;
    }

    private void RoleRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 240f, r.m_Height), NameOf(pc), _rowName);
        int idx = NocturneForceRoles.IndexOf(pc.PlayerId);
        Color col = idx == 0 ? Ui.C(0.5f, 0.55f, 0.62f, 1f) : NocturneStyle.Current.Accent;
        if (SmallButton(Ui.R(Ui.Right(r) - 178f, r.m_YMin + 3f, 122f, 24f), NocturneForceRoles.Name(idx) + "  ▸", col))
            NocturneForceRoles.Cycle(pc.PlayerId);
        if (SmallButton(Ui.R(Ui.Right(r) - 52f, r.m_YMin + 3f, 48f, 24f), NocturneText.T("ФОРС", "SET"), Ui.C(0.4f, 0.8f, 0.5f, 1f)))
            NocturneForceRoles.ForceNow(pc.PlayerId);
        y += 32f;
    }

    private void ImmortalRow(float x, ref float y, float w, PlayerControl pc, int ventId)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);

        bool me = pc == PlayerControl.LocalPlayer;
        bool on = NocturneGodMode.IsGranted(pc.PlayerId);

        if (!me)
        {
            bool mk = NocturneVentTp.IsMarked(pc.PlayerId);
            var box = Ui.R(r.m_XMin + 24f, r.m_YMin + 5f, 20f, 20f);
            NocturneStyle.FillRounded(box, mk ? NocturneStyle.Current.Accent : Pane.A(Ui.Black, 0.25f), 5);
            if (mk)
                Lab(box, "✔", _star);
            NocturneStyle.StrokeRounded(box, Pane.A(Ui.White, 0.14f), 5, 1);
            if (Btn(box))
                NocturneVentTp.ToggleMark(pc.PlayerId);
        }

        Lab(Ui.R(r.m_XMin + 50f, r.m_YMin, r.m_Width - 212f, r.m_Height), NameOf(pc), _rowName);

        if (me)
        {
            Lab(Ui.R(Ui.Right(r) - 158f, r.m_YMin, 154f, r.m_Height), NocturneText.T("это ты", "you"), _muted);
        }
        else
        {
            if (SmallButton(Ui.R(Ui.Right(r) - 158f, r.m_YMin + 3f, 96f, 24f), on ? NocturneText.T("СНЯТЬ", "REMOVE") : NocturneText.T("БЕСС.", "GOD"), on ? Ui.C(0.95f, 0.78f, 0.3f, 1f) : Ui.C(0.5f, 0.55f, 0.62f, 1f)))
                NocturneToast.Push(NocturneText.T("Бессмертие", "Immortality"), NocturneGodMode.Toggle(pc), 2.2f, NocturneNotifyKind.Info);
            if (SmallButton(Ui.R(Ui.Right(r) - 58f, r.m_YMin + 3f, 54f, 24f), NocturneText.T("ВЕНТ", "VENT"), Ui.C(0.55f, 0.7f, 1f, 1f)))
                NocturneToast.Push(NocturneText.T("Вент-ТП", "Vent TP"), NocturneVentTp.Send(pc, ventId), 2.2f, NocturneNotifyKind.Info);
        }

        y += 32f;
    }

    private static InnerNetClient GuardNet()
    {
        return AmongUsClient.Instance == null ? null : AmongUsClient.Instance;
    }

    private static string ClientInfo(ClientData c)
    {
        string s = string.Empty;
        string lvl = Patches.NocturneJoinLevels.Display(c);
        if (lvl != "?")
            s = NocturneText.T("ур.", "lvl") + lvl;
        if (c.PlatformData != null)
        {
            string pl = Plat(c.PlatformData.Platform);
            if (pl.Length > 0)
                s = s.Length > 0 ? s + " · " + pl : pl;
        }
        return s;
    }

    private static string Plat(Platforms p)
    {
        return p switch
        {
            Platforms.StandaloneEpicPC => "Epic",
            Platforms.StandaloneSteamPC => "Steam",
            Platforms.StandaloneMac => "Mac",
            Platforms.StandaloneWin10 => "MS",
            Platforms.StandaloneItch => "Itch",
            Platforms.IPhone => "iOS",
            Platforms.Android => "Android",
            Platforms.Switch => "Switch",
            Platforms.Xbox => "Xbox",
            Platforms.Playstation => "PS",
            _ => string.Empty,
        };
    }

    private PlayerControl CardTarget()
    {
        for (int i = 0; i < _cardPlayers.Count; i++)
        {
            PlayerControl pc = _cardPlayers[i];
            if (pc != null && pc.PlayerId == _cardPid)
                return pc;
        }
        return null;
    }

    private void PlayerCard(float x, ref float y, float w)
    {
        _cardPlayers.Clear();
        CollectPlayers(_cardPlayers);

        PlayerControl sel = CardTarget();
        if (sel == null && NocturneMouseTools.Selected != null)
        {
            _cardPid = NocturneMouseTools.Selected.PlayerId;
            sel = CardTarget();
        }

        InnerNetClient net = GuardNet();
        ClientData c = sel != null && net != null ? NocturneAccess.FindClient(net, sel.OwnerId) : null;
        bool me = sel != null && sel == PlayerControl.LocalPlayer;

        bool narrow = w < 430f;
        float lw = narrow ? w : Ui.Max(190f, w * 0.42f);
        float rw = narrow ? w : w - lw - 8f;
        float rx = narrow ? x : x + lw + 8f;
        float ly = y;
        float ry = y;

        float listH = _cardPlayers.Count > 0 ? _cardPlayers.Count * 30f + 10f : 26f;
        Rect b = Card(x, ref ly, lw, NocturneText.T("Игроки", "Players"), listH);
        float by = b.m_YMin;
        if (_cardPlayers.Count == 0)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Нет игроков.", "No players."), _muted);
        else
        {
            var box = Ui.R(b.m_XMin, by, b.m_Width, listH);
            if (NocturneStyle.Painting)
            {
                NocturneStyle.FillRounded(box, Pane.A(Ui.Black, 0.26f), 8);
                NocturneStyle.StrokeRounded(box, Pane.A(Ui.White, 0.09f), 8, 1);
            }
            by += 5f;
            for (int i = 0; i < _cardPlayers.Count; i++)
                CardRow(b.m_XMin + 5f, ref by, b.m_Width - 10f, _cardPlayers[i]);
        }

        b = Card(x, ref ly, lw, NocturneText.T("Карточка", "Card"), sel != null ? 296f : 26f);
        by = b.m_YMin;
        if (sel == null)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Выбери игрока.", "Pick a player."), _muted);
        else if (!Hid(b))
            CardInfo(b.m_XMin, ref by, b.m_Width, sel, c);

        if (narrow)
            ry = ly;

        bool acts = sel != null && !me;
        bool lobbyNameColor = acts && LobbyNameColors.CanChange(sel);
        int rows = _cardAct == 0 ? 6 : _cardAct == 1 ? 3 : 2;
        if (lobbyNameColor && _cardAct == 1)
            rows += 1 + (LobbyNameColors.Palette.Length + 3) / 3;
        b = Card(rx, ref ry, rw, NocturneText.T("Действия", "Actions"), acts ? 34f + rows * 30f : 26f);
        by = b.m_YMin;
        if (sel == null)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Выбери игрока.", "Pick a player."), _muted);
        else if (me)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Это ты.", "That's you."), _muted);
        else if (!Hid(b))
        {
            ActTabs(b.m_XMin, ref by, b.m_Width);
            if (_cardAct == 0)
                CardActs(b.m_XMin, ref by, b.m_Width, sel);
            else if (_cardAct == 1)
            {
                CardLook(b.m_XMin, ref by, b.m_Width, sel);
                if (lobbyNameColor)
                    CardLobbyNameColor(b.m_XMin, ref by, b.m_Width, sel);
            }
            else
                CardAttack(b.m_XMin, ref by, b.m_Width, sel);
        }

        b = Card(rx, ref ry, rw, NocturneText.T("Модерация", "Moderation"), acts ? 64f : 26f);
        by = b.m_YMin;
        if (!acts)
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("—", "—"), _muted);
        else if (!Hid(b))
            CardMod(b.m_XMin, ref by, b.m_Width, sel, net, c);

        y = Ui.Max(ly, ry);
    }

    private void ActTabs(float x, ref float y, float w)
    {
        string[] names = NocturneText.IsRussian ? ActTabsRu : ActTabsEn;
        float bw = (w - 8f) / names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            var r = Ui.R(x + (bw + 4f) * i, y, bw, 24f);
            bool on = _cardAct == i;
            if (NocturneStyle.Painting)
            {
                if (on)
                    Skin.Grad(r, 12);
                else
                    Skin.Glass(r, 12);
                Lab(r, names[i], on ? _tabOn : _tabOff);
            }
            if (Btn(r))
                _cardAct = i;
        }
        y += 30f;
    }

    private void CardRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 28f, 30f))
            return;
        var r = Ui.R(x, y, w, 28f);
        bool on = pc.PlayerId == _cardPid;
        if (on)
            Skin.Lit(r, 10);
        else
            HoverFill(r);

        DrawColorDot(Ui.R(r.m_XMin + 7f, r.m_YMin + 8f, 13f, 13f), pc, 3);
        if (NocturneStyle.Painting)
        {
            bool isMe = pc == PlayerControl.LocalPlayer;
            GUIStyle nameStyle = on ? _rowSel : _rowName;
            string nm = NameOf(pc);
            float textWidth = r.m_Width - 32f;
            if (isMe)
            {
                string tag = NocturneText.T("это ты", "you");
                float tagWidth = nameStyle.CalcSize(new GUIContent(tag)).x + 2f;
                float nameWidth = Ui.Max(0f, textWidth - tagWidth - 8f);
                float shownWidth = Ui.Min(nameStyle.CalcSize(new GUIContent(nm)).x, nameWidth);
                GUI.BeginGroup(Ui.R(r.m_XMin + 28f, r.m_YMin, nameWidth, r.m_Height));
                NocturneStyle.Flush();
                GUI.Label(Ui.R(0f, 0f, nameWidth, r.m_Height), nm, nameStyle);
                GUI.EndGroup();
                Lab(Ui.R(r.m_XMin + 28f + shownWidth + 8f, r.m_YMin - 1f, tagWidth, r.m_Height), "<color=#8A94AC>" + tag + "</color>", nameStyle);
            }
            else
                Lab(Ui.R(r.m_XMin + 28f, r.m_YMin, textWidth, r.m_Height), nm, nameStyle);
        }
        if (Btn(r))
        {
            _cardPid = pc.PlayerId;
            NocturneMouseTools.Select(pc);
        }
        y += 30f;
    }

    private void CardActs(float x, ref float y, float w, PlayerControl pc)
    {
        float bw = (w - 16f) / 3f;
        byte pid = pc.PlayerId;

        bool watch = NocturneFollow.IsTarget(pid);
        if (CardBtn(x, y, bw, 0, watch ? NocturneText.T("СТОП", "STOP") : NocturneText.T("СЛЕДИТЬ", "WATCH"), watch ? CGold : CBlue))
            NocturneToast.Push(NocturneText.T("Слежка", "Watch"), NocturneFollow.Toggle(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 1, NocturneText.T("ЗРЕНИЕ", "VISION"), NocturneBlind.IsDark(pid) || NocturneBlind.IsBright(pid) ? CGold : CGray))
            NocturneToast.Push(NocturneText.T("Зрение", "Vision"), NocturneBlind.Cycle(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 2, NocturneText.T("ШЕПНУТЬ", "WHISPER"), CBlue))
            NocturneWhisper.Prefill(pid.ToString());
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("ЩИТ", "SHIELD"), NocturneStyle.Current.Accent))
            NocturneToast.Push(NocturneText.T("Щит", "Shield"), NocturneShield.Give(pc), 2.2f, NocturneNotifyKind.Info);
        bool god = NocturneGodMode.IsGranted(pid);
        if (CardBtn(x, y, bw, 1, god ? NocturneText.T("СНЯТЬ", "UNGOD") : NocturneText.T("БЕСС.", "GOD"), god ? CGold : CGray))
            NocturneToast.Push(NocturneText.T("Бессмертие", "Immortality"), NocturneGodMode.Toggle(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 2, NocturneText.T("В ВЕНТ", "TO VENT"), CBlue))
            NocturneToast.Push(NocturneText.T("Вент-ТП", "Vent TP"), NocturneVentTp.Send(pc, NocturneVentTp.Vent), 2.2f, NocturneNotifyKind.Info);
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("ВЕНТ-КИК", "VENT KICK"), CPurple))
            NocturneToast.Push(NocturneText.T("Венты", "Vents"), NocturneVentKick.Kick(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 1, NocturneText.T("ВЫБИТЬ", "BOOT"), CPurple))
            NocturneToast.Push(NocturneText.T("Венты", "Vents"), NocturneVentTp.BootOnly(pc, NocturneVentTp.Vent), 2.2f, NocturneNotifyKind.Info);
        bool marked = NocturneVentKick.IsSelected(pid);
        if (CardBtn(x, y, bw, 2, marked ? NocturneText.T("ОТМЕЧЕН", "MARKED") : NocturneText.T("ОТМЕТИТЬ", "MARK"), marked ? CGold : CGray))
            NocturneVentKick.ToggleSelect(pid);
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("КИК ОТМ.", "KICK MARKED") + " " + NocturneVentKick.SelectedCount, CPurple))
            NocturneToast.Push(NocturneText.T("Венты", "Vents"), NocturneVentKick.KickSelected(), 2.2f, NocturneNotifyKind.Info);
        bool jail = NocturneJail.IsTarget(pid);
        if (CardBtn(x, y, bw, 1, NocturneText.T("ТЮРЬМА", "JAIL"), jail ? CGold : CGray))
            NocturneJail.ToggleTarget(pid);
        bool petting = NocturnePet.IsTarget(pid);
        if (CardBtn(x, y, bw, 2, NocturneText.T("ГЛАДИТЬ", "PET"), petting ? CGold : CBlue))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), petting ? NocturnePet.Stop2() : NocturnePet.Grab(pc), 2.2f, NocturneNotifyKind.Info);
        y += 30f;

        bool chasing = NocturnePet.IsFollow(pid);
        if (CardBtn(x, y, bw, 0, NocturneText.T("ПЁС ЗА", "PET CHASE"), chasing ? CGold : CBlue))
            NocturneToast.Push(NocturneText.T("Пет", "Pet"), chasing ? NocturnePet.Stop2() : NocturnePet.Chase(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 1, NocturneText.T("ТАСКИ+", "TASKS+"), CGray))
            NocturneToast.Push(NocturneText.T("Таски", "Tasks"), TaskTools.Flood(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 2, NocturneText.T("ТАСКИ−", "TASKS−"), CGray))
            NocturneToast.Push(NocturneText.T("Таски", "Tasks"), TaskTools.Clear(pc), 2.2f, NocturneNotifyKind.Info);
        y += 30f;

        bool dragging = DragPlayer.IsTarget(pid);
        if (CardBtn(x, y, bw, 1, dragging ? NocturneText.T("ОТПУСТИТЬ", "RELEASE") : NocturneText.T("ТАЩИТЬ", "DRAG"), dragging ? CGold : CBlue))
            NocturneToast.Push(NocturneText.T("Перетаскивание", "Drag"), DragPlayer.Toggle(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 0, NocturneText.T("НОРМА", "NORMAL"), CGray))
            NocturneToast.Push(NocturneText.T("Таски", "Tasks"), TaskTools.Normal(pc), 2.2f, NocturneNotifyKind.Info);
        y += 30f;
    }

    private void CardLook(float x, ref float y, float w, PlayerControl pc)
    {
        float bw = (w - 16f) / 3f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("МОРФ→Я", "MORPH→ME"), CPurple))
            NocturneToast.Push(NocturneText.T("Морф", "Morph"), NocturneMorph.Into(pc, PlayerControl.LocalPlayer), 2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 1, NocturneText.T("ОБЛИК→Я", "LOOK→ME"), CPurple))
        {
            NocturneOutfitApplier.Borrow(pc);
            NocturneToast.Push(NocturneText.T("Облик", "Look"), NocturneText.T("Скопирован.", "Copied."), 2f, NocturneNotifyKind.Success);
        }
        if (CardBtn(x, y, bw, 2, NocturneText.T("РАНДОМ", "RANDOM"), CGray))
            NocturneToast.Push(NocturneText.T("Облик", "Look"), NocturneOutfits.Randomize(pc), 2f, NocturneNotifyKind.Info);
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("ВЕРНУТЬ", "RESTORE"), NocturneOutfitApplier.Borrowed ? CGold : CGray))
        {
            NocturneOutfitApplier.Restore();
            NocturneToast.Push(NocturneText.T("Облик", "Look"), NocturneText.T("Возвращён.", "Restored."), 2f, NocturneNotifyKind.Info);
        }
        if (CardBtn(x, y, bw, 1, NocturneText.T("КЛОН", "CLONE"), CBlue))
            NocturneToast.Push(NocturneText.T("Клон", "Clone"), NocturneTwins.CloneOf(pc), 2.2f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 2, NocturneText.T("ИСЧЕЗ", "VANISH"), CBlue))
        {
            PhantomPoof.Vanish(pc);
            NocturneToast.Push(NocturneText.T("Фантом", "Phantom"), NocturneText.T("Исчез.", "Vanished."), 2f, NocturneNotifyKind.Info);
        }
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("ЦВЕТ", "COLOR"), CPurple))
        {
            int cn = Palette.PlayerColors != null ? Palette.PlayerColors.Length : 12;
            NocturneOutfits.SetColor(pc, UnityEngine.Random.Range(0, cn));
            NocturneToast.Push(NocturneText.T("Облик", "Look"), NocturneText.T("Цвет сменён.", "Color changed."), 2f, NocturneNotifyKind.Info);
        }
        if (CardBtn(x, y, bw, 1, NocturneText.T("ПОЯВИТЬ", "APPEAR"), CBlue))
        {
            PhantomPoof.Appear(pc);
            NocturneToast.Push(NocturneText.T("Фантом", "Phantom"), NocturneText.T("Появился.", "Appeared."), 2f, NocturneNotifyKind.Info);
        }
        if (CardBtn(x, y, bw, 2, NocturneText.T("ЗАРЯД", "CHARGE"), CGray))
        {
            PhantomPoof.Charge(pc);
            NocturneToast.Push(NocturneText.T("Фантом", "Phantom"), NocturneText.T("Заряжен.", "Charged."), 2f, NocturneNotifyKind.Info);
        }
        y += 30f;
    }

    private void CardLobbyNameColor(float x, ref float y, float w, PlayerControl pc)
    {
        float bw = (w - 16f) / 3f;
        Lab(Ui.R(x + 2f, y, w - 2f, 24f), NocturneText.T("Цвет ника", "Name color"), _rowLabel);
        y += 30f;
        var palette = LobbyNameColors.Palette;
        for (int i = 0; i < palette.Length; i++)
        {
            var (ru, en, tint) = palette[i];
            if (CardBtn(x, y, bw, i % 3, NocturneText.T(ru, en), tint))
                LobbyNameColors.Set(pc, tint);
            if (i % 3 == 2) y += 30f;
        }
        if (CardBtn(x, y, bw, palette.Length % 3, NocturneText.T("СБРОС", "RESET"), CGray))
            LobbyNameColors.Reset(pc);
        y += 30f;
    }

    private void CardAttack(float x, ref float y, float w, PlayerControl pc)
    {
        float bw = (w - 16f) / 3f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("УБИТЬ", "KILL"), CRed))
            NocturneToast.Push(NocturneText.T("Убийство", "Kill"), NocturneKillTools.KillOne(pc), 2.2f, NocturneNotifyKind.Warning);
        if (CardBtn(x, y, bw, 1, NocturneText.T("ТЕЛЕКИЛЛ", "TELEKILL"), CRed))
            NocturneToast.Push(NocturneText.T("Убийство", "Kill"), NocturneKillTools.Telekill(pc), 2.2f, NocturneNotifyKind.Warning);
        if (CardBtn(x, y, bw, 2, NocturneText.T("ЭНДЕР", "ENDER"), CRed))
            NocturneToast.Push(NocturneText.T("Эндермен", "Enderman"), NocturneEnderman.Kill(pc), 2.2f, NocturneNotifyKind.Warning);
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("ВЫКИНУТЬ", "EJECT"), CRed))
            NocturneToast.Push(NocturneText.T("Выброс", "Eject"), NocturneMeetingTools.Eject(pc), 2.5f, NocturneNotifyKind.Warning);
        if (CardBtn(x, y, bw, 1, NocturneText.T("РЕПОРТ", "REPORT"), COrange))
            NocturneToast.Push(NocturneText.T("Собрание", "Meeting"), NocturneMeetingTools.RequestMeeting(PlayerControl.LocalPlayer, pc.Data), 2.5f, NocturneNotifyKind.Info);
        if (CardBtn(x, y, bw, 2, NocturneText.T("ЦИКЛ×3", "LOOP×3"), CRed))
            NocturneToast.Push(NocturneText.T("Пранк", "Prank"), NocturneLobbyPranks.MurderLoop(pc, 3), 2.5f, NocturneNotifyKind.Warning);
        y += 30f;
    }

    private void CardMod(float x, ref float y, float w, PlayerControl pc, InnerNetClient net, ClientData c)
    {
        float bw = (w - 16f) / 3f;
        string mfc = NocturneColorReservations.Fc(pc);

        bool muted = NocturneMuteList.IsMuted(mfc);
        if (CardBtn(x, y, bw, 0, NocturneText.T("МУТ", "MUTE"), muted ? CRed : CGray))
            NocturneMuteList.Toggle(mfc);
        if (CardBtn(x, y, bw, 1, NocturneText.T("КИК", "KICK"), COrange))
        {
            if (c != null && net != null)
                NocturneAccess.Kick(net, c.Id, false);
            else
                NoClientToast();
        }
        y += 30f;

        if (CardBtn(x, y, bw, 0, NocturneText.T("НИК-БАН", "NICK BAN"), COrange))
        {
            if (c != null && net != null)
                NocturneAccess.NickBanClient(net, c);
            else
                NoClientToast();
        }
        if (CardBtn(x, y, bw, 1, NocturneText.T("БАН", "BAN"), CRed))
        {
            if (c != null && net != null)
                NocturneAccess.BanClient(net, c);
            else
                NoClientToast();
        }
        if (CardBtn(x, y, bw, 2, NocturneText.T("ВАЙТ", "WHITE"), NocturneStyle.Current.Accent))
        {
            if (c != null)
                NocturneAccess.WhiteClient(c);
            else
                NoClientToast();
        }
        y += 30f;
    }

    private void LiveRefresh(PlayerControl pc, ClientData c)
    {
        float now = NocturneStyle.Now;
        if (pc.PlayerId == _livePid && now - _liveAt < 0.4f)
            return;

        _livePid = pc.PlayerId;
        _liveAt = now;
        _liveSeen = "—";
        if (c != null && NocturneNameHistory.KnownBefore(c, out string since, out string knownNick))
            _liveSeen = since + (knownNick.Length > 0 && knownNick != (pc.Data != null ? pc.Data.PlayerName : string.Empty) ? " · " + knownNick : string.Empty);

        _liveFc = c != null ? (c.FriendCode ?? string.Empty).Trim() : NocturneColorReservations.Fc(pc);
        _livePuid = c != null ? (c.ProductUserId ?? string.Empty).Trim() : string.Empty;
        _livePuidShort = _livePuid.Length > 12 ? _livePuid.Substring(0, 11) + "…" : (_livePuid.Length > 0 ? _livePuid : "—");
        _liveLvl = c != null ? Patches.NocturneJoinLevels.Display(c) : Patches.NocturneJoinLevels.Display(pc);
        _livePlat = string.Empty;
        if (c != null && c.PlatformData != null)
        {
            _livePlat = Plat(c.PlatformData.Platform);
            string raw = NocturneAccess.SafePlatform(c);
            if (raw.Length > 0 && raw != _livePlat && raw != "TESTNAME")
                _livePlat = _livePlat.Length > 0 ? _livePlat + " · " + raw : raw;
        }

        _liveIds = c != null ? pc.PlayerId + " · " + c.Id : pc.PlayerId.ToString();
        _liveMod = ModHandshake.ModOf(pc.OwnerId) ?? ForeignMods.Name(pc.OwnerId);
        _liveNickN = NocturneNameHistory.KnownNickCount(pc);
        _liveNicks = (_liveNickN > 0 ? _liveNickN : 1).ToString();

        _liveSt = string.Empty;
        if (NocturneAccess.IsBanned(_liveFc, _livePuid))
            _liveSt = NocturneText.T("в бане", "banned");
        else if (NocturneAccess.IsWhite(_liveFc, _livePuid))
            _liveSt = NocturneText.T("вайтлист", "whitelist");
        if (NocturneMuteList.IsMuted(_liveFc))
            _liveSt = _liveSt.Length > 0 ? _liveSt + " · " + NocturneText.T("мут", "muted") : NocturneText.T("мут", "muted");
    }

    private void LobbyHistoryCard(float x, ref float y, float w)
    {
        IReadOnlyList<LobbyRow> rows = LobbyHistory.Entries;
        int n = Ui.Min(rows.Count, LobbyHistShown);
        float body = 30f + (n > 0 ? n * 44f : 26f);

        Rect b = Card(x, ref y, w, NocturneText.T("История лобби", "Lobby history"), body, true, rows.Count);
        if (Hid(b))
            return;
        float by = b.m_YMin;

        if (SmallButton(Ui.R(b.m_XMin + b.m_Width - 96f, by, 92f, 24f), NocturneText.T("ОЧИСТИТЬ", "CLEAR"), CRed))
            LobbyHistory.Clear();
        Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 104f, 24f), NocturneText.T("Где играл: код, хост, карта.", "Where you played: code, host, map."), _muted);
        by += 30f;

        if (n == 0)
        {
            Lab(Ui.R(b.m_XMin + 2f, by, b.m_Width - 2f, 24f), NocturneText.T("Пусто.", "Empty."), _muted);
            return;
        }

        for (int i = 0; i < n; i++)
            LobbyHistRow(b.m_XMin, ref by, b.m_Width, rows[i]);
    }

    [HideFromIl2Cpp]
    private void LobbyHistRow(float x, ref float y, float w, LobbyRow r)
    {
        if (RowCull(ref y, 42f, 44f))
            return;

        var box = Ui.R(x, y, w, 42f);
        HoverFill(box);

        if (NocturneStyle.Painting)
        {
            if (!RowLine(r, 0, out string head))
                _rowLines[(r, 0)] = head = $"<b>{r.Code}</b>   <color=#8A94AC><size=11>{r.When}</size></color>";
            if (!RowLine(r, 1, out string info))
                _rowLines[(r, 1)] = info = r.Host + " · " + r.Map + " · " + r.Players + NocturneText.T(" игр.", " ppl") + " · " + r.Region + (r.Public ? NocturneText.T(" · публ.", " · public") : string.Empty);
            Lab(Ui.R(box.m_XMin + 8f, box.m_YMin + 1f, box.m_Width - 190f, 22f), head, _rowName);
            Lab(Ui.R(box.m_XMin + 8f, box.m_YMin + 21f, box.m_Width - 190f, 20f), info, _rowInfo);
        }

        float by = box.m_YMin + (box.m_Height - 24f) / 2f;
        if (SmallButton(Ui.R(Ui.Right(box) - 176f, by, 84f, 24f), NocturneText.T("КОПИЯ", "COPY"), CGray))
        {
            GUIUtility.systemCopyBuffer = r.Code;
            NocturneToast.Push(NocturneText.T("Лобби", "Lobby"), NocturneText.T("Код скопирован.", "Code copied."), 2f, NocturneNotifyKind.Success);
        }
        if (SmallButton(Ui.R(Ui.Right(box) - 88f, by, 84f, 24f), NocturneText.T("ЗАЙТИ", "JOIN"), NocturneStyle.Current.Accent))
            LobbyHistory.Rejoin(r);

        y += 44f;
    }

    private void CardKvCopy(float x, ref float y, float w, string label, string value, string copy, float split = 0.4f)
    {
        var r = Ui.R(x, y, w, 24f);
        bool can = !string.IsNullOrEmpty(copy);

        if (NocturneStyle.Painting)
        {
            float since = NocturneStyle.Now - _copyFlash;
            if (_copyRow == label && since < 0.45f)
                NocturneStyle.FillRounded(r, Pane.A(NocturneStyle.Current.Accent, 0.3f * (1f - since / 0.45f)), 6);
            else if (can && Ui.In(r, NocturneStyle.Mouse))
                NocturneStyle.FillRounded(r, Pane.A(Ui.White, 0.05f), 6);
        }

        Lab(Ui.R(x + 2f, y, w * split, 24f), label, _muted);
        Lab(Ui.R(x + w * split, y, w * (1f - split) - 2f, 24f), value, _cardVal);

        if (can && Btn(r))
        {
            GUIUtility.systemCopyBuffer = copy;
            _copyFlash = NocturneStyle.Now;
            _copyRow = label;
            NocturneToast.Push(label, NocturneText.T("Скопирован.", "Copied."), 2f, NocturneNotifyKind.Success);
        }

        y += 26f;
    }

    private void CardKv(float x, ref float y, float w, string label, string value)
    {
        Lab(Ui.R(x + 2f, y, w * 0.4f, 24f), label, _muted);
        Lab(Ui.R(x + w * 0.4f, y, w * 0.6f - 2f, 24f), value, _cardVal);
        y += 26f;
    }

    private void CardInfo(float x, ref float y, float w, PlayerControl pc, ClientData c)
    {
        LiveRefresh(pc, c);
        string name = NameOf(pc);

        CardKv(x, ref y, w, NocturneText.T("Ник", "Name"), name);
        CardKv(x, ref y, w, "ID", _liveIds);
        CardKvCopy(x, ref y, w, NocturneText.T("Френдкод", "Friend code"), _liveFc.Length > 0 ? _liveFc : "—", _liveFc);

        Lab(Ui.R(x + 2f, y, w * 0.3f, 24f), "PUID", _muted);
        Lab(Ui.R(x + w * 0.3f, y, w * 0.7f - 42f, 24f), _livePuidShort, _cardVal);
        if (_livePuid.Length > 0 && SmallButton(Ui.R(x + w - 38f, y, 38f, 24f), NocturneText.T("КОП", "COPY"), CGray))
        {
            GUIUtility.systemCopyBuffer = _livePuid;
            NocturneToast.Push("PUID", NocturneText.T("Скопирован.", "Copied."), 2f, NocturneNotifyKind.Success);
        }
        y += 26f;

        CardKv(x, ref y, w, NocturneText.T("Уровень", "Level"), _liveLvl);
        CardKv(x, ref y, w, NocturneText.T("Платформа", "Platform"), _livePlat.Length > 0 ? _livePlat : "—");

        CardKv(x, ref y, w, "Mod Client", _liveMod != null ? _liveMod : NocturneText.T("нет", "no"));
        CardKv(x, ref y, w, NocturneText.T("Ники · ВК", "Nicks · VK"), _liveNicks);
        CardKv(x, ref y, w, NocturneText.T("Знаком", "Seen before"), _liveSeen);
        CardKv(x, ref y, w, NocturneText.T("Статус", "Status"), _liveSt.Length > 0 ? _liveSt : "—");

        y += 2f;
        if (SmallButton(Ui.R(x + 2f, y, w - 4f, 24f), NocturneText.T("КОПИРОВАТЬ ВСЁ", "COPY ALL"), CBlue))
            CopyCard(name, _liveIds, _liveFc, _livePuid, _liveLvl, _livePlat, _liveMod, _liveNickN, _liveSt);
        y += 26f;
    }

    private void CopyCard(string name, string ids, string fc, string puid, string lvl, string plat, string mod, int nicks, string st)
    {
        string txt = NocturneText.T("Ник", "Name") + ": " + name + "\n"
            + "ID: " + ids + "\n"
            + NocturneText.T("Френдкод", "Friend code") + ": " + (fc.Length > 0 ? fc : "—") + "\n"
            + "PUID: " + (puid.Length > 0 ? puid : "—") + "\n"
            + NocturneText.T("Уровень", "Level") + ": " + lvl + "\n"
            + NocturneText.T("Платформа", "Platform") + ": " + (plat.Length > 0 ? plat : "—") + "\n"
            + "Mod Client: " + (mod != null ? mod : NocturneText.T("нет", "no")) + "\n"
            + NocturneText.T("Ники", "Nicks") + ": " + (nicks > 0 ? nicks : 1) + "\n"
            + NocturneText.T("Знаком", "Seen before") + ": " + _liveSeen + "\n"
            + NocturneText.T("Статус", "Status") + ": " + (st.Length > 0 ? st : "—");

        GUIUtility.systemCopyBuffer = txt;
        NocturneToast.Push(NocturneText.T("Карточка", "Card"), NocturneText.T("Инфо скопировано.", "Info copied."), 2f, NocturneNotifyKind.Success);
    }

    private static void NoClientToast()
    {
        NocturneToast.Push(NocturneText.T("Игрок", "Player"), NocturneText.T("Нет данных клиента.", "No client data."), 2.2f, NocturneNotifyKind.Warning);
    }

    private void OutfitPickRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 110f, r.m_Height), NameOf(pc), _rowName);
        if (SmallButton(Ui.R(Ui.Right(r) - 100f, r.m_YMin + 3f, 96f, 24f), NocturneText.T("ВЗЯТЬ", "TAKE"), NocturneStyle.Current.Accent))
        {
            ConfigEntry<string> slot = _outfitPickSlot >= 0 && _outfitPickSlot < NocturneConfig.FavoriteOutfits.Length ? NocturneConfig.FavoriteOutfits[_outfitPickSlot] : null;
            string cap = NocturneOutfits.Capture(pc);
            if (slot != null && cap.Length > 0)
            {
                slot.Value = cap;
                NocturneToast.Push(NocturneText.T("Образ", "Outfit"), NocturneText.T($"Слот {_outfitPickSlot + 1}: {(NameOf(pc))}", $"Slot {_outfitPickSlot + 1}: {(NameOf(pc))}"), 2f, NocturneNotifyKind.Success);
            }
            else
                NocturneToast.Push(NocturneText.T("Образ", "Outfit"), NocturneText.T("не вышло", "failed"), 1.8f, NocturneNotifyKind.Warning);
            _outfitPickSlot = -1;
        }
        y += 32f;
    }

    private void QuickOutfitRow(float x, ref float y, float w, PlayerControl pc)
    {
        if (RowCull(ref y, 30f, 32f))
            return;
        var r = Ui.R(x, y, w, 30f);
        HoverFill(r);
        DrawColorDot(Ui.R(r.m_XMin + 6f, r.m_YMin + 9f, 12f, 12f), pc);
        Lab(Ui.R(r.m_XMin + 26f, r.m_YMin, r.m_Width - 110f, r.m_Height), NameOf(pc), _rowName);
        if (SmallButton(Ui.R(Ui.Right(r) - 100f, r.m_YMin + 3f, 96f, 24f), NocturneText.T("ВЗЯТЬ", "TAKE"), NocturneStyle.Current.Accent))
        {
            NocturneOutfitApplier.Borrow(pc);
            NocturneToast.Push(NocturneText.T("Образ", "Outfit"), NocturneText.T($"надет: {(NameOf(pc))}", $"applied: {(NameOf(pc))}"), 2f, NocturneNotifyKind.Success);
        }
        y += 32f;
    }
}
