<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-VendingMachines/main/icon.png" alt="" width="160">
</p>

# Vending Machines

**Adds vending machines that eat your loot and sell you healing, smoke or a mystery ticket. If one jams, hit it.**

Listen for a hum in the corridors: that's a CHOMP-O! machine, and there are one or two to find.

Everyone needs the mod and [REPOLib](https://thunderstore.io/c/repo/p/Zehs/REPOLib/). The host sets the rules. Works in solo and multiplayer.

## How to buy

1. Hold a valuable against the teeth under **INSERT LOOT** for a moment. The machine swallows it and credits its current value. Damaged and cursed loot works too. Anyone on the team can spend the credit.
2. Aim at a numbered button from within two metres. Check the price, then press **E**. Each machine carries three to five different products, one per button.
3. Grab your purchase from the bottom tray. Check for a printed change ticket too, whatever the sticker says. Feed that ticket to another machine or put it in the extractor.
4. Changed your mind? Aim at the small lever and press **E** for a ticket worth the full balance.
5. Watch the risk on the screen. A machine that owes more than $5,000 in change can break down and keep half of it.

The machine refuses loot if taking it would leave too little for the remaining extraction points. It checks the total value available now. Break more loot later and you can still come up short.

## Products and jams

Six products: Healing Can, Energy Bar, Smoke Grenade, Anti-Shock Foam, Flare and Mystery Ticket, from $2,000 to $5,000 at the start of a run. If a sale jams, press **E** on the cabinet to thump it.

<details>
<summary>What each product does and costs</summary>

Grab a product and press **E** to use it once. Carry it in your hand or cart. Products stay in the current level and take no inventory slots.

| Product | Starting price | What it does |
|---|---:|---|
| Healing Can | $4,000 | Restores up to 25 HP. At full health you keep the can. |
| Energy Bar | $3,000 | Gives you unlimited stamina for 15 seconds. |
| Smoke Grenade | $5,000 | Throws a grenade. Hide within four metres of the smoke to break a chase. Lasts eight seconds. |
| Anti-Shock Foam | $4,000 | Aim at a valuable within four metres. The foam absorbs the next hit that would cost it money. |
| Flare | $2,000 | Lights up about 12 metres for 30 seconds. Aim down to drop it or ahead to throw it. |
| Mystery Ticket | $3,000 | Tear it for another product (55%), a cash ticket worth up to twice the price (20%) or a squeaky rubber duck (25%). |

With [Company Pet](https://thunderstore.io/c/repo/p/Sokenzane/CompanyPet/) and a dog in the crew, every machine also sells a bag of **kibble** for $4,000 to $6,000. That price does not rise.

Prices rise by 15% of the starting price per cleared level, up to three times that price, rounded to the nearest $100.

</details>

<details>
<summary>Jams: how to free your purchase</summary>

One sale in ten jams on average. Press **E** on the cabinet to thump it, hit it with a weapon, throw something hard at it or tumble into it. Each thump has a 35% chance of freeing your purchase. The fourth always works. Monsters within 15 metres hear every bang.

</details>

<details>
<summary>Breakdowns: the risk of cashing in big loot</summary>

A ticket is much lighter than a piano, so large change is a gamble. The screen and the prompt show the risk before you press.

| Change to print | With a purchase | Without a purchase |
|---|---:|---:|
| Up to $5,000 | none | none |
| $5,001 to $15,000 | 20% | 40% |
| $15,001 to $30,000 | 40% | 60% |
| Over $30,000 | 60% | 80% |

When it breaks down, the machine coughs, smokes and spits out a torn ticket worth half the change. You still get what you bought. The machine is then out of order for the rest of the level, and monsters within 15 metres hear it. Cash won from a Mystery Ticket carries no risk.

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx and REPOLib. By hand, copy `VendingMachines.dll` into `BepInEx/plugins/`.

## Configuration

Edit `BepInEx/config/Sokenzane.VendingMachines.cfg` or use REPOConfig.

<details>
<summary>All settings</summary>

| Section | Settings |
|---|---|
| General | Enabled, Language, MachinesMin / MachinesMax (1–2), SlotsMin / SlotsMax (3–5) |
| Economy | ProtectQuota (on), GrowthPercent (15), MaxMultiplier (3) |
| Prices | CanK, BarK, SmokeK, FoamK, FlareK, MysteryK, KibbleMinK / KibbleMaxK in thousands of dollars |
| Jams | JamPercent (10), NoiseRadius (15 metres), BreakdownRiskPercent (100, 0 turns breakdowns off), BreakdownLossPercent (50) |
| Mystery | ProductWeight (55), CashWeight (20), DuckWeight (25) |
| Developer | DevMenuEnabled (off), DevMenuKey (PageUp) |

</details>

<details>
<summary>Language: English and French</summary>

Set `Language` in **1. General** to `Auto`, `English` or `French`. Auto follows the game. Each player can choose separately. The screen, prompts, menu and config descriptions switch languages. The lettering painted on the machine stays in English.

</details>

<details>
<summary>Test menu (off by default)</summary>

Enable the test menu and press **PageUp**, or use the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**). Use ↑ / ↓ and Enter. The host can place a machine, add $10,000, restock, force the next jam or breakdown, spawn supplies and check the quota.

</details>

## With other mods

<details>
<summary>Vending Spree contract and API</summary>

[Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/) 1.7.0 adds **Vending Spree**. Buy three products as a team in one level.

`VendingMachines.VendingMachinesApi` exposes `IsEnabled()`, `MachineCount()`, `StockCount()`, `PurchaseCount()` and `WasSpent(int instanceId)` on the host.

</details>

## AI disclosure

This mod was made with generative AI. The code, texts and 3D models were made by OpenAI GPT-6.3 Astra. The design document, icon, review and the breakdowns of 1.2.0 were done by Anthropic's Claude. Sokenzane designed and directed the mod.

## Source and license

[Source code](https://github.com/Sokenzane/REPO-VendingMachines) · [MIT license](LICENSE). Made by Sokenzane.
