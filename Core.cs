using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Footprinting;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Arguments.WarheadEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Features.Wrappers;
using LabApi.Loader;
using LabApi.Loader.Features.Plugins;
using MapGeneration;
using MEC;
using Mirror;
using PlayerRoles.Ragdolls;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using Object = UnityEngine.Object;

namespace CleanMyMess;

public class Core : Plugin
{
    public override string Name => "CleanMyMess";
    public override string Description => "CleanMyMess";
    public override string Author => "CosmosZvezdochkin";
    public override Version Version => new(0, 9, 0);
    public override Version RequiredApiVersion => new(LabApiProperties.CompiledVersion);

    internal static Core Singleton;

    internal Config Config;
    
    private bool _hasValidConfigs;
    private CoroutineHandle _pickupsCoroutine;
    private CoroutineHandle _ragdollsCoroutine;
    private int cleanedPickups;
    private int cleanedRagdolls;
    
    private readonly HashSet<uint> uniquePickups = new();
    private readonly HashSet<uint> uniqueRagdolls = new();
    private readonly List<CoroutineHandle> miscCoroutines = new();

    public override void Enable()
    {
        if (!_hasValidConfigs)
        {
            Logger.Error("Invalid config file!");
            return;
        }
        
        RegisterEvents();

        if (Config.Pickups.IsEnabled && !_pickupsCoroutine.IsRunning)
            _pickupsCoroutine = Timing.RunCoroutine(CleanupPickups());
        
        if (Config.Ragdolls.IsEnabled && !_ragdollsCoroutine.IsRunning)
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

        foreach (var coroutine in miscCoroutines.Where(x => x.IsRunning))
            Timing.KillCoroutines(coroutine);
        
        miscCoroutines.Clear();
        
        cleanedPickups = 0;
        cleanedRagdolls = 0;
        
        uniquePickups.Clear();
        uniqueRagdolls.Clear();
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
    }

    private void OnWaitingForPlayers()
    {
        if (Config.Pickups.IsEnabled && !_pickupsCoroutine.IsRunning)
            _pickupsCoroutine = Timing.RunCoroutine(CleanupPickups());
        
        if (Config.Ragdolls.IsEnabled && !_ragdollsCoroutine.IsRunning)
            _ragdollsCoroutine = Timing.RunCoroutine(CleanupRagdolls());
    }

    private void OnRoundRestarted()
    {
        Dispose();
    }

    private void OnRoundEnded(RoundEndedEventArgs ev)
    {
        if (Config.Ragdolls.CleanZonesOnRoundEnd.Any())
            miscCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnRoundEnd)));
    }

    private void OnLczDecontaminationStarted()
    {
        if (Config.Ragdolls.CleanZonesOnLczDecontamination.Any())
            miscCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnLczDecontamination)));
    }

    private void OnItemSpawning(ItemSpawningEventArgs ev)
    {
        if (!ev.IsAllowed)
            return;

        if (Round.IsRoundEnded && !Config.Pickups.SpawnOnRoundEnd)
            ev.IsAllowed = false;
    }

    private void OnItemSpawned(ItemSpawnedEventArgs ev)
    {
        if (!ev.Pickup.Base.PreviousOwner.IsSet && ReferenceHub.TryGetLocalHub(out var localHub))
            ev.Pickup.Base.PreviousOwner = new Footprint(localHub);

        uniquePickups.Add(ev.Pickup.Serial);
    }

    private void OnDetonated(WarheadDetonatedEventArgs ev)
    {
        if (Config.Ragdolls.CleanZonesOnWarheadDetonation.Any())
            miscCoroutines.Add(Timing.RunCoroutine(CleanupRagdollsInZones(Config.Ragdolls.CleanZonesOnWarheadDetonation)));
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
        uniqueRagdolls.Add(ev.Ragdoll.Serial);
    }

    private IEnumerator<float> CleanupPickups()
    {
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

            var ragdollsCount = Ragdoll.List.Count(Extensions.IsValid);
            
            while (iteration == 0 || (ragdollsCount > ragdollsTotalLimit && iteration < 2))
            {
                Logger.Debug($"Found {ragdollsCount} ragdoll(-s) on map ({ragdollsTotalLimit})", Config.Debug);
                Logger.Debug($"Starting CleanupRagdolls process ({iteration}) ...", Config.Debug);
                
                foreach (var ragdoll in Ragdoll.List.Where(Extensions.IsValid).OrderByDescending(x => x.Base._existenceTime))
                {
                    if (Ragdoll.List.Count(Extensions.IsValid) <= ragdollsTotalLimit && iteration == 1)
                        break;
                    
                    if (!Config.Ragdolls.IgnoreServerRagdolls && ragdoll.IsServer())
                        continue;
                    
                    // This prevents from breaking SCP-3114 disguise and saves meat for zombies
                    
                    if (ragdoll.IsScp3114Disguise() || Player.List.Any(x => x.IsInteractingWithRagdoll(ragdoll)))
                        continue;

                    var maxRagdollExistenceTime = ragdoll.GetMaxExistenceTime();
                
                    if ((maxRagdollExistenceTime <= 0 || ragdoll.Base._existenceTime < maxRagdollExistenceTime || ragdoll.IsAnyPlayerNear()) && iteration == 0)
                        continue;
                    
                    cleanedRagdollsCount++;
                    
                    ragdoll.Destroy();
                }
                
                iteration++;
            }

            stopwatch.Stop();

            if (cleanedRagdollsCount > 0)
            {
                cleanedPickups += cleanedRagdollsCount;
                Logger.Debug($"Succesfully cleaned {cleanedRagdollsCount} / {cleanedPickups} ragdoll(-s) in {stopwatch.ElapsedMilliseconds} ms", Config.Debug);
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

        foreach (var ragdoll in Ragdoll.List.Where(Extensions.IsValid))
        {
            if (!facilityZones.Contains(ragdoll.Base.CenterPoint.position.GetZone()))
                continue;
            
            // This prevents from breaking SCP-3114 disguise
            
            if (ragdoll.IsScp3114Disguise() || Player.List.Any(x => x.IsInteractingWithRagdoll(ragdoll)))
                continue;
            
            ragdoll.Destroy();

            cleanedRagdollsCount++;
        }

        if (cleanedRagdollsCount > 0)
        {
            cleanedRagdolls += cleanedRagdollsCount;
            Logger.Debug($"Successfully cleaned {cleanedRagdollsCount} / {cleanedRagdolls} ragdoll(-s) in {stopwatch.ElapsedMilliseconds} ms ({string.Join(",", facilityZones)})", Config.Debug);
        }
        else
        {
            Logger.Debug($"There is no ragdolls to clean ({string.Join(",", facilityZones)})", Config.Debug);
        }

        stopwatch.Stop();
        
        yield break;
    }
}