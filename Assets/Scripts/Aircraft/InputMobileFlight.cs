using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MGAssets
{
    /// <summary>
    /// On-screen stick/slider for aircraft. Writes the selected axes into the static inputs read by
    /// <see cref="AircraftPhysics.AircraftInput"/>. Supports return-to-centre/bottom/top, free-touch and hat modes.
    /// </summary>
    public class InputMobileFlight : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public enum AxisInput { None = 0, Pitch = 1, Roll = 2, Yaw = 3, Throttle = 4, ThrustForward = 5, ThrustLateral = 6 }
        public enum AxisReturnTo { None = 0, Center = 1, Bottom = 2, Top = 3 }
        public enum AxisStartPos { Center = 0, Bottom = 1, Top = 2 }

        [Header("Input Settings")]
        [Space] public bool allowX = true;
        public float xFactor = 1f;
        public AxisInput inputX_Axis = AxisInput.Roll;
        public AxisReturnTo returnX = AxisReturnTo.Center;
        [Tooltip("Set Start Position of Stick when Return mode is set no NONE.")]
        public AxisStartPos startX = AxisStartPos.Center;
        [Tooltip("Normalize Input between (0 -> 1) instead of (-1 -> 1).")]
        public bool normalizeX;
        [Space] public bool allowY = true;
        public float yFactor = 1f;
        public AxisInput inputY_Axis = AxisInput.Pitch;
        public AxisReturnTo returnY = AxisReturnTo.Center;
        [Tooltip("Set Start Position of Stick when Return mode is set no NONE.")]
        public AxisStartPos startY = AxisStartPos.Center;
        [Tooltip("Normalize Input between (0 -> 1) instead of (-1 -> 1).")]
        public bool normalizeY;
        [Space] public bool freeTouchMode;
        public bool hatMode;
        public bool allowDrag = true;
        [Tooltip("Stick travel in pixels for full deflection.")]
        public float maxDelta = 80f;
        [Space] public GameObject centerBackground;

        Vector2 inputTarget;
        public static float pitchInput;
        public static float rollInput;
        public static float yawInput;
        public static float throttleInput;
        public static float thrustForwardInput;
        public static float thrustLateralInput;
        float deltaX;
        float deltaY;
        Vector3 centerPos;
        Vector2 offSet;
        bool printInputTarget;
        bool returnAxis;
        bool firstTime = true;
        public static int total;

        [Space] [Header("Modes")] [Space(15)]
        public bool ignoreModes = true;
        [Space] public bool allowAll = true;
        [Space] public bool allowManual = true;
        public bool allowFlyByWire = true;
        public bool allowNavigation = true;
        public bool allowTargeting = true;
        float delta;

        [Tooltip("Speed (units/s) the stick returns when released.")]
        public float returnSpeed = 4f;

        IEnumerator Start()
        {
            yield return null; // wait for the canvas layout so positions are valid
            updateCenterPos(true);
            updateStartPos();
            firstTime = false;
        }

        void OnDisable()
        {
            total = Mathf.Max(0, total - 1);
            deltaX = deltaY = 0f;
            WriteAxes();
        }

        void OnEnable()
        {
            total++;
            if (!firstTime) updateStartPos();
        }

        void updateCenterPos(bool goToCenter)
        {
            var bg = centerBackground != null ? centerBackground.transform : transform.parent;
            centerPos = bg != null ? bg.position : transform.position;
            if (goToCenter) transform.position = centerPos;
        }

        void updateStartPos()
        {
            deltaX = StartValue(startX, returnX);
            deltaY = StartValue(startY, returnY);
            transform.position = centerPos + new Vector3(deltaX, deltaY, 0f) * maxDelta * CanvasScale();
            WriteAxes();
        }

        static float StartValue(AxisStartPos start, AxisReturnTo ret)
        {
            if (ret == AxisReturnTo.Bottom) return -1f;
            if (ret == AxisReturnTo.Top) return 1f;
            if (ret == AxisReturnTo.Center) return 0f;
            return start == AxisStartPos.Bottom ? -1f : start == AxisStartPos.Top ? 1f : 0f;
        }

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            returnAxis = false;
            if (freeTouchMode || hatMode)
            {
                centerPos = eventData.position;
                if (centerBackground != null) centerBackground.transform.position = centerPos;
            }
            offSet = (Vector2)transform.position - eventData.position;
            if (freeTouchMode || hatMode) offSet = Vector2.zero;
            calculateInput(eventData);
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            returnAxis = true;
            if (freeTouchMode) updateCenterPos(false);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            if (allowDrag) calculateInput(eventData);
        }

        void calculateInput(PointerEventData eventData)
        {
            Vector2 p = eventData.position + offSet;
            float scale = CanvasScale();
            inputTarget = (p - (Vector2)centerPos) / Mathf.Max(1f, maxDelta * scale);
            inputTarget = Vector2.ClampMagnitude(inputTarget, 1.414f);
            deltaX = allowX ? Mathf.Clamp(inputTarget.x, -1f, 1f) : deltaX;
            deltaY = allowY ? Mathf.Clamp(inputTarget.y, -1f, 1f) : deltaY;
            transform.position = centerPos + new Vector3(deltaX, deltaY, 0f) * maxDelta * scale;
            if (printInputTarget) Debug.Log($"[InputMobileFlight] {name} input {deltaX:0.00},{deltaY:0.00}");
            WriteAxes();
        }

        void Update()
        {
            if (!returnAxis) return;
            delta = returnSpeed * Time.unscaledDeltaTime;
            float tx = ReturnTarget(returnX, deltaX), ty = ReturnTarget(returnY, deltaY);
            deltaX = Mathf.MoveTowards(deltaX, tx, delta);
            deltaY = Mathf.MoveTowards(deltaY, ty, delta);
            transform.position = centerPos + new Vector3(deltaX, deltaY, 0f) * maxDelta * CanvasScale();
            WriteAxes();
            if (Mathf.Approximately(deltaX, tx) && Mathf.Approximately(deltaY, ty)) returnAxis = false;
        }

        static float ReturnTarget(AxisReturnTo r, float current)
        {
            switch (r)
            {
                case AxisReturnTo.Center: return 0f;
                case AxisReturnTo.Bottom: return -1f;
                case AxisReturnTo.Top: return 1f;
                default: return current;
            }
        }

        void WriteAxes()
        {
            Write(inputX_Axis, normalizeX ? (deltaX + 1f) * 0.5f : deltaX, xFactor);
            Write(inputY_Axis, normalizeY ? (deltaY + 1f) * 0.5f : deltaY, yFactor);
        }

        static void Write(AxisInput axis, float value, float factor)
        {
            value *= factor;
            switch (axis)
            {
                case AxisInput.Pitch: pitchInput = value; break;
                case AxisInput.Roll: rollInput = value; break;
                case AxisInput.Yaw: yawInput = value; break;
                case AxisInput.Throttle: throttleInput = value; break;
                case AxisInput.ThrustForward: thrustForwardInput = value; break;
                case AxisInput.ThrustLateral: thrustLateralInput = value; break;
            }
        }

        float CanvasScale()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null ? canvas.scaleFactor : 1f;
        }

        /// <summary>Shows this control only in the flight modes it supports (FlightScript.ControlType index).</summary>
        public void checkMode(int mode)
        {
            if (ignoreModes || allowAll) { gameObject.SetActive(true); return; }
            bool on = mode == 0 && allowManual || mode == 1 && allowFlyByWire || mode == 2 && allowNavigation || mode == 3 && allowTargeting;
            gameObject.SetActive(on);
        }
    }
}
