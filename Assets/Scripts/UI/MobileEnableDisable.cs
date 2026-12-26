using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows/hides groups of mobile controls. Used by menus (hide controls while open) and the HUD
/// (on-foot vs. driving button sets). Controls hide automatically on desktop if desired.
/// </summary>
public class MobileEnableDisable : MonoBehaviour
{
    public List<GameObject> onFootControls = new List<GameObject>();
    public List<GameObject> vehicleControls = new List<GameObject>();
    public List<GameObject> alwaysControls = new List<GameObject>();
    [Tooltip("Hide all touch controls on non-mobile platforms (keyboard/gamepad still work).")]
    public bool hideOnDesktop;

    bool inVehicle;
    bool controlsVisible = true;

    public bool ControlsVisible => controlsVisible;

    void Start()
    {
        if (hideOnDesktop && !Application.isMobilePlatform) controlsVisible = false;
        Apply();
    }

    public void SetVehicleMode(bool vehicle)
    {
        inVehicle = vehicle;
        Apply();
    }

    /// <summary>Show or hide every mobile control (e.g. while a menu is open).</summary>
    public void SetControlsVisible(bool visible)
    {
        controlsVisible = visible;
        Apply();
    }

    public void EnableControls() => SetControlsVisible(true);
    public void DisableControls() => SetControlsVisible(false);

    void Apply()
    {
        foreach (var g in onFootControls) if (g != null) g.SetActive(controlsVisible && !inVehicle);
        foreach (var g in vehicleControls) if (g != null) g.SetActive(controlsVisible && inVehicle);
        foreach (var g in alwaysControls) if (g != null) g.SetActive(controlsVisible);
    }
}
