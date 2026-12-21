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
using PlayerRoles;
using PlayerRoles.Ragdolls;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using ThrowableItem = InventorySystem.Items.ThrowableProjectiles.ThrowableItem;

namespace CleanMyMess;

public class Core : Plugin
{
    public override string Name => "CleanMyMess";
    public override string Description => "LabAPI plugin that performs a gentle cleanup throughout the entire facility";
    public override string Author => "CosmosZvezdochkin";
    public override Version Version => new(1, 0, 2);
    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);
    public override LoadPriority Priority => LoadPriority.Lowest;

    internal static Core Singleton;

    internal Config Config;
    
    private bool _hasValidConfigs;
    private bool _isLczDecontaminationStarted;
    private CoroutineHandle _pickupsCoroutine;
    private CoroutineHandle _ragdollsCoroutine;
    private CoroutineHandle _statsLogCoroutine;
    
    private readonly Dictionary<string, int> _pickupsStats = new()
    {
        { "Regular cleanup", 0 },
        { "Panic cleanup", 0 },
        { "Event-based cleanup", 0 },
        { "Max. found (regular/panic)", 0 },
        { "Max. found (event-based)", 0 }
    };
    private readonly Dictionary<string, int> _ragdollsStats = new()
    {
        { "Regular cleanup", 0 },
        { "Panic cleanup", 0 },
        { "Event-based cleanup", 0 },
        { "Max. found (regular/panic)", 0 },
        { "Max. found (event-based)", 0 }
    };
    private readonly List<CoroutineHandle> _eventBasedCoroutines = new();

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
        
        if (_statsLogCoroutine.IsRunning)
            Timing.KillCoroutines(_statsLogCoroutine);

        foreach (var coroutine in _eventBasedCoroutines.Where(x => x.IsRunning))
            Timing.KillCoroutines(coroutine);
        
        _eventBasedCoroutines.Clear();

        foreach (var kvp in new Dictionary<string, int>(_pickupsStats))
            _pickupsStats[kvp.Key] = 0;
        
        foreach (var kvp in new Dictionary<string, int>(_ragdollsStats))
            _ragdollsStats[kvp.Key] = 0;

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
            _eventBasedCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnRoundEnd)));
        
        if (Config.Pickups.CleanZonesOnRoundEnd.Any())
            _eventBasedCoroutines.Add(Timing.RunCoroutine(CleanupPickupsInZones(Config.Pickups.CleanZonesOnRoundEnd)));

        if (!_statsLogCoroutine.IsRunning)
            _statsLogCoroutine = Timing.RunCoroutine(SendStatsLog());
    }

    private void OnLczDecontaminationStarted()
    {
        // this prevents event spam
        
        if (_isLczDecontaminationStarted)
            return;

        _isLczDecontaminationStarted = true;
        
        if (Config.Ragdolls.CleanZonesOnLczDecontamination.Any())
            _eventBasedCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnLczDecontamination)));
        
        if (Config.Pickups.CleanZonesOnLczDecontamination.Any())
            _eventBasedCoroutines.Add(Timing.RunCoroutine(CleanupPickupsInZones(Config.Pickups.CleanZonesOnLczDecontamination)));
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
            _eventBasedCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnWarheadDetonation)));
        
        if (Config.Pickups.CleanZonesOnWarheadDetonation.Any())
            _eventBasedCoroutines.Add(Timing.RunCoroutine(CleanupPickupsInZones(Config.Pickups.CleanZonesOnWarheadDetonation)));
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
            
            Logger.Debug("Starting CleanupPickups process", Config.Debug);

            var pickups = Pickup.List
                .Where(x => x.IsSpawned() && !x.IsInUse &&
                            (!Config.Pickups.ExcludeServerPickupsOnRegular || !x.IsServer()) &&
                            (!Config.Pickups.ExcludeLockedPickupsOnRegular || !x.IsLocked)).OrderByDescending(x =>
                    x.Base.PreviousOwner.IsSet ? x.Base.PreviousOwner.Stopwatch.ElapsedMilliseconds : 0).ToList();
            var pickupsCount = pickups.Count();
            
            if (pickupsCount > _pickupsStats["Max. found (regular/panic)"])
                _pickupsStats["Max. found (regular/panic)"] = pickupsCount;
            
            Logger.Debug($"(Regular) Found {pickupsCount} pickup(-s) on map", Config.Debug);
            
            while (iteration == 0 || (pickupsTotalLimit > 0 && pickupsCount > pickupsTotalLimit && iteration < 2))
            {
                foreach (var pickup in pickups)
                {
                    if (pickupsCount - cleanedPickupsCount <= pickupsTotalLimit && iteration == 1)
                        break;
                    
                    if (!pickup.IsSpawned())
                        continue;
                    
                    // this prevents from destroying active projectiles and deployable pickups
                    
                    if ((pickup is TimedGrenadeProjectile timedGrenadeProjectile && timedGrenadeProjectile.RemainingTime >= 0) || pickup.Base is Scp244DeployablePickup)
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
                    
                    if (iteration == 0)
                        _pickupsStats["Regular cleanup"]++;
                    else
                        _pickupsStats["Panic cleanup"]++;
                    
                    pickup.Destroy();
                }
                
                iteration++;
            }
            
            stopwatch.Stop();

            Logger.Debug(cleanedPickupsCount > 0 ? $"(Regular) Succesfully cleaned {cleanedPickupsCount} pickup(-s) ({stopwatch.ElapsedMilliseconds} ms)" : "(Regular) There is no pickups to clean", Config.Debug);

            yield return Timing.WaitForSeconds(coroutineDelay);
        }
        
        goto RoundIsNotInProgress;
    }

    private IEnumerator<float> CleanupPickupsInZones(List<FacilityZone> facilityZones)
    {
        var cleanedPickupsCount = 0;
        var stopwatch = Stopwatch.StartNew();

        Logger.Debug($"Starting CleanupPickupsInZones process in {string.Join(", ", facilityZones)}", Config.Debug);
        
        var pickups = Pickup.List
            .Where(x => x.IsSpawned(false) && !x.IsInUse && facilityZones.Contains(x.Position.GetZone()) &&
                        (!Config.Pickups.ExcludeServerPickupsOnEvents || !x.IsServer()) &&
                        (!Config.Pickups.ExcludeLockedPickupsOnEvents || !x.IsLocked)).ToList();
            
        if (pickups.Count() > _pickupsStats["Max. found (event-based)"])
            _pickupsStats["Max. found (event-based)"] = pickups.Count();
        
        Logger.Debug($"(Event-based) Found {pickups.Count()} pickup(-s) on {string.Join(", ", facilityZones)}", Config.Debug);

        foreach (var pickup in pickups)
        {
            if (!pickup.IsSpawned(false))
                continue;
            
            // this prevents from destroying active projectiles (ignores deployable pickups this time)
            
            if (pickup is TimedGrenadeProjectile timedGrenadeProjectile && timedGrenadeProjectile.RemainingTime >= 0)
                continue;
            
            pickup.Destroy();

            cleanedPickupsCount++;
            _pickupsStats["Event-based cleanup"]++;
        }
        
        stopwatch.Stop();

        Logger.Debug(cleanedPickupsCount > 0 ? $"(Event-based) Successfully cleaned {cleanedPickupsCount} pickup(-s) in {string.Join(", ", facilityZones)} ({stopwatch.ElapsedMilliseconds} ms)" : $"(Event-based) There is no pickups to clean in {string.Join(", ", facilityZones)}", Config.Debug);
        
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
            
            Logger.Debug("Starting CleanupRagdolls process", Config.Debug);

            var ragdolls = Ragdoll.List.Where(x => x.IsSpawned() && (!Config.Ragdolls.ExcludeServerRagdollsOnRegular || !x.IsServer())).OrderByDescending(x => x.Base.Info.ExistenceTime).ToList();
            var ragdollsCount = ragdolls.Count();
            
            if (ragdollsCount > _ragdollsStats["Max. found (regular/panic)"])
                _ragdollsStats["Max. found (regular/panic)"] = ragdollsCount;
            
            Logger.Debug($"(Regular) Found {ragdollsCount} ragdoll(-s) on map", Config.Debug);
            
            while (iteration == 0 || (ragdollsTotalLimit > 0 && ragdollsCount > ragdollsTotalLimit && iteration < 2))
            {
                foreach (var ragdoll in ragdolls)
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

                    if (iteration == 0)
                        _ragdollsStats["Regular cleanup"]++;
                    else
                        _ragdollsStats["Panic cleanup"]++;
                    
                    ragdoll.Destroy();
                }
                
                iteration++;
            }

            stopwatch.Stop();

            Logger.Debug(cleanedRagdollsCount > 0 ? $"(Regular) Succesfully cleaned {cleanedRagdollsCount} ragdoll(-s) ({stopwatch.ElapsedMilliseconds} ms)" : "(Regular) There is no ragdolls to clean", Config.Debug);

            yield return Timing.WaitForSeconds(coroutineDelay);
        }
        
        goto RoundIsNotInProgress;
    }

    private IEnumerator<float> CleanupRagdollsInZones(List<FacilityZone> facilityZones)
    {
        var cleanedRagdollsCount = 0;
        var stopwatch = Stopwatch.StartNew();

        Logger.Debug($"Starting CleanupRagdollsInZones process in {string.Join(", ", facilityZones)}", Config.Debug);

        var ragdolls = Ragdoll.List.Where(x =>
            x.IsSpawned(false) && facilityZones.Contains(x.Base.CenterPoint.position.GetZone()) && (!Config.Ragdolls.ExcludeServerRagdollsOnEvents || !x.IsServer())).ToList();
        
        if (ragdolls.Count() > _ragdollsStats["Max. found (event-based)"])
            _ragdollsStats["Max. found (event-based)"] = ragdolls.Count();
            
        Logger.Debug($"(Event-based) Found {ragdolls.Count()} ragdoll(-s) on {string.Join(", ", facilityZones)}", Config.Debug);

        foreach (var ragdoll in ragdolls)
        {
            if (!ragdoll.IsSpawned(false))
                continue;
            
            // this prevents from breaking SCP-3114 disguise and saves meat for zombies
            
            if (ragdoll.IsScp3114Disguise() || Player.List.Any(x => x.IsInteractingWithRagdoll(ragdoll)))
                continue;
            
            ragdoll.Destroy();

            cleanedRagdollsCount++;
            _ragdollsStats["Event-based cleanup"]++;
        }
        
        stopwatch.Stop();

        Logger.Debug(cleanedRagdollsCount > 0 ? $"(Event-based) Successfully cleaned {cleanedRagdollsCount} ragdoll(-s) in {string.Join(", ", facilityZones)} ({stopwatch.ElapsedMilliseconds} ms)" : $"(Event-based) There is no ragdolls to clean in {string.Join(", ", facilityZones)}", Config.Debug);
        
        yield break;
    }

    private IEnumerator<float> SendStatsLog()
    {
        while (_eventBasedCoroutines.Any(x => x.IsRunning))
            yield return Timing.WaitForOneFrame;
        
        Logger.Info($"Cleanup stats in this round:\n Pickups:\n - {string.Join("\n - ", _pickupsStats.Select(x => $"{x.Key}: {x.Value}"))}\n Ragdolls:\n - {string.Join("\n - ", _ragdollsStats.Select(x => $"{x.Key}: {x.Value}"))}");
    }
}