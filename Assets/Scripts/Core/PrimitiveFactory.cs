using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Builds fully working gameplay objects from Unity primitives. Used whenever a prefab slot
/// is empty, so the game is playable before art is imported. Objects are assembled while
/// inactive so component Awake() runs only after configuration is complete.
/// </summary>
public static class PrimitiveFactory
{
    static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
    static Material baseMaterial;

    static readonly Color[] carColors =
    {
        new Color(0.85f, 0.1f, 0.1f), new Color(0.95f, 0.95f, 0.95f), new Color(0.1f, 0.1f, 0.1f),
        new Color(0.95f, 0.8f, 0.1f), new Color(0.15f, 0.35f, 0.85f), new Color(0.6f, 0.6f, 0.62f),
        new Color(0.1f, 0.45f, 0.2f)
    };

    public static Color RandomCarColor() => carColors[Random.Range(0, carColors.Length)];

    // ---------------- Materials ----------------

    public static Material GetMaterial(Color c)
    {
        if (materials.TryGetValue(c, out var m) && m != null) return m;
        if (baseMaterial == null)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMaterial = tmp.GetComponent<Renderer>().sharedMaterial;
            Object.Destroy(tmp);
        }
        m = new Material(baseMaterial) { name = "Prim_" + ColorUtility.ToHtmlStringRGB(c), color = c };
        materials[c] = m;
        return m;
    }

    public static void Tint(GameObject go, Color c)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = GetMaterial(c);
    }

    static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Color color,
        bool keepCollider = false, Quaternion? rot = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial(color);
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // ---------------- Characters ----------------

    /// <summary>Simple humanoid figure (no colliders), pivot at the feet.</summary>
    public static GameObject CreateHumanoidBody(Color body, Color head)
    {
        var root = new GameObject("Body");
        var t = root.transform;
        Color legs = body * 0.55f; legs.a = 1f;
        Part(PrimitiveType.Capsule, t, "Torso", new Vector3(0f, 1.15f, 0f), new Vector3(0.55f, 0.45f, 0.35f), body);
        Part(PrimitiveType.Sphere, t, "Head", new Vector3(0f, 1.7f, 0f), new Vector3(0.3f, 0.32f, 0.3f), head);
        Part(PrimitiveType.Cube, t, "Hair", new Vector3(0f, 1.82f, -0.02f), new Vector3(0.28f, 0.1f, 0.28f), new Color(0.08f, 0.06f, 0.05f));
        Part(PrimitiveType.Cube, t, "LegL", new Vector3(-0.13f, 0.4f, 0f), new Vector3(0.18f, 0.8f, 0.2f), legs);
        Part(PrimitiveType.Cube, t, "LegR", new Vector3(0.13f, 0.4f, 0f), new Vector3(0.18f, 0.8f, 0.2f), legs);
        Part(PrimitiveType.Cube, t, "ArmL", new Vector3(-0.36f, 1.1f, 0f), new Vector3(0.14f, 0.65f, 0.16f), body);
        Part(PrimitiveType.Cube, t, "ArmR", new Vector3(0.36f, 1.1f, 0f), new Vector3(0.14f, 0.65f, 0.16f), body);
        Part(PrimitiveType.Cube, t, "Nose", new Vector3(0f, 1.7f, 0.15f), new Vector3(0.06f, 0.06f, 0.06f), head * 0.9f);
        var hold = new GameObject("HoldPoint").transform;
        hold.SetParent(t, false);
        hold.localPosition = new Vector3(0.36f, 0.85f, 0.15f);
        return root;
    }

    public static void ApplyCharacterLook(GameObject character, CharacterData data)
    {
        if (character == null || data == null) return;
        var body = character.transform.Find("Body");
        if (body == null) return;
        Color legs = data.bodyColor * 0.55f; legs.a = 1f;
        foreach (Transform part in body)
        {
            var r = part.GetComponent<Renderer>();
            if (r == null) continue;
            switch (part.name)
            {
                case "Torso": case "ArmL": case "ArmR": r.sharedMaterial = GetMaterial(data.bodyColor); break;
                case "Head": r.sharedMaterial = GetMaterial(data.headColor); break;
                case "LegL": case "LegR": r.sharedMaterial = GetMaterial(legs); break;
            }
        }
    }

    /// <summary>Complete player: CharacterController + all player scripts + body.</summary>
    public static GameObject CreatePlayer(CharacterData data)
    {
        var go = new GameObject("Player");
        go.SetActive(false);
        TrySetTag(go, "Player");
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.slopeLimit = 50f;
        cc.stepOffset = 0.4f;
        cc.skinWidth = 0.05f;
        var body = CreateHumanoidBody(data != null ? data.bodyColor : new Color(0.9f, 0.55f, 0.2f), data != null ? data.headColor : new Color(0.85f, 0.65f, 0.5f));
        body.transform.SetParent(go.transform, false);
        go.AddComponent<PlayerHealth>();
        go.AddComponent<MovePlayerToCarLocation>();
        var pc = go.AddComponent<PlayerController>();
        pc.weaponHoldPoint = body.transform.Find("HoldPoint");
        go.AddComponent<PlayerImpactCheck>();
        go.SetActive(true);
        if (data != null) pc.ApplyCharacterData(data);
        return go;
    }

    static void TrySetTag(GameObject go, string tag)
    {
        try { go.tag = tag; } catch (UnityException) { }
    }

    /// <summary>Pooled pedestrian/police/gang NPC. Returned inactive.</summary>
    public static GameObject CreatePed(PedRole role)
    {
        var go = new GameObject(role + "_NPC");
        go.SetActive(false);
        Color body, head = new Color(Random.Range(0.55f, 0.8f), Random.Range(0.4f, 0.6f), Random.Range(0.3f, 0.45f));
        switch (role)
        {
            case PedRole.Police: body = new Color(0.75f, 0.65f, 0.4f); break; // khaki uniform
            case PedRole.Gangster: body = new Color(0.12f, 0.12f, 0.12f); break;
            default: body = Color.white; break;
        }
        var bodyGo = CreateHumanoidBody(body, head);
        bodyGo.transform.SetParent(go.transform, false);
        if (role == PedRole.Police)
            Part(PrimitiveType.Cube, bodyGo.transform, "Cap", new Vector3(0f, 1.87f, 0.02f), new Vector3(0.32f, 0.08f, 0.34f), new Color(0.6f, 0.5f, 0.25f));
        if (role == PedRole.Gangster)
            Part(PrimitiveType.Cube, bodyGo.transform, "Bandana", new Vector3(0f, 1.8f, 0f), new Vector3(0.32f, 0.06f, 0.32f), new Color(0.8f, 0.1f, 0.1f));

        var col = go.AddComponent<CapsuleCollider>();
        col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0f, 0.9f, 0f);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 70f;
        rb.isKinematic = true;
        var agent = go.AddComponent<NavMeshAgent>();
        agent.radius = 0.3f;
        agent.height = 1.8f;
        agent.acceleration = 12f;
        agent.stoppingDistance = 0.3f;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
        agent.avoidancePriority = Random.Range(40, 60);

        var npc = go.AddComponent<PedNPCTree>();
        npc.role = role;
        switch (role)
        {
            case PedRole.Police:
                npc.maxHealth = 120f; npc.aimAccuracy = 0.55f; npc.sightRange = 40f; npc.meleeDamage = 10f; break;
            case PedRole.Gangster:
                npc.maxHealth = 110f; npc.weaponType = WeaponType.Sword; npc.danceChance = 0.02f; npc.prayChance = 0f; break;
            default:
                npc.maxHealth = Random.Range(60f, 100f); npc.bravery = Random.Range(0f, 0.25f); break;
        }

        if (role == PedRole.Civilian)
        {
            var cust = go.AddComponent<NPCCustomize>();
            var parts = new List<Renderer>();
            foreach (var n in new[] { "Torso", "ArmL", "ArmR" })
            {
                var p = bodyGo.transform.Find(n);
                if (p != null) parts.Add(p.GetComponent<Renderer>());
            }
            cust.clothingRenderers = parts.ToArray();
        }
        return go;
    }

    /// <summary>Pooled animal. Returned inactive.</summary>
    public static GameObject CreateAnimal(AnimalNPCTree.AnimalKind kind)
    {
        var go = new GameObject(kind + "_Animal");
        go.SetActive(false);
        Vector3 size; Color c;
        switch (kind)
        {
            case AnimalNPCTree.AnimalKind.Cow: size = new Vector3(0.8f, 0.9f, 1.8f); c = new Color(0.95f, 0.93f, 0.88f); break;
            case AnimalNPCTree.AnimalKind.Goat: size = new Vector3(0.35f, 0.45f, 0.8f); c = new Color(0.4f, 0.3f, 0.2f); break;
            default: size = new Vector3(0.3f, 0.35f, 0.75f); c = new Color(0.7f, 0.5f, 0.3f); break;
        }
        float legH = size.y * 0.7f;
        var body = new GameObject("Body").transform;
        body.SetParent(go.transform, false);
        Part(PrimitiveType.Cube, body, "Torso", new Vector3(0f, legH + size.y * 0.5f, 0f), size, c);
        Part(PrimitiveType.Cube, body, "Head", new Vector3(0f, legH + size.y * 0.9f, size.z * 0.6f), size * 0.45f, c * 0.9f);
        float lx = size.x * 0.35f, lz = size.z * 0.38f;
        foreach (var off in new[] { new Vector3(-lx, 0, lz), new Vector3(lx, 0, lz), new Vector3(-lx, 0, -lz), new Vector3(lx, 0, -lz) })
            Part(PrimitiveType.Cube, body, "Leg", off + Vector3.up * legH * 0.5f, new Vector3(size.x * 0.2f, legH, size.x * 0.2f), c * 0.8f);
        if (kind == AnimalNPCTree.AnimalKind.Cow)
        {
            Part(PrimitiveType.Cube, body, "HornL", new Vector3(-0.15f, legH + size.y * 1.15f, size.z * 0.62f), new Vector3(0.05f, 0.2f, 0.05f), new Color(0.3f, 0.25f, 0.2f));
            Part(PrimitiveType.Cube, body, "HornR", new Vector3(0.15f, legH + size.y * 1.15f, size.z * 0.62f), new Vector3(0.05f, 0.2f, 0.05f), new Color(0.3f, 0.25f, 0.2f));
        }

        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(size.x, legH + size.y, size.z * 1.2f);
        col.center = new Vector3(0f, (legH + size.y) * 0.5f, 0f);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = kind == AnimalNPCTree.AnimalKind.Cow ? 400f : 25f;
        rb.isKinematic = true;
        var agent = go.AddComponent<NavMeshAgent>();
        agent.radius = Mathf.Max(0.25f, size.x * 0.6f);
        agent.height = legH + size.y;
        agent.stoppingDistance = 0.3f;
        var a = go.AddComponent<AnimalNPCTree>();
        a.kind = kind;
        a.aggressive = kind == AnimalNPCTree.AnimalKind.Dog;
        return go;
    }

    // ---------------- Weapons & pickups ----------------

    /// <summary>Weapon object with WeaponBase configured for <paramref name="type"/>.</summary>
    public static GameObject CreateWeaponVisual(WeaponType type)
    {
        var go = new GameObject(type.ToString());
        go.SetActive(false);
        var t = go.transform;
        Color metal = new Color(0.15f, 0.15f, 0.17f);
        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(t, false);
        switch (type)
        {
            case WeaponType.Pistol:
                Part(PrimitiveType.Cube, t, "Slide", new Vector3(0f, 0.05f, 0.08f), new Vector3(0.04f, 0.05f, 0.2f), metal);
                Part(PrimitiveType.Cube, t, "Grip", new Vector3(0f, -0.02f, 0f), new Vector3(0.035f, 0.1f, 0.05f), new Color(0.3f, 0.2f, 0.1f));
                muzzle.localPosition = new Vector3(0f, 0.05f, 0.2f);
                break;
            case WeaponType.Rifle:
                Part(PrimitiveType.Cube, t, "Body", new Vector3(0f, 0.04f, 0.2f), new Vector3(0.05f, 0.08f, 0.6f), metal);
                Part(PrimitiveType.Cube, t, "Mag", new Vector3(0f, -0.06f, 0.22f), new Vector3(0.03f, 0.12f, 0.06f), metal);
                Part(PrimitiveType.Cube, t, "Stock", new Vector3(0f, 0.02f, -0.15f), new Vector3(0.05f, 0.1f, 0.2f), new Color(0.35f, 0.22f, 0.1f));
                muzzle.localPosition = new Vector3(0f, 0.04f, 0.52f);
                break;
            case WeaponType.Sword:
                Part(PrimitiveType.Cube, t, "Blade", new Vector3(0f, 0f, 0.5f), new Vector3(0.02f, 0.06f, 0.9f), new Color(0.85f, 0.85f, 0.9f));
                Part(PrimitiveType.Cube, t, "Guard", new Vector3(0f, 0f, 0.04f), new Vector3(0.04f, 0.18f, 0.03f), new Color(0.7f, 0.55f, 0.1f));
                Part(PrimitiveType.Cube, t, "Hilt", new Vector3(0f, 0f, -0.06f), new Vector3(0.03f, 0.03f, 0.16f), new Color(0.3f, 0.15f, 0.05f));
                break;
        }
        var w = go.AddComponent<WeaponBase>();
        w.ApplyPreset(type);
        w.muzzle = type == WeaponType.Sword ? null : muzzle;
        go.SetActive(true);
        return go;
    }

    public static GameObject CreatePickup(WeaponPickup.PickupKind kind, WeaponType weapon, Vector3 position)
    {
        var go = new GameObject("Pickup_" + (kind == WeaponPickup.PickupKind.Weapon ? weapon.ToString() : kind.ToString()));
        go.SetActive(false);
        go.transform.position = position + Vector3.up * 0.8f;
        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.8f;
        col.isTrigger = true;
        Color c = kind == WeaponPickup.PickupKind.Health ? new Color(0.2f, 0.9f, 0.3f) : kind == WeaponPickup.PickupKind.Armor ? new Color(0.2f, 0.5f, 1f) : new Color(1f, 0.8f, 0.1f);
        Part(PrimitiveType.Cube, go.transform, "Icon", Vector3.zero, new Vector3(0.4f, 0.4f, 0.4f), c, false, Quaternion.Euler(45f, 0f, 45f));
        var p = go.AddComponent<WeaponPickup>();
        p.kind = kind;
        p.weaponType = weapon;
        go.SetActive(true);
        return go;
    }

    // ---------------- Vehicles ----------------

    /// <summary>Drivable 4-wheel car with WheelColliders and a CarController.</summary>
    public static GameObject CreateCar(Color color)
    {
        var go = new GameObject("Car");
        go.SetActive(false);
        var t = go.transform;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 1200f;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.5f;

        var bodyCol = go.AddComponent<BoxCollider>();
        bodyCol.center = new Vector3(0f, 0.85f, 0f);
        bodyCol.size = new Vector3(1.8f, 0.6f, 4.2f);
        var cabinCol = new GameObject("CabinCollider").AddComponent<BoxCollider>();
        cabinCol.transform.SetParent(t, false);
        cabinCol.center = new Vector3(0f, 1.35f, -0.2f);
        cabinCol.size = new Vector3(1.6f, 0.55f, 2.2f);

        var visual = new GameObject("Visual").transform;
        visual.SetParent(t, false);
        Part(PrimitiveType.Cube, visual, "Chassis", new Vector3(0f, 0.85f, 0f), new Vector3(1.8f, 0.6f, 4.2f), color);
        Part(PrimitiveType.Cube, visual, "Cabin", new Vector3(0f, 1.35f, -0.2f), new Vector3(1.6f, 0.55f, 2.2f), color * 0.9f);
        Part(PrimitiveType.Cube, visual, "Windshield", new Vector3(0f, 1.35f, 0.92f), new Vector3(1.5f, 0.45f, 0.05f), new Color(0.3f, 0.5f, 0.6f));
        Part(PrimitiveType.Cube, visual, "RearWindow", new Vector3(0f, 1.35f, -1.32f), new Vector3(1.5f, 0.45f, 0.05f), new Color(0.3f, 0.5f, 0.6f));
        Part(PrimitiveType.Cube, visual, "HeadlightL", new Vector3(-0.6f, 0.9f, 2.11f), new Vector3(0.35f, 0.15f, 0.02f), new Color(1f, 1f, 0.85f));
        Part(PrimitiveType.Cube, visual, "HeadlightR", new Vector3(0.6f, 0.9f, 2.11f), new Vector3(0.35f, 0.15f, 0.02f), new Color(1f, 1f, 0.85f));
        Part(PrimitiveType.Cube, visual, "TaillightL", new Vector3(-0.6f, 0.9f, -2.11f), new Vector3(0.35f, 0.12f, 0.02f), new Color(0.8f, 0.05f, 0.05f));
        Part(PrimitiveType.Cube, visual, "TaillightR", new Vector3(0.6f, 0.9f, -2.11f), new Vector3(0.35f, 0.12f, 0.02f), new Color(0.8f, 0.05f, 0.05f));

        var car = go.AddComponent<CarController>();
        var wheelsRoot = new GameObject("WheelColliders").transform;
        wheelsRoot.SetParent(t, false);
        var specs = new[]
        {
            (name: "FL", pos: new Vector3(-0.82f, 0.55f, 1.35f), front: true),
            (name: "FR", pos: new Vector3(0.82f, 0.55f, 1.35f), front: true),
            (name: "RL", pos: new Vector3(-0.82f, 0.55f, -1.3f), front: false),
            (name: "RR", pos: new Vector3(0.82f, 0.55f, -1.3f), front: false),
        };
        var wheels = new CarController.Wheel[4];
        for (int i = 0; i < 4; i++)
        {
            var wc = CreateWheelCollider(wheelsRoot, specs[i].name, specs[i].pos, 0.36f, 20f, 35000f, 4500f, 0.22f);
            var mesh = CreateWheelMesh(visual, "Wheel_" + specs[i].name, specs[i].pos, 0.36f, 0.26f);
            wheels[i] = new CarController.Wheel
            {
                wheelCollider = wc,
                wheelTransform = mesh,
                steer = specs[i].front,
                drive = !specs[i].front,
                brake = true,
                handbrake = !specs[i].front,
                sidewaysForceFactor = 0.6f,
                sidewaysForceFactor_SpeedLimit = 220f
            };
        }
        car.wheels = wheels;
        car.groundMaterials = new List<CarController.GroundMaterial>();

        SetPoint(car, "SeatPoint", new Vector3(-0.38f, 0.75f, -0.1f), ref car.seatPoint);
        SetPoint(car, "EnterPoint", new Vector3(-1.5f, 0.05f, 0.1f), ref car.enterPoint);
        SetPoint(car, "ExitPoint", new Vector3(-1.7f, 0.1f, 0f), ref car.exitPoint);
        SetPoint(car, "CameraTarget", new Vector3(0f, 1.3f, 0f), ref car.cameraTarget);

        go.AddComponent<VehicleSongs>();
        go.SetActive(true);
        return go;
    }

    /// <summary>Drivable motorbike with two WheelColliders and a BikeController.</summary>
    public static GameObject CreateBike(Color color)
    {
        var go = new GameObject("Bike");
        go.SetActive(false);
        var t = go.transform;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 220f;
        rb.angularDamping = 1.5f;
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.7f, 0f);
        col.size = new Vector3(0.4f, 0.5f, 1.7f);

        var visual = new GameObject("Visual").transform;
        visual.SetParent(t, false);
        Part(PrimitiveType.Cube, visual, "Frame", new Vector3(0f, 0.7f, 0f), new Vector3(0.3f, 0.35f, 1.3f), color);
        Part(PrimitiveType.Cube, visual, "Tank", new Vector3(0f, 0.92f, 0.25f), new Vector3(0.34f, 0.2f, 0.45f), color * 1.1f);
        Part(PrimitiveType.Cube, visual, "Seat", new Vector3(0f, 0.92f, -0.25f), new Vector3(0.3f, 0.08f, 0.6f), new Color(0.1f, 0.1f, 0.1f));
        var bars = new GameObject("Handlebar").transform;
        bars.SetParent(visual, false);
        bars.localPosition = new Vector3(0f, 1.05f, 0.6f);
        Part(PrimitiveType.Cube, bars, "Bar", Vector3.zero, new Vector3(0.7f, 0.04f, 0.04f), new Color(0.2f, 0.2f, 0.2f));

        var bike = go.AddComponent<BikeController>();
        var wheelsRoot = new GameObject("WheelColliders").transform;
        wheelsRoot.SetParent(t, false);
        bike.frontWheel = CreateWheelCollider(wheelsRoot, "Front", new Vector3(0f, 0.5f, 0.75f), 0.33f, 15f, 22000f, 2500f, 0.18f);
        bike.rearWheel = CreateWheelCollider(wheelsRoot, "Rear", new Vector3(0f, 0.5f, -0.72f), 0.33f, 15f, 22000f, 2500f, 0.18f);
        bike.frontWheelMesh = CreateWheelMesh(visual, "FrontWheel", new Vector3(0f, 0.5f, 0.75f), 0.33f, 0.12f);
        bike.rearWheelMesh = CreateWheelMesh(visual, "RearWheel", new Vector3(0f, 0.5f, -0.72f), 0.33f, 0.14f);
        bike.handlebar = bars;

        SetPoint(bike, "SeatPoint", new Vector3(0f, 0.95f, -0.2f), ref bike.seatPoint);
        SetPoint(bike, "EnterPoint", new Vector3(-0.9f, 0.05f, -0.1f), ref bike.enterPoint);
        SetPoint(bike, "ExitPoint", new Vector3(-1.1f, 0.1f, 0f), ref bike.exitPoint);
        SetPoint(bike, "CameraTarget", new Vector3(0f, 1.3f, 0f), ref bike.cameraTarget);

        go.AddComponent<VehicleSongs>();
        go.SetActive(true);
        return go;
    }

    static void SetPoint(VehicleBase v, string name, Vector3 local, ref Transform field)
    {
        var p = new GameObject(name).transform;
        p.SetParent(v.transform, false);
        p.localPosition = local;
        field = p;
    }

    static WheelCollider CreateWheelCollider(Transform parent, string name, Vector3 pos, float radius, float mass, float spring, float damper, float travel)
    {
        var go = new GameObject("WC_" + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var wc = go.AddComponent<WheelCollider>();
        wc.radius = radius;
        wc.mass = mass;
        wc.suspensionDistance = travel;
        wc.forceAppPointDistance = 0.15f;
        var s = wc.suspensionSpring;
        s.spring = spring;
        s.damper = damper;
        s.targetPosition = 0.5f;
        wc.suspensionSpring = s;
        var f = wc.forwardFriction;
        f.extremumSlip = 0.4f; f.extremumValue = 1f; f.asymptoteSlip = 0.8f; f.asymptoteValue = 0.5f; f.stiffness = 1.5f;
        wc.forwardFriction = f;
        var sd = wc.sidewaysFriction;
        sd.extremumSlip = 0.25f; sd.extremumValue = 1f; sd.asymptoteSlip = 0.5f; sd.asymptoteValue = 0.75f; sd.stiffness = 1.8f;
        wc.sidewaysFriction = sd;
        return wc;
    }

    static Transform CreateWheelMesh(Transform parent, string name, Vector3 pos, float radius, float width)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pos;
        Part(PrimitiveType.Cylinder, pivot, "Tire", Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f), new Color(0.08f, 0.08f, 0.08f), false, Quaternion.Euler(0f, 0f, 90f));
        Part(PrimitiveType.Cube, pivot, "Rim", Vector3.zero, new Vector3(width * 1.05f, radius * 1.1f, radius * 0.25f), new Color(0.7f, 0.7f, 0.72f));
        return pivot;
    }

    // ---------------- World ----------------

    /// <summary>
    /// Builds a playable town: ground, road grid, buildings, trees, a temple, pickups and a
    /// NavMesh. Split into chunks (children of the returned root) so MapManager can stream them.
    /// </summary>
    public static GameObject CreateTown(int chunksPerSide = 3, float chunkSize = 160f, int seed = 1234, float stuntFieldLength = 150f)
    {
        var state = Random.state;
        Random.InitState(seed);

        var root = new GameObject("World");
        float half = chunksPerSide * chunkSize * 0.5f;

        float zMax = half + 30f + stuntFieldLength;
        float zMin = -half - 30f;
        Part(PrimitiveType.Cube, root.transform, "Ground", new Vector3(0f, -0.5f, (zMax + zMin) * 0.5f), new Vector3(half * 2f + 60f, 1f, zMax - zMin), new Color(0.55f, 0.5f, 0.35f), true);

        // Invisible boundary walls.
        for (int i = 0; i < 4; i++)
        {
            var wall = new GameObject("Boundary" + i).AddComponent<BoxCollider>();
            wall.transform.SetParent(root.transform, false);
            float e = half + 30f;
            float zc = (zMax + zMin) * 0.5f, zl = zMax - zMin;
            wall.transform.localPosition = i switch { 0 => new Vector3(0, 10, zMax), 1 => new Vector3(0, 10, zMin), 2 => new Vector3(e, 10, zc), _ => new Vector3(-e, 10, zc) };
            wall.size = i < 2 ? new Vector3(e * 2f, 20f, 1f) : new Vector3(1f, 20f, zl);
            MarkNotWalkable(wall.gameObject);
        }

        var chunksRoot = new GameObject("Chunks").transform;
        chunksRoot.SetParent(root.transform, false);
        Color road = new Color(0.18f, 0.18f, 0.2f);
        Color[] buildingColors =
        {
            new Color(0.95f, 0.85f, 0.65f), new Color(0.9f, 0.6f, 0.45f), new Color(0.7f, 0.85f, 0.9f),
            new Color(0.95f, 0.95f, 0.9f), new Color(0.85f, 0.7f, 0.9f), new Color(0.6f, 0.75f, 0.55f)
        };
        const float blockSize = 40f;
        const float roadWidth = 12f;

        for (int cx = 0; cx < chunksPerSide; cx++)
        for (int cz = 0; cz < chunksPerSide; cz++)
        {
            var chunk = new GameObject($"Chunk_{cx}_{cz}").transform;
            chunk.SetParent(chunksRoot, false);
            Vector3 origin = new Vector3(-half + cx * chunkSize, 0f, -half + cz * chunkSize);
            int blocks = Mathf.FloorToInt(chunkSize / blockSize);

            for (int bx = 0; bx < blocks; bx++)
            for (int bz = 0; bz < blocks; bz++)
            {
                Vector3 bpos = origin + new Vector3((bx + 0.5f) * blockSize, 0f, (bz + 0.5f) * blockSize);
                // Roads run along the block edges.
                if (bz == 0) Part(PrimitiveType.Cube, chunk, "RoadX", new Vector3(bpos.x, 0.01f, origin.z + bz * blockSize), new Vector3(blockSize, 0.02f, roadWidth), road);
                if (bx == 0) Part(PrimitiveType.Cube, chunk, "RoadZ", new Vector3(origin.x + bx * blockSize, 0.01f, bpos.z), new Vector3(roadWidth, 0.02f, blockSize), road);
                Part(PrimitiveType.Cube, chunk, "RoadX", new Vector3(bpos.x, 0.01f, bpos.z + blockSize * 0.5f), new Vector3(blockSize, 0.02f, roadWidth), road);
                Part(PrimitiveType.Cube, chunk, "RoadZ", new Vector3(bpos.x + blockSize * 0.5f, 0.01f, bpos.z), new Vector3(roadWidth, 0.02f, blockSize), road);

                // Keep the spawn area around the origin open.
                if (Mathf.Abs(bpos.x) < blockSize && Mathf.Abs(bpos.z) < blockSize) continue;

                float r = Random.value;
                if (r < 0.12f) BuildPark(chunk, bpos, blockSize - roadWidth);
                else if (r < 0.16f) BuildTemple(chunk, bpos);
                else BuildBlock(chunk, bpos, blockSize - roadWidth - 4f, buildingColors);
            }
        }

        // Open plaza at the origin with a few pickups.
        CreatePickup(WeaponPickup.PickupKind.Weapon, WeaponType.Pistol, new Vector3(8f, 0f, 8f)).transform.SetParent(root.transform, true);
        CreatePickup(WeaponPickup.PickupKind.Weapon, WeaponType.Sword, new Vector3(-8f, 0f, 8f)).transform.SetParent(root.transform, true);
        CreatePickup(WeaponPickup.PickupKind.Weapon, WeaponType.Rifle, new Vector3(20f, 0f, -20f)).transform.SetParent(root.transform, true);
        CreatePickup(WeaponPickup.PickupKind.Health, WeaponType.Unarmed, new Vector3(-8f, 0f, -8f)).transform.SetParent(root.transform, true);
        CreatePickup(WeaponPickup.PickupKind.Armor, WeaponType.Unarmed, new Vector3(8f, 0f, -8f)).transform.SetParent(root.transform, true);

        // NavMesh over everything (roofs excluded by modifiers on buildings).
        var surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize = true;
        surface.voxelSize = 0.25f; // coarser voxels: much faster runtime bake on mobile
        surface.BuildNavMesh();

        Random.state = state;
        return root;
    }

    static void BuildBlock(Transform parent, Vector3 center, float size, Color[] palette)
    {
        int n = Random.Range(1, 4);
        float cell = size / n;
        for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
        {
            if (Random.value < 0.15f) continue;
            float h = Random.Range(4f, 22f);
            float w = cell * Random.Range(0.7f, 0.95f);
            Vector3 pos = center + new Vector3(-size * 0.5f + (i + 0.5f) * cell, h * 0.5f, -size * 0.5f + (j + 0.5f) * cell);
            var b = Part(PrimitiveType.Cube, parent, "Building", pos, new Vector3(w, h, w), palette[Random.Range(0, palette.Length)], true);
            MarkNotWalkable(b);
            // Shop awning on the street side.
            if (Random.value < 0.5f)
                Part(PrimitiveType.Cube, b.transform, "Awning", new Vector3(0f, -0.5f + 2.6f / h, 0.55f), new Vector3(0.8f, 0.2f / h, 0.1f),
                    new Color(Random.value, Random.value * 0.5f + 0.3f, 0.2f));
        }
    }

    static void BuildPark(Transform parent, Vector3 center, float size)
    {
        Part(PrimitiveType.Cube, parent, "Grass", center + Vector3.up * 0.02f, new Vector3(size, 0.04f, size), new Color(0.3f, 0.6f, 0.25f));
        int trees = Random.Range(4, 9);
        for (int i = 0; i < trees; i++)
        {
            Vector3 p = center + new Vector3(Random.Range(-size * 0.4f, size * 0.4f), 0f, Random.Range(-size * 0.4f, size * 0.4f));
            var trunk = Part(PrimitiveType.Cylinder, parent, "Tree", p + Vector3.up * 1.5f, new Vector3(0.4f, 1.5f, 0.4f), new Color(0.4f, 0.25f, 0.1f), true);
            MarkNotWalkable(trunk);
            Part(PrimitiveType.Sphere, trunk.transform, "Leaves", new Vector3(0f, 1.6f, 0f), new Vector3(8f, 2.2f, 8f), new Color(0.2f, 0.5f, 0.15f));
        }
    }

    static void BuildTemple(Transform parent, Vector3 center)
    {
        Color stone = new Color(0.9f, 0.55f, 0.25f);
        var b = Part(PrimitiveType.Cube, parent, "TempleBase", center + Vector3.up * 1f, new Vector3(14f, 2f, 14f), stone, true);
        MarkNotWalkable(b);
        var s = Part(PrimitiveType.Cube, parent, "TempleShrine", center + Vector3.up * 5f, new Vector3(8f, 6f, 8f), stone * 1.05f, true);
        MarkNotWalkable(s);
        var top = Part(PrimitiveType.Cylinder, parent, "TempleShikhara", center + Vector3.up * 11f, new Vector3(5f, 3f, 5f), new Color(0.95f, 0.75f, 0.2f), true);
        MarkNotWalkable(top);
        Part(PrimitiveType.Cube, parent, "Flag", center + Vector3.up * 15f, new Vector3(0.1f, 2f, 0.1f), new Color(1f, 0.5f, 0f));
    }

    static void MarkNotWalkable(GameObject go)
    {
        var m = go.AddComponent<NavMeshModifier>();
        m.overrideArea = true;
        m.area = 1; // built-in "Not Walkable"
        m.applyToChildren = true;
    }
}
