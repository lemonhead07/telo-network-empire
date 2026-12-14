using System.Text.Json;
using Godot;
using Telo.Sim.Content;

namespace Telo.Game.World;

/// <summary>
/// AGE1 (D78, THE_WORLD_GROWS.md): the world visibly ages with the acts.
/// Reads <c>game/content/ages.json</c> and swaps decade variants (cars, roof aerials/dishes/solar,
/// street lamps, Main Street's phone box, NezTel's van, Sol's 5 display windows, and night window
/// glow + window-sill Wi-Fi routers) when the act advances. Reads only <c>actIndex</c> — zero sim rules.
/// </summary>
public sealed class Ages
{
    private sealed record AgeAct(
        int Act,
        string[] Cars,
        float CarNewShare,
        string Roof,
        float DishShare,
        float SolarShare,
        string Lamp,
        bool LampLed,
        string Phonebox,
        string? SolsWindow,
        string WindowGlow,
        float RouterShare,
        string NezVan);

    private static readonly Color Sodium = new(1f, 0.70f, 0.36f);
    private static readonly Color LedWhite = new(0.90f, 0.95f, 1.0f);
    private static readonly Color WarmGlow = new(1f, 0.82f, 0.50f);
    private static readonly Color BlueGlow = new(0.62f, 0.80f, 1.0f);
    private static readonly Color ModemGlow = new(0.78f, 0.95f, 0.72f);

    private readonly Town _town;
    private readonly List<AgeAct> _acts;
    private int _appliedAct = -1;
    private Node3D? _appliedNezVan;
    private string? _appliedNezProp;

    private readonly Dictionary<string, Node3D> _roofMounts = new();
    private readonly Dictionary<string, Node3D> _solarMounts = new();
    private readonly Dictionary<string, Node3D> _routerMounts = new();
    private Node3D? _solsMount;

    public Ages(Town town)
    {
        _town = town;
        _acts = Load();
    }

    private static List<AgeAct> Load()
    {
        var list = new List<AgeAct>();
        if (!Godot.FileAccess.FileExists("res://content/ages.json")) return list;
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://content/ages.json"));
        foreach (var el in doc.RootElement.GetProperty("acts").EnumerateArray())
        {
            var cars = el.GetProperty("cars").EnumerateArray().Select(c => c.GetString()!).ToArray();
            var sw = el.TryGetProperty("solswindow", out var swp) && swp.ValueKind == JsonValueKind.String ? swp.GetString() : null;
            list.Add(new AgeAct(
                el.GetProperty("act").GetInt32(),
                cars,
                el.GetProperty("carNewShare").GetSingle(),
                el.GetProperty("roof").GetString()!,
                el.GetProperty("dishShare").GetSingle(),
                el.GetProperty("solarShare").GetSingle(),
                el.GetProperty("lamp").GetString()!,
                el.GetProperty("lampLed").GetBoolean(),
                el.GetProperty("phonebox").GetString()!,
                sw,
                el.GetProperty("windowGlow").GetString()!,
                el.GetProperty("routerShare").GetSingle(),
                el.GetProperty("nezvan").GetString()!));
        }
        return list;
    }

    private AgeAct? ForAct(int actIndex)
    {
        if (_acts.Count == 0) return null;
        int clamped = Math.Clamp(actIndex, 0, _acts[^1].Act);
        return _acts.FirstOrDefault(a => a.Act == clamped) ?? _acts[^1];
    }

    /// <summary>Stable 0..1 hash per id and salt so changes roll out unevenly house by house, never all at once.</summary>
    private static float Share(string id, uint salt)
    {
        uint h = 2166136261u ^ salt;
        foreach (char ch in id) { h ^= ch; h *= 16777619u; }
        h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12;
        return (h & 0xFFFF) / 65535f;
    }

    /// <summary>The prop id NezTel's van should use in this act.</summary>
    public string NezVanProp(int actIndex) => ForAct(actIndex)?.NezVan ?? "vehicle.nez-van";

    /// <summary>Apply this act's decade variants across the town, villages, lamps, Sol's window, and NezTel's van.</summary>
    public void Sync(int actIndex, Node3D? nezVan = null)
    {
        if (ForAct(actIndex) is not { } age) return;
        if (_appliedAct != actIndex)
        {
            _appliedAct = actIndex;
            ApplyPhoneBox(age);
            ApplyLamps(age);
            ApplySolsWindow(age);
            ApplyHouses(age);
        }
        if (nezVan is not null && (nezVan != _appliedNezVan || _appliedNezProp != age.NezVan))
            ApplyNezVan(nezVan, age.NezVan);
    }

    private void ApplyPhoneBox(AgeAct age)
    {
        if (_town.PhoneBoxHost is not { } host) return;
        foreach (var c in host.GetChildren()) c.QueueFree();
        if (Props.HasModel(age.Phonebox)) host.AddChild(Props.Make(age.Phonebox));
    }

