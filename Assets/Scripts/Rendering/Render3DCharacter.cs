using Akshat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Renders a character (or vehicle) preview into a RenderTexture shown on a RawImage,
/// e.g. on the character-select screen. Drag on the image to spin the model.
/// The preview stage is placed far below the world so it never appears in gameplay.
/// </summary>
public class Render3DCharacter : MonoBehaviour, IDragHandler
{
    public RawImage target;
    public int textureSize = 512;
    public Vector3 stagePosition = new Vector3(0f, -500f, 0f);
    public float cameraDistance = 3.2f;
    public float cameraHeight = 1.1f;
    public float autoRotateSpeed = 20f;
    public float dragSpeed = 0.4f;
    public Color background = new Color(0.08f, 0.08f, 0.12f, 1f);

    Camera previewCam;
    RenderTexture rt;
    Transform stage;
    GameObject model;
    Light keyLight;
    float yaw;
    float lastDragTime = -10f;

    public GameObject CurrentModel => model;

    void Awake()
    {
        if (target == null) target = GetComponent<RawImage>();
        stage = new GameObject("PreviewStage").transform;
        stage.position = stagePosition;

        rt = new RenderTexture(textureSize, textureSize, 24, RenderTextureFormat.ARGB32) { name = "CharacterPreviewRT", antiAliasing = 2 };
        rt.Create();

        var camGo = new GameObject("PreviewCamera");
        camGo.transform.SetParent(stage, false);
        camGo.transform.localPosition = new Vector3(0f, cameraHeight, -cameraDistance);
        camGo.transform.LookAt(stage.position + Vector3.up * (cameraHeight * 0.85f));
        previewCam = camGo.AddComponent<Camera>();
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = background;
        previewCam.targetTexture = rt;
        previewCam.fieldOfView = 35f;
        previewCam.nearClipPlane = 0.1f;
        previewCam.farClipPlane = 20f;
        previewCam.depth = -20;

        var lightGo = new GameObject("PreviewLight");
        lightGo.transform.SetParent(stage, false);
        lightGo.transform.localPosition = new Vector3(1.5f, 3f, -2f);
        lightGo.transform.LookAt(stage.position + Vector3.up);
        keyLight = lightGo.AddComponent<Light>();
        keyLight.type = LightType.Spot;
        keyLight.range = 10f;
        keyLight.spotAngle = 60f;
        keyLight.intensity = 2.5f;

        if (target != null) target.texture = rt;
    }

    public void ShowCharacter(Character c)
    {
        var gm = GameManager.Instance;
        GameObject prefab = null;
        if (gm != null && gm.characterList != null && (int)c < gm.characterList.Count) prefab = gm.characterList[(int)c];
        if (prefab != null) ShowModel(Instantiate(prefab));
        else
        {
            var data = CharacterData.Load(c);
            var body = PrimitiveFactory.CreateHumanoidBody(data.bodyColor, data.headColor);
            ShowModel(body);
        }
    }

    public void ShowModel(GameObject instance)
    {
        if (model != null) Destroy(model);
        model = instance;
        if (model == null) return;

        // Strip gameplay behaviour; we only want visuals.
        foreach (var mb in model.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
        foreach (var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;
        foreach (var rb in model.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;
        var agent = model.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.enabled = false;

        model.transform.SetParent(stage, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
        FrameModel();
    }

    void FrameModel()
    {
        var rs = model.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        float size = Mathf.Max(b.size.y, b.size.x * 0.8f, b.size.z * 0.8f);
        float dist = size / (2f * Mathf.Tan(previewCam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1.25f;
        previewCam.transform.position = b.center + new Vector3(0f, size * 0.1f, -dist);
        previewCam.transform.LookAt(b.center);
    }

    public void OnDrag(PointerEventData e)
    {
        yaw -= e.delta.x * dragSpeed;
        lastDragTime = Time.unscaledTime;
    }

    void Update()
    {
        if (model == null) return;
        if (Time.unscaledTime - lastDragTime > 2f) yaw += autoRotateSpeed * Time.unscaledDeltaTime;
        model.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
    }

    void OnDestroy()
    {
        if (stage != null) Destroy(stage.gameObject);
        if (rt != null) { rt.Release(); Destroy(rt); }
    }
}
