using System;
using UnityEngine;
using UnityEngine.UI;

namespace Akshat
{
    /// <summary>
    /// Player-side vehicle interaction: shows the enter/exit buttons when a car or bike is in reach,
    /// enters/exits through PlayerController, drives the speedometer text, horn and drift toggle.
    /// </summary>
    public class CollisionCase : MonoBehaviour
    {
        public enum VehicleType { None = 0, Car = 1, Bike = 2, Jetpack = 3, Helicopter = 4, Airplane = 5, PhysicsAirplane = 6, Train = 7 }

        public delegate void OnEnterButtonPressed();
        public delegate void OnActivePlayerChanged();

        public GameObject enterButton;
        [SerializeField] GameObject exitButton;
        [SerializeField] GameObject carExitButton;
        [SerializeField] GameObject _vehicle;

        [Header("Bike")]
        public BikeDriving bikeDriving;
        public bool bikeDrivingEnabled;
        public BikeDetails bikeDetails;

        public string vehicleTag = "Vehicle";
        public static bool isSitting;
        Player player;
        public GameObject activePlayer;

        public GameObject horn;
        public AudioSource audioSource;
        public System.Collections.Generic.List<AudioClip> hornClips = new System.Collections.Generic.List<AudioClip>();
        int hornSoundType;
        public CarDetails carDetails;
        [SerializeField] Text speedText;

        float speed;
        VehicleType vehicleType;

        [Header("Car Mode")]
        [Tooltip("Toggles drift mode of the car.")]
        public Image driftModeImage;
        public Color activatedDriftColor = new Color(1f, 0.6f, 0f);
        public Color deactivatedDriftColor = Color.white;
        bool isDriftMode;

        [Space(30)]
        [Header("Efficient Enter System")]
        public float distanceToEnter = 4f;
        public float crashThreshold = 18f;
        public float vehicleCrashThreshold = 12f;
        public float lastCrashForce;

        public event OnEnterButtonPressed onEnterButtonPressed;
        public event OnActivePlayerChanged onActivePlayerChanged;

        PlayerController controller;
        VehicleBase nearVehicle;
        CarController driftCar;
        float driftOriginalGrip;

        GameObject vehicle { get => _vehicle; set => _vehicle = value; }

        /// <summary>Writes the current speed (km/h) into the speedometer text.</summary>
        public void SpeedTextUpdate(VehicleType vehicleType)
        {
            if (speedText == null) return;
            speedText.gameObject.SetActive(vehicleType != VehicleType.None);
            speedText.text = Mathf.RoundToInt(GetSpeed()).ToString();
        }

        public float GetSpeed()
        {
            var v = controller != null ? controller.CurrentVehicle : null;
            speed = v != null ? v.SpeedKmh : 0f;
            return speed;
        }

        void OnEnable()
        {
            controller = GetComponent<PlayerController>();
            if (controller == null) return;
            controller.OnVehicleEntered += HandleEntered;
            controller.OnVehicleExited += HandleExited;
        }

        void OnDisable()
        {
            if (controller == null) return;
            controller.OnVehicleEntered -= HandleEntered;
            controller.OnVehicleExited -= HandleExited;
        }

        void Start()
        {
            player = GetComponent<Player>();
            activePlayer = gameObject;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (enterButton != null) enterButton.SetActive(false);
            if (exitButton != null) exitButton.SetActive(false);
            if (carExitButton != null) carExitButton.SetActive(false);
            ToggleHornBtn(false);
            DisableSpeedText();
        }

        public void ToggleHornBtn(bool show)
        {
            if (horn != null) horn.SetActive(show);
        }

        /// <summary>Selects which horn clip <see cref="PlayHorn"/> uses.</summary>
        public void SetHornSound(int index) => hornSoundType = Mathf.Clamp(index, 0, Mathf.Max(0, hornClips.Count - 1));

        /// <summary>Horn button / key.</summary>
        public void PlayHorn()
        {
            if (hornClips.Count == 0 || audioSource == null) return;
            var clip = hornClips[Mathf.Clamp(hornSoundType, 0, hornClips.Count - 1)];
            if (clip != null) audioSource.PlayOneShot(clip);
            // Honking scares nearby pedestrians.
            if (NPCManager.Instance != null) NPCManager.Instance.BroadcastPanic(transform.position, 12f);
        }

        void Update()
        {
            if (controller == null) return;
            isSitting = controller.IsInVehicle;
            if (isSitting)
            {
                SpeedTextUpdate(vehicleType);
                return;
            }
            if (controller.State != PlayerController.PlayerState.OnFoot) return;

            var v = controller.FindNearestVehicle();
            if (v != null && Vector3.Distance(v.transform.position, transform.position) > distanceToEnter + 2f) v = null;
            if (v == nearVehicle) return;
            if (nearVehicle != null)
            {
                if (nearVehicle.GetComponent<BikeDetails>() != null) OnTriggerExitBike();
                else OnTriggerExitCar(nearVehicle.gameObject);
            }
            nearVehicle = v;
            if (v == null) return;
            var bd = v.GetComponent<BikeDetails>();
            if (bd != null || v is BikeController || v is BikeDriving) OnTriggerBikeEnter(v.gameObject);
            else OnTriggerEnterCar(v.gameObject);
        }

