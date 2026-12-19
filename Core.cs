using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Footprinting;
using InventorySystem;
using InventorySystem.Items.ThrowableProjectiles;
using InventorySystem.Items.Usables.Scp244;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using MapGeneration;
using MEC;
using Mirror;
using PlayerRoles;
using PlayerRoles.Ragdolls;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using Object = UnityEngine.Object;
using ThrowableItem = InventorySystem.Items.ThrowableProjectiles.ThrowableItem;

namespace CleanMyMess;

public class Core : Plugin
{
    public override string Name => "CleanMyMess";
    public override string Description => "LabAPI plugin that performs a gentle cleanup throughout the entire facility";
    public override string Author => "CosmosZvezdochkin";
    public override Version Version => new(1, 0, 1);
    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);
    public override LoadPriority Priority => LoadPriority.Lowest;

    internal static Core Singleton;

    internal Config Config;
    
    private bool _hasValidConfigs;
    private bool _isLczDecontaminationStarted;
    private CoroutineHandle _pickupsCoroutine;
    private CoroutineHandle _ragdollsCoroutine;
    private int _cleanedPickups;
    private int _cleanedRagdolls;
    
    private readonly List<CoroutineHandle> _miscCoroutines = new();

    public override void Enable()
    {
        if (!_hasValidConfigs)
        {
            Logger.Error("Invalid config file!");
            return;
        }
        
        RegisterEvents();

        if (Config.Pickups.CoroutineDelay > 0 && !_pickupsCoroutine.IsRunning)
            _pickupsCoroutine = Timing.RunCoroutine(CleanupPickups());
        
        if (Config.Ragdolls.CoroutineDelay > 0 && !_ragdollsCoroutine.IsRunning)
            _ragdollsCoroutine = Timing.RunCoroutine(CleanupRagdolls());

        Singleton = this;
    }

    public override void Disable()
    {
        UnregisterEvents();
        
        Dispose();
        
        Singleton = null;
    }
    
    public override void LoadConfigs()
    {
        base.LoadConfigs();
        
        _hasValidConfigs = this.TryLoadConfig("config.yml", out Config);
    }

    private void Dispose()
    {
        if (_pickupsCoroutine.IsRunning)
            Timing.KillCoroutines(_pickupsCoroutine);
        
        if (_ragdollsCoroutine.IsRunning)
            Timing.KillCoroutines(_ragdollsCoroutine);

        foreach (var coroutine in _miscCoroutines.Where(x => x.IsRunning))
            Timing.KillCoroutines(coroutine);
        
        _miscCoroutines.Clear();
        
        _cleanedPickups = 0;
        _cleanedRagdolls = 0;

        _isLczDecontaminationStarted = false;
    }

    private void RegisterEvents()
    {
        ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        ServerEvents.RoundRestarted += OnRoundRestarted;
        ServerEvents.RoundEnded += OnRoundEnded;
        ServerEvents.LczDecontaminationStarted += OnLczDecontaminationStarted;
        ServerEvents.ItemSpawning += OnItemSpawning;
        ServerEvents.ItemSpawned += OnItemSpawned;
        
        WarheadEvents.Detonated += OnDetonated;
        
        PlayerEvents.SpawningRagdoll += OnSpawningRagdoll;
        PlayerEvents.SpawnedRagdoll += OnSpawnedRagdoll;
        PlayerEvents.DroppedItem += OnDroppedItem;
        PlayerEvents.DroppedAmmo += OnDroppedAmmo;
        PlayerEvents.Dying += OnDying;
    }

    private void UnregisterEvents()
    {
        ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
        ServerEvents.RoundRestarted -= OnRoundRestarted;
        ServerEvents.RoundEnded -= OnRoundEnded;
        ServerEvents.LczDecontaminationStarted -= OnLczDecontaminationStarted;
        ServerEvents.ItemSpawning -= OnItemSpawning;
        ServerEvents.ItemSpawned -= OnItemSpawned;
            
        WarheadEvents.Detonated -= OnDetonated;

        PlayerEvents.SpawningRagdoll -= OnSpawningRagdoll;
        PlayerEvents.SpawnedRagdoll -= OnSpawnedRagdoll;
        PlayerEvents.DroppedItem -= OnDroppedItem;
        PlayerEvents.DroppedAmmo -= OnDroppedAmmo;
    }

    private void OnWaitingForPlayers()
    {
        if (Config.Pickups.CoroutineDelay > 0 && !_pickupsCoroutine.IsRunning)
            _pickupsCoroutine = Timing.RunCoroutine(CleanupPickups());
        
        if (Config.Ragdolls.CoroutineDelay > 0 && !_ragdollsCoroutine.IsRunning)
            _ragdollsCoroutine = Timing.RunCoroutine(CleanupRagdolls());
    }

    private void OnRoundRestarted()
    {
        Dispose();
    }

    private void OnRoundEnded(RoundEndedEventArgs ev)
    {
        if (Config.Ragdolls.CleanZonesOnRoundEnd.Any())
            _miscCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnRoundEnd)));
        
        if (Config.Pickups.CleanZonesOnRoundEnd.Any())
            _miscCoroutines.Add(Timing.RunCoroutine(CleanupPickupsInZones(Config.Pickups.CleanZonesOnRoundEnd)));
        
        Logger.Info($"This round was cleaned up {_cleanedRagdolls} ragdoll(-s) and {_cleanedPickups} pickup(-s)");
    }

    private void OnLczDecontaminationStarted()
    {
        // this prevents event spam
        
        if (_isLczDecontaminationStarted)
            return;

        _isLczDecontaminationStarted = true;
        
        if (Config.Ragdolls.CleanZonesOnLczDecontamination.Any())
            _miscCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnLczDecontamination)));
        
        if (Config.Pickups.CleanZonesOnLczDecontamination.Any())
            _miscCoroutines.Add(Timing.RunCoroutine(CleanupPickupsInZones(Config.Pickups.CleanZonesOnLczDecontamination)));
    }

    private void OnItemSpawning(ItemSpawningEventArgs ev)
    {
        if (!ev.IsAllowed)
            return;

        if (Round.IsRoundEnded && !Config.Pickups.SpawnOnRoundEnd && !ev.ItemType.TryGetTemplate(out ThrowableItem _))
            ev.IsAllowed = false;
    }

    private void OnItemSpawned(ItemSpawnedEventArgs ev)
    {
        if (Config.Pickups.SetOwner && !ev.Pickup.Base.PreviousOwner.IsSet && ReferenceHub.TryGetLocalHub(out var localHub))
            ev.Pickup.Base.PreviousOwner = new Footprint(localHub);
    }

    private void OnDetonated(WarheadDetonatedEventArgs ev)
    {
        if (Config.Ragdolls.CleanZonesOnWarheadDetonation.Any())
            _miscCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnWarheadDetonation)));
        
        if (Config.Pickups.CleanZonesOnWarheadDetonation.Any())
            _miscCoroutines.Add(Timing.RunCoroutine(CleanupPickupsInZones(Config.Pickups.CleanZonesOnWarheadDetonation)));
    }

    private void OnSpawningRagdoll(PlayerSpawningRagdollEventArgs ev)
    {
        if (!ev.IsAllowed)
            return;

        if (Round.IsRoundEnded && !Config.Ragdolls.SpawnOnRoundEnd)
            ev.IsAllowed = false;
    }
    
    private void OnSpawnedRagdoll(PlayerSpawnedRagdollEventArgs ev)
    {
        if (Config.Ragdolls.SetOwner && ev.Ragdoll.Base.NetworkInfo.OwnerHub == null &&
            ReferenceHub.TryGetLocalHub(out var localHub))
        {
            RagdollData newRagdollData = new(localHub, ev.Ragdoll.Base.NetworkInfo.Handler,
                ev.Ragdoll.Base.NetworkInfo.RoleType, ev.Ragdoll.Base.NetworkInfo.StartRelativePosition,
                ev.Ragdoll.Base.NetworkInfo.StartRelativeRotation, ev.Ragdoll.Base.NetworkInfo.Scale, string.Empty,
                ev.Ragdoll.Base.NetworkInfo.CreationTime, ev.Ragdoll.Base.NetworkInfo.Serial);

            ev.Ragdoll.Base.NetworkInfo = newRagdollData;
        }
    }

    private void OnDroppedItem(PlayerDroppedItemEventArgs ev)
    {
        if (Round.IsRoundEnded && !Config.Pickups.SpawnOnRoundEnd && ev.Pickup.Base is not ThrownProjectile)
            ev.Pickup.Destroy();
    }

    private void OnDroppedAmmo(PlayerDroppedAmmoEventArgs ev)
    {
        if (Round.IsRoundEnded && !Config.Pickups.SpawnOnRoundEnd)
            ev.AmmoPickup.Destroy();
    }

    private void OnDying(PlayerDyingEventArgs ev)
    {
        if (!ev.IsAllowed)
            return;
        
        if (ev.Player.Role.IsAlive() && Round.IsRoundEnded && !Config.Pickups.SpawnOnRoundEnd)
            ev.Player.ClearInventory();
    }

    private IEnumerator<float> CleanupPickups()
    {
        var stopwatch = new Stopwatch();
        
        var pickupsTotalLimit = Mathf.Max(Config.Pickups.TotalLimit, 0);
        var coroutineDelay = Mathf.Max(Config.Pickups.CoroutineDelay, 0.1f);

        RoundIsNotInProgress:
        while (!Round.IsRoundInProgress)
            yield return Timing.WaitForOneFrame;

        while (Round.IsRoundInProgress)
        {
            var iteration = 0;
            var cleanedPickupsCount = 0;

            stopwatch.Restart();

            var pickupsCount = Pickup.List.Count(x => x.IsSpawned() && !x.IsInUse && (!Config.Pickups.ExcludeServerPickupsOnRegular || !x.IsServer()) && (!Config.Pickups.ExcludeLockedPickupsOnRegular || !x.IsLocked));
            
            Logger.Debug($"Found {pickupsCount} pickup(-s) on map", Config.Debug);
            
            while (iteration == 0 || (pickupsTotalLimit > 0 && pickupsCount > pickupsTotalLimit && iteration < 2))
            {
                Logger.Debug($"Starting CleanupPickups process ({iteration}) ...", Config.Debug);
                
                foreach (var pickup in Pickup.List.Where(x => x.IsSpawned() && !x.IsInUse && (!Config.Pickups.ExcludeServerPickupsOnRegular || !x.IsServer()) && (!Config.Pickups.ExcludeLockedPickupsOnRegular || !x.IsLocked)).OrderByDescending(x => x.Base.PreviousOwner.IsSet ? x.Base.PreviousOwner.Stopwatch.ElapsedMilliseconds : 0))
                {
                    if (pickupsCount - cleanedPickupsCount <= pickupsTotalLimit && iteration == 1)
                        break;
                    
                    if (!pickup.IsSpawned())
                        continue;
                    
                    // this prevents from destroying active projectiles and deployable pickups
                    
                    if (pickup.Base is ThrownProjectile || pickup.Base is Scp244DeployablePickup)
                        continue;
                    
                    // the game features its own system for pickups dropping from 106's pocket dimension
                    
                    if (Config.Pickups.ExcludePocketDimensionOnRegular && pickup.Room != null && pickup.Room.Name == RoomName.Pocket)
                        continue;

                    var maxPickupExistenceTime = pickup.GetMaxExistenceTime();
                    
                    if (maxPickupExistenceTime < 0)
                        continue;
                
                    if ((maxPickupExistenceTime == 0 || pickup.Base.PreviousOwner.Stopwatch.Elapsed.TotalSeconds < maxPickupExistenceTime || pickup.IsAnyPlayerNear()) && iteration == 0)
                        continue;
                    
                    cleanedPickupsCount++;
                    
                    pickup.Destroy();
                }
                
                iteration++;
            }

            stopwatch.Stop();

            if (cleanedPickupsCount > 0)
            {
                _cleanedPickups += cleanedPickupsCount;
                Logger.Debug($"Succesfully cleaned {cleanedPickupsCount} / {_cleanedPickups} pickup(-s) in {stopwatch.ElapsedMilliseconds} ms", Config.Debug);
            }
            else
            {
                Logger.Debug("There is no pickups to clean", Config.Debug);
            }
            
            yield return Timing.WaitForSeconds(coroutineDelay);
        }
        
        goto RoundIsNotInProgress;
    }

    private IEnumerator<float> CleanupPickupsInZones(List<FacilityZone> facilityZones)
    {
        var cleanedPickupsCount = 0;
        var stopwatch = Stopwatch.StartNew();

        Logger.Debug($"Starting CleanupPickupsInZones process ({string.Join(",", facilityZones)})", Config.Debug);

        foreach (var pickup in Pickup.List.Where(x => x.IsSpawned(false) && !x.IsInUse && (!Config.Pickups.ExcludeServerPickupsOnEvents || !x.IsServer()) && (!Config.Pickups.ExcludeLockedPickupsOnEvents || !x.IsLocked)))
        {
            if (!facilityZones.Contains(pickup.Position.GetZone()))
                continue;
            
            if (!pickup.IsSpawned(false))
                continue;
            
            // this prevents from destroying active projectiles (ignores deployable pickups this time)
            
            if (pickup.Base is ThrownProjectile)
                continue;
            
            if (NetworkServer.spawned.ContainsKey(pickup.Base.netId))
                pickup.Destroy();
            else
                Object.Destroy(pickup.Base);

            cleanedPickupsCount++;
        }

        if (cleanedPickupsCount > 0)
        {
            _cleanedPickups += cleanedPickupsCount;
            Logger.Debug($"Successfully cleaned {cleanedPickupsCount} / {_cleanedPickups} pickup(-s) in {stopwatch.ElapsedMilliseconds} ms ({string.Join(",", facilityZones)})", Config.Debug);
        }
        else
        {
            Logger.Debug($"There is no pickups to clean ({string.Join(",", facilityZones)})", Config.Debug);
        }

        stopwatch.Stop();
        
        yield break;
    }

    private IEnumerator<float> CleanupRagdolls()
    {
        var stopwatch = new Stopwatch();
        
        var ragdollsTotalLimit = Mathf.Clamp(Config.Ragdolls.TotalLimit, 0, float.MaxValue);
        var coroutineDelay = Mathf.Max(Config.Ragdolls.CoroutineDelay, 0.1f);

        RoundIsNotInProgress:
        while (!Round.IsRoundInProgress)
            yield return Timing.WaitForOneFrame;

        while (Round.IsRoundInProgress)
        {
            var iteration = 0;
            var cleanedRagdollsCount = 0;

            stopwatch.Restart();

            var ragdollsCount = Ragdoll.List.Count(x => x.IsSpawned() && (!Config.Ragdolls.ExcludeServerRagdollsOnRegular || !x.IsServer()));
            
            Logger.Debug($"Found {ragdollsCount} ragdoll(-s) on map", Config.Debug);
            
            while (iteration == 0 || (ragdollsTotalLimit > 0 && ragdollsCount > ragdollsTotalLimit && iteration < 2))
            {
                Logger.Debug($"Starting CleanupRagdolls process ({iteration}) ...", Config.Debug);
                
                foreach (var ragdoll in Ragdoll.List.Where(x => x.IsSpawned() && (!Config.Ragdolls.ExcludeServerRagdollsOnRegular || !x.IsServer())).OrderByDescending(x => x.Base.Info.ExistenceTime))
                {
                    if (ragdollsCount - cleanedRagdollsCount <= ragdollsTotalLimit && iteration == 1)
                        break;
                    
                    if (!ragdoll.IsSpawned())
                        continue;
                    
                    // this prevents from breaking SCP-3114 disguise and saves meat for zombies
                    
                    if (ragdoll.IsScp3114Disguise() || Player.List.Any(x => x.IsInteractingWithRagdoll(ragdoll)))
                        continue;

                    var maxRagdollExistenceTime = ragdoll.GetMaxExistenceTime();
                    
                    if (maxRagdollExistenceTime < 0)
                        continue;
                
                    if ((maxRagdollExistenceTime == 0 || ragdoll.Base._existenceTime < maxRagdollExistenceTime || ragdoll.IsAnyPlayerNear()) && iteration == 0)
                        continue;
                    
                    cleanedRagdollsCount++;
                    
                    ragdoll.Destroy();
                }
                
                iteration++;
            }

            stopwatch.Stop();

            if (cleanedRagdollsCount > 0)
            {
                _cleanedRagdolls += cleanedRagdollsCount;
                Logger.Debug($"Succesfully cleaned {cleanedRagdollsCount} / {_cleanedRagdolls} ragdoll(-s) in {stopwatch.ElapsedMilliseconds} ms", Config.Debug);
            }
            else
            {
                Logger.Debug("There is no ragdolls to clean", Config.Debug);
            }
            
            yield return Timing.WaitForSeconds(coroutineDelay);
        }
        
        goto RoundIsNotInProgress;
    }

    private IEnumerator<float> CleanupRagdollsInZones(List<FacilityZone> facilityZones)
    {
        var cleanedRagdollsCount = 0;
        var stopwatch = Stopwatch.StartNew();

        Logger.Debug($"Starting CleanupRagdollsInZones process ({string.Join(",", facilityZones)})", Config.Debug);

        foreach (var ragdoll in Ragdoll.List.Where(x => x.IsSpawned(false) && (!Config.Ragdolls.ExcludeServerRagdollsOnEvents || !x.IsServer())))
        {
            if (!facilityZones.Contains(ragdoll.Base.CenterPoint.position.GetZone()))
                continue;
            
            if (!ragdoll.IsSpawned(false))
                continue;
            
            // this prevents from breaking SCP-3114 disguise and saves meat for zombies
            
            if (ragdoll.IsScp3114Disguise() || Player.List.Any(x => x.IsInteractingWithRagdoll(ragdoll)))
                continue;
            
            ragdoll.Destroy();

            cleanedRagdollsCount++;
        }

        if (cleanedRagdollsCount > 0)
        {
            _cleanedRagdolls += cleanedRagdollsCount;
            Logger.Debug($"Successfully cleaned {cleanedRagdollsCount} / {_cleanedRagdolls} ragdoll(-s) in {stopwatch.ElapsedMilliseconds} ms ({string.Join(",", facilityZones)})", Config.Debug);
        }
        else
        {
            Logger.Debug($"There is no ragdolls to clean ({string.Join(",", facilityZones)})", Config.Debug);
        }

        stopwatch.Stop();
        
        yield break;
    }
}