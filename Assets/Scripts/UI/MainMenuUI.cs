using System;
using Akshat;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu: character selection with a live 3D preview, garage, steering mode toggle and Play.
/// Builds its own UI when nothing is assigned.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    public Render3DCharacter preview;
    public CartScreenUI garage;

    UIText characterName, steeringLabel;
    int characterIndex;
    int characterCount;

    void Awake()
    {
        var gm = GameManager.EnsureInstance();
        GameInput.Initialize();
        characterCount = Enum.GetValues(typeof(Character)).Length;
        characterIndex = (int)gm.character;

        if (Camera.main == null)
        {
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
            cam.gameObject.AddComponent<AudioListener>();
        }
        Build();
    }

    void Start() => RefreshCharacter();

    void Build()
    {
        var canvas = UIFactory.CreateCanvas("MenuCanvas", 0);
        var root = UIFactory.Stretch(canvas.transform, "Menu");
        root.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.05f, 0.1f, 1f);

        UIFactory.Text(root, "Title", "SHERU BHAI", 110, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1200f, 140f),
            TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.15f));

        if (preview == null)
        {
            var raw = new GameObject("CharacterPreview", typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)raw.transform;
            rt.SetParent(root, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(620f, 620f);
            rt.anchoredPosition = new Vector2(0f, -20f);
            preview = raw.AddComponent<Render3DCharacter>();
        }

        characterName = UIFactory.Text(root, "CharacterName", "", 56, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -370f), new Vector2(800f, 80f));
        UIFactory.Button(root, "Prev", "<", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, -20f), new Vector2(120f, 120f),
            new Color(1f, 1f, 1f, 0.2f), () => StepCharacter(-1), 64);
        UIFactory.Button(root, "Next", ">", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420f, -20f), new Vector2(120f, 120f),
            new Color(1f, 1f, 1f, 0.2f), () => StepCharacter(1), 64);

        UIFactory.Button(root, "Play", "PLAY", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 60f), new Vector2(380f, 140f),
            new Color(0.2f, 0.75f, 0.3f, 1f), Play, 60);
        UIFactory.Button(root, "Garage", "GARAGE", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 60f), new Vector2(320f, 110f),
            new Color(0.85f, 0.55f, 0.1f, 1f), () => garage.Open(), 44);
        var steer = UIFactory.Button(root, "Steering", "", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 190f), new Vector2(320f, 90f),
            new Color(1f, 1f, 1f, 0.2f), ToggleSteering, 32);
        steeringLabel = UIFactory.Text(steer.transform, "Label", "", 32, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 90f));
        UpdateSteeringLabel();

        if (garage == null)
        {
            var g = new GameObject("Garage", typeof(RectTransform));
            g.transform.SetParent(canvas.transform, false);
            garage = g.AddComponent<CartScreenUI>();
        }
    }

    void StepCharacter(int dir)
    {
        characterIndex = (characterIndex + dir + characterCount) % characterCount;
        GameManager.Instance.SetCharacter((Character)characterIndex);
        RefreshCharacter();
    }

    void RefreshCharacter()
    {
        var c = (Character)characterIndex;
        characterName.text = CharacterData.Load(c).displayName;
        if (preview != null) preview.ShowCharacter(c);
    }

    void ToggleSteering()
    {
        var gm = GameManager.Instance;
        gm.SetSteering(gm.carSteeringIndexType == CarSteeringIndexType.Touch ? CarSteeringIndexType.SteeringWheel : CarSteeringIndexType.Touch);
        UpdateSteeringLabel();
    }

    void UpdateSteeringLabel()
    {
        if (steeringLabel == null) return;
        steeringLabel.text = "Steering: " + (GameManager.Instance.carSteeringIndexType == CarSteeringIndexType.Touch ? "Touch" : "Wheel");
    }

    void Play()
    {
        GameManager.Instance.Save();
        SceneLoader.Load(SceneLoader.GameWorldScene);
    }
}
