# Items and the shop (Service Station)

**Source.** ILSpy on game **v0.5.4** (Steam build 26893562), 2026-12-18. Own words; names exact.

## Item definition

- `Item` ScriptableObject (one per buyable thing; keyed **by asset name**, e.g. `"Item Power Crystal"`, `"Item Cart Medium"`):
  `itemName` (+ localized), `description`, `itemType` (`SemiFunc.itemType`: drone, orb, cart, item_upgrade, player_upgrade,
  power_crystal, grenade, melee, healthPack, gun, tracker, mine, pocket_cart, tool, vehicle, launcher), `itemVolume`
  (`SemiFunc.itemVolume`, which shop/truck slot size it fits), `itemSecretShopType` (none / shop_attic), `prefab` (`PrefabRef`),
  `value` (`Value` preset, in dollars), `maxAmount`, `maxAmountInShop`, `minPlayerCount`, `maxPurchase` +
  `maxPurchaseAmount`, `physicalItem`, `disabled`, `status`.
- All items are loaded into `StatsManager.itemDictionary` (`LoadItemsFromFolder`, from Resources). REPOLib registers modded
  items here.
- In the world: `ItemAttributes` (links to its `Item`, holds the rolled shop `value`), `ItemToggle` (use/activate, synced),
  `ItemEquippable` (inventory slots), `ItemBattery`, plus a type-specific behaviour class (`ItemGun`, `ItemMelee`,
  `ItemGrenade*`, `ItemMine*`, `ItemDrone*`, `ItemOrb*`, `ItemCart*`, `ItemUpgrade*`, `ItemVehicle`, ...: ~90 `Item*` types).
- `ItemManager.instance`: local inventory/icons, `powerCrystals`, `FetchLocalPlayersInventory`.

## Prices (host, `ItemAttributes.GetValue`)

Prices are in **thousands** (shown as $K), same unit as run currency (see [stats-and-saves.md](stats-and-saves.md)):

1. `Random(valueMin, valueMax)` of the item's `Value` preset x `ShopManager.itemValueMultiplier` (4), at least 1000,
   then `/1000` rounded up.
2. Type adjustments (`ShopManager`):
   - `item_upgrade`: -10% per player beyond the first (max 6 players), then **+50% per upgrade of the same item already
     bought this run** (`upgradeValueIncrease` 0.5, `StatsManager.GetItemsUpgradesPurchased(name)`).
   - `healthPack`: -10% per extra player, +5% per completed level (cap 15).
   - `power_crystal`: +20% per completed level (cap 15).
3. Sent to clients with `GetValueRPC`. `ItemAttributes.ValueDiscount(fraction, min)` lowers it (host).

Private tuning fields on `ShopManager`: `itemValueMultiplier`, `upgradeValueIncrease`, `healthPackValueIncrease`,
`crystalValueIncrease` (good targets for a price-tweak mod, host only).

## Shop flow

- Shop level (`SemiFunc.RunIsShop`): `ShopManager.ShopInitialize` takes `totalCurrency` from stats, builds the item pool
  from `StatsManager` (`GetAllItemsFromStatsManager`), finds `ItemVolume`s and fills them (`SemiFunc.ShopPopulateItemVolumes`
  -> `PunManager.ShopPopulateItemVolumes` / `SpawnShopItem`).
- Players put items in the shop extraction point; `ShoppingListItemAdd/Remove` -> `PunManager.UpdateShoppingListRPC`,
  `ShopUpdateCost` -> `ShopCostUI`. Extracting it (`ExtractionPoint` with `isShop`) subtracts each item's `value` from
  currency and records the purchase (`StatsManager.ItemPurchase`, `itemsPurchased`, `itemsPurchasedTotal`).
- Purchased items reappear in the truck at the next level (`SemiFunc.TruckPopulateItemVolumes` /
  `PunManager.TruckPopulateItemVolumes`). Each run starts with one Power Crystal and one medium C.A.R.T.
  (`StatsManager.RunStartStats`).
- Secret shop room ("attic", `ShopKeycard`, `ShopKeycardDoor`, `ShopKeeper`) sells `itemSecretShopType == shop_attic` items.
  `ShopKeeper` is a large hostile NPC class with its own `SemiFunc.PlayerShopKeeper*Host` hooks.

## Hook points

| Want to | Patch |
|---|---|
| Change prices | postfix `ItemAttributes.GetValue` (host) or the `ShopManager.*ValueGet` methods |
| Change shop stock | `ShopManager.GetAllItemsFromStatsManager` / `PunManager.ShopPopulateItemVolumes` (host) |
| React to a purchase | `StatsManager.ItemPurchase` |
| Add an item | REPOLib (registers `Item` + prefab on every client) |

## Shop layout

Read from the prefabs in `resources.assets` (game v0.5.4, 2026-12-23): positions of colliders, not seen in the game.

- The shop is a **start room** (10 variants, `Start Room - Shop <Scenery> - 1/2`: they differ in the scenery outside) and one
  15 x 15 m **sales room** (`Module - Shop - N - Middle Stands / Center Extract / Corner Stands`), plus dead ends.
- In every start room the **truck door is at the room's origin**, the truck lies behind it (-z) and you step out towards +z.
  Left is -x.
- The sales room starts right at the door (z 0 to 15, x -7.5 to 7.5) and is **turned by 0/90/180/270 degrees at random**, so walls,
  shelves and the counter are never in a fixed place: search with physics, do not use coordinates. Walls are 4 to 5 m high.
- The truck door is still closed when `LevelGenerator.Generated` turns true, and opens about 2 s later: a ray hits it like a wall.
- Useful models that are always loaded there: mesh `Truck Screen` (the wide monitor in the truck, front along its local -x) and
  `shopkeeper monitor` (almost square). `Neon sign <COLOUR>` materials exist in the game, but no object with "neon" in its name was found in the shop rooms.
