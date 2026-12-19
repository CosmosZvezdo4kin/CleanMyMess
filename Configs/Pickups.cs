using System.Collections.Generic;
using InventorySystem.Items;
using MapGeneration;

namespace CleanMyMess.Configs;

public class Pickups
{
    public bool SetOwner { get; set; } = true;
    public bool SpawnOnRoundEnd { get; set; } = false;
    public bool ExcludeServerPickupsOnRegular { get; set; } = true;
    public bool ExcludeLockedPickupsOnRegular { get; set; } = true;
    public bool ExcludePocketDimensionOnRegular { get; set; } = true;
    public bool ExcludeServerPickupsOnEvents { get; set; } = false;
    public bool ExcludeLockedPickupsOnEvents { get; set; } = false;
    public int TotalLimit { get; set; } = 450;
    public float CoroutineDelay { get; set; } = 20f;
    public float DefaultMaxExistenceTime { get; set; } = 240;
    public Dictionary<ItemRarity, float> RarityMaxExistenceTime { get; set; } = new()
    {
        { ItemRarity.Unique, -1 }
    };

    public Dictionary<ItemCategory, float> CategoryMaxExistenceTime { get; set; } = new()
    {
        { ItemCategory.SCPItem , -1 },
        { ItemCategory.SpecialWeapon, -1 }
    };
    public Dictionary<ItemType, float> ItemMaxExistenceTime { get; set; } = new()
    {
        { ItemType.Coin, 120 },
        { ItemType.Flashlight, 120 },
        { ItemType.Radio, 120 },
        { ItemType.ArmorLight, 160 },
        { ItemType.Ammo9x19, 160 },
        { ItemType.Ammo12gauge, 160 },
        { ItemType.Ammo44cal, 160 },
        { ItemType.Ammo556x45, 160 },
        { ItemType.Ammo762x39, 160 },
        { ItemType.ArmorCombat, 160 }
    };
    public List<FacilityZone> CleanZonesOnLczDecontamination { get; set; } = new() 
    {
        FacilityZone.LightContainment
    };
    public List<FacilityZone> CleanZonesOnWarheadDetonation { get; set; } = new()
    {
        FacilityZone.LightContainment,
        FacilityZone.HeavyContainment,
        FacilityZone.Entrance
    };
    public List<FacilityZone> CleanZonesOnRoundEnd { get; set; } = new()
    {
        FacilityZone.LightContainment,
        FacilityZone.HeavyContainment,
        FacilityZone.Entrance,
        FacilityZone.Surface,
        FacilityZone.Other
    };
    public ProximityCheck ProximityCheck { get; set; } = new();
}