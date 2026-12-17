using System.Collections.Generic;
using MapGeneration;
using PlayerRoles;

namespace CleanMyMess.Configs;

public class Ragdolls
{
    public bool SetOwner { get; set; } = true;
    public bool SpawnOnRoundEnd { get; set; } = false;
    public bool ExcludeServerRagdollsOnRegular { get; set; } = true;
    public bool ExcludeServerRagdollsOnEvents { get; set; } = false;
    public int TotalLimit { get; set; } = 40;
    public float CoroutineDelay { get; set; } = 20f;
    public float DefaultMaxExistenceTime { get; set; } = 240;
    public Dictionary<Faction, float> FactionMaxExistenceTime { get; set; } = new()
    {
        { Faction.SCP, 120 }
    };
    public Dictionary<Team, float> TeamMinExistenceTime { get; set; } = new();
    public Dictionary<RoleTypeId, float> RoleMinExistenceTime { get; set; } = new();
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