using UnityEngine;

namespace Nocturne;

public sealed partial class NocturneMenu
{
    private static readonly string[] _photoBadges = { "1", "2", "3" };

    private void SpiritPhotoCard(float x, ref float y, float w)
    {
        SpiritPhotos.Scan();
        int count = SpiritPhotos.Count;
        const float gap = 6f;
        float inner = CardW(w) - 20f;
        float cell = Ui.Min(52f, inner);
        int cols = Ui.Max(1, (int)((inner + gap) / (cell + gap)));
        int rows = (count + cols - 1) / cols;
        float body = count == 0 ? 30f : 74f + rows * (cell + gap);
        Rect b = Card(x, ref y, w, NocturneText.T("Инфлюэнсер: выбор фото", "Spirit Guide: photo picker"), body);
        if (b.m_YMin == -20000f || Cull(b.m_YMin, b.m_Height)) return;

        if (count == 0)
        {
            Lab(Ui.R(b.m_XMin, b.m_YMin, b.m_Width, 24f),
                NocturneText.T("Открой панель Инфлюэнсера.", "Open the Spirit Guide panel."), _muted);
            return;
        }

        Lab(Ui.R(b.m_XMin, b.m_YMin, b.m_Width, 38f),
            NocturneText.T("Выбери до трёх фото.\nОткрой панель роли заново.", "Pick up to three photos.\nReopen the role panel."), _mutedClip);
        float top = b.m_YMin + 40f;
        NocturnePalette p = NocturneStyle.Current;
        for (int i = 0; i < count; i++)
        {
            float ty = top + i / cols * (cell + gap);
            if (Cull(ty, cell)) continue;
            Rect tile = Ui.R(b.m_XMin + i % cols * (cell + gap), ty, cell, cell);
            int order = SpiritPhotos.PickOrder(i);
            if (NocturneStyle.Painting)
            {
                NocturneStyle.FillRounded(tile, order >= 0 ? Pane.A(p.Accent, 0.22f) : Pane.A(Ui.White, Ui.In(tile, M) ? 0.12f : 0.06f), 8);
                Texture2D tex = SpiritPhotos.Thumb(i);
                if (tex == null)
                    Lab(tile, SpiritPhotos.Label(i), _centerMuted);
                else
                {
                    float scale = (cell - 8f) / Ui.Max(tex.width, tex.height);
                    float tw = tex.width * scale;
                    float th = tex.height * scale;
                    NocturneStyle.DrawTex(Ui.R(tile.m_XMin + (cell - tw) * 0.5f, ty + (cell - th) * 0.5f, tw, th), tex);
                }
                if (order >= 0)
                {
                    NocturneStyle.StrokeRounded(tile, p.Accent, 8, 2);
                    Rect badge = Ui.R(tile.m_XMin + 3f, ty + 3f, 17f, 17f);
                    NocturneStyle.FillRounded(badge, p.Accent, 6);
                    Lab(badge, _photoBadges[order], _centerMuted);
                }
            }
            if (GUI.Button(tile, NocturneStyle.Blank, GUIStyle.none))
                SpiritPhotos.Toggle(i);
        }

        top += rows * (cell + gap);
        if (SpiritPhotos.PickCount == 0)
            Lab(Ui.R(b.m_XMin, top, b.m_Width, 26f), NocturneText.T("Сейчас: случайные фото", "Current selection: random"), _muted);
        else if (SmallButton(Ui.R(b.m_XMin, top, b.m_Width, 26f), NocturneText.T("ВЕРНУТЬ СЛУЧАЙНЫЕ ФОТО", "RESTORE RANDOM PHOTOS"), p.Accent))
            SpiritPhotos.Clear();
    }
}
