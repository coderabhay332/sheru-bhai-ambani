using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Central access to gameplay input. Loads Resources/InputActions.inputactions and
/// falls back to equivalent bindings built in code. On-screen mobile controls
/// (OnScreenStick / OnScreenButton) drive the Gamepad controls these actions bind to.
/// </summary>
public static class GameInput
{
    public static InputActionAsset Asset { get; private set; }
    public static InputAction Move { get; private set; }
    public static InputAction Look { get; private set; }
    public static InputAction Jump { get; private set; }
    public static InputAction Attack { get; private set; }
    public static InputAction EnterVehicle { get; private set; }
    public static InputAction Nitro { get; private set; }
    public static InputAction HandBrake { get; private set; }
    public static InputAction NextWeapon { get; private set; }
    public static InputAction Roll { get; private set; }
    public static InputAction Sprint { get; private set; }
    public static InputAction Radio { get; private set; }
    public static InputAction Brake { get; private set; }
    public static InputAction Throttle { get; private set; }

    // Gamepad control paths used by on-screen controls.
    public const string PathMoveStick = "<Gamepad>/leftStick";
    public const string PathLookStick = "<Gamepad>/rightStick";
    public const string PathJump = "<Gamepad>/buttonSouth";
    public const string PathAttack = "<Gamepad>/buttonWest";
    public const string PathEnter = "<Gamepad>/buttonNorth";
    public const string PathRollOrHandbrake = "<Gamepad>/buttonEast";
    public const string PathNitro = "<Gamepad>/leftShoulder";
    public const string PathNextWeapon = "<Gamepad>/rightShoulder";
    public const string PathRadio = "<Gamepad>/dpad/up";
    public const string PathBrake = "<Gamepad>/leftTrigger";
    public const string PathThrottle = "<Gamepad>/rightTrigger";

    static Vector2 touchLookDelta;
    static float uiSteer;
    static bool uiSteerActive;

    public static bool Initialized => Asset != null;

    public static void Initialize(InputActionAsset overrideAsset = null)
    {
        if (Asset != null && overrideAsset == null) return;
        if (Asset != null) Asset.Disable();

        Asset = overrideAsset != null ? overrideAsset : Resources.Load<InputActionAsset>("InputActions");
        if (Asset == null) Asset = BuildDefaultAsset();

        var map = Asset.FindActionMap("Gameplay") ?? Asset.actionMaps[0];
        Move = Get(map, "Move", InputActionType.Value);
        Look = Get(map, "Look", InputActionType.Value);
        Jump = Get(map, "Jump", InputActionType.Button);
        Attack = Get(map, "Attack", InputActionType.Button);
        EnterVehicle = Get(map, "EnterVehicle", InputActionType.Button);
        Nitro = Get(map, "Nitro", InputActionType.Button);
        HandBrake = Get(map, "HandBrake", InputActionType.Button);
        NextWeapon = Get(map, "NextWeapon", InputActionType.Button);
        Roll = Get(map, "Roll", InputActionType.Button);
        Sprint = Get(map, "Sprint", InputActionType.Button);
        Radio = Get(map, "Radio", InputActionType.Button);
        Brake = Get(map, "Brake", InputActionType.Value);
        Throttle = Get(map, "Throttle", InputActionType.Value);
        Asset.Enable();
    }

    static InputAction Get(InputActionMap map, string name, InputActionType type)
    {
        var a = map.FindAction(name);
        if (a != null) return a;
        if (map.enabled) map.Disable();
        return map.AddAction(name, type);
    }

    static InputActionAsset BuildDefaultAsset()
    {
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        asset.name = "InputActions (runtime)";
        var map = asset.AddActionMap("Gameplay");

        var move = map.AddAction("Move", InputActionType.Value, PathMoveStick);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");

        var look = map.AddAction("Look", InputActionType.Value, PathLookStick);
        look.AddBinding("<Mouse>/delta").WithProcessor("scaleVector2(x=0.05,y=0.05)");

        map.AddAction("Jump", InputActionType.Button, PathJump).AddBinding("<Keyboard>/space");
        map.AddAction("Attack", InputActionType.Button, PathAttack).AddBinding("<Mouse>/leftButton");
        map.AddAction("EnterVehicle", InputActionType.Button, PathEnter).AddBinding("<Keyboard>/f");
        map.AddAction("Nitro", InputActionType.Button, PathNitro).AddBinding("<Keyboard>/leftShift");
        map.AddAction("HandBrake", InputActionType.Button, PathRollOrHandbrake).AddBinding("<Keyboard>/space");
        map.AddAction("NextWeapon", InputActionType.Button, PathNextWeapon).AddBinding("<Keyboard>/q");
        map.AddAction("Roll", InputActionType.Button, PathRollOrHandbrake).AddBinding("<Keyboard>/c");
        map.AddAction("Sprint", InputActionType.Button, "<Gamepad>/leftStickPress").AddBinding("<Keyboard>/leftShift");
        map.AddAction("Radio", InputActionType.Button, PathRadio).AddBinding("<Keyboard>/r");
        map.AddAction("Brake", InputActionType.Value, PathBrake);
        map.AddAction("Throttle", InputActionType.Value, PathThrottle);
        return asset;
    }

    // ---------- Convenience readers ----------

    public static Vector2 MoveValue => Initialized ? Vector2.ClampMagnitude(Move.ReadValue<Vector2>(), 1f) : Vector2.zero;

    /// <summary>Look delta in "stick units" (roughly -1..1 per frame-normalised second) plus touch drag.</summary>
    public static Vector2 LookValue
    {
        get
        {
            Vector2 v = Initialized ? Look.ReadValue<Vector2>() : Vector2.zero;
            v += touchLookDelta;
            return v;
        }
    }

    /// <summary>Called by touch look panels each frame they are dragged.</summary>
    public static void AddTouchLook(Vector2 delta) => touchLookDelta += delta;

    /// <summary>Must be called once per frame after consumers have read LookValue.</summary>
    public static void EndFrame() => touchLookDelta = Vector2.zero;

    public static void SetUISteer(float value, bool active)
    {
        uiSteer = Mathf.Clamp(value, -1f, 1f);
        uiSteerActive = active;
    }

    public static float SteerValue
    {
        get
        {
            float s = MoveValue.x;
            if (uiSteerActive) s = uiSteer;
            return Mathf.Clamp(s, -1f, 1f);
        }
    }

    public static float ThrottleValue
    {
        get
        {
            float t = Mathf.Max(0f, MoveValue.y);
            if (Initialized) t = Mathf.Max(t, Throttle.ReadValue<float>());
            return Mathf.Clamp01(t);
        }
    }

    public static float BrakeValue
    {
        get
        {
            float b = Mathf.Max(0f, -MoveValue.y);
            if (Initialized) b = Mathf.Max(b, Brake.ReadValue<float>());
            return Mathf.Clamp01(b);
        }
    }

    public static bool Pressed(InputAction a) => a != null && a.WasPressedThisFrame();
    public static bool Held(InputAction a) => a != null && a.IsPressed();
}
