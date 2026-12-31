<!--
  GENERATED FILE -- DO NOT EDIT. Source: RogueDate/page.md
  Generator: 2.2.0 (92b5f550)
-->

# RogueDate

Adds The Holodeck hub location and custom roguelite puzzle integration for [HuniePop 2 - Double Date](https://huniepop2doubledate.com/), built on [Hp2BaseMod](../Hp2BaseMod/README.md) and [HuniePop Ultimate](../HuniePopUltimate/README.md).

## Features

* **The Holodeck:** Adds a custom `IGameState` location (`The Holodeck`) accessible from the Hub menu, with custom save-slot handling and hologram doll effects.

## Gamemode Mechanics

**Rogue Date** transforms [HuniePop 2 - Double Date](https://huniepop2doubledate.com/) into a replayable, *Slay the Spire*-inspired deck-building roguelite inside Celeste's holographic **Tri-Partner Training Simulator**. Every run is isolated from your main campaign save—girl levels, gifts, baggage, stats, currencies, and removals reset between runs while keeping your campaign untouched.

```mermaid
flowchart TD
    Hub["Hotel Room Hub / Title Shortcut"] --> Holodeck["The Holodeck (Celeste)"]
    Holodeck -->|Start / Continue Run| LocSelect["1. Inspect & Pick 1 of 3 Locations"]
    LocSelect --> Actions["2. Choose 1 Action: Rest, Rap, or Talk"]
    Actions --> Shop["3. Round Shop & Gift Swapping"]
    Shop --> DateChoice["4. Choose Single Date or Double Date"]
    DateChoice --> Puzzle["5. Match-3 Date (Two-Pool Moves)"]
    Puzzle -->|"In-Date & Reserve = 0"| Loss["Run Failed -> Summary"]
    Puzzle -->|Single Date Clear| SoloRem["Optional: Remove 1 of 2 Girls"]
    Puzzle -->|Double Date Clear| BossCheck{"Wings >= Target?"}
    SoloRem --> BossCheck
    BossCheck -->|Keep Preparing| LocSelect
    BossCheck -->|"Challenge Mt. Nymphojaro"| Boss["6. Nymphojinn Gauntlet (3 Rounds + Finale)"]
    Boss -->|"In-Date & Reserve = 0"| Loss
    Boss -->|All Rounds Cleared| Win["Victory -> Rewards & Unlocks"]
```

---

### 1. Unlocking, Entry & Save Isolation

* **Unlock Condition:** Completing the main story (defeating the Nymphojinn) and traveling back to the Hotel Room Hub triggers the **Celeste Intro Cutscene**, permanently adding **The Holodeck** to your Hub travel menu for that save slot.
  * *Config Bypass:* Setting `UnlockBeforePostGame = true` in `BepInEx/config/OSK.BepInEx.RogueDate.cfg` allows entering The Holodeck before beating the main game.
* **Title Screen Shortcut:** On the Continue/Load screen, unlocked save profiles display an adjacent **`ROGUE`** (resume active run) or **`NEW ROGUE`** (open run setup in The Holodeck) button beside the normal Continue button. Normal Continue still loads the standard campaign Hub.
* **Save Isolation:** Active runs, run history, passive unlocks, and challenge records are stored per profile inside `ModSaveData.json` via `Hp2BaseMod`. Vanilla girls, pairs, inventory, and fruit stats are never modified.

---

### 2. Run Setup & Win/Loss Conditions

* **Starting State:**
  * **30 Reserve Moves** (or **22** with Challenge 2).
  * **5** of each of the 4 currencies (**Talent**, **Flirtation**, **Romance**, **Sexuality**).
  * **0** Token Stat Levels across all 4 traits.
  * All eligible girls start in the active pool at **Relationship Level 0**, with **1** unlocked gift slot (max **4**), **0** held items, and a **3-baggage pool** (all locked initially; girls with fewer than 3 vanilla baggage items are filled with *High Maintenance* and/or *Stage Fright*).
* **Pool Filters & Seeds (Start Run Modal):**
  * **Exclude characters without base-game non-single date pairs:** Filters out solo/special characters that have no vanilla HP2 double-date pairs.
  * **Exclude characters with zero compatible pairs:** Keeps modded double-date pairs while removing solo-only characters.
  * **Custom Seed:** Enter any number or text string to play a deterministic seed (text is hashed into a reproducible RNG seed).
  * **Skip Cutscenes:** Fast-forwards bonus round and Rap dialog sequences (also toggleable mid-run in Settings).
* **Win Condition:** Earn **Wings** from **3** compatible pairs (**4** with Challenge 1), then enter **Mt. Nymphojaro** and clear the **Nymphojinn Gauntlet**.
* **Loss Condition:** Running out of both **In-Date Moves** and **Reserve Moves** before reaching a date's Affection Goal.

---

### 3. The Round Loop

#### Step 1: Location Selection & Full Inspection
Each round generates **3 locations**, each hosting **2 girls** from the active pool:
* At least **1 compatible pair** is guaranteed to appear each round (prioritizing un-winged compatible pairs) whenever one exists in the pool.
* If a compatible pair has both girls at **Relationship Level 1+**, the offer prefers their canon HP2 sex location (without duplicating locations across the 3 cards).
* **Zero Hidden Information:** Clicking any girl's portrait opens the **Girl Inspector** inside the cellphone dock, showing her Relationship Level, Favorite & Least Favorite token types, all 4 gift slots, all 3 baggage items (marked **Locked** or **Unlocked**), her compatible partners (and whether Wings have been earned with each), and any `Soul Glue` partner link.
* **Deck / Pool Tracking:** Use the **Girls** and **Stats** tabs in the bottom cellphone dock at any time to check remaining active/removed girls, Winged Pairs, Token Stat Levels, and remaining currency earners per trait.

#### Step 2: Pre-Date Action (Pick 1 of 3)
After arriving at a location, choose **one** action before the shop opens:

| Action | Effect | Notes |
|---|---|---|
| **Rest** | Adds **+12 Reserve Moves** (**+8** with Challenge 4) | Keeps long runs alive at the cost of slot/stat growth. |
| **Rap** *(Left or Right girl)* | Pick **1 of 2** randomly offered locked baggage from her 3-baggage pool -> unlocks that baggage and grants **+1 Held Gift Slot** (up to 4) | Unavailable once all 3 baggage / 4 slots are unlocked. |
| **Talk** *(Left or Right girl)* | Answer a *Her Question* or shared *Favorite Question* -> on a correct answer, grants **+1 Token Stat Level** to that girl's **Favorite** token type | Stat upgrades belong to the run and boost scoring for **every** girl. |

#### Step 3: The Round Shop & Gift Management
The shop opens automatically after your action with both girls' **Edge Strips** (3 baggage + 4 gift slots) visible on the sides:
* **24-Slot Stock & 3-Date Restock:** The shop holds **24** items and fully clears and restocks automatically **every 3 completed dates**. Purchased items leave empty slots until the next restock.
* **Shop Composition (per restock):**
  * **4 Smoothies** (1 of each trait, priced in their matching currency, base **5**)
  * **4 Foods** (random currency, base **4**)
  * **2 Reserve Move Packs** (`+8 Reserve Moves`, random currency, base **6**)
  * **4 Passive Gifts** (random currency, base **8**, or **10** for *Bonk Hammer*)
  * **10 Date Gifts** (drawn from HP2's date gift pool, random currency, base **6**)
  * Currencies for non-smoothie slots are evenly balanced across all 4 traits (6 total offers per currency).
* **Paid Girl Removal:** Each shop visit rolls **1** removable girl from the active pool (respecting the winnability safeguard) whom you may remove immediately for **7** of a random currency.
* **Drag-and-Drop Buying & Swapping:**
  * Drag any item onto either girl (or directly onto a gift slot) to buy it.
  * If a girl's gift slots are full, dragging onto an occupied slot **replaces and destroys** the old item (a pending *Bonk Hammer* cannot be replaced).
  * Drag held gifts between the left and right girls' Edge Strip slots to **swap them freely** (`Soul Glue` and pending `Bonk Hammer` cannot be swapped; `Locket` swaps check compatibility rules).

#### Step 4: Single Date vs. Double Date

| Rule | Single Date *(HP1 Rules)* | Double Date *(Fast HP2 Rules)* |
|---|---|---|
| **Grid & Stamina** | **8×8** grid; **no Stamina** (Stamina tokens are invalid) | Standard HP2 grid; both girls start at **3/6 Stamina** (**6/6** with *Hot Coffee*); resets each date |
| **Baggage Rules** | Exhaustion/focus-only baggage, *Commitment Issues*, and *Self Effacing* are **disabled** | All unlocked baggage on both girls is active |
| **Hazard / Pacing** | **Broken Hearts** deduct `max(1, floor(Affection × 12%))` Affection per match | **+35% Sentiment** and **+35% Passion** gained per match (`1.35×`) |
| **Base Affection Goal** | **160** (+ escalation) | **180** (+ escalation; **+80** in the Wings bonus round) |
| **Currency Reward** | **6 + Level** of her Favorite currency (+ **4** post-date fruits) | **3 + Level** of each girl's Favorite currency (+ **6** post-date fruits) |
| **Progression** | **+1 Relationship Level** to the dated girl | **+1 Relationship Level** to **both** girls |
| **Special Bonus** | Optional **Post-Solo Removal** of *either* girl at the location | Earns **Wings** (triggers bonus round) if compatible & both were **already Lv 1+** |

---

### 4. Two-Pool Move Economy

Moves are tracked across two separate pools during every date:
1. **In-Date Moves (`MOVES`):** Starts at **16** at the beginning of every date (**+4** with *Energy Gel*). All extra moves earned from **Joy** matches or Date Gifts are added here. Unused In-Date moves **do not carry over** after the date ends.
2. **Reserve Moves (`RESERVE`):** Shared across the entire run (including all 3 main rounds of the Nymphojinn Gauntlet). Reserve moves are **only** spent once In-Date Moves hit `0` (highlighted by a pulsing warning on the HUD and status roller).

---

### 5. Escalation, Stat Scaling & Wings

* **Affection Goal Escalation:** Every completed date raises future Affection Goals:
  * **Normal Dates:** `round_to_5((BaseGoal + CompletedDates × EscalationStep + HighMaintenancePriorDates × 25) × HoloMintMult)` (minimum `50`), where `EscalationStep` is **20** (**30** with Challenge 3) and `HoloMintMult` is **0.80** if *Holo-Mint* is active.
  * **Boss Gauntlet Round `i` (`0..2`):** `((340 + CompletedDates × (EscalationStep / 2) + i × 35) / 5) × 5` (**+120** in the Nymphojinn bonus round).
* **Token Stat Levels:** Each level in Talent, Flirtation, Romance, or Sexuality (from **Talk** or **Smoothies**) adds **+12%** bonus Affection to matching token rewards for **all** girls for the remainder of the run.
* **Earning Wings:** A girl's Relationship Level carries across all her pairings. Completing a **Double Date** with a compatible pair where **both girls were already Relationship Level 1 or higher before the date started** awards **Wings** for that pair and plays the HP2 bonus round.

---

### 6. Shop Consumables, Passive Gifts & New Baggage

#### Immediate Consumables (No Gift Slot Required)
* **Smoothies** *(Base 5, matching currency)*: Permanently grants **+1 Token Stat Level** (**+2 Lv** if given to a girl whose **Favorite** matches that flavor; **rejected** if it is her **Least Favorite**).
* **Cosmic Ration** *(Base 4)*: **+6 Reserve Moves** immediately.
* **+8 Moves** *(Base 6)*: **+8 Reserve Moves** immediately.
* **Energy Gel** *(Base 4)*: **+4 In-Date Moves** on your next normal date.
* **Holo-Mint** *(Base 4)*: **-20% Affection Goal** on your next normal date.
* **Spark Fizz** *(Base 4)*: Start your next normal date with **+20 Passion** and **+10 Sentiment**.

#### Passive Date Gifts (Occupy 1 Held Gift Slot)
| Gift | Base Cost | Unlock | Effect |
|---|---|---|---|
| **Hot Coffee** | 8 | Default | Holder always starts double dates and boss rounds at **6/6 Stamina**. |
| **Shopping Bag** | 8 | Default | Dating her queues a free **shop restock + 25% discount** on your next shop visit *without* resetting the 3-date restock timer. |
| **Bonk Hammer** | 10 | Default | Marks the holder for removal *after* the current round ends (she can still be dated this round; also removes her *Soul Glue* partner). |
| **Locket** | 8 | 1 Win | Holder can only appear alongside **compatible** partners. |
| **Cosmic Shard** | 8 | 1–2 Wins | Guarantees the holder appears in the **Nymphojinn Gauntlet**. |
| **Soul Glue** | 8 | 2–3 Wins | Binds the holder and her current location partner so they **only appear together** for the rest of the run (including the Boss Gauntlet and removals). |

*(Victories unlock `Locket`, `Cosmic Shard`, and `Soul Glue` progressively across completed runs.)*

#### New Rogue Date Baggage
* **High Maintenance:** Adds **+25 Affection Goal** per prior completed date with her on normal dates, but grants **1.25× (+25%) Affection** on matches in the Nymphojinn Gauntlet.
* **Stage Fright:** Multiplies Sentiment and Passion match gains by **1.30× (+30%)** on normal dates, but reduces them to **0.70× (-30%)** in the Nymphojinn Gauntlet.

---

### 7. Deck Thinning & Winnability Safeguard

Removing unwanted girls shrinks your pool so upgraded girls and needed compatible pairs appear more often—and keeps weak girls out of the random Nymphojinn Gauntlet pairs. However, thinning away every girl who favors a specific token type cuts off your ability to earn that currency.

To prevent softlocks, **RogueWinnabilityGuard** blocks any removal or passive equip (`Locket`, `Soul Glue`, `Cosmic Shard`, `Bonk Hammer`) that would:
1. Drop the active girl pool below **6** girls.
2. Leave too few achievable un-winged compatible pairs to reach your required Wing count.
3. Prevent forming **3 disjoint valid pairs** for the Nymphojinn Gauntlet under active `Locket`, `Soul Glue`, and `Cosmic Shard` constraints.

---

### 8. Nymphojinn Gauntlet & Stacking Challenges

* **Mt. Nymphojaro (Boss Gauntlet):** Unlocks as soon as you meet your Wing target (though you can keep running normal rounds to level up at the risk of rising goals and Reserve drain).
  * **Pair Selection:** You pick **Pair 1** manually from active girls; **Pairs 2 & 3** are drawn randomly from the remaining pool with no duplicates, prioritizing **Cosmic Shard** holders and keeping **Soul Glue** pairs together.
  * **Gauntlet Rules:** 3 consecutive Double Dates (fresh `In-Date Moves` each round, shared `Reserve Moves`, no shop/action breaks) followed by the **Nymphojinn (Moxie & Jewn) Bonus Finale**.
* **Stacking Challenges:** Clearing a run unlocks the next Challenge level (toggleable in any combination when starting a new run):
  * **Challenge 1:** Wings required from **4** pairs (instead of 3).
  * **Challenge 2:** Start with **22** Reserve Moves (instead of 30).
  * **Challenge 3:** Affection goals escalate faster (**+30** per completed date instead of +20).
  * **Challenge 4:** Rest restores **8** Reserve Moves (instead of 12).

## Dependencies

* [**HuniePop 2 - Double Date**](<https://huniepop2doubledate.com/>)
* [**BepInEx**](<https://github.com/BepInEx/BepInEx/releases>)
* [**Hp2BaseMod**](<../Hp2BaseMod/README.md>)
* [**HuniePop Ultimate**](<../HuniePopUltimate/README.md>)

## Installation

* Install [**Hp2BaseMod**](../Hp2BaseMod/README.md)
* Install [**HuniePop Ultimate**](../HuniePopUltimate/README.md)
* Place the `RogueDate` folder in `HuniePop 2 - Double Date/BepInEx/plugins`

## Contributions

* **Developer**: OneSuchKeeper ([Linktree](<https://linktr.ee/onesuchkeeper>))
