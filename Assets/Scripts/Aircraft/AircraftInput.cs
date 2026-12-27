using UnityEngine;
using UnityEngine.UI;

namespace MGAssets.AircraftPhysics
{
    /// <summary>
    /// Collects aircraft input from keyboard, mouse, on-screen mobile controls and joystick, and feeds
    /// it to <see cref="flightScript"/> as torque (pitch, yaw, roll) and force (lateral, 0, throttle).
    /// Also exposes the button actions (gear, brake, flaps, mode, camera, recover) for UI buttons.
    /// </summary>
    public class AircraftInput : MonoBehaviour
    {
        public static AircraftInput current;

        [Space] public bool isActive = true;
        [Tooltip("Aircraft that will receive Inputs from this Script")]
        public FlightScript flightScript;
        public Vector2 throttleClamp = new Vector2(0f, 1f);
        public float throttleClampX = 1f;
        [Space] public bool cursorStartLocked;
        bool clampInput = true;

        [Space] [Header("Input Settings")] [Space(15)]
        public bool useKeyboard = true;
        public KeyCode toogleCursorKey = KeyCode.Escape;
        [Space] public KeyCode recoverKey = KeyCode.R;
        public KeyCode modeKey = KeyCode.M;
        public KeyCode cameraKey = KeyCode.C;
        [Space] public KeyCode gearKey = KeyCode.G;
        public KeyCode brakeKey = KeyCode.B;
        public KeyCode flapsUpKey = KeyCode.F;
        public KeyCode flapsDownKey = KeyCode.V;
        [Space] public float throttleKeyFactor = 1f;
        public KeyCode throttleUp = KeyCode.LeftShift;
        public KeyCode throttleDown = KeyCode.LeftControl;
        public float throttleKeyStep = 0.5f;
        [Space] public float yawKeyFactor = 1f;
        public KeyCode yawLeft = KeyCode.Q;
        public KeyCode yawRight = KeyCode.E;
        [Space] public float pitchKeyFactor = 1f;
        public KeyCode pitchDown = KeyCode.W;
        public KeyCode pitchUp = KeyCode.S;
        [Space] public float rollKeyFactor = 1f;
        public KeyCode rollLeft = KeyCode.A;
        public KeyCode rollRight = KeyCode.D;

        [Space(30)] public bool useMouse = true;
        [Tooltip("0 = Left Button; 1 = Right Button; 2 = Middle Button")]
        public int brakeMouseButton = 1;
        [Space] public float pitchMouseFactor = 0.5f;
        public string pitchMouse = "Mouse Y";
        public float rollMouseFactor = 0.5f;
        public string rollMouse = "Mouse X";
        [Space] public float yawMouseFactor;
        public string yawMouse = "Mouse X";
        [Space] public float throttleMouseFactor = 1f;
        public string throttleMouse = "Mouse ScrollWheel";
        public float throttleMouseStep = 0.1f;

        [Space(30)] public bool useMobile = true;
        [Tooltip("Show Mobile controls even in other platforms")]
        public bool forceMobile;
        public float pitchMobileFactor = 1f;
        public float rollMobileFactor = 1f;
        public float yawMobileFactor = 1f;
        [Space] public float throttleMobileFactor = 1f;

        [Space(30)] public bool useJoystick;
        public KeyCode recoverJoystick = KeyCode.JoystickButton3;
        public KeyCode modeJoystick = KeyCode.JoystickButton6;
        public KeyCode cameraJoystick = KeyCode.JoystickButton7;
        [Space] public KeyCode gearJoystick = KeyCode.JoystickButton2;
        public KeyCode brakeJoystick = KeyCode.JoystickButton1;
        public KeyCode flapsUpJoystick = KeyCode.JoystickButton5;
        public KeyCode flapsDownJoystick = KeyCode.JoystickButton4;
        [Space] public float pitchAxisFactor = 1f;
        public string pitchAxis = "Vertical";
        public float rollAxisFactor = 1f;
        public string rollAxis = "Horizontal";
        public float yawAxisFactor = 1f;
        public string yawAxis = "";
        [Space] public float throttleAxisFactor = 1f;
        public string throttleAxis = "";

        [Space(30)] [Header("GUI References")] [Space]
        public RectTransform mobileInputCanvas;
        public Image gearButton;
        public Image brakeButton;
        public FlashImg recoverFlashImgBut;
        [Tooltip("GUI Elements visible only by FP Camera that are disabled on External Cameras")]
        public RectTransform[] disableExtGuis = new RectTransform[0];
        [HideInInspector] public InputMobileFlight[] inputsMobile = new InputMobileFlight[0];

