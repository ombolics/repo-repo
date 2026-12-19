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
