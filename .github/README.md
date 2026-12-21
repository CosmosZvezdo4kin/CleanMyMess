<img src="https://github.com/CosmosZvezdo4kin/CleanMyMess/blob/master/.github/img/cmm_logo.png?raw=true" width="20%">

# CleanMyMess
LabAPI plugin that performs a gentle cleanup throughout the entire facility

# Installation
Put `CleanMyMess.dll` from [releases](https://github.com/CosmosZvezdo4kin/CleanMyMess/releases/latest) in `LabAPI/plugins/...`

# Resources
<table>
    <tr>
        <td align="center">
            <b>Configuration</b><br><br>Config values and their meaning (includes config template)
        </td>
        <td align="center" colspan="2">
            <a href="https://github.com/CosmosZvezdo4kin/CleanMyMess/blob/master/.github/docs/CONFIGURATION.md"><img src="https://flagsapi.com/US/flat/64.png" width="30"> <img src="https://flagsapi.com/GB/flat/64.png" width="30"><br>English</a>
        </td>
    </tr>
</table>

# Features
## Regular cleanup
Automatic cleanup, based on how long pickups/ragdolls have been left unattended. Pickups/ragdolls are cleared based on the duration they have been left unattended (from the longest time in existence to the shortest)

By default, this automatic cleanup does not affect the following pickups:
1. Pickup currently being interacted with by a player
2. Pickup with an active "IsLocked" flag
3. Pickup that remained untouched (it was spawned at the start of the round and has never been picked up)
4. Pickup categorized as "throwable" (such as grenades or SCP-018) and SCP-244
5. Pickup is located within 106's pocket dimension
6. There is a player within a 12-meter radius

By default, this automatic cleanup does not affect the following ragdolls:
1. The server itself is the owner of the ragdoll
2. Ragdoll currently being interacted with by a player (for example, SCP-049 reviving a player, or a zombie consuming a ragdoll)
3. Ragdoll being used as a disguise by SCP-3114
4. There is a player within a 12-meter radius
## Panic cleanup
Automatic cleanup that triggers after the regular cleanup if the total number of pickups/ragdolls exceeds the specified limit

It follows the same rules as the regular cleanup but completely ignores the distance to the nearest player and the duration for which an pickup/ragdoll has been left unattended (with the exception of cases where a negative value is set for the `*_max_existence_time` config). Whenever possible, it attempts to remove pickups/ragdolls based on how long they have been left unattended, continuing until their total count falls to the specified limit

> [!NOTE]
> By default, the total number of pickups is calculated using the following formula:
> 
> `Total number of pickups` = `all valid pickups` - `pickups in use` - `untouched pickups` - `pickups with an active 'IsLocked' flag`

> [!NOTE]
> By default, the total number of ragdolls is calculated using the following formula:
>
> `Total number of ragdolls` = `all valid ragdolls` - `ownerless ragdolls (owned by the server)`
## Event-based cleanup
Automatic cleanup, which is triggered by specific events (end of a round, LCZ decontamination, and warhead detonation)

By default, it clears absolutely all pickups/ragdolls within the zones specified for a given event
## No pickups and ragdolls at the end of the round
By default, at the end of the round, the spawn of pickups and ragdolls is disabled (the `config spawn_on_round_end` is responsible for this)
# FAQ
### What is this plugin for?
To maintain server cleanliness and TPS without significantly interfering with player gameplay