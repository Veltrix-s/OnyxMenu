using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Nocturne;

internal static class CloneTetris
{
    private const int Width = 10;
    private const int Height = 20;
    private const float Cell = 0.42f;
    private static readonly int[,,] Shapes =
    {
        { {0,1},{1,1},{2,1},{3,1} },
        { {1,0},{2,0},{1,1},{2,1} },
        { {1,0},{0,1},{1,1},{2,1} },
        { {1,0},{2,0},{0,1},{1,1} },
        { {0,0},{1,0},{1,1},{2,1} },
        { {0,0},{0,1},{1,1},{2,1} },
        { {2,0},{0,1},{1,1},{2,1} }
    };
    private static readonly Color[] Colors =
    {
        new Color(0.1f, 0.9f, 1f), new Color(1f, 0.85f, 0.1f),
        new Color(0.75f, 0.2f, 0.95f), new Color(0.2f, 0.9f, 0.3f),
        new Color(1f, 0.2f, 0.25f), new Color(0.2f, 0.4f, 1f),
        new Color(1f, 0.5f, 0.1f)
    };
    private static readonly int[,] Board = new int[Width, Height];
    private static readonly List<GameObject> Blocks = new List<GameObject>(Width * Height + 4);
    private static readonly int[] Bag = new int[7];
    private static readonly System.Random Rng = new System.Random();
    private static int _bagIndex = 7;
    private static int _piece, _next, _rotation, _x, _y, _score, _lines;
    private static float _fall, _repeatAt;
    private static KeyCode _held;
    private static Vector3 _origin;
    private static GameObject _frame;
    private static Texture2D _frameTexture;
    private static Sprite _frameSprite;
    private static Color _frameAccent;
    private static bool _gameOver;
    private static bool _dirty;

    internal static bool Active { get; private set; }

    internal static string Toggle()
    {
        if (Active)
        {
            Stop();
            return NocturneText.T("Тетрис остановлен", "Tetris stopped");
        }
        if (LobbyBehaviour.Instance == null || PlayerControl.LocalPlayer == null || NocturneLobbyClones.Instance == null)
            return NocturneText.T("Доступно только в лобби", "Available in lobby only");

        Array.Clear(Board, 0, Board.Length);
        _score = 0;
        _lines = 0;
        _bagIndex = 7;
        _gameOver = false;
        _held = KeyCode.None;
        Vector3 p = PlayerControl.LocalPlayer.transform.position;
        _origin = new Vector3(p.x - Cell * 4.5f, p.y - Cell * 9.5f, -0.5f);
        CreateFrame();
        Active = true;
        _next = TakePiece();
        Spawn();
        return NocturneText.T("Закрой меню: J/L, I, K, пробел; R — заново", "Close menu: J/L, I, K, Space; R to restart");
    }

    internal static void Stop()
    {
        Active = false;
        for (int i = 0; i < Blocks.Count; i++)
            if (Blocks[i] != null) Object.Destroy(Blocks[i]);
        Blocks.Clear();
        if (_frame != null) Object.Destroy(_frame);
        if (_frameSprite != null) Object.Destroy(_frameSprite);
        if (_frameTexture != null) Object.Destroy(_frameTexture);
        _frame = null;
        _frameSprite = null;
        _frameTexture = null;
    }

