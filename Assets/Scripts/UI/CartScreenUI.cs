using System.Collections.Generic;
using Akshat;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Garage / shop. Lists cars and bikes with prices; buy with coins or select an owned one.
/// The selection is stored in GameManager.uiCarIndex / uiBikeIndex.
/// </summary>
public class CartScreenUI : MonoBehaviour
{
    public UiCarSpawner catalog;
    public GameObject panel;
    public RectTransform listRoot;
    public UIText coinsLabel;
    public UIText messageLabel;
    public ModMenuOptions category = ModMenuOptions.Car;
    public Color selectedColor = new Color(1f, 0.78f, 0.15f);

    readonly List<GameObject> rows = new List<GameObject>();
    Image carTab, bikeTab;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (catalog == null) catalog = UiCarSpawner.Instance != null ? UiCarSpawner.Instance : FindAnyObjectByType<UiCarSpawner>();
        if (catalog == null)
        {
            // Menus have no world spawner; create a catalogue-only instance.
            var go = new GameObject("VehicleCatalog");
            go.transform.SetParent(transform, false);
            catalog = go.AddComponent<UiCarSpawner>();
        }
        catalog.EnsureDefaults();
        if (panel == null) Build();
        panel.SetActive(false);
    }

    void OnEnable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnCoinsChanged += UpdateCoins;
    }

    void OnDisable()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnCoinsChanged -= UpdateCoins;
    }

    public void Open()
    {
        panel.SetActive(true);
        Refresh();
    }

    public void Close() => panel.SetActive(false);

    public void ShowCars() { category = ModMenuOptions.Car; Refresh(); }
    public void ShowBikes() { category = ModMenuOptions.Bike; Refresh(); }

    void UpdateCoins(int coins)
    {
        if (coinsLabel != null) coinsLabel.text = "Rs " + coins.ToString("N0");
    }

    public void Refresh()
    {
        var gm = GameManager.EnsureInstance();
        UpdateCoins(gm.Coins);
        if (carTab != null) carTab.color = category == ModMenuOptions.Car ? selectedColor : new Color(1f, 1f, 1f, 0.15f);
        if (bikeTab != null) bikeTab.color = category == ModMenuOptions.Bike ? selectedColor : new Color(1f, 1f, 1f, 0.15f);

        foreach (var r in rows) Destroy(r);
        rows.Clear();
        var list = catalog.GetList(category);
        if (list == null) return;
        int selected = category == ModMenuOptions.Car ? gm.uiCarIndex : gm.uiBikeIndex;

        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            int idx = i;
            bool owned = catalog.IsOwned(category, i);
            var row = UIFactory.Image(listRoot, "Row_" + e.name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f - i * 120f), new Vector2(1100f, 105f),
                i == selected ? new Color(0.35f, 0.28f, 0.05f, 0.95f) : new Color(0.12f, 0.12f, 0.16f, 0.95f), UIFactory.RoundedSprite);
            UIFactory.Image(row.transform, "Swatch", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(120f, 70f), e.color, UIFactory.RoundedSprite).raycastTarget = false;
            UIFactory.Text(row.transform, "Name", e.name, 38, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(170f, 0f), new Vector2(450f, 60f), TextAnchor.MiddleLeft);
            UIFactory.Text(row.transform, "Speed", Mathf.RoundToInt(e.topSpeed) + " km/h", 28, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(560f, 0f), new Vector2(200f, 60f), TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.7f));

            string label = i == selected ? "SELECTED" : owned ? "SELECT" : "BUY Rs " + e.price.ToString("N0");
            Color c = i == selected ? new Color(0.3f, 0.3f, 0.3f, 0.9f) : owned ? new Color(0.2f, 0.6f, 0.25f, 0.95f) : new Color(0.85f, 0.55f, 0.1f, 0.95f);
            var btn = UIFactory.Button(row.transform, "Action", label, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(280f, 75f), c,
                () => OnItemPressed(idx), 28);
            btn.interactable = i != selected;
            rows.Add(row.gameObject);
        }
        listRoot.sizeDelta = new Vector2(listRoot.sizeDelta.x, list.Count * 120f + 40f);
    }

    void OnItemPressed(int index)
    {
        var gm = GameManager.EnsureInstance();
        var list = catalog.GetList(category);
        if (list == null || index >= list.Count) return;

        if (!catalog.IsOwned(category, index))
        {
            if (!gm.TrySpend(list[index].price))
            {
                Message("Not enough coins!");
                return;
            }
            gm.SetOwned(UiCarSpawner.OwnershipKey(category, index));
            Message("Purchased " + list[index].name);
        }
        if (category == ModMenuOptions.Car) gm.uiCarIndex = index;
        else gm.uiBikeIndex = index;
        gm.Save();
        Refresh();
    }

    void Message(string m)
    {
        if (messageLabel == null) return;
        messageLabel.text = m;
        CancelInvoke(nameof(ClearMessage));
        Invoke(nameof(ClearMessage), 2f);
    }

    void ClearMessage()
    {
        if (messageLabel != null) messageLabel.text = "";
    }

    void Build()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = UIFactory.CreateCanvas("GarageCanvas", 40);
            transform.SetParent(canvas.transform, false);
        }
        UIFactory.EnsureRectFill(gameObject);
        var root = UIFactory.Stretch(transform, "GaragePanel");
        root.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.92f);
        panel = root.gameObject;

        UIFactory.Text(root, "Title", "GARAGE", 64, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, selectedColor);
        coinsLabel = UIFactory.Text(root, "Coins", "Rs 0", 40, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(400f, 60f), TextAnchor.MiddleLeft, new Color(0.5f, 1f, 0.5f));
        messageLabel = UIFactory.Text(root, "Message", "", 34, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(900f, 60f), TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.4f));

        carTab = UIFactory.Button(root, "CarsTab", "CARS", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-170f, -130f), new Vector2(320f, 80f), Color.white, ShowCars, 32).GetComponent<Image>();
        bikeTab = UIFactory.Button(root, "BikesTab", "BIKES", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(170f, -130f), new Vector2(320f, 80f), Color.white, ShowBikes, 32).GetComponent<Image>();
        UIFactory.Button(root, "Close", "X", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(90f, 90f), new Color(0.8f, 0.15f, 0.15f, 0.95f), Close, 44);

        var viewport = UIFactory.Rect(root, "Viewport", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1160f, 700f));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
        listRoot = UIFactory.Rect(viewport, "List", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1160f, 700f));
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = listRoot;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }
}
