# Templates
<table>
    <tr>
        <td align="center">
            <b>Config</b>
        </td>
        <td align="center" colspan="2">
            <a href="https://github.com/CosmosZvezdo4kin/CleanMyMess/blob/master/.github/templates/config.yml"><img src="https://flagsapi.com/US/flat/64.png" width="30"> <img src="https://flagsapi.com/GB/flat/64.png" width="30"><br>English</a>
        </td>
    </tr>
</table>

# Config
Config file is located at `LabAPI/configs/.../CleanMyMess/config.yml`

| Name       | Description                                                                                    | Default value         |
|------------|------------------------------------------------------------------------------------------------|-----------------------|
| debug      | Displays hidden logs for debugging                                                             | false                 |
| dummy_mode | Dummies will be taken into account when determining the distance to the nearest pickup/ragdoll | false                 |
| pickups    | Pickups Settings                                                                               | [See Here](#pickups)  |
| ragdolls   | Ragdolls Settings                                                                              | [See Here](#ragdolls) |

## Pickups

| Name                                | Description                                                                                                                                                                | Default value                                                                                                                                                                           |
|-------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| set_owner                           | Automatically sets the `LocalHub` as the owner of pickup if this parameter is not specified for that pickup (this is also necessary for determining the pickup's lifespan) | true                                                                                                                                                                                    |
| spawn_on_round_end                  | Enables/disables the spawning of pickups after a round ends                                                                                                                | false                                                                                                                                                                                   |
| exclude_server_pickups_on_regular   | Excludes pickups that have no owner, or whose owner is LocalHub, from regular and panic cleanup                                                                            | true                                                                                                                                                                                    |
| exclude_locked_pickups_on_regular   | Excludes pickups that have an active IsLocked flag from regular and panic cleanup                                                                                          | true                                                                                                                                                                                    |
| exclude_pocket_dimension_on_regular | Excludes pickups located within 106's pocket dimension from regular and panic cleanup                                                                                      | true                                                                                                                                                                                    |
| exclude_server_pickups_on_events    | Excludes pickups that have no owner, or whose owner is LocalHub, from event-based cleanup                                                                                  | false                                                                                                                                                                                   |
| exclude_locked_pickups_on_events    | Excludes pickups that have an active IsLocked flag from event-based cleanup                                                                                                | false                                                                                                                                                                                   |
| total_limit                         | The overall pickup limit used during panic cleanup                                                                                                                         | 450                                                                                                                                                                                     |
| coroutine_delay                     | Delay between cycles for regular and panic cleanup (`0` = disable regular and panic cleanup)                                                                               | 20                                                                                                                                                                                      |
| default_max_existence_time          | Default maximum lifespan (seconds) of pickup                                                                                                                               | 240                                                                                                                                                                                     |
| rarity_max_existence_time           | Maximum lifespan (seconds) of pickups based on their [rarity](ITEM_RARITY.md)                                                                                              | `Unique: 0`                                                                                                                                                                             |
| category_max_existence_time         | Maximum lifespan (seconds) of pickups by [category](ITEM_CATEGORY.md)                                                                                                      | {}                                                                                                                                                                                      |
| item_min_existence_time             | Maximum lifespan (seconds) of pickups by [type](ITEM_TYPE.md)                                                                                                              | Coin: 120<br/>Flashlight: 120<br/>Radio: 120<br/>ArmorLight: 160<br/>Ammo9x19: 160<br/>Ammo12gauge: 160<br/>Ammo44cal: 160<br/>Ammo556x45: 160<br/>Ammo762x39: 160<br/>ArmorCombat: 160 |
| clean_zones_on_lcz_decontamination  | List of [zones](FACILITY_ZONE.md) to be cleared following the "LCZ Decontamination" event                                                                                  | `- LightContainment`                                                                                                                                                                    |
| clean_zones_on_warhead_detonation   | List of [zones](FACILITY_ZONE.md) to be cleared following the "Warhead Detonation" event                                                                                   | - LightContainment<br/>- HeavyContainment<br/>- Entrance                                                                                                                                |
| clean_zones_on_round_end            | List of [zones](FACILITY_ZONE.md) to be cleared following the "Round End" event                                                                                            | - LightContainment<br/>- HeavyContainment<br/>- Entrance<br/>- Surface<br/>- Other                                                                                                      |
| proximity_check                     | Proximity Settings                                                                                                                                                         | [See Here](#proximity)                                                                                                                                                                  |

> [!NOTE]
> The maximum lifespan of pickup is determined in the following order (configurations on the left have higher priority):
> 
> `item_max_existence_time` -> `category_max_existence_time` -> `rarity_max_existence_time` -> `default_max_existence_time`

> [!NOTE]
> Setting the `*_max_existence_time` configuration values to `0` excludes pickup from regular cleanup.
> 
> Negative values for the `*_max_existence_time` configuration settings exclude pickup from regular and panic cleanup.
## Ragdolls

| Name                               | Description                                                                                                      | Default value                                                                      |
|------------------------------------|------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------|
| set_owner                          | Automatically sets the `LocalHub` as the owner of an ragdoll if this parameter is not specified for that ragdoll | true                                                                               |
| spawn_on_round_end                 | Enables/disables the spawning of ragdolls after a round ends                                                     | false                                                                              |
| exclude_server_ragdolls_on_regular | Excludes ragdolls that have no owner, or whose owner is LocalHub, from regular and panic cleanup                 | true                                                                               |
| exclude_server_ragdolls_on_events  | Excludes ragdolls that have no owner, or whose owner is LocalHub, from event-based cleanup                       | false                                                                              |
| total_limit                        | The overall ragdoll limit used during panic cleanup                                                              | 40                                                                                 |
| coroutine_delay                    | Delay between cycles for regular and panic cleanup (`0` = disable regular and panic cleanup)                     | 20                                                                                 |
| default_max_existence_time         | Default maximum lefespan (seconds) of ragdoll                                                                             | 240                                                                                |
| faction_max_existence_time         | Maximum lifespan (seconds) of ragdolls based on their [faction](FACTION.md)                                      | `SCP: 120`                                                                         |
| team_max_existence_time            | Maximum lifespan (seconds) of ragdolls by [team](TEAM.md)                                                        | {}                                                                                 |
| role_max_existence_time            | Maximum lifespan (seconds) of ragdolls by [role](ROLE_TYPE.md)                                                   | {}                                                                                 |
| clean_zones_on_lcz_decontamination | List of [zones](FACILITY_ZONE.md) to be cleared following the "LCZ Decontamination" event                        | `- LightContainment`                                                               |
| clean_zones_on_warhead_detonation  | List of [zones](FACILITY_ZONE.md) to be cleared following the "Warhead Detonation" event                         | - LightContainment<br/>- HeavyContainment<br/>- Entrance                           |
| clean_zones_on_round_end           | List of [zones](FACILITY_ZONE.md) to be cleared following the "Round End" event                                  | - LightContainment<br/>- HeavyContainment<br/>- Entrance<br/>- Surface<br/>- Other |
| proximity_check                    | Proximity Settings                                                                                               | [See Here](#proximity)                                                             |

> [!NOTE]
> The maximum lifetime of ragdoll is determined in the following order (configurations on the left have higher priority):
>
> `role_max_existence_time` -> `team_max_existence_time` -> `faction_max_existence_time` -> `default_max_existence_time`

> [!NOTE]
> Setting the `*_max_existence_time` configuration values to `0` excludes ragdoll from regular cleanup.
>
> Negative values for the `*_max_existence_time` configuration settings exclude ragdoll from regular and panic cleanup.
## Proximity
This setting is used to exclude pickups/ragdolls that have players nearby from the regular cleanup

| Name                 | Description                                                     | Default value |
|----------------------|-----------------------------------------------------------------|---------------|
| default_min_distance | Default minimum distance to the player                          | 12            |
| faction_min_distance | Minimum distance (meters) based on player [faction](FACTION.md) | {}            |
| team_min_distance    | Minimum distance (meters) based on player [team](TEAM.md)       | {}            |
| role_min_distance    | Minimum distance (meters) based on player [role](ROLE_TYPE.md)          | {}            |

> [!NOTE]
> Setting the `*_min_distance` configuration values to `0` disables proximity check for specified roles, teams and factions

> [!NOTE]
> The minimum distance to the player is determined in the following order (configurations on the left have higher priority):
>
> `role_min_distance` -> `team_min_distance` -> `faction_min_distance` -> `default_min_distance`