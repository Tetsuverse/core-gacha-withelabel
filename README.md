# Gacha & PvP White Label Core

Version 1.0.0. Package name: `com.tetsuverse.gachawhitelabel`.

Pure C# runtime for a white-label gacha game: a stacked inventory, a multi-currency wallet, and a weighted banner pull. Nothing in this package inherits from `MonoBehaviour`. Unity is responsible for presentation, input, and persistence. The engine is responsible for the rules.

Namespace: `Tetsuverse.Gacha`.

Unity 2022.3 or newer.

Version 1.0 contains inventory, wallet, banners, and the engine entry point. It does not contain PvP, accounts, save files, pity, or a seeded random source.

## Install

In the Unity Package Manager, choose **Add package from disk** and select this folder's `package.json`.

From a `manifest.json` dependency, point at the folder that contains `package.json`:

```json
{
  "dependencies": {
    "com.tetsuverse.gachawhitelabel": "file:../core-gacha-whitelabel"
  }
}
```

Scripts are in `Package/Runtime`. The package does not ship an assembly definition.

## Architecture

`GachaEngineCore` is the entry point. Its constructor creates an `InventoryManager`, a `WalletManager`, and a `GachaSystem` bound to both.

```
GachaEngineCore
├── Inventory   InventoryManager   items by id
├── Wallet      WalletManager      currencies by id
└── Gacha       GachaSystem        spends currency, rolls a banner, grants the drop
```

`GachaSystem` stores the manager instances it receives. Replacing those managers without creating a new `GachaSystem` leaves pulls on the old state. `ClearAllData()` replaces all three together.

A banner is data, not a scene object. Build a `GachaBanner`, fill `possibleDrops`, and pass it to `ExecutePull`.

## Quick start

```csharp
using System.Collections.Generic;
using Tetsuverse.Gacha;

public sealed class GameSession
{
    private readonly GachaEngineCore engine = new GachaEngineCore();

    public void Start()
    {
        engine.Inventory.OnInventoryChanged += RefreshInventory;
        engine.Wallet.OnCurrencyChanged += RefreshCurrency;

        engine.Wallet.AddCurrency("Gems", 300);
    }

    public InventoryItem PullStandardBanner()
    {
        var banner = new GachaBanner(
            "standard",
            "Gems",
            100,
            new List<GachaDropOption>
            {
                new GachaDropOption("card_slime", "Slime", Rarity.Common, ItemType.Card, 70),
                new GachaDropOption("card_knight", "Knight", Rarity.Rare, ItemType.Card, 25),
                new GachaDropOption("hero_luna", "Luna", Rarity.Legendary, ItemType.Character, 5)
            });

        return engine.Gacha.ExecutePull(banner);
    }

    public void LogOut()
    {
        engine.Inventory.OnInventoryChanged -= RefreshInventory;
        engine.Wallet.OnCurrencyChanged -= RefreshCurrency;

        engine.ClearAllData();

        engine.Inventory.OnInventoryChanged += RefreshInventory;
        engine.Wallet.OnCurrencyChanged += RefreshCurrency;
    }

    private void RefreshInventory() { }
    private void RefreshCurrency(string currencyId, int balance) { }
}
```

`ExecutePull` returns `null` when the wallet cannot pay. Any other failure throws before the currency is spent.

## Inventory

### Rarity

| Value | Name |
| --- | --- |
| 0 | `Common` |
| 1 | `Rare` |
| 2 | `Epic` |
| 3 | `Legendary` |
| 4 | `Mythic` |

### ItemType

| Value | Name |
| --- | --- |
| 0 | `Card` |
| 1 | `Equipment` |
| 2 | `Character` |

### InventoryItem

Serializable data for one stacked item. Fields are public so Unity and network code can read them without property wrappers.

| Field | Type | Meaning |
| --- | --- | --- |
| `id` | `string` | Stack key. One id is one stack. |
| `name` | `string` | Display name stored on the stack. |
| `rarity` | `Rarity` | Rarity stored on the stack. |
| `itemType` | `ItemType` | Kind stored on the stack. |
| `quantity` | `int` | How many copies are in the stack. The parameterless constructor sets this to 1. |
| `attributes` | `Dictionary<string, int>` | Integer stats keyed by name, such as `"Attack"` or `"Level"`. Created empty. |

