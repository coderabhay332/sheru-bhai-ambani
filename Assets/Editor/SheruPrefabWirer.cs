using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Adds game scripts/components to the ripped prefabs and assigns controllers and fields.</summary>
public static class SheruPrefabWirer
{
    public const string PrefabDir = "Assets/Prefabs/";
    const string CtrlDir = "Assets/AnimatorController/";

    public static readonly string[] Cars =
    {
        "AMG", "Buggati Chiron", "CTR", "Coupe", "Ferrari Laferrari", "Ferrari SF90", "F1", "F1 Gold", "Jeep",
        "Koenigsegg Agera", "Koenigsegg Jesko", "Koenigsegg Jesko Absolut", "Lamborghini Huracan",
        "Lamborghini Terzo", "M3_E36", "M3_E46_New", "M5_E30", "Mclaren 765LT", "Model_Skyline", "Pickup",
        "Police Sedan", "Porsche GT3 RS", "Rolls Royce", "SVJ", "Sian", "Truck", "Van", "Buggy"
    };
    public static readonly string[] Bikes =
    {
        "BMW M1000RR", "BMW R1200GS", "Ducati Diavel", "Ducati V4r Fixed", "Ghost Rider Bike", "GTA 5 Brinjal Fixed",
        "GTA 5 Tron", "Harley Davidson Fatboy 1", "Hayabusa Gen 2", "Hayabusa Gen 3 Red", "Hero Splendor 1",
        "KTM Dirt Bike", "KTM Duke 200", "KTM Duke 690 Orange", "KTM Duke 690 White", "KTM RC 200", "KTM RC8",
        "MotoGP Redbull", "MotoGP Yahama", "Ninja H2r Fixed", "Ninja Z1000", "Ninja ZX10R", "Pulsar 150",
        "Royal Enfield Classic 350 1", "Royal Enfield Hunter 350 1", "Tomahawk", "Yahama R1", "Cycle"
    };
    public static readonly string[] Pedestrians =
    {
        "Old Man NPC", "School Person Casual Man", "School Person Red Dress Woman", "School Person Sporty Woman",
        "School Person Striped Man", "School Person Suit Man", "Thief NPC"
    };
    public static readonly string[] Bodyguards = { "Rhino Bodyguard", "Black Panther Bodyguard", "Tiger Bodyguard", "Wolf Bodyguard" };
    public static readonly string[] BikeDrivers =
    {
        "Combat_business04_m BikeDriver", "Combat_business19_f BikeDriver", "Combat_sportive01_f BikeDriver", "Flee_casual07_m BikeDriver"
    };
    public static readonly string[] CarDrivers = { "Model_Sofie@Driving by BUMSTRUM" };
    public static readonly string[] Animals = { "Deer NPC", "Donkey NPC", "Fox NPC", "Poodle NPC", "Snake NPC" };
    public static readonly string[] Police = { "Police Dog Car Driver", "Police Dog Sitting", "Police Dog Standing", "Police Dog Walking" };
    public static readonly string[] Weapons = { "RPG -7", "GrenadeModel", "Sticky bomb" };

    [MenuItem("Sheru Bhai/Wire All Prefabs")]
    public static void WireAll()
    {
        int n = 0;
        foreach (var p in Cars) n += Edit(p, WireCar);
        foreach (var p in Bikes) n += Edit(p, WireBike);
        foreach (var p in Pedestrians) n += Edit(p, g => WirePed(g, "NPCController", NPCRole.Civilian, WeaponType.Unarmed));
        foreach (var p in Bodyguards) n += Edit(p, g => WirePed(g, "CustomNPCController", NPCRole.Gangster, WeaponType.Pistol));
        foreach (var p in BikeDrivers) n += Edit(p, g => WirePed(g, "NPCBikeController", NPCRole.Civilian, WeaponType.Unarmed));
        foreach (var p in CarDrivers) n += Edit(p, g => WirePed(g, "CarDriverController", NPCRole.Civilian, WeaponType.Unarmed));
        foreach (var p in Police) n += Edit(p, g => WirePed(g, "Police_AnimatorController", NPCRole.Police, WeaponType.Pistol));
        foreach (var p in Animals) n += Edit(p, WireAnimal);
        foreach (var p in Weapons) n += Edit(p, WireWeapon);
        AssetDatabase.SaveAssets();
        Debug.Log($"[SheruPrefabWirer] Wired {n} prefabs.");
    }

