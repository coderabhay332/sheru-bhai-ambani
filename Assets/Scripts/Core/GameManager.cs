using System.Collections.Generic;
using UnityEngine;

namespace Akshat
{
    /// <summary>
    /// Global singleton that carries the player's choices (character, car, bike, steering mode)
    /// from the menu into the gameplay scene. Survives scene loads and persists to PlayerPrefs.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Character List")]
        public List<GameObject> characterList = new List<GameObject>();

        [Space(30)]
        [Header("Data to pass to the next scene")]
        public CarSteeringIndexType carSteeringIndexType = CarSteeringIndexType.Touch;
        public Character character = Character.FRANKLIN;
        public bool isFranklin = true;
        public bool isPrefabCharacter;
        public int uiCarIndex;
        public int uiBikeIndex;
        [Tooltip("Explicit player prefab override. Takes priority over characterList.")]
        public GameObject Prefab;

        [Header("Economy")]
        public int startingCoins = 5000;

        const string KeyCharacter = "sb_character";
        const string KeyCar = "sb_car";
        const string KeyBike = "sb_bike";
        const string KeySteering = "sb_steering";
        const string KeyCoins = "sb_coins";

        public event System.Action<int> OnCoinsChanged;

        public int Coins
        {
            get => PlayerPrefs.GetInt(KeyCoins, startingCoins);
            private set
            {
                PlayerPrefs.SetInt(KeyCoins, Mathf.Max(0, value));
                PlayerPrefs.Save();
                OnCoinsChanged?.Invoke(Coins);
            }
        }

        /// <summary>Returns the existing instance, adopting one in the scene or creating a new one.</summary>
        public static GameManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<GameManager>();
            if (existing != null) { existing.Awake(); return existing; }
            var go = new GameObject("GameManager");
            return go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            if (Instance == this) return;
            Instance = this;
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            Load();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit() => Save();

        /// <summary>Prefab to spawn for the player, or null to use the procedural fallback.</summary>
        public GameObject GetCharacterPrefab()
        {
            if (Prefab != null) return Prefab;
            int i = (int)character;
            if (characterList != null && i >= 0 && i < characterList.Count) return characterList[i];
            return null;
        }

        /// <summary>True when the selected character is Franklin (the default rig with full animation set).</summary>
        public bool IsFranklin()
        {
            isFranklin = character == Character.FRANKLIN && !isPrefabCharacter;
            return isFranklin;
        }

        public void SetCharacter(Character c)
        {
            character = c;
            isPrefabCharacter = Prefab != null;
            isFranklin = c == Character.FRANKLIN && !isPrefabCharacter;
            Save();
        }

        public void SetSteering(CarSteeringIndexType type)
        {
            carSteeringIndexType = type;
            Save();
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            Coins -= amount;
            return true;
        }

        public void AddCoins(int amount)
        {
            if (amount > 0) Coins += amount;
        }

        public bool IsOwned(string itemKey, bool ownedByDefault) =>
            PlayerPrefs.GetInt("sb_owned_" + itemKey, ownedByDefault ? 1 : 0) == 1;

        public void SetOwned(string itemKey)
        {
            PlayerPrefs.SetInt("sb_owned_" + itemKey, 1);
            PlayerPrefs.Save();
        }

        public void Save()
        {
            PlayerPrefs.SetInt(KeyCharacter, (int)character);
            PlayerPrefs.SetInt(KeyCar, uiCarIndex);
            PlayerPrefs.SetInt(KeyBike, uiBikeIndex);
            PlayerPrefs.SetInt(KeySteering, (int)carSteeringIndexType);
            PlayerPrefs.Save();
        }

        void Load()
        {
            character = (Character)PlayerPrefs.GetInt(KeyCharacter, (int)character);
            uiCarIndex = PlayerPrefs.GetInt(KeyCar, uiCarIndex);
            uiBikeIndex = PlayerPrefs.GetInt(KeyBike, uiBikeIndex);
            carSteeringIndexType = (CarSteeringIndexType)PlayerPrefs.GetInt(KeySteering, (int)carSteeringIndexType);
            isPrefabCharacter = Prefab != null;
            isFranklin = character == Character.FRANKLIN && !isPrefabCharacter;
        }
    }
}
