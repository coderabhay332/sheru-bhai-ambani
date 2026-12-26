using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Assigns engine, effect and radio audio to vehicle and weapon prefabs.</summary>
public static class SheruAudioWirer
{
    const string AudioDir = "Assets/Audio/";

    static AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + file);

    [MenuItem("Sheru Bhai/Wire Audio")]
    public static void WireAudio()
    {
        var stations = BuildStations();
        int n = 0;
        foreach (var name in SheruPrefabWirer.Cars) n += Edit(name, g => WireVehicle(g, CarEngineClip(name), stations));
        foreach (var name in SheruPrefabWirer.Bikes) n += Edit(name, g => WireVehicle(g, "Fast_Idle.ogg", stations));
        foreach (var name in SheruPrefabWirer.Weapons) n += Edit(name, WireWeapon);
        foreach (var name in SheruPrefabWirer.Animals) n += Edit(name, g =>
        {
            var a = g.GetComponent<AnimalNPCTree>();
            if (a == null) return;
            a.hitSound = Clip("BodyHit.ogg");
            a.idleSound = Clip(name.StartsWith("Fox") ? "fox-amount-voice.ogg" : "Ambient.ogg");
        });
        AssetDatabase.SaveAssets();
        Debug.Log($"[SheruAudioWirer] Wired audio on {n} prefabs.");
    }

    static string CarEngineClip(string car)
    {
        if (car.StartsWith("M3") || car.StartsWith("M5")) return "E36_Idle.ogg";
        if (car == "Buggy") return "Buggy_Idle.ogg";
        if (car == "Truck" || car == "Van" || car == "Pickup" || car == "Jeep") return "SUV_Idle.ogg";
        if (car.StartsWith("Koenigsegg")) return "Sport1_Idle.ogg";
        if (car == "AMG" || car == "Rolls Royce" || car == "Coupe" || car == "Model_Skyline") return "Muscle_Idle.ogg";
        return "Sport2_Idle.ogg";
    }

    static VehicleSongs.Station[] BuildStations()
    {
        var azteca = Directory.GetFiles("Assets/Audio", "*Azteca*.ogg").OrderBy(p => p).Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p.Replace('\\', '/'))).Where(c => c != null).ToArray();
        var cyber = Directory.GetFiles("Assets/Audio", "Cyberpunk*.ogg").Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p.Replace('\\', '/'))).Where(c => c != null).ToArray();
        var tokyo = Clip("Tokyo Drift - Teriyaki Boyz _Bass Boosted_.ogg");
        var list = new System.Collections.Generic.List<VehicleSongs.Station>();
        if (azteca.Length > 0) list.Add(new VehicleSongs.Station { name = "Azteca FM", tracks = azteca });
        var sport = cyber.Concat(tokyo != null ? new[] { tokyo } : new AudioClip[0]).ToArray();
        if (sport.Length > 0) list.Add(new VehicleSongs.Station { name = "Cyberpunk Sport", tracks = sport });
        return list.ToArray();
    }

    static int Edit(string name, System.Action<GameObject> wire)
    {
        string path = SheruPrefabWirer.PrefabDir + name + ".prefab";
        if (!File.Exists(path)) return 0;
        var root = PrefabUtility.LoadPrefabContents(path);
        try { wire(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return 1;
    }

    static void WireVehicle(GameObject g, string engineClip, VehicleSongs.Station[] stations)
    {
        AudioSource engine = null;
        var car = g.GetComponent<CarController>();
        var bike = g.GetComponent<BikeController>();
        if (car != null)
        {
            engine = car.engineAudio;
            if (car.skidAudio == null)
            {
                var skid = SheruPrefabWirer.FindDeep(g.transform, "SkidAudio") ?? new GameObject("SkidAudio").transform;
                skid.SetParent(g.transform, false);
                var src = skid.GetComponent<AudioSource>() ?? skid.gameObject.AddComponent<AudioSource>();
                src.clip = Clip("AsphaltSkid.ogg"); src.loop = true; src.playOnAwake = false; src.spatialBlend = 1f;
                car.skidAudio = src;
            }
            else car.skidAudio.clip = Clip("AsphaltSkid.ogg");
            if (car.nitroAudio == null)
            {
                var nt = SheruPrefabWirer.FindDeep(g.transform, "NitroAudio") ?? new GameObject("NitroAudio").transform;
                nt.SetParent(g.transform, false);
                var src = nt.GetComponent<AudioSource>() ?? nt.gameObject.AddComponent<AudioSource>();
                src.clip = Clip("ISB_NitroLoop.ogg"); src.loop = true; src.playOnAwake = false; src.spatialBlend = 1f;
                car.nitroAudio = src;
            }
        }
        else if (bike != null) engine = bike.engineAudio;

        if (engine != null) { engine.clip = Clip(engineClip) ?? Clip("E36_Idle.ogg"); engine.loop = true; engine.playOnAwake = false; }

        var songs = g.GetComponent<VehicleSongs>() ?? g.AddComponent<VehicleSongs>();
        songs.stations = stations.Select(s => new VehicleSongs.Station { name = s.name, tracks = s.tracks }).ToList();
        songs.autoLoadFromResources = false;
    }

    static void WireWeapon(GameObject g)
    {
        var w = g.GetComponent<WeaponBase>();
        if (w != null)
        {
            w.fireSound = Clip(g.name.StartsWith("RPG") ? "shoot rpg-7.ogg" : "explosion-4_using.ogg");
            w.reloadSound = Clip("m416 reload.ogg");
        }
        var p = g.GetComponent<WeaponPickup>();
        if (p != null) p.pickupSound = Clip("Touch_321477.ogg");
    }
}
