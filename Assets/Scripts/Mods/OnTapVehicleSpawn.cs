using Akshat;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mod-menu item button. Tapping spawns the vehicle (or switches character) for its
/// category/index, then closes the mod screen.
/// </summary>
[RequireComponent(typeof(Button))]
public class OnTapVehicleSpawn : MonoBehaviour
{
    public ModMenuOptions category = ModMenuOptions.Car;
    public int index;
    public GameplayModScreen screen;
    public bool closeOnTap = true;

    void Awake() => GetComponent<Button>().onClick.AddListener(OnTap);

    void OnDestroy()
    {
        var b = GetComponent<Button>();
        if (b != null) b.onClick.RemoveListener(OnTap);
    }

    public void OnTap()
    {
        if (category == ModMenuOptions.Character)
        {
            var c = (Character)index;
            if (GameManager.Instance != null) GameManager.Instance.SetCharacter(c);
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                var data = CharacterData.Load(c);
                player.ApplyCharacterData(data);
                PrimitiveFactory.ApplyCharacterLook(player.gameObject, data);
            }
        }
        else
        {
            var spawner = UiCarSpawner.Instance;
            if (spawner == null) { Debug.LogWarning("[OnTapVehicleSpawn] No UiCarSpawner in scene."); return; }
            var v = spawner.Spawn(category, index);
            if (v != null && GameManager.Instance != null)
            {
                if (category == ModMenuOptions.Car) GameManager.Instance.uiCarIndex = index;
                else if (category == ModMenuOptions.Bike) GameManager.Instance.uiBikeIndex = index;
            }
        }
        if (closeOnTap && screen != null) screen.CloseScreen();
    }
}