    private static void CreateFrame()
    {
        const int unit = 20;
        const int margin = 16;
        int width = Width * unit + margin * 2;
        int height = Height * unit + margin * 2;
        Color32[] pixels = new Color32[width * height];
        Color32 outer = new Color32(9, 14, 24, 245);
        _frameAccent = NocturneStyle.Current.Accent;
        Color32 bevel = Color.Lerp(new Color(0.08f, 0.1f, 0.14f, 1f), _frameAccent, 0.2f);
        Color32 trim = Color.Lerp(new Color(0.12f, 0.14f, 0.18f, 1f), _frameAccent, 0.8f);
        Color32 shine = Color.Lerp(_frameAccent, Color.white, 0.45f);
        Color32 panel = new Color32(9, 17, 27, 205);
        Color gridColor = Color.Lerp(new Color(0.12f, 0.15f, 0.18f, 1f), _frameAccent, 0.25f);
        gridColor.a = 150f / 255f;
        Color32 grid = gridColor;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int edge = Math.Min(Math.Min(x, width - 1 - x), Math.Min(y, height - 1 - y));
                bool inside = x >= margin && x < width - margin && y >= margin && y < height - margin;
                Color32 color;
                if (inside)
                    color = (x - margin) % unit == 0 || (y - margin) % unit == 0 ? grid : panel;
                else if (edge < 2) color = outer;
                else if (edge < 4) color = bevel;
                else if (edge < 6) color = trim;
                else if (edge < 12) color = outer;
                else if (edge < 14) color = bevel;
                else color = trim;
                int cornerX = Math.Min(x, width - 1 - x);
                int cornerY = Math.Min(y, height - 1 - y);
                if (!inside && edge >= 4 && edge < 6 && cornerX < 32 && cornerY < 32) color = shine;
                pixels[y * width + x] = color;
            }
        }

        _frameTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        _frameTexture.filterMode = FilterMode.Point;
        _frameTexture.SetPixels32(pixels);
        _frameTexture.Apply();
        _frameSprite = Sprite.Create(_frameTexture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), unit / Cell);
        _frame = new GameObject("CloneTetrisFrame");
        _frame.transform.position = new Vector3(_origin.x + (Width - 1) * Cell * 0.5f,
            _origin.y + (Height - 1) * Cell * 0.5f, _origin.z + 0.05f);
        SpriteRenderer sr = _frame.AddComponent<SpriteRenderer>();
        sr.sprite = _frameSprite;
        PlayerControl pc = PlayerControl.LocalPlayer;
        SpriteRenderer body = pc.cosmetics != null && pc.cosmetics.currentBodySprite != null
            ? pc.cosmetics.currentBodySprite.BodySprite : null;
        if (body != null)
        {
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = body.sortingOrder - 1;
        }
    }
    private static int TakePiece()
    {
        if (_bagIndex >= Bag.Length)
        {
            for (int i = 0; i < Bag.Length; i++) Bag[i] = i;
            for (int i = Bag.Length - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                int n = Bag[i];
                Bag[i] = Bag[j];
                Bag[j] = n;
            }
            _bagIndex = 0;
        }
        return Bag[_bagIndex++];
    }

    private static void Spawn()
    {
        _piece = _next;
        _next = TakePiece();
        _rotation = 0;
        _x = 3;
        _y = Height - 2;
        _fall = 0f;
        _dirty = true;
        if (!Fits(_x, _y, _rotation))
        {
            _gameOver = true;
            NocturneToast.Push("Clone Tetris", NocturneText.T("Игра окончена. Очки: ", "Game over. Score: ") + _score + "  R: restart", 5f, NocturneNotifyKind.Info);
        }
    }

    private static void CellAt(int piece, int rotation, int index, out int x, out int y)
    {
        x = Shapes[piece, index, 0];
        y = Shapes[piece, index, 1];
        if (piece == 1) return;
        int size = piece == 0 ? 4 : 3;
        for (int i = 0; i < rotation; i++)
        {
            int oldX = x;
            x = size - 1 - y;
            y = oldX;
        }
    }

    private static bool Fits(int px, int py, int rotation)
    {
        for (int i = 0; i < 4; i++)
        {
            CellAt(_piece, rotation, i, out int x, out int y);
            x += px;
            y += py;
            if (x < 0 || x >= Width || y < 0 || y >= Height || Board[x, y] != 0) return false;
        }
        return true;
    }

    private static void Lock()
    {
        for (int i = 0; i < 4; i++)
        {
            CellAt(_piece, _rotation, i, out int x, out int y);
            Board[_x + x, _y + y] = _piece + 1;
        }
        int cleared = 0;
        for (int y = 0; y < Height; y++)
        {
            bool full = true;
            for (int x = 0; x < Width; x++)
                if (Board[x, y] == 0) { full = false; break; }
            if (!full) continue;
            cleared++;
            for (int row = y; row < Height - 1; row++)
                for (int x = 0; x < Width; x++) Board[x, row] = Board[x, row + 1];
            for (int x = 0; x < Width; x++) Board[x, Height - 1] = 0;
            y--;
        }
        if (cleared > 0)
        {
            int[] points = { 0, 100, 300, 500, 800 };
            _score += points[cleared] * (1 + _lines / 10);
            _lines += cleared;
            NocturneToast.Push("Clone Tetris", "Lines: " + _lines + "   Score: " + _score, 2f, NocturneNotifyKind.Info);
        }
        Spawn();
    }

    internal static void Tick()
    {
        if (!Active) return;
        if (LobbyBehaviour.Instance == null || PlayerControl.LocalPlayer == null)
        {
            Stop();
            return;
        }
        if (!Ui.Same(_frameAccent, NocturneStyle.Current.Accent))
        {
            if (_frame != null) Object.Destroy(_frame);
            if (_frameSprite != null) Object.Destroy(_frameSprite);
            if (_frameTexture != null) Object.Destroy(_frameTexture);
            CreateFrame();
        }
        HudManager hud = HudManager.Instance;
        if (NocturneMenu.Opened || (hud != null && hud.Chat != null && hud.Chat.IsOpenOrOpening)) return;
        if (Input.GetKeyDown(KeyCode.R))
        {
            Stop();
            Toggle();
        }
        if (_gameOver)
        {
            if (_dirty) Render();
            return;
        }
        KeyCode key = Input.GetKey(KeyCode.J) ? KeyCode.J : Input.GetKey(KeyCode.L) ? KeyCode.L : KeyCode.None;
        if (key != _held)
        {
            _held = key;
            _repeatAt = Time.unscaledTime + 0.18f;
            if (key != KeyCode.None) Move(key == KeyCode.J ? -1 : 1);
        }
        else if (key != KeyCode.None && Time.unscaledTime >= _repeatAt)
        {
            _repeatAt = Time.unscaledTime + 0.07f;
            Move(key == KeyCode.J ? -1 : 1);
        }
        if (Input.GetKeyDown(KeyCode.I))
        {
            int r = (_rotation + 1) % 4;
            for (int dx = 0; dx <= 2; dx++)
            {
                int offset = dx == 2 ? -1 : dx;
                if (!Fits(_x + offset, _y, r)) continue;
                _x += offset;
                _rotation = r;
                _dirty = true;
                break;
            }
        }
        if (Input.GetKeyDown(KeyCode.Space))
        {
            while (Fits(_x, _y - 1, _rotation)) { _y--; _score += 2; }
            Lock();
        }
        else
        {
            _fall += Time.unscaledDeltaTime;
            float delay = Input.GetKey(KeyCode.K) ? 0.045f : Mathf.Max(0.08f, 0.8f - (_lines / 10) * 0.06f);
            if (_fall >= delay)
            {
                _fall = 0f;
                if (Fits(_x, _y - 1, _rotation))
                {
                    _y--;
                    if (Input.GetKey(KeyCode.K)) _score++;
                    _dirty = true;
                }
                else Lock();
            }
        }
        if (_dirty) Render();
    }

    private static void Move(int dx)
    {
        if (!Fits(_x + dx, _y, _rotation)) return;
        _x += dx;
        _dirty = true;
    }

    private static void PutBlock(int index, int x, int y, int color)
    {
        while (Blocks.Count <= index)
        {
            GameObject go = NocturneLobbyClones.MakeClone(PlayerControl.LocalPlayer);
            if (go == null) return;
            go.transform.localScale = PlayerControl.LocalPlayer.transform.localScale * 0.49f;
            Blocks.Add(go);
        }
        GameObject block = Blocks[index];
        if (block == null) return;
        block.transform.position = _origin + new Vector3(x * Cell, y * Cell, 0f);
        PlayerControl pc = block.GetComponent<PlayerControl>();
        if (pc != null && pc.cosmetics != null && pc.cosmetics.currentBodySprite != null)
        {
            SpriteRenderer body = pc.cosmetics.currentBodySprite.BodySprite;
            if (body != null) PlayerMaterial.SetColors(Colors[color - 1], body);
        }
        if (!block.activeSelf) block.SetActive(true);
    }

    private static void Render()
    {
        _dirty = false;
        int index = 0;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (Board[x, y] != 0) PutBlock(index++, x, y, Board[x, y]);
        if (!_gameOver)
            for (int i = 0; i < 4; i++)
            {
                CellAt(_piece, _rotation, i, out int x, out int y);
                PutBlock(index++, _x + x, _y + y, _piece + 1);
            }
        if (!_gameOver)
            for (int i = 0; i < 4; i++)
            {
                CellAt(_next, 0, i, out int x, out int y);
                PutBlock(index++, Width + 1 + x, Height - 3 + y, _next + 1);
            }
        for (int i = index; i < Blocks.Count; i++)
            if (Blocks[i] != null && Blocks[i].activeSelf) Blocks[i].SetActive(false);
    }
}
