using System.Collections.Generic;
using PlayerRoles;

namespace CleanMyMess.Configs;

public class ProximityCheck
{
    public float DefaultMinDistance { get; set; } = 12f;
    public Dictionary<Faction, float> FactionMinDistance { get; set; } = new();
    public Dictionary<Team, float> TeamMinDistance { get; set; } = new();
    public Dictionary<RoleTypeId, float> RoleMinDistance { get; set; } = new();
}