        [Space(30)] [Header("Current Input - Read Only!")]
        public Vector3 inputForce;
        public Vector3 inputTorque;
        public float keyThrottle;
        float lastInputZ;
        Vector3 controlledInputTorque;

        static readonly Color activeColor = new Color(0.3f, 1f, 0.3f);
        static readonly Color inactiveColor = Color.white;

        void Awake()
        {
            current = this;
            if (flightScript == null) flightScript = GetComponent<FlightScript>();
            if (flightScript == null) flightScript = FindAnyObjectByType<FlightScript>();
            if (mobileInputCanvas != null) inputsMobile = mobileInputCanvas.GetComponentsInChildren<InputMobileFlight>(true);
            if (flightScript != null) UpdateMobile((int)flightScript.getMode());
        }

        void Start()
        {
            if (cursorStartLocked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        void OnEnable()
        {
            current = this;
            detectControls();
            if (flightScript == null) return;
            flightScript.gearDelegate += gearUpdate;
            flightScript.brakeDelegate += brakeUpdate;
            flightScript.recoverDelegate += recoverUpdate;
            gearUpdate();
            brakeUpdate();
        }

        void OnDisable()
        {
            if (flightScript != null)
            {
                flightScript.gearDelegate -= gearUpdate;
                flightScript.brakeDelegate -= brakeUpdate;
                flightScript.recoverDelegate -= recoverUpdate;
                flightScript.setInputTorque(Vector3.zero);
            }
            if (mobileInputCanvas != null) mobileInputCanvas.gameObject.SetActive(false);
            if (current == this) current = null;
        }

        /// <summary>Enables the on-screen controls on mobile (or when forced).</summary>
        public void detectControls()
        {
            bool mobile = useMobile && (Application.isMobilePlatform || forceMobile);
            if (mobileInputCanvas != null) mobileInputCanvas.gameObject.SetActive(mobile && isActive);
            if (mobile && Application.isMobilePlatform) useMouse = false;
        }

        void Update()
        {
            if (!isActive || flightScript == null) return;
            Vector3 torque = Vector3.zero;
            float lateral = 0f;

            if (useKeyboard)
            {
                if (Input.GetKeyDown(toogleCursorKey))
                {
                    bool locked = Cursor.lockState == CursorLockMode.Locked;
                    Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                    Cursor.visible = locked;
                }
                if (Input.GetKeyDown(recoverKey)) recoverAttitude();
                if (Input.GetKeyDown(modeKey)) toogleArcade();
                if (Input.GetKeyDown(cameraKey)) changeCamera();
                if (Input.GetKeyDown(gearKey)) toogleGear();
                if (Input.GetKeyDown(brakeKey)) toogleBrake();
                if (Input.GetKeyDown(flapsUpKey)) flapsUp();
                if (Input.GetKeyDown(flapsDownKey)) flapsDown();

                if (Input.GetKey(throttleUp)) AddKeyThrottle(throttleKeyStep * throttleKeyFactor * Time.deltaTime);
                if (Input.GetKey(throttleDown)) SubtractKeyThrottle(throttleKeyStep * throttleKeyFactor * Time.deltaTime);

                torque.x += (Input.GetKey(pitchDown) ? 1f : 0f) * pitchKeyFactor - (Input.GetKey(pitchUp) ? 1f : 0f) * pitchKeyFactor;
                torque.y += (Input.GetKey(yawRight) ? 1f : 0f) * yawKeyFactor - (Input.GetKey(yawLeft) ? 1f : 0f) * yawKeyFactor;
                torque.z += (Input.GetKey(rollRight) ? 1f : 0f) * rollKeyFactor - (Input.GetKey(rollLeft) ? 1f : 0f) * rollKeyFactor;
            }

            if (useMouse && Cursor.lockState == CursorLockMode.Locked)
            {
                torque.x += -Axis(pitchMouse) * pitchMouseFactor;
                torque.z += Axis(rollMouse) * rollMouseFactor;
                torque.y += Axis(yawMouse) * yawMouseFactor;
                float scroll = Axis(throttleMouse);
                if (Mathf.Abs(scroll) > 0.001f) AddKeyThrottle(Mathf.Sign(scroll) * throttleMouseStep * throttleMouseFactor);
                if (Input.GetMouseButtonDown(Mathf.Clamp(brakeMouseButton, 0, 2))) toogleBrake();
            }

            if (useMobile && (Application.isMobilePlatform || forceMobile) && InputMobileFlight.total > 0)
            {
                torque.x += -InputMobileFlight.pitchInput * pitchMobileFactor;
                torque.z += InputMobileFlight.rollInput * rollMobileFactor;
                torque.y += InputMobileFlight.yawInput * yawMobileFactor;
                lateral += InputMobileFlight.thrustLateralInput;
                float mobileThrottle = InputMobileFlight.throttleInput * throttleMobileFactor;
                if (Mathf.Abs(mobileThrottle - lastInputZ) > 0.001f) SetKeyThrottle(mobileThrottle);
                lastInputZ = mobileThrottle;
            }

            if (useJoystick)
            {
                if (Input.GetKeyDown(recoverJoystick)) recoverAttitude();
                if (Input.GetKeyDown(modeJoystick)) toogleArcade();
                if (Input.GetKeyDown(cameraJoystick)) changeCamera();
                if (Input.GetKeyDown(gearJoystick)) toogleGear();
                if (Input.GetKeyDown(brakeJoystick)) toogleBrake();
                if (Input.GetKeyDown(flapsUpJoystick)) flapsUp();
                if (Input.GetKeyDown(flapsDownJoystick)) flapsDown();
                torque.x += Axis(pitchAxis) * pitchAxisFactor;
                torque.z += Axis(rollAxis) * rollAxisFactor;
                torque.y += Axis(yawAxis) * yawAxisFactor;
                if (!string.IsNullOrEmpty(throttleAxis)) SetKeyThrottle((Axis(throttleAxis) + 1f) * 0.5f * throttleAxisFactor);
            }

            if (clampInput)
            {
                torque.x = Mathf.Clamp(torque.x, -1f, 1f);
                torque.y = Mathf.Clamp(torque.y, -1f, 1f);
                torque.z = Mathf.Clamp(torque.z, -1f, 1f);
            }
            // Light smoothing so keyboard input does not snap the controls.
            controlledInputTorque = Vector3.MoveTowards(controlledInputTorque, torque, Time.deltaTime * 6f);
            inputTorque = controlledInputTorque;
            keyThrottle = Mathf.Clamp(keyThrottle, throttleClamp.x, Mathf.Min(throttleClamp.y, throttleClampX));
            inputForce = new Vector3(Mathf.Clamp(lateral, -1f, 1f), 0f, keyThrottle);

            flightScript.setInputTorque(inputTorque);
            flightScript.setInputForce(inputForce);
        }

        static float Axis(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0f;
            try { return Input.GetAxis(name); }
            catch (System.ArgumentException) { return 0f; } // axis not defined in the Input Manager
        }

        /// <summary>Shows/hides the mobile controls valid for flight mode <paramref name="mode"/>.</summary>
        public static void UpdateMobile(int mode)
        {
            if (current == null || current.inputsMobile == null) return;
            foreach (var m in current.inputsMobile) if (m != null) m.checkMode(mode);
        }

        public void toogleArcade()
        {
            if (flightScript == null) return;
            flightScript.toogleArcade();
            UpdateMobile((int)flightScript.getMode());
        }

        public void recoverAttitude()
        {
            if (flightScript == null) return;
            flightScript.recoverAttitude();
        }

        public void changeCamera()
        {
            if (flightScript == null) return;
            flightScript.changeCamera();
            // Cockpit-only GUI is hidden on external cameras (camera index 0 is the cockpit).
            bool fp = flightScript.getCamIndex() == 0;
            foreach (var g in disableExtGuis) if (g != null) g.gameObject.SetActive(fp);
        }

        public void flapsDown() { if (flightScript != null) flightScript.flapsDown(); }

        public void flapsUp() { if (flightScript != null) flightScript.flapsUp(); }

        public void toogleGear() { if (flightScript != null) flightScript.toogleGear(); }

        public void toogleBrake() { if (flightScript != null) flightScript.toogleBrake(); }

        void gearUpdate()
        {
            if (gearButton != null && flightScript != null) gearButton.color = flightScript.getIsGearDown() ? activeColor : inactiveColor;
        }

        void brakeUpdate()
        {
            if (brakeButton != null && flightScript != null) brakeButton.color = flightScript.getIsBraking() ? activeColor : inactiveColor;
        }

        void recoverUpdate()
        {
            if (recoverFlashImgBut != null) recoverFlashImgBut.flash();
        }

        public void AddKeyThrottle(float value) => keyThrottle = Mathf.Clamp01(keyThrottle + value);

        public void SubtractKeyThrottle(float value) => keyThrottle = Mathf.Clamp01(keyThrottle - value);

        public void SetKeyThrottle(float value) => keyThrottle = value;

        public void SetInputTorque(Vector3 value) => controlledInputTorque = value;
    }
}
