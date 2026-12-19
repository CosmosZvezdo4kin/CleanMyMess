using System.Linq;
using LabApi.Features.Wrappers;
using Mirror;
using PlayerRoles;
using PlayerRoles.PlayableScps.Scp049;
using PlayerRoles.PlayableScps.Scp3114;
using PlayerRoles.Ragdolls;
using PlayerRoles.Subroutines;
using UnityEngine;

namespace CleanMyMess;

public static class Extensions
{
    public static float GetMaxExistenceTime(this Pickup pickup)
    {
        if (Core.Singleton == null || pickup == null || pickup.GameObject == null)
            return 0f;
        
        var maxExistenceTime = 0f;
        
        if (Core.Singleton.Config.Pickups.ItemMaxExistenceTime.TryGetValue(pickup.Type, out maxExistenceTime))
            return maxExistenceTime;
        
        if (Core.Singleton.Config.Pickups.CategoryMaxExistenceTime.TryGetValue(pickup.Category, out maxExistenceTime))
            return maxExistenceTime;
        
        if (Core.Singleton.Config.Pickups.RarityMaxExistenceTime.TryGetValue(pickup.Rarity, out maxExistenceTime))
            return maxExistenceTime;
        
        return Mathf.Max(Core.Singleton.Config.Pickups.DefaultMaxExistenceTime, -1f);
    }
    
    public static float GetMaxExistenceTime(this Ragdoll ragdoll)
    {
        if (Core.Singleton == null || ragdoll == null || ragdoll.Base.gameObject == null)
            return 0f;
        
        var maxExistenceTime = 0f;
        
        if (Core.Singleton.Config.Ragdolls.RoleMaxExistenceTime.TryGetValue(ragdoll.Role, out maxExistenceTime))
            return maxExistenceTime;
        
        if (Core.Singleton.Config.Ragdolls.TeamMaxExistenceTime.TryGetValue(ragdoll.Role.GetTeam(), out maxExistenceTime))
            return maxExistenceTime;
        
        if (Core.Singleton.Config.Ragdolls.FactionMaxExistenceTime.TryGetValue(ragdoll.Role.GetFaction(), out maxExistenceTime))
            return maxExistenceTime;
        
        return Mathf.Max(Core.Singleton.Config.Ragdolls.DefaultMaxExistenceTime, -1f);
    }
    
    public static bool IsInteractingWithRagdoll(this Player player, Ragdoll ragdoll)
    {
        if (player.IsDestroyed || !player.IsReady || player.RoleBase is not ISubroutinedRole subroutinedRole)
            return false;
        
        var targetGenericDef = typeof(RagdollAbilityBase<>);
        
        foreach (var subroutine in subroutinedRole.SubroutineModule.AllSubroutines)
        {
            var type = subroutine.GetType();
            
            if (!type.IsGenericType || type.GetGenericTypeDefinition() != targetGenericDef)
                continue;
                
            var isInProgressProp = type.GetProperty("IsInProgress");
            var curRagdollProp = type.GetProperty("CurRagdoll");
            
            if (isInProgressProp == null || curRagdollProp == null)
                continue;
            
            var isInProgress = (bool)(isInProgressProp.GetValue(subroutine) ?? false);
            
            if (!isInProgress)
                continue;
            
            var curRagdollObj = (BasicRagdoll)curRagdollProp.GetValue(subroutine);
            
            if (curRagdollObj == ragdoll.Base)
                return true;
        }

        return false;
    }
    
    public static bool IsAnyPlayerNear(this Pickup pickup) => Player.List.Any(x => !x.IsDestroyed && x.IsReady && x.IsAlive && x.GetPickupMinDistance() > 0 && Vector3.Distance(x.Position, pickup.Position) < x.GetPickupMinDistance());
    
    public static bool IsServer(this Pickup pickup) => !pickup.Base.PreviousOwner.IsSet || (ReferenceHub.TryGetLocalHub(out var localHub) && pickup.Base.PreviousOwner.Hub == localHub);

    public static bool IsSpawned(this Pickup pickup, bool checkServer = true) => pickup.GameObject != null && (!checkServer || NetworkServer.spawned.ContainsKey(pickup.Base.netId));
    
    public static bool IsAnyPlayerNear(this Ragdoll ragdoll) => Player.List.Any(x => !x.IsDestroyed && x.IsReady && x.IsAlive && x.GetRagdollMinDistance() > 0 && Vector3.Distance(x.Position, ragdoll.Position) < x.GetRagdollMinDistance());
    
    public static bool IsScp3114Disguise(this Ragdoll ragdoll) => Player.List.Any(x => !x.IsDestroyed && x.IsReady && x.IsAlive && x.RoleBase is Scp3114Role scp3114Role && scp3114Role.CurIdentity.Ragdoll != null && scp3114Role.CurIdentity.Ragdoll == ragdoll.Base);
    
    public static bool IsServer(this Ragdoll ragdoll) => ragdoll.Base.NetworkInfo.OwnerHub == null || (ReferenceHub.TryGetLocalHub(out var localHub) && ragdoll.Base.NetworkInfo.OwnerHub == localHub);
    
    public static bool IsSpawned(this Ragdoll ragdoll, bool checkServer = true) => ragdoll.Base.gameObject != null && (!checkServer || NetworkServer.spawned.ContainsKey(ragdoll.Base.netId));
    
    private static float GetPickupMinDistance(this Player player)
    {
        if (Core.Singleton == null || player == null || player.IsDestroyed || !player.IsReady || (!player.IsPlayer && !Core.Singleton.Config.DummyMode))
            return 0f;
        
        var minDistance = 0f;
        
        if (Core.Singleton.Config.Pickups.ProximityCheck.RoleMinDistance.TryGetValue(player.Role, out minDistance))
            return minDistance;
        
        if (Core.Singleton.Config.Pickups.ProximityCheck.TeamMinDistance.TryGetValue(player.Role.GetTeam(), out minDistance))
            return minDistance;
        
        if (Core.Singleton.Config.Pickups.ProximityCheck.FactionMinDistance.TryGetValue(player.Role.GetFaction(), out minDistance))
            return minDistance;
        
        return Mathf.Max(Core.Singleton.Config.Pickups.ProximityCheck.DefaultMinDistance, 0f);
    }
    
    private static float GetRagdollMinDistance(this Player player)
    {
        if (Core.Singleton == null || player == null || player.IsDestroyed || !player.IsReady || (!player.IsPlayer && !Core.Singleton.Config.DummyMode))
            return 0f;
        
        var minDistance = 0f;
        
        if (Core.Singleton.Config.Ragdolls.ProximityCheck.RoleMinDistance.TryGetValue(player.Role, out minDistance))
            return minDistance;
        
        if (Core.Singleton.Config.Ragdolls.ProximityCheck.TeamMinDistance.TryGetValue(player.Role.GetTeam(), out minDistance))
            return minDistance;
        
        if (Core.Singleton.Config.Ragdolls.ProximityCheck.FactionMinDistance.TryGetValue(player.Role.GetFaction(), out minDistance))
            return minDistance;
        
        return Mathf.Max(Core.Singleton.Config.Ragdolls.ProximityCheck.DefaultMinDistance, 0f);
    }
}