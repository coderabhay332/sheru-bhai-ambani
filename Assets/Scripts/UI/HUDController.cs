using System.Collections;
using Akshat;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game HUD: health/armour bars, wanted stars, minimap, weapon + ammo, speedometer/RPM,
/// radio station, death overlay and mobile controls (joysticks + action buttons).
/// Any reference left empty in the inspector is built procedurally.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Bars")]
    public Slider healthBar;
    public Slider armorBar;

    [Header("Wanted")]
    public Image[] wantedStars = new Image[0];
    public Color starOnColor = new Color(1f, 0.85f, 0.2f);
    public Color starOffColor = new Color(0f, 0f, 0f, 0.45f);

    [Header("Minimap")]
    public RawImage minimap;

    [Header("Weapon")]
    public Image weaponIcon;
    public UIText weaponName;
    public UIText ammoText;

    [Header("Vehicle gauge")]
    public GameObject vehicleGauge;
    public Image rpmFill;
    public UIText speedText;
    public UIText gearText;
    public UIText nitroText;

    [Header("Misc")]
    public UIText coinsText;
    public UIText radioText;
    public UIText interactHint;
    public GameObject deathOverlay;
    public MobileEnableDisable mobileControls;
    public GameplayModScreen modScreen;

    PlayerController player;
    PlayerHealth health;
    WantedSystem wanted;
    WeaponBase trackedWeapon;
    Canvas canvas;
    GameObject steeringWheel, leftStick;
    Coroutine radioRoutine;
    bool searching;
    float blinkTimer;
    int level;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = UIFactory.CreateCanvas("HUDCanvas", 10);
            transform.SetParent(canvas.transform, false);
        }
        UIFactory.EnsureRectFill(gameObject);
        BuildMissing();
    }

    /// <summary>Wire the HUD to gameplay systems (called by WorldSetup).</summary>
    public void Connect(PlayerController p, PlayerHealth h, WantedSystem w)
    {
        Disconnect();
        player = p;
        health = h;
        wanted = w;

        if (health != null)
        {
            health.OnHealthChanged += UpdateHealth;
            health.OnArmorChanged += UpdateArmor;
            health.OnDeath += HandleDeath;
            health.OnRespawn += HandleRespawn;
            UpdateHealth(health.CurrentHealth, health.maxHealth);
            UpdateArmor(health.Armor, health.maxArmor);
        }
        if (wanted != null)
        {
            wanted.OnWantedLevelChanged += UpdateWanted;
            wanted.OnSearchingChanged += HandleSearching;
            UpdateWanted(wanted.CurrentLevel);
        }
        if (player != null)
        {
            player.OnWeaponChanged += HandleWeaponChanged;
            player.OnVehicleEntered += HandleVehicleEntered;
            player.OnVehicleExited += HandleVehicleExited;
            HandleWeaponChanged(player.CurrentWeapon);
        }
        VehicleSongs.OnStationChanged += ShowRadio;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnCoinsChanged += UpdateCoins;
            UpdateCoins(GameManager.Instance.Coins);
        }
        if (MapManager.Instance != null && minimap != null) MapManager.Instance.BindMinimap(minimap);
        if (vehicleGauge != null) vehicleGauge.SetActive(false);
        if (mobileControls != null) mobileControls.SetVehicleMode(false);
    }

    void Disconnect()
    {
        if (health != null)
        {
            health.OnHealthChanged -= UpdateHealth;
            health.OnArmorChanged -= UpdateArmor;
            health.OnDeath -= HandleDeath;
            health.OnRespawn -= HandleRespawn;
        }
        if (wanted != null)
        {
            wanted.OnWantedLevelChanged -= UpdateWanted;
            wanted.OnSearchingChanged -= HandleSearching;
        }
        if (player != null)
        {
            player.OnWeaponChanged -= HandleWeaponChanged;
            player.OnVehicleEntered -= HandleVehicleEntered;
            player.OnVehicleExited -= HandleVehicleExited;
        }
        if (trackedWeapon != null) trackedWeapon.OnAmmoChanged -= UpdateAmmo;
        trackedWeapon = null;
        VehicleSongs.OnStationChanged -= ShowRadio;
        if (GameManager.Instance != null) GameManager.Instance.OnCoinsChanged -= UpdateCoins;
    }

    void OnDestroy() => Disconnect();

    // ---------------- Updates ----------------

    void Update()
    {
        UpdateVehicleGauge();
        UpdateInteractHint();

        if (searching && level > 0)
        {
            blinkTimer += Time.deltaTime;
            bool on = Mathf.Repeat(blinkTimer, 0.6f) < 0.35f;
            for (int i = 0; i < wantedStars.Length; i++)
                wantedStars[i].color = i < level ? (on ? starOnColor : starOffColor) : starOffColor;
        }
    }

    void UpdateHealth(float current, float max)
    {
        if (healthBar != null) healthBar.value = max > 0f ? current / max : 0f;
    }

    void UpdateArmor(float current, float max)
    {
        if (armorBar == null) return;
        armorBar.value = max > 0f ? current / max : 0f;
        armorBar.gameObject.SetActive(current > 0.01f);
    }

    void UpdateWanted(int stars)
    {
        level = stars;
        for (int i = 0; i < wantedStars.Length; i++)
        {
            if (wantedStars[i] == null) continue;
            wantedStars[i].color = i < stars ? starOnColor : starOffColor;
            wantedStars[i].transform.localScale = Vector3.one * (i < stars ? 1.1f : 0.9f);
        }
        if (stars == 0) searching = false;
    }

    void HandleSearching(bool s)
    {
        searching = s;
        blinkTimer = 0f;
        if (!s) UpdateWanted(level);
    }

    void HandleWeaponChanged(WeaponBase w)
    {
        if (trackedWeapon != null) trackedWeapon.OnAmmoChanged -= UpdateAmmo;
        trackedWeapon = w;
        if (w != null) w.OnAmmoChanged += UpdateAmmo;

        if (weaponName != null) weaponName.text = w != null ? w.displayName : "Fists";
        if (weaponIcon != null)
        {
            weaponIcon.sprite = w != null && w.icon != null ? w.icon : UIFactory.CircleSprite;
            weaponIcon.color = w == null ? new Color(1f, 1f, 1f, 0.5f) : WeaponColor(w.weaponType);
        }
        if (w == null || w.IsMelee) { if (ammoText != null) ammoText.text = ""; }
        else UpdateAmmo(w.ammoInMagazine, w.reserveAmmo);
    }

    static Color WeaponColor(WeaponType t)
    {
        switch (t)
        {
            case WeaponType.Pistol: return new Color(0.8f, 0.8f, 0.85f);
            case WeaponType.Rifle: return new Color(0.5f, 0.55f, 0.35f);
            case WeaponType.Sword: return new Color(0.85f, 0.85f, 1f);
            default: return Color.white;
        }
    }

    void UpdateAmmo(int mag, int reserve)
    {
        if (ammoText == null) return;
        ammoText.text = trackedWeapon != null && trackedWeapon.infiniteAmmo ? "∞" : $"{mag} / {reserve}";
    }

    void UpdateCoins(int coins)
    {
        if (coinsText != null) coinsText.text = "Rs " + coins.ToString("N0");
    }

    void HandleVehicleEntered(VehicleBase v)
    {
        if (vehicleGauge != null) vehicleGauge.SetActive(true);
        if (mobileControls != null) mobileControls.SetVehicleMode(true);
    }

    void HandleVehicleExited(VehicleBase v)
    {
        if (vehicleGauge != null) vehicleGauge.SetActive(false);
        if (mobileControls != null) mobileControls.SetVehicleMode(false);
    }

    void UpdateVehicleGauge()
    {
        if (player == null || vehicleGauge == null || !vehicleGauge.activeSelf) return;
        var v = player.CurrentVehicle;
        if (v == null) return;
        if (speedText != null) speedText.text = Mathf.RoundToInt(v.SpeedKmh).ToString();
        if (rpmFill != null) rpmFill.fillAmount = Mathf.Lerp(rpmFill.fillAmount, 0.05f + v.NormalizedRpm * 0.7f, Time.deltaTime * 10f);
        if (v is CarController car)
        {
            if (gearText != null) gearText.text = car.CurrentGear < 0 ? "R" : car.SpeedKmh < 1f ? "N" : car.CurrentGear.ToString();
            if (nitroText != null)
                nitroText.text = !car.nitro.enabled ? "" :
                    car.IsNitroActive ? "NITRO!" :
                    car.nitro.infiniteCharges ? "NOS ∞" : $"NOS x{car.NitroCharges}";
        }
        else
        {
            if (gearText != null) gearText.text = "";
            if (nitroText != null) nitroText.text = "";
        }
    }

    void UpdateInteractHint()
    {
        if (interactHint == null || player == null) return;
        string hint = "";
        if (player.State == PlayerController.PlayerState.OnFoot && Time.frameCount % 10 == 0)
        {
            var v = player.FindNearestVehicle();
            hint = v != null ? (v.NPCDriver != null ? "ENTER: Hijack" : "ENTER: Get in") : "";
            interactHint.text = hint;
        }
        else if (player.State != PlayerController.PlayerState.OnFoot) interactHint.text = "";
    }

    void ShowRadio(string station)
    {
        if (radioText == null) return;
        if (radioRoutine != null) StopCoroutine(radioRoutine);
        radioRoutine = StartCoroutine(RadioRoutine(station));
    }

    IEnumerator RadioRoutine(string station)
    {
        radioText.text = station;
        radioText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2.5f);
        radioText.gameObject.SetActive(false);
        radioRoutine = null;
    }

    void HandleDeath()
    {
        if (deathOverlay != null) deathOverlay.SetActive(true);
        if (mobileControls != null) mobileControls.SetControlsVisible(false);
    }

    void HandleRespawn()
    {
        if (deathOverlay != null) deathOverlay.SetActive(false);
        if (mobileControls != null) mobileControls.SetControlsVisible(true);
        HandleVehicleExited(null);
    }

    // ---------------- Procedural layout ----------------

    void BuildMissing()
    {
        var root = transform;
        Vector2 TL = new Vector2(0f, 1f), TR = new Vector2(1f, 1f), BL = Vector2.zero, BR = new Vector2(1f, 0f), BC = new Vector2(0.5f, 0f), TC = new Vector2(0.5f, 1f);

        // Touch look area sits behind everything else so buttons still receive touches.
        var look = UIFactory.Image(root, "TouchLookArea", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
        look.rectTransform.anchorMin = new Vector2(0.4f, 0f);
        look.rectTransform.anchorMax = new Vector2(1f, 0.85f);
        look.rectTransform.offsetMin = look.rectTransform.offsetMax = Vector2.zero;
        look.gameObject.AddComponent<TouchLookPanel>();

        if (minimap == null)
        {
            var mask = UIFactory.Image(root, "MinimapMask", TL, TL, new Vector2(30f, -30f), new Vector2(300f, 300f), Color.white, UIFactory.CircleSprite);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = new GameObject("Minimap", typeof(RectTransform), typeof(RawImage));
            var rrt = (RectTransform)raw.transform;
            rrt.SetParent(mask.transform, false);
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            minimap = raw.GetComponent<RawImage>();
            minimap.raycastTarget = false;
            var ring = UIFactory.Image(root, "MinimapRing", TL, TL, new Vector2(24f, -24f), new Vector2(312f, 312f), new Color(0f, 0f, 0f, 0.7f), UIFactory.RingSprite);
            ring.raycastTarget = false;
        }

        if (healthBar == null)
            healthBar = UIFactory.Bar(root, "HealthBar", TL, TL, new Vector2(30f, -345f), new Vector2(300f, 22f), new Color(0.25f, 0.85f, 0.3f), new Color(0f, 0f, 0f, 0.6f));
        if (armorBar == null)
        {
            armorBar = UIFactory.Bar(root, "ArmorBar", TL, TL, new Vector2(30f, -373f), new Vector2(300f, 14f), new Color(0.3f, 0.6f, 1f), new Color(0f, 0f, 0f, 0.6f));
            armorBar.gameObject.SetActive(false);
        }

        if (wantedStars == null || wantedStars.Length == 0)
        {
            wantedStars = new Image[WantedSystem.MaxStars];
            for (int i = 0; i < wantedStars.Length; i++)
            {
                float x = -30f - (WantedSystem.MaxStars - 1 - i) * 58f;
                wantedStars[i] = UIFactory.Image(root, "Star" + (i + 1), TR, TR, new Vector2(x, -30f), new Vector2(54f, 54f), starOffColor, UIFactory.StarSprite);
                wantedStars[i].raycastTarget = false;
            }
        }

        if (coinsText == null)
            coinsText = UIFactory.Text(root, "Coins", "Rs 0", 40, TR, TR, new Vector2(-30f, -95f), new Vector2(400f, 50f), TextAnchor.MiddleRight, new Color(0.5f, 1f, 0.5f));

        if (weaponIcon == null)
        {
            weaponIcon = UIFactory.Image(root, "WeaponIcon", TR, TR, new Vector2(-30f, -150f), new Vector2(110f, 110f), Color.white, UIFactory.CircleSprite);
            weaponIcon.raycastTarget = false;
            weaponName = UIFactory.Text(root, "WeaponName", "Fists", 28, TR, TR, new Vector2(-150f, -165f), new Vector2(260f, 40f), TextAnchor.MiddleRight);
            ammoText = UIFactory.Text(root, "Ammo", "", 34, TR, TR, new Vector2(-150f, -210f), new Vector2(260f, 40f), TextAnchor.MiddleRight);
        }

        if (vehicleGauge == null)
        {
            var gauge = UIFactory.Image(root, "VehicleGauge", BC, BC, new Vector2(0f, 30f), new Vector2(240f, 240f), new Color(0f, 0f, 0f, 0.55f), UIFactory.CircleSprite);
            gauge.raycastTarget = false;
            vehicleGauge = gauge.gameObject;
            rpmFill = UIFactory.Image(gauge.transform, "RPM", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230f, 230f), new Color(1f, 0.45f, 0.1f, 0.9f), UIFactory.RingSprite);
            rpmFill.type = Image.Type.Filled;
            rpmFill.fillMethod = Image.FillMethod.Radial360;
            rpmFill.fillOrigin = (int)Image.Origin360.Bottom;
            rpmFill.fillClockwise = true;
            rpmFill.fillAmount = 0.05f;
            rpmFill.raycastTarget = false;
            speedText = UIFactory.Text(gauge.transform, "Speed", "0", 72, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(200f, 90f));
            UIFactory.Text(gauge.transform, "Unit", "km/h", 24, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(200f, 30f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
            gearText = UIFactory.Text(gauge.transform, "Gear", "N", 34, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(80f, 40f), TextAnchor.MiddleCenter, new Color(1f, 0.8f, 0.3f));
            nitroText = UIFactory.Text(gauge.transform, "Nitro", "", 26, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(200f, 30f), TextAnchor.MiddleCenter, new Color(0.4f, 0.8f, 1f));
            vehicleGauge.SetActive(false);
        }

        if (radioText == null)
        {
            radioText = UIFactory.Text(root, "Radio", "", 44, TC, TC, new Vector2(0f, -40f), new Vector2(700f, 60f), TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            radioText.gameObject.SetActive(false);
        }

        if (interactHint == null)
            interactHint = UIFactory.Text(root, "InteractHint", "", 32, new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 50f));

        if (deathOverlay == null)
        {
            var o = UIFactory.Stretch(root, "DeathOverlay");
            var img = o.gameObject.AddComponent<Image>();
            img.color = new Color(0.3f, 0f, 0f, 0.45f);
            img.raycastTarget = false;
            UIFactory.Text(o, "Wasted", "WASTED", 140, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 200f), TextAnchor.MiddleCenter, new Color(0.9f, 0.15f, 0.15f));
            deathOverlay = o.gameObject;
            deathOverlay.SetActive(false);
        }

        if (mobileControls == null) BuildMobileControls(root, BL, BR, TR);
    }

    void BuildMobileControls(Transform root, Vector2 BL, Vector2 BR, Vector2 TR)
    {
        var holder = UIFactory.Stretch(root, "MobileControls");
        mobileControls = holder.gameObject.AddComponent<MobileEnableDisable>();
        Color btn = new Color(1f, 1f, 1f, 0.28f);
        Color red = new Color(1f, 0.3f, 0.3f, 0.45f);

        // Shared
        var moveStick = UIFactory.Stick(holder, "MoveStick", GameInput.PathMoveStick, BL, new Vector2(260f, 260f), 300f);
        leftStick = moveStick.transform.parent.gameObject;
        var lookStick = UIFactory.Stick(holder, "LookStick", GameInput.PathLookStick, BR, new Vector2(-620f, 200f), 220f);
        var enter = UIFactory.TouchButton(holder, "EnterButton", "ENTER", GameInput.PathEnter, BR, new Vector2(-160f, 520f), 130f, new Color(1f, 0.85f, 0.2f, 0.45f));
        mobileControls.alwaysControls.Add(enter.gameObject);
        mobileControls.alwaysControls.Add(lookStick.transform.parent.gameObject);

        // On foot
        var attack = UIFactory.TouchButton(holder, "AttackButton", "HIT", GameInput.PathAttack, BR, new Vector2(-170f, 190f), 190f, red);
        var jump = UIFactory.TouchButton(holder, "JumpButton", "JUMP", GameInput.PathJump, BR, new Vector2(-370f, 120f), 140f, btn);
        var roll = UIFactory.TouchButton(holder, "RollButton", "ROLL", GameInput.PathRollOrHandbrake, BR, new Vector2(-350f, 300f), 120f, btn);
        var next = UIFactory.TouchButton(holder, "WeaponButton", "GUN", GameInput.PathNextWeapon, BR, new Vector2(-150f, 380f), 110f, btn);
        mobileControls.onFootControls.AddRange(new[] { attack.gameObject, jump.gameObject, roll.gameObject, next.gameObject });

        // Vehicle
        var gas = UIFactory.TouchButton(holder, "GasPedal", "GAS", GameInput.PathThrottle, BR, new Vector2(-170f, 190f), 190f, new Color(0.3f, 1f, 0.4f, 0.4f));
        var brake = UIFactory.TouchButton(holder, "BrakePedal", "BRAKE", GameInput.PathBrake, BR, new Vector2(-380f, 130f), 150f, red);
        var hb = UIFactory.TouchButton(holder, "HandbrakeButton", "DRIFT", GameInput.PathRollOrHandbrake, BR, new Vector2(-360f, 310f), 120f, btn);
        var nos = UIFactory.TouchButton(holder, "NitroButton", "NOS", GameInput.PathNitro, BR, new Vector2(-150f, 380f), 110f, new Color(0.3f, 0.7f, 1f, 0.5f));
        var radio = UIFactory.TouchButton(holder, "RadioButton", "FM", GameInput.PathRadio, BR, new Vector2(-560f, 420f), 90f, btn);
        mobileControls.vehicleControls.AddRange(new[] { gas.gameObject, brake.gameObject, hb.gameObject, nos.gameObject, radio.gameObject });

        // Steering wheel (CarSteeringIndexType.SteeringWheel)
        var wheelImg = UIFactory.Image(holder, "SteeringWheel", BL, new Vector2(0.5f, 0.5f), new Vector2(260f, 260f), new Vector2(320f, 320f), new Color(1f, 1f, 1f, 0.35f), UIFactory.RingSprite);
        UIFactory.Image(wheelImg.transform, "Spoke", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 24f), new Color(1f, 1f, 1f, 0.35f), UIFactory.RoundedSprite).raycastTarget = false;
        UIFactory.Image(wheelImg.transform, "Top", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(24f, 40f), new Color(1f, 0.3f, 0.3f, 0.7f), UIFactory.RoundedSprite).raycastTarget = false;
        wheelImg.gameObject.AddComponent<SteeringWheelControl>();
        steeringWheel = wheelImg.gameObject;
        steeringWheel.SetActive(false);

        // Mod menu
        var mods = UIFactory.Button(holder, "ModsButton", "MODS", TR, TR, new Vector2(-30f, -260f), new Vector2(150f, 70f), new Color(0.9f, 0.7f, 0.1f, 0.85f), () => { if (modScreen != null) modScreen.Open(); }, 30);
        mobileControls.alwaysControls.Add(mods.gameObject);
    }

    /// <summary>
    /// The left stick moves on foot and steers in "Touch" mode; in "SteeringWheel" mode the
    /// on-screen wheel replaces it while driving a car.
    /// </summary>
    void LateUpdate()
    {
        if (leftStick == null || mobileControls == null) return;
        bool visible = mobileControls.ControlsVisible;
        bool wheelMode = GameManager.Instance != null && GameManager.Instance.carSteeringIndexType == CarSteeringIndexType.SteeringWheel;
        bool inCar = player != null && player.CurrentVehicle is CarController && player.IsInVehicle;
        bool showWheel = visible && wheelMode && inCar;
        if (steeringWheel != null && steeringWheel.activeSelf != showWheel) steeringWheel.SetActive(showWheel);
        bool showStick = visible && !showWheel;
        if (leftStick.activeSelf != showStick) leftStick.SetActive(showStick);
    }
}
