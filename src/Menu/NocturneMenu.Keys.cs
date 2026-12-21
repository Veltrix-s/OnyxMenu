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
    private void KeyRow(float x, ref float y, float w, string label, ConfigEntry<KeyCode> entry)
    {
        if (entry == null)
        {
            y += RowH;
            return;
        }
        string fk = FavKey(entry);
        var kit = FavReg(fk, FavKind.Key);
        if (kit != null)
        {
            kit.Label = label;
            kit.K = entry;
        }
        if (Cull(y, RowH))
        {
            y += RowH;
            return;
        }
        FavRow(Ui.R(x, y, w, RowH - 4f), fk);
        NocturnePalette p = NocturneStyle.Current;
        var r = Ui.R(x, y, w, RowH - 4f);
        HoverFill(r);
        bool listening = _rebinding && ReferenceEquals(_rebindTarget, entry);
        int chord = NocturneKeys.Mod(entry);
        float bw = chord >= NocturneKeys.CtrlShift ? 188f : listening || chord != NocturneKeys.NoMod ? 138f : 96f;
        bool canClear = !listening && entry.Value != KeyCode.None && entry != NocturneConfig.MenuKey;
        float labW = r.m_Width - bw - 20f - (canClear ? 26f : 0f);
        Lab(Ui.R(r.m_XMin + 12f, r.m_YMin, Ui.Max(40f, labW), r.m_Height), label, _rowLabel);

        var badge = Ui.R(Ui.Right(r) - bw - 4f, r.m_YMin + (r.m_Height - 24f) / 2f, bw, 24f);
        if (listening)
            Skin.Grad(badge, 12);
        else
            Skin.Glass(badge, 12);
        if (NocturneStyle.Painting)
        {
            Tc(_keyBadge, listening ? Rgb(26, 11, 20) : p.Text);
            string shown = KeyDisp(entry);
            if (listening)
            {
                int held = NocturneKeys.Pressed();
                shown = held == NocturneKeys.NoMod ? NocturneText.T("Клавиша или мышь…", "Key or mouse…") : NocturneKeys.Prefix(held) + "…";
            }
            Lab(badge, shown, _keyBadge);
        }

        Event e = NocturneStyle.Ev;

        if (canClear)
        {
            var del = Ui.R(badge.m_XMin - 26f, badge.m_YMin, 22f, 24f);
            bool dh = e != null && Ui.In(del, NocturneStyle.Mouse);
            NocturneStyle.FillRounded(del, dh ? Pane.A(Ui.C(0.9f, 0.3f, 0.3f, 1f), 0.30f) : Pane.A(Ui.White, 0.06f), 6);
            NocturneIcons.Draw(NocturneIcon.Trash, Ui.R(del.m_XMin + 5f, del.m_YMin + 5f, 14f, 14f), dh ? Ui.C(0.95f, 0.5f, 0.5f, 1f) : Pane.A(p.Muted, 0.9f));
            if (Btn(del))
            {
                NocturneKeys.SetMod(entry, NocturneKeys.NoMod);
                entry.Value = KeyCode.None;
                EndRebind();
            }
        }

        bool rightClear = e != null && NocturneStyle.Is(EventType.MouseDown) && e.button == 1 && Ui.In(badge, NocturneStyle.Mouse) && entry != NocturneConfig.MenuKey;
        bool clicked = Btn(badge) && (e == null || e.button == 0);
        if (rightClear)
        {
            NocturneKeys.SetMod(entry, NocturneKeys.NoMod);
            entry.Value = KeyCode.None;
            EndRebind();
            e.Use();
        }
        else if (clicked)
        {
            EndRebind();
            if (!listening)
            {
                _rebinding = true;
                _rebindTarget = entry;
                Rebinding = true;
            }
        }
        y += RowH;
        Skin.Hair(x, y - 2f, w);
    }

    private void EndRebind()
    {
        _rebinding = false;
        _rebindTarget = null;
        Rebinding = false;
        _modSeen = 0;
    }

    [HideFromIl2Cpp]
    private void Bind(KeyCode key, int chord)
    {
        NocturneKeys.SetMod(_rebindTarget, chord);
        _rebindTarget.Value = key;
        EndRebind();
    }

    [HideFromIl2Cpp]
    private KeyCode PollRebind()
    {
        for (KeyCode k = KeyCode.Mouse2; k <= KeyCode.Mouse6; k++)
        {
            if (Input.GetKeyDown(k))
                return k;
        }

        KeyCode[] mods = NocturneKeys.ModKeys;
        for (int i = 0; i < mods.Length; i++)
        {
            if (Input.GetKeyDown(mods[i]))
                _modSeen |= 1 << i;
        }

        bool held = false;
        for (int i = 0; i < mods.Length; i++)
        {
            if (Input.GetKeyUp(mods[i]) && _modSeen == 1 << i)
                return mods[i];
            held |= Input.GetKey(mods[i]);
        }
        if (!held)
            _modSeen = 0;
        return KeyCode.None;
    }

    private void HandleRebindCapture()
    {
        Rebinding = _rebinding;
        if (!_rebinding || _rebindTarget == null)
            return;

        KeyCode special = PollRebind();
        if (special != KeyCode.None)
        {
            Bind(special, NocturneKeys.IsModKey(special) ? NocturneKeys.NoMod : NocturneKeys.Pressed());
            return;
        }

        Event e = NocturneStyle.Ev;
        if (e == null || !NocturneStyle.Is(EventType.KeyDown))
            return;
        KeyCode kc = e.keyCode;
        if (kc == KeyCode.Escape)
            EndRebind();
        else if (NocturneKeys.IsModKey(kc))
            return;
        else if (kc != KeyCode.None)
            Bind(kc, NocturneKeys.Pressed());
        e.Use();
    }

    private static string KeyStr(KeyCode k)
    {
        if (!_keyStr.TryGetValue(k, out string s))
        {
            s = NocturneKeys.Name(k);
            _keyStr[k] = s;
        }
        return s;
    }
}