`Dictionary<string, int>` is not serialized by Unity's default serializer. Persist attributes with your own save format if a stack must survive a domain reload.

The constructor `InventoryItem(string id, string name, Rarity rarity, ItemType itemType, int quantity = 1)` throws `ArgumentNullException` when `id` or `name` is null.

Adding the same id again does not refresh `name`, `rarity`, `itemType`, or `attributes`. Only `quantity` increases.

### InventoryManager

Items live in a private dictionary keyed by `id`.

| Member | Behavior |
| --- | --- |
| `event Action OnInventoryChanged` | Raised after a successful add or a successful remove. |
| `void AddItem(string id, string name, Rarity rarity, ItemType type, int quantity)` | Stacks `quantity` onto an existing id. Otherwise creates a new `InventoryItem`. |
| `bool RemoveItem(string id, int quantity)` | Subtracts `quantity`. Removes the stack when the result is 0 or less. |
| `InventoryItem GetItem(string id)` | Returns the live stack, or `null` when the id is missing or empty. |
| `IReadOnlyCollection<InventoryItem> GetAllItems()` | Returns the live collection of stacks. |

`AddItem` throws `ArgumentException` when `id` is null or empty, and `ArgumentOutOfRangeException` when `quantity` is less than 1.

`RemoveItem` returns `false` and does not raise the event when `id` is null or empty, `quantity` is less than 1, or the id is not in the inventory. Removing more than the current quantity still returns `true` and deletes the stack.

`GetItem` returns the object stored in the dictionary. Changing its public fields changes the inventory. `GetAllItems` is the dictionary's value collection, so it reflects later adds and removes.

## Wallet

Balances are non-negative `int` values in a private `Dictionary<string, int>`. The key is a currency id you choose, such as `"Gold"` or `"Gems"`. A missing currency has balance 0 and is not stored until the first successful add.

| Member | Behavior |
| --- | --- |
| `event Action<string, int> OnCurrencyChanged` | Raised with the currency id and the new balance after a successful add or spend. |
| `void AddCurrency(string currencyId, int amount)` | Adds a positive amount. Creates the currency when needed. |
| `bool SpendCurrency(string currencyId, int amount)` | Subtracts `amount` only when the balance can cover it. |
| `bool HasEnough(string currencyId, int amount)` | `true` when the balance is greater than or equal to `amount`. |
| `int GetBalance(string currencyId)` | Current balance, or `0` when the id is missing or empty. |

`AddCurrency` throws `ArgumentException` when `currencyId` is null or empty, and `ArgumentOutOfRangeException` when `amount` is less than 1. The addition runs in a checked context, so a result above `int.MaxValue` throws `OverflowException` and leaves the previous balance in place.

`SpendCurrency` returns `false` without changing the balance when the id is empty, `amount` is less than 1, or the balance is too low. A successful spend that reaches 0 keeps the currency id in the dictionary with balance 0.

`HasEnough` returns `false` when `currencyId` is null or empty. For any other id it compares `GetBalance(currencyId) >= amount`, including a missing currency whose balance is 0.

## Banners and pulls

### GachaDropOption

One weighted prize.

| Field | Type | Meaning |
| --- | --- | --- |
| `itemId` | `string` | Inventory id granted on a hit. |
| `itemName` | `string` | Name passed to `AddItem` when the stack is created. |
| `rarity` | `Rarity` | Rarity passed to `AddItem` when the stack is created. |
| `type` | `ItemType` | Item type passed to `AddItem` when the stack is created. |
| `weight` | `int` | Relative chance. `0` is skipped. Negative values make the banner invalid. |

The parameterized constructor throws `ArgumentNullException` when `itemId` or `itemName` is null.

### GachaBanner

One raffle table and its price.

| Field | Type | Meaning |
| --- | --- | --- |
| `bannerId` | `string` | Identifier for your own catalog. `ExecutePull` does not read it. |
| `costCurrencyId` | `string` | Currency charged for one pull. |
| `costAmount` | `int` | Positive price of one pull. |
| `possibleDrops` | `List<GachaDropOption>` | Prizes. The parameterless constructor creates an empty list. |