    // ---------- helpers ----------
    static int Edit(string name, System.Action<GameObject> wire)
    {
        string path = PrefabDir + name + ".prefab";
        if (!File.Exists(path)) { Debug.LogWarning("[SheruPrefabWirer] Missing prefab " + path); return 0; }
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Ripped prefabs reference scripts that do not exist in this project.
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            wire(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return 1;
    }

    public static T Ensure<T>(GameObject g) where T : Component
    {
        var c = g.GetComponent<T>();
        return c != null ? c : g.AddComponent<T>();
    }

    public static Transform FindDeep(Transform root, params string[] names)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            foreach (var n in names)
                if (t.name.Trim().Equals(n, System.StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    public static RuntimeAnimatorController Ctrl(string name) =>
        AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CtrlDir + name + ".controller");

    static void AssignController(GameObject g, string ctrlName)
    {
        var anim = g.GetComponent<Animator>();
        if (anim == null) anim = g.GetComponentInChildren<Animator>(true);
        if (anim == null) anim = g.AddComponent<Animator>();
        var c = Ctrl(ctrlName);
        if (c != null) anim.runtimeAnimatorController = c;
        else Debug.LogWarning("[SheruPrefabWirer] Controller not found: " + ctrlName);
    }

    static void AddChildPrefab(GameObject root, string prefabName, Vector3 localPos)
    {
        if (FindDeep(root.transform, prefabName) != null) return;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + prefabName + ".prefab");
        if (src == null) return;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = Quaternion.identity;
    }

    static void SetupEnterPoints(GameObject g, VehicleBase v, MovePlayerToCarLocation mp)
    {
        v.enterPoint = FindDeep(g.transform, "CarEnterPoint", "BikeEnterLeftSide", "EnterPos");
        var extra = new List<Transform>();
        foreach (var n in new[] { "CarEnterPointLeft", "PassengerEnterPoint", "BikeEnterRightSide" })
        { var t = FindDeep(g.transform, n); if (t != null) extra.Add(t); }
        v.enterExtraPoints = extra.ToArray();
        v.seatPoint = FindDeep(g.transform, "DriverPos", "FrontDriverPosL", "Sitpos");
        v.exitPoint = FindDeep(g.transform, "StartPosForExit");
        v.cameraTarget = FindDeep(g.transform, "camTarget", "View-1") ?? g.transform;
        mp.targetCar = v;
        mp.enterPoints = v.enterPoint != null ? new[] { v.enterPoint } : new Transform[0];
    }

    // ---------- vehicles ----------
    static void WireCar(GameObject g)
    {
        var rb = Ensure<Rigidbody>(g);
        rb.mass = 1500f;
        var car = Ensure<CarController>(g);
        Ensure<VehicleSongs>(g);
        Ensure<PlayerHealth>(g);
        var mp = Ensure<MovePlayerToCarLocation>(g);
        SetupEnterPoints(g, car, mp);

        var wcs = g.GetComponentsInChildren<WheelCollider>(true);
        var list = new List<CarController.Wheel>();
        foreach (var wc in wcs)
        {
            Vector3 local = g.transform.InverseTransformPoint(wc.transform.position);
            bool front = local.z > 0f;
            // The visual wheel is a child of the collider, or a sibling with a matching name.
            Transform visual = wc.transform.childCount > 0 ? wc.transform.GetChild(0) : wc.transform;
            list.Add(new CarController.Wheel
            {
                wheelCollider = wc, wheelTransform = visual, steer = front, drive = !front || wcs.Length <= 2,
                brake = true, handbrake = !front,
                sidewaysForceFactor = 0f, sidewaysForceFactor_SpeedLimit = 0f
            });
        }
        car.wheels = list.ToArray();
        car.centerOfMass = FindDeep(g.transform, "CenterOfMass", "COM");

        // Engine audio source (clip assigned by SheruAudioWirer).
        if (car.engineAudio == null)
        {
            var existing = g.GetComponents<AudioSource>().FirstOrDefault();
            car.engineAudio = existing != null ? existing : g.AddComponent<AudioSource>();
        }
        car.engineAudio.loop = true; car.engineAudio.playOnAwake = false; car.engineAudio.spatialBlend = 1f;

        AssignController(g, "CarDriverController");
        if (g.name.StartsWith("Police Sedan")) AddChildPrefab(g, "Sirens", new Vector3(0f, 1.5f, 0f));
        AddChildPrefab(g, "BrakeLight", new Vector3(0f, 0.7f, -2f));
        AddChildPrefab(g, "HeadLight", new Vector3(0f, 0.7f, 2f));
    }

    static void WireBike(GameObject g)
    {
        var rb = Ensure<Rigidbody>(g);
        if (rb.mass < 100f) rb.mass = 200f;
        var bike = Ensure<BikeController>(g);
        Ensure<VehicleSongs>(g);
        var mp = Ensure<MovePlayerToCarLocation>(g);
        SetupEnterPoints(g, bike, mp);

        var wcs = g.GetComponentsInChildren<WheelCollider>(true)
            .OrderByDescending(w => g.transform.InverseTransformPoint(w.transform.position).z).ToArray();
        if (wcs.Length > 0) { bike.frontWheel = wcs[0]; bike.frontWheelMesh = wcs[0].transform.childCount > 0 ? wcs[0].transform.GetChild(0) : null; }
        if (wcs.Length > 1) { bike.rearWheel = wcs[wcs.Length - 1]; bike.rearWheelMesh = bike.rearWheel.transform.childCount > 0 ? bike.rearWheel.transform.GetChild(0) : null; }
        bike.handlebar = FindDeep(g.transform, "Handlebar", "Handle", "Steer");
        bike.centerOfMass = FindDeep(g.transform, "CenterOfMass", "COM");
        if (bike.engineAudio == null)
        {
            var existing = g.GetComponents<AudioSource>().FirstOrDefault();
            bike.engineAudio = existing != null ? existing : g.AddComponent<AudioSource>();
        }
        bike.engineAudio.loop = true; bike.engineAudio.playOnAwake = false; bike.engineAudio.spatialBlend = 1f;
    }

    // ---------- NPCs ----------
    static void WirePed(GameObject g, string ctrl, NPCRole role, WeaponType weapon)
    {
        var npc = Ensure<PedNPCTree>(g);
        npc.role = role;
        npc.weaponType = weapon;
        npc.poolKey = g.name;
        StandardNpcBody(g, ctrl);
    }

    static void WireAnimal(GameObject g)
    {
        var npc = Ensure<AnimalNPCTree>(g);
        npc.role = NPCRole.Animal;
        npc.poolKey = g.name;
        npc.kind = g.name.StartsWith("Donkey") ? AnimalNPCTree.AnimalKind.Cow
                 : g.name.StartsWith("Deer") ? AnimalNPCTree.AnimalKind.Goat : AnimalNPCTree.AnimalKind.Dog;
        npc.aggressive = g.name.StartsWith("Poodle") || g.name.StartsWith("Fox") || g.name.StartsWith("Snake");
        StandardNpcBody(g, "BoingUltimate");
    }

    static void StandardNpcBody(GameObject g, string ctrl)
    {
        AssignController(g, ctrl);
        var agent = Ensure<NavMeshAgent>(g);
        agent.radius = 0.3f; agent.height = 1.8f; agent.speed = 3.5f;
        var col = Ensure<CapsuleCollider>(g);
        col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0f, 0.9f, 0f);
        var rb = Ensure<Rigidbody>(g);
        rb.isKinematic = true;
    }

    // ---------- weapons ----------
    static void WireWeapon(GameObject g)
    {
        var w = Ensure<WeaponBase>(g);
        w.weaponType = g.name.StartsWith("RPG") ? WeaponType.Rifle : WeaponType.Pistol;
        w.displayName = g.name;
        w.muzzle = FindDeep(g.transform, "Muzzle", "Flame_Particles") ?? g.transform;
        var col = Ensure<BoxCollider>(g);
        col.isTrigger = true;
        var pickup = Ensure<WeaponPickup>(g);
        pickup.kind = WeaponPickup.PickupKind.Weapon;
        pickup.weaponType = w.weaponType;
    }
}