        public void OnTriggerEnterCar(GameObject car)
        {
            vehicle = car;
            carDetails = car != null ? car.GetComponent<CarDetails>() : null;
            vehicleType = VehicleType.Car;
            ShowEnterButton();
        }

        public void OnTriggerExitCar(GameObject car)
        {
            if (vehicle != car) return;
            vehicle = null;
            carDetails = null;
            vehicleType = VehicleType.None;
            HideEnterButton();
        }

        public void ShowEnterButton()
        {
            if (enterButton != null) enterButton.SetActive(true);
        }

        public void HideEnterButton()
        {
            if (enterButton != null) enterButton.SetActive(false);
        }

        public void OnTriggerBikeEnter(BikeDetails bikeDetails, BikeDriving bikeControl)
        {
            this.bikeDetails = bikeDetails;
            bikeDriving = bikeControl;
            vehicle = bikeDetails != null ? bikeDetails.gameObject : bikeControl != null ? bikeControl.gameObject : null;
            vehicleType = VehicleType.Bike;
            ShowEnterButton();
        }

        public void OnTriggerBikeEnter(GameObject bike)
        {
            if (bike == null) return;
            OnTriggerBikeEnter(bike.GetComponent<BikeDetails>(), bike.GetComponent<BikeDriving>());
        }

        public void OnTriggerExitBike()
        {
            if (vehicleType != VehicleType.Bike) return;
            bikeDetails = null;
            bikeDriving = null;
            vehicle = null;
            vehicleType = VehicleType.None;
            HideEnterButton();
        }

        public void DisableSpeedText()
        {
            if (speedText != null) speedText.gameObject.SetActive(false);
        }

        public void PressExitButton()
        {
            if (controller == null || !controller.IsInVehicle) return;
            controller.ExitVehicle();
        }

        public void PressEnterButton()
        {
            onEnterButtonPressed?.Invoke();
            AfterPressEnterButton();
        }

        public void AfterPressEnterButton()
        {
            if (controller == null) return;
            if (controller.IsInVehicle) { PressExitButton(); return; }
            EnterIntoVehicle();
        }

        public void EnterIntoVehicle()
        {
            var target = vehicle != null ? vehicle.GetComponent<VehicleBase>() : null;
            if (target != null && target.CanEnter(controller)) controller.BeginEnterVehicle(target);
            else controller.TryEnterNearestVehicle();
        }

        void HandleEntered(VehicleBase v)
        {
            HideEnterButton();
            vehicle = v.gameObject;
            carDetails = v.GetComponent<CarDetails>();
            bikeDetails = v.GetComponent<BikeDetails>();
            bikeDriving = v as BikeDriving;
            bikeDrivingEnabled = bikeDriving != null;
            vehicleType = bikeDetails != null || v is BikeController || v is BikeDriving ? VehicleType.Bike : VehicleType.Car;
            if (exitButton != null) exitButton.SetActive(true);
            if (carExitButton != null) carExitButton.SetActive(vehicleType == VehicleType.Car);
            ToggleHornBtn(vehicleType == VehicleType.Car);
            if (driftModeImage != null) driftModeImage.color = isDriftMode ? activatedDriftColor : deactivatedDriftColor;
            if (isDriftMode) ApplyDrift(v as CarController, true);
            onActivePlayerChanged?.Invoke();
        }

        void HandleExited(VehicleBase v)
        {
            ApplyDrift(driftCar, false);
            if (exitButton != null) exitButton.SetActive(false);
            if (carExitButton != null) carExitButton.SetActive(false);
            ToggleHornBtn(false);
            DisableSpeedText();
            vehicleType = VehicleType.None;
            vehicle = null;
            nearVehicle = null;
            bikeDrivingEnabled = false;
            onActivePlayerChanged?.Invoke();
        }

        /// <summary>Drift mode: lower rear grip so the car slides more easily.</summary>
        public void ToggleDriftMode()
        {
            isDriftMode = !isDriftMode;
            if (driftModeImage != null) driftModeImage.color = isDriftMode ? activatedDriftColor : deactivatedDriftColor;
            var car = controller != null ? controller.CurrentVehicle as CarController : null;
            ApplyDrift(car, isDriftMode);
        }

        void ApplyDrift(CarController car, bool on)
        {
            if (on)
            {
                if (car == null || driftCar == car) return;
                ApplyDrift(driftCar, false);
                driftCar = car;
                driftOriginalGrip = car.handbrakeGripFactor;
                car.handbrakeGripFactor = Mathf.Max(0.1f, driftOriginalGrip * 0.6f);
                car.baseSidewaysStiffness *= 0.8f;
            }
            else if (driftCar != null)
            {
                driftCar.handbrakeGripFactor = driftOriginalGrip;
                driftCar.baseSidewaysStiffness /= 0.8f;
                driftCar = null;
            }
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null) return;
            lastCrashForce = rb.linearVelocity.magnitude;
        }
    }
}
