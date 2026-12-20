using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Core prototype. Add this one component to an empty GameObject and press Play.
// Everything (pools, creatures, sprites) is built from code with placeholder shapes.
// Tap/click a pool to lift its top creature, tap another pool to drop it there.
// Keys (editor): R = restart level, N = next level.
public class TideSortGame : MonoBehaviour
{
    // Placeholder creature kinds: color + shape (0 = circle, 1 = square, 2 = diamond).
    static readonly Color[] KindColors =
    {
        new Color(1.00f, 0.45f, 0.35f), // A coral
        new Color(0.30f, 0.75f, 1.00f), // B blue
        new Color(1.00f, 0.85f, 0.25f), // C yellow
        new Color(0.55f, 0.90f, 0.45f), // D green
        new Color(0.80f, 0.55f, 1.00f), // E purple
        new Color(1.00f, 0.60f, 0.85f), // F pink
    };
    static readonly int[] KindShapes = { 0, 1, 2, 0, 1, 2 };

    const float PoolSpacing = 1.6f;
    const float ItemSize = 0.8f;
    const float ItemGap = 0.9f;
    const float LiftHeight = 0.7f;
    const float AutoAdvanceDelay = 1.2f; // seconds after solving before the next level loads

    int levelIndex;
    int moves;
    bool won;
    readonly List<TidePool> pools = new List<TidePool>();
    readonly List<List<GameObject>> visuals = new List<List<GameObject>>();
    TidePool selected;
    Sprite circle, square, diamond, rect;
    Camera cam;

    void Start()
    {
        cam = Camera.main;
        if (cam == null)
        {
            cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
        }
        cam.orthographic = true;
        cam.backgroundColor = new Color(0.05f, 0.18f, 0.30f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        circle = MakeSprite(0);
        square = MakeSprite(1);
        diamond = MakeSprite(2);
        rect = MakeSprite(1);
        LoadLevel(0);
    }

    void LoadLevel(int index)
    {
        CancelInvoke(nameof(NextLevel));
        foreach (var p in pools) Destroy(p.gameObject);
        pools.Clear();
        visuals.Clear();
        selected = null;
        moves = 0;
        won = false;
        levelIndex = (index % TideSortLevels.All.Count + TideSortLevels.All.Count) % TideSortLevels.All.Count;

        string[] data = TideSortLevels.All[levelIndex];
        float startX = -(data.Length - 1) * PoolSpacing / 2f;
        for (int i = 0; i < data.Length; i++)
        {
            var go = new GameObject("Pool " + i);
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(startX + i * PoolSpacing, -1.5f, 0);
            var pool = go.AddComponent<TidePool>();
            foreach (char c in data[i]) pool.Items.Add(c - 'A');

            // Pool background
            var bg = new GameObject("Basin").AddComponent<SpriteRenderer>();
            bg.sprite = rect;
            bg.color = new Color(1f, 1f, 1f, 0.15f);
            bg.transform.SetParent(go.transform, false);
            bg.transform.localScale = new Vector3(1.1f, ItemGap * pool.Capacity + 0.2f, 1f);
            bg.transform.localPosition = new Vector3(0, ItemGap * (pool.Capacity - 1) / 2f, 0);
            bg.sortingOrder = 0;

            pools.Add(pool);
            visuals.Add(new List<GameObject>());
        }

        // Fit camera to the row of pools
        float width = data.Length * PoolSpacing + 1f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.orthographicSize = Mathf.Max(4f, width / cam.aspect / 2f);

        RefreshAll();
    }

    void Update()
    {
        if (PressedThisFrame(out Vector2 screenPos))
            HandleTap(cam.ScreenToWorldPoint(screenPos));

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame) LoadLevel(levelIndex);
        if (kb != null && kb.nKey.wasPressedThisFrame) LoadLevel(levelIndex + 1);
#else
        if (Input.GetKeyDown(KeyCode.R)) LoadLevel(levelIndex);
        if (Input.GetKeyDown(KeyCode.N)) LoadLevel(levelIndex + 1);
#endif
    }

    // Works with either the new Input System or the old Input Manager, mouse or touch.
    static bool PressedThisFrame(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        { pos = Touchscreen.current.primaryTouch.position.ReadValue(); return true; }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        { pos = Mouse.current.position.ReadValue(); return true; }
#else
        if (Input.GetMouseButtonDown(0)) { pos = Input.mousePosition; return true; }
#endif
        pos = default;
        return false;
    }

    void HandleTap(Vector3 world)
    {
        if (won) { NextLevel(); return; }

        TidePool tapped = null;
        foreach (var p in pools)
        {
            Vector3 c = p.transform.position;
            float top = c.y + ItemGap * p.Capacity;
            if (Mathf.Abs(world.x - c.x) < PoolSpacing / 2f && world.y > c.y - 1f && world.y < top + 1f)
            { tapped = p; break; }
        }
        if (tapped == null) { selected = null; RefreshAll(); return; }

        if (selected == null)
        {
            if (!tapped.IsEmpty) selected = tapped;
        }
        else if (tapped == selected)
        {
            selected = null;
        }
        else if (tapped.CanAccept(selected.Top))
        {
            int kind = selected.Top;
            selected.Items.RemoveAt(selected.Items.Count - 1);
            tapped.Items.Add(kind);
            moves++;
            selected = null;
            CheckWin();
        }
        else
        {
            // Illegal drop: switch selection to the tapped pool if it has something.
            selected = tapped.IsEmpty ? null : tapped;
        }
        RefreshAll();
    }

    void CheckWin()
    {
        foreach (var p in pools) if (!p.IsSolved()) return;
        won = true;
        Debug.Log($"Level {levelIndex + 1} solved in {moves} moves. Next level shortly.");
        Invoke(nameof(NextLevel), AutoAdvanceDelay);
    }

    void NextLevel() => LoadLevel(levelIndex + 1);

    void RefreshAll()
    {
        for (int i = 0; i < pools.Count; i++)
        {
            var pool = pools[i];
            var list = visuals[i];
            foreach (var v in list) Destroy(v);
            list.Clear();
            for (int j = 0; j < pool.Items.Count; j++)
            {
                int kind = pool.Items[j];
                var sr = new GameObject("Creature").AddComponent<SpriteRenderer>();
                sr.sprite = KindShapes[kind % KindShapes.Length] switch { 0 => circle, 1 => square, _ => diamond };
                sr.color = KindColors[kind % KindColors.Length];
                sr.sortingOrder = 1;
                sr.transform.SetParent(pool.transform, false);
                float y = j * ItemGap;
                if (pool == selected && j == pool.Items.Count - 1) y = ItemGap * pool.Capacity + LiftHeight - ItemGap;
                sr.transform.localPosition = new Vector3(0, y, 0);
                sr.transform.localScale = Vector3.one * ItemSize;
                list.Add(sr.gameObject);
            }
        }
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 28 };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 20, 800, 40), $"Level {levelIndex + 1}   Moves: {moves}", style);
        if (won) GUI.Label(new Rect(20, 60, 800, 40), "Solved!", style);
    }

    // Builds a 64x64 white sprite: 0 circle, 1 square, 2 diamond. Tinted via SpriteRenderer.color.
    static Sprite MakeSprite(int shape)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        float r = n / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                bool inside = shape switch
                {
                    0 => dx * dx + dy * dy <= r * r,
                    2 => Mathf.Abs(dx) + Mathf.Abs(dy) <= r,
                    _ => true,
                };
                px[y * n + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
