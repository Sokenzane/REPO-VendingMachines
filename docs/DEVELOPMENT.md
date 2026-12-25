# Vending Machines development

[Build](#build) · [Runtime](#runtime) · [Game integration](#game-integration) · [Live checks](#live-checks)

## Build

From the project directory with .NET 8 and Windows PowerShell, run these commands to build without installing.

```powershell
dotnet run --project tests
.\scripts\build.ps1 -BuildOnly
.\scripts\package.ps1
```

The project targets netstandard2.1. Override `REPOManagedDir`, `BepInExCoreDir` and `REPOLibDir` on the dotnet command line for other installations. Krafs.Publicizer exposes internal game members at compile time. Packaging embeds four compressed resources and puts the DLL in `BepInEx/plugins/VendingMachines/` inside the ZIP. The script reads the existing icon. Running the build script **without** `-BuildOnly` installs into Taxman Dev and creates `mods.yml.bak-vending` on first install.

## Runtime

- [Model](MODEL.md) specifies units, pivots, UVs and text areas. Model.cs reads the two BMV1/BMA1 pairs. Cabinet.cs stages the visible sale and keeps the lower bin open. Sfx.cs synthesizes the cues.
- Manager.cs creates cabinets after level generation, just after Safe Cracking. Placement.cs checks the final wall position, the swing of nearby doors (Doors.cs, the same file in all six Sokenzane mods that place something), floor, solid cases, truck distance and standing space. The host can place fewer machines when no safe spot is available.
- Net.cs uses reliable Photon event 166 with the CHOMP1 tag. The host sends a snapshot on changes and every 1.5 seconds. A request carries the level token, cabinet index, action and expected revision. Product use identifies the object the sender must actually hold. Snapshot effects use Photon time online.
- An intake holds one candidate for 0.4 seconds. The host reserves its instance ID before deletion. Only copied renderers move through the hatch. A locked sale keeps its balance until both outputs exist. A failed ticket spawn retracts the product and leaves the full balance and stock available. Prices and stock belong to the cabinet. A change ticket carries exact whole dollars in Photon instantiation data.
- The API reports −1 machines before placement, remaining stock and completed sales. WasSpent takes a host-side ValuableObject instance ID, valid for one level. Taxman Contracts reads this without a reference.

## Game integration

- Prefabs.cs builds from the stun grenade in `StatsManager.itemDictionary` (postfix on `LoadItemsFromFolder`, before room join), through its `PrefabRef`, like Monster Bait. Only REPOLib NetworkPrefabs receives the clones. ItemAttributes and ItemEquippable would call StatsManager.ItemFetchName and PlayerInventoryUpdate. Removing both keeps these props hand-held and level-local. The coupon replaces NotValuableObject with ValuableObject, its own mass and durability presets and an exact value override.
- Intake.cs mirrors RoundDirector.Update for current haul, including boxes and event credit. ExtractionPoint uses integer division of haulGoal by extractionPoints. Rules.cs reserves the active shortfall plus one share per later point. Surplus becomes loose loot when SpawnTaxReturn creates it. The guard checks aggregate value and cannot guarantee a particular packing order.
- PhysGrabber.OverrideGrabRelease targets each holder. PhysGrabObject.DestroyPhysGrabObject removes the prop without calling the impact detector’s destruction or break paths.
- Effects.cs uses PlayerHealth.HealOther for the owner and refills stamina locally from the approved expiry. Foam intercepts a damaging Break before the RPC. Smoke suppresses EnemyVision.VisionTrigger and Enemy.SetChaseTarget for hidden players and ends standard chases targeting them. World effects expire independently. Death or disconnect removes personal boosts.
- Settings and translations live in Plugin.cs and Lang*.cs. DevHubEntry exposes Title, Key, Enabled and Open.

## Live checks

1. Try solo and two clients with different languages. Check walls, safe clearance, navmesh, screen and ticket readability, grabbing at the sides of the tray and joining mid-jam.
2. Feed large, damaged and cursed props with two grabbers. Verify one credit, no shatter or investigation and a new Intact Delivery target. Check quota before activation, with part of the haul inside and after one extraction.
3. Request the same button simultaneously, buy for exact credit, extract and reinsert change, return credit and sell out. Force a jam and try E, melee, a thrown object and a tumble.
4. Test each effect as a client. Include full health, a second impact, entering and leaving smoke, disconnect, death and the next shop. Check that the save and truck contain no vending items.
5. Check Vending Spree without the mod, disabled, with two slots and with three. Buy across cabinets and verify one reward. Confirm resets and the ninth HUD row.