The parameterized constructor throws `ArgumentNullException` when `bannerId`, `costCurrencyId`, or `possibleDrops` is null.

### Weighted roll

`ExecutePull` sums every non-negative weight, draws an integer in `[0, totalWeight)`, and walks the list in order. A drop owns the next `weight` numbers. Weights do not need to sum to 100.

A banner with weights 70, 25, and 5 has total 100, so those drops land 70%, 25%, and 5% of the time. Weights 7, 2, and 1 produce the same odds. A weight of 0 never wins and does not add to the total.

The roll uses `System.Random` created inside `GachaSystem`. Version 1.0 does not accept a seed. Two sessions will not reproduce the same sequence.

### GachaSystem

```csharp
public GachaSystem(InventoryManager inventory, WalletManager wallet)
public InventoryItem ExecutePull(GachaBanner banner)
```

The constructor throws `ArgumentNullException` when either manager is null.

`ExecutePull` validates the banner before it charges the player. It throws when:

- `banner` is null (`ArgumentNullException`).
- `costCurrencyId` is null or empty.
- `costAmount` is less than 1.
- `possibleDrops` is null or empty.
- any drop is null.
- any drop has a null or empty `itemId`.
- any drop has a negative `weight`.
- the weights overflow `int`, or their sum is 0.

Those failures throw `InvalidOperationException`, except for a null banner and an overflowing weight sum (`OverflowException`). No currency is spent.

When validation passes and `HasEnough` is false, `ExecutePull` returns `null`. The wallet is unchanged.

When the player can pay, the method spends `costAmount`, selects one drop, and calls `AddItem` with quantity 1. The return value is `GetItem` of that drop's `itemId`: the live stack. On a duplicate, `quantity` is the new stack total, not 1.

## Engine entry point

```csharp
public InventoryManager Inventory { get; private set; }
public WalletManager Wallet { get; private set; }
public GachaSystem Gacha { get; private set; }

public GachaEngineCore()
public void ClearAllData()
```

The constructor calls `ClearAllData()`. That method assigns a new `InventoryManager`, a new `WalletManager`, and a new `GachaSystem` constructed with those instances.

Use `ClearAllData()` when an account logs out or a session must return to an empty inventory and an empty wallet. Subscribers on the previous instances do not move to the new ones. Unsubscribe first, call `ClearAllData()`, then subscribe to `engine.Inventory` and `engine.Wallet` again. Code that kept its own reference to the old managers is still looking at the old session.

## UI binding

Subscribe to the two events. Do not poll.

- `Inventory.OnInventoryChanged` has no arguments. Read `GetAllItems()` or `GetItem` inside the handler.
- `Wallet.OnCurrencyChanged` passes the currency id and the balance after that change. Update the matching label.

`ExecutePull` raises the wallet event during `SpendCurrency`, then the inventory event during `AddItem`. Bind both before the pull if the animation should start from the returned `InventoryItem` and the labels should already show the spent currency.

A `null` return is the insufficient-funds result. Show that state without treating it as an exception.

## Version 1.0 scope

Included:

- Stacked inventory addressed by string id.
- Integer attribute bag on each stack.
- Several named currencies, each an `int` balance.
- Single-pull banners priced in one currency.
- Weighted drops for cards, equipment, and characters.
- Change events for inventory and wallet UI.
- A full session reset through `GachaEngineCore.ClearAllData()`.

Not included:

- PvP, matchmaking, or combat resolution.
- Pity, rate-up, ten-pulls, or duplicate conversion.
- Persistence, cloud save, or account login.
- A deterministic or injectable random source.
- Unity `MonoBehaviour` or `ScriptableObject` wrappers.
- Serialization of `attributes` or of the manager dictionaries.

## Engineering Decisions & Validation

- **Decoupled Architecture:** Zero dependency on Unity's `MonoBehaviour` in the core runtime, enabling deterministic unit testing, clean state snapshots for Rollback Netcode, and cross-platform cloud persistence (JSON serialization).
- **AI-Assisted Workflow (Cursor):** Built iteratively using AI pair programming to scaffold data structures, weighted RNG rolls, and binary network buffers, followed by strict manual architectural refactoring (assembly definitions, checked arithmetic contexts, and interface segregation).


Game code owns banners, currencies, starting grants, saving, and everything drawn on screen.
