using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game "mods" menu: tabs for Cars, Bikes, Aircraft and Characters; tapping an item spawns
/// it (via OnTapVehicleSpawn). Pauses the game and hides mobile controls while open.
/// </summary>
public class GameplayModScreen : MonoBehaviour
{
    public ModMenuOptions currentOption = ModMenuOptions.Car;
    [Tooltip("Tab highlight images, indexed by ModMenuOptions.")]
    public Image[] goldTabs = new Image[0];
    public MobileEnableDisable mobileEnableDisable;
    public GameObject panel;
    public RectTransform contentRoot;
    public Color goldColor = new Color(1f, 0.78f, 0.15f);
    public Color tabIdleColor = new Color(1f, 1f, 1f, 0.15f);
    public bool pauseWhileOpen = true;

    readonly List<GameObject> items = new List<GameObject>();
    UIText emptyLabel;
    float previousTimeScale = 1f;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel == null) Build();
        panel.SetActive(false);
    }

    public void Open()
    {
        if (IsOpen) return;
        panel.SetActive(true);
        if (mobileEnableDisable != null) mobileEnableDisable.SetControlsVisible(false);
        if (pauseWhileOpen) { previousTimeScale = Time.timeScale; Time.timeScale = 0f; }
        Show(currentOption);
    }

    public void ShowCars() => Show(ModMenuOptions.Car);
    public void ShowBikes() => Show(ModMenuOptions.Bike);
    public void ShowAircraft() => Show(ModMenuOptions.Aircraft);
    public void ShowCharacters() => Show(ModMenuOptions.Character);

    public void CloseScreen()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        if (pauseWhileOpen) Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        if (mobileEnableDisable != null) mobileEnableDisable.SetControlsVisible(true);
    }

    public void Show(ModMenuOptions option)
    {
        currentOption = option;
        for (int i = 0; i < goldTabs.Length; i++)
            if (goldTabs[i] != null) goldTabs[i].color = i == (int)option ? goldColor : tabIdleColor;
        Populate(option);
    }

    void Populate(ModMenuOptions option)
    {
        foreach (var g in items) Destroy(g);
        items.Clear();

        var names = new List<string>();
        var colors = new List<Color>();
        if (option == ModMenuOptions.Character)
        {
            foreach (Character c in System.Enum.GetValues(typeof(Character)))
            {
                var d = CharacterData.Load(c);
                names.Add(d.displayName);
                colors.Add(d.bodyColor);
            }
        }
        else if (UiCarSpawner.Instance != null)
        {
            var list = UiCarSpawner.Instance.GetList(option);
            if (list != null)
                foreach (var e in list) { names.Add(e.name); colors.Add(e.color); }
        }

        if (emptyLabel != null)
        {
            emptyLabel.gameObject.SetActive(names.Count == 0);
            emptyLabel.text = option == ModMenuOptions.Aircraft ? "No aircraft installed yet" : "Nothing here";
        }

        const int columns = 4;
        Vector2 cell = new Vector2(330f, 200f);
        for (int i = 0; i < names.Count; i++)
        {
            int col = i % columns, row = i / columns;
            Vector2 pos = new Vector2(30f + col * (cell.x + 20f), -30f - row * (cell.y + 20f));
            var btn = UIFactory.Button(contentRoot, "Item_" + names[i], names[i], new Vector2(0f, 1f), new Vector2(0f, 1f), pos, cell,
                new Color(0.12f, 0.12f, 0.16f, 0.95f), null, 30);
            var swatch = UIFactory.Image(btn.transform, "Swatch", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(110f, 60f), colors[i], UIFactory.RoundedSprite);
            swatch.raycastTarget = false;
            var tap = btn.gameObject.AddComponent<OnTapVehicleSpawn>();
            tap.category = option;
            tap.index = i;
            tap.screen = this;
            items.Add(btn.gameObject);
        }
        float rows = Mathf.Ceil(names.Count / (float)columns);
        contentRoot.sizeDelta = new Vector2(contentRoot.sizeDelta.x, Mathf.Max(400f, rows * (cell.y + 20f) + 40f));
    }

    void Build()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = UIFactory.CreateCanvas("ModCanvas", 50);
            transform.SetParent(canvas.transform, false);
        }
        UIFactory.EnsureRectFill(gameObject);

        var root = UIFactory.Stretch(transform, "ModPanel");
        var bg = root.gameObject.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.82f);
        panel = root.gameObject;

        UIFactory.Text(root, "Title", "MODS", 64, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, goldColor);

        string[] tabNames = { "CARS", "BIKES", "AIRCRAFT", "CHARACTERS" };
        goldTabs = new Image[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            var opt = (ModMenuOptions)i;
            var b = UIFactory.Button(root, "Tab_" + tabNames[i], tabNames[i], new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-495f + i * 330f, -130f), new Vector2(310f, 80f), tabIdleColor, () => Show(opt), 32);
            goldTabs[i] = b.GetComponent<Image>();
        }

        UIFactory.Button(root, "Close", "X", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(90f, 90f),
            new Color(0.8f, 0.15f, 0.15f, 0.95f), CloseScreen, 44);

        // Scroll view
        var viewport = UIFactory.Rect(root, "Viewport", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(1440f, 720f));
        viewport.gameObject.AddComponent<RectMask2D>();
        var vpImg = viewport.gameObject.AddComponent<Image>();
        vpImg.color = new Color(1f, 1f, 1f, 0.03f);
        contentRoot = UIFactory.Rect(viewport, "Content", new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1440f, 720f));
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = contentRoot;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        emptyLabel = UIFactory.Text(viewport, "Empty", "", 40, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 80f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.6f));
        emptyLabel.gameObject.SetActive(false);
    }
}