    private void ApplyLamps(AgeAct age)
    {
        if (_town.Lamps.Count == 0) return;
        var col = age.LampLed ? LedWhite : Sodium;
        var glowMat = new StandardMaterial3D
        {
            AlbedoColor = col,
            EmissionEnabled = true,
            Emission = col,
            EmissionEnergyMultiplier = age.LampLed ? 3.5f : 3f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        bool hasModel = Props.HasModel(age.Lamp);
        foreach (var (host, glow, spot, _) in _town.Lamps)
        {
            if (hasModel)
            {
                foreach (var c in host.GetChildren()) c.QueueFree();
                host.AddChild(Props.Make(age.Lamp));
            }
            glow.MaterialOverride = glowMat;
            spot.LightColor = col;
        }
    }

    private void ApplySolsWindow(AgeAct age)
    {
        var shop = _town.Lots.FirstOrDefault(l => l.Lot.Kind == LotKind.Shop);
        if (shop is null) return;
        if (_solsMount is null)
        {
            _solsMount = new Node3D { Name = "AgeSolsWindow", Position = new Vector3(-3.0f, 0.81f, 3.55f) };
            shop.Body.AddChild(_solsMount);
        }
        foreach (var c in _solsMount.GetChildren()) c.QueueFree();

        bool showAct0 = string.IsNullOrEmpty(age.SolsWindow);
        if (shop.Look is not null)
        {
            foreach (var prefix in new[] { "tv1", "tv2", "radio", "poster" })
                foreach (var p in Props.Parts(shop.Look, prefix))
                    p.Visible = showAct0;
        }
        if (!showAct0 && age.SolsWindow is { } prop && Props.HasModel(prop))
            _solsMount.AddChild(Props.Make(prop));
    }

    private void ApplyHouses(AgeAct age)
    {
        var warmMat = new StandardMaterial3D { AlbedoColor = WarmGlow, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var blueMat = new StandardMaterial3D { AlbedoColor = BlueGlow, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var modemMat = new StandardMaterial3D { AlbedoColor = ModemGlow, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };

        foreach (var lot in _town.Lots)
        {
            if (lot.Lot.Kind != LotKind.House) continue;
            string id = lot.Lot.Id;

            // --- cars: gradually replace 80s fleet by stable per-house hash ---
            if (lot.Car is not null && age.Cars.Length > 0)
            {
                string targetCar = age.CarNewShare > 0f && Share(id, 11u) < age.CarNewShare
                    ? age.Cars[(int)(Share(id, 17u) * age.Cars.Length) % age.Cars.Length]
                    : $"car.{new[] { "saloon", "estate", "hatch", "coupe" }[(id.Sum(ch => ch) + lot.Lot.Resident.Length) % 4]}";
                if (Props.HasModel(targetCar) && lot.Car.Name != targetCar.Replace('.', '_'))
                {
                    var xf = lot.Car.Transform;
                    bool vis = lot.Car.Visible;
                    var parent = lot.Car.GetParent();
                    lot.Car.QueueFree();
                    var next = Props.Make(targetCar);
                    next.Transform = xf;
                    next.Visible = vis;
                    parent.AddChild(next);
                    lot.Car = next;
                }
            }

            // --- roof: chimney Yagi aerial -> satellite dish + Act 5 solar panels ---
            if (!_roofMounts.TryGetValue(id, out var roofMount))
            {
                roofMount = new Node3D { Name = "AgeRoof" };
                lot.Body.AddChild(roofMount);
                _roofMounts[id] = roofMount;
            }
            foreach (var c in roofMount.GetChildren()) c.QueueFree();

            bool sideChimney = lot.Variant == 2; // house.c
            float cx = sideChimney ? -4.25f : 2.6f;
            float cz = sideChimney ? -0.8f : -1.2f;
            bool hasDish = age.DishShare > 0f && Share(id, 23u) < age.DishShare;
            bool keepAerial = age.Roof == "roof.aerial" || (!hasDish && age.Act < 4);
            if (keepAerial && Props.HasModel("roof.aerial"))
            {
                var aerial = Props.Make("roof.aerial");
                aerial.Position = new Vector3(cx, lot.WallH + 2.05f, cz + 0.37f);
                roofMount.AddChild(aerial);
            }
            if (hasDish && Props.HasModel("roof.dish"))
            {
                var dish = Props.Make("roof.dish");
                dish.Position = new Vector3(3.55f, lot.WallH - 0.55f, 3.51f);
                roofMount.AddChild(dish);
            }

            if (!_solarMounts.TryGetValue(id, out var solarMount))
            {
                solarMount = new Node3D { Name = "AgeSolar" };
                lot.Body.AddChild(solarMount);
                _solarMounts[id] = solarMount;
            }
            foreach (var c in solarMount.GetChildren()) c.QueueFree();
            if (age.SolarShare > 0f && Share(id, 31u) < age.SolarShare && Props.HasModel("roof.solar"))
            {
                var solar = Props.Make("roof.solar");
                solar.Position = new Vector3(-1.4f, lot.WallH + 1.29f, 1.85f);
                solarMount.AddChild(solar);
            }

            // --- night window glow & window-sill Wi-Fi router (Acts 4-5) ---
            if (lot.Lights is not null)
            {
                var mat = age.WindowGlow switch
                {
                    "blue" => Share(id, 41u) < 0.7f ? blueMat : warmMat,
                    "modem" => Share(id, 41u) < 0.35f ? modemMat : warmMat,
                    "router" => Share(id, 41u) < 0.45f ? blueMat : warmMat,
                    _ => warmMat,
                };
                foreach (var mi in lot.Lights.GetChildren().OfType<MeshInstance3D>())
                    mi.MaterialOverride = mat;
            }

            if (!_routerMounts.TryGetValue(id, out var routerMount))
            {
                routerMount = new Node3D { Name = "AgeRouter", Position = new Vector3(-2.5f, 1.22f, 3.59f) };
                lot.Body.AddChild(routerMount);
                _routerMounts[id] = routerMount;
            }
            foreach (var c in routerMount.GetChildren()) c.QueueFree();
            if (age.RouterShare > 0f && Share(id, 53u) < age.RouterShare && Props.HasModel("age.window-router"))
                routerMount.AddChild(Props.Make("age.window-router"));
        }
    }

    private void ApplyNezVan(Node3D nezVan, string propId)
    {
        _appliedNezVan = nezVan;
        _appliedNezProp = propId;
        if (!Props.HasModel(propId)) return;
        foreach (var c in nezVan.GetChildren()) c.QueueFree();
        nezVan.AddChild(Props.Make(propId));
    }
}
