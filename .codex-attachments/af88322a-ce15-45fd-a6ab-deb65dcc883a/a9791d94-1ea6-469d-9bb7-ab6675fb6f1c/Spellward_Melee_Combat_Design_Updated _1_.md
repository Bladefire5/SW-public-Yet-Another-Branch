# Spellward — Melee Combat Rework

**Document type:** Gameplay design specification  
**Status:** Agreed initial design; numerical balance subject to playtesting  
**Scope:** Feinting, recommitment, active blocking, Hasty Block, Off Balance, shield stance, parrying interactions, combat stamina, dual-wielding and combat timing.

This document consolidates the design decisions from the combat rework discussion. It describes desired gameplay behavior, not implementation details. Existing mechanics remain unchanged unless explicitly modified here. The Off Balance poise multiplier is a temporary balance placeholder.

## 1. Design goals

- Give players a way to manipulate attack timing and punish prematurely committed defenses.
- Make active blocking a meaningful defensive commitment that rewards successful timing and punishes failure.
- Allow players to abandon an offensive commitment to defend themselves through a weaker emergency block.
- Preserve the distinction between light attacks and charged attacks: light attacks can preserve swing progress, while charged attacks must commit fully once their swing begins.
- Reward efficient combat through combat stamina without disproportionately penalizing heavier armor classes.
- Maintain distinct roles for parrying, weapon blocking, shield blocking and shield stance.
- Preserve independent attack timelines when dual-wielding, while applying actor-wide defensive restrictions consistently.
- Reuse existing combat and defense networking strategies, including prediction and communication slips, without changing the intended gameplay rules.

## 2. Initial balance values

All time values below are nominal, before simulation tick rounding, unless otherwise stated. Percentage values are relative to the indicated base value, not percentage-point additions to resistance or damage.

### 2.0 Shared communication timing

The existing **66 ms communication / preparation delay** is distinct from gameplay wind-up, charge duration, block duration, defensive grace and hit confirmation. Use the existing shared delay rather than defining a second independent 66 ms balance value. All totals below are nominal; individual scheduled intervals follow the existing tick-rounding rules.

| Transition | Communication timing |
|---|---|
| Start light attack | 66 ms before visible wind-up |
| Start charged attack | 66 ms before charge-up |
| Commit normal charged strike (release or maximum charge) | 66 ms before final strike wind-up |
| Request light feint | 40% of original light wind-up, capped at 200 ms by default (runtime CVar); no additional 66 ms |
| Request charged feint | Hardcoded 100 ms delay while the charge timer continues, followed by a false wind-up lasting 70% of the original charged strike wind-up; no additional 66 ms before the false wind-up |
| Recommit paused light attack | 66 ms preparation, then resumed wind-up |
| Recommit paused charged attack | 66 ms preparation, then accelerated final strike wind-up |
| Start Hasty Block | Cancel attacks immediately; 66 ms communication slip before scheduled active window |
| Regular Block and parry | Preserve their existing input timing and grace; no new preparation delay |

The separate 66 ms preparation on both recommitment types is the working interpretation of the communication-delay requirement. The pause timeout governs when the player must recommit, not when the subsequent strike must land. The 600 ms charged cap applies to the strike wind-up itself, excluding communication preparation.

### 2.1 Feinting and recommitment

| Setting | Initial value |
|---|---:|
| Light feint slip | 40% of original light strike wind-up, capped at 200 ms by default |
| Light feint slip cap | 200 ms (runtime CVar) |
| Charged feint preparation | 100 ms (hardcoded constant, not a CVar) |
| Charged feint slip / false wind-up | 70% of original charged strike wind-up, uncapped |
| Maximum feints per attack | 1 |
| Minimum pause duration | None |
| Maximum pause duration | Regular Block duration (600 ms by default) |
| Shared absolute minimum recommitted wind-up | 300 ms, excluding 66 ms preparation |
| Recommitment preparation | Existing shared 66 ms |
| Light minimum resumed wind-up | 40% of original light wind-up |
| Light recommitment stamina cost | 20% of original committed attack cost or 2 stamina minimum |
| Charged recommitted strike wind-up multiplier | 0.65× |
| Charged maximum recommitted strike wind-up | 600 ms |
| Charged health damage bonus retained after recommitment | 40% |
| Charged earned poise damage retained | 100% |
| Charged recommitment stamina cost | 25% of original committed attack cost |
| Recommitment combat stamina consumption ratio | 1:1 |
| Extra stamina cost for initiating a feint | None |
| Special immediate stamina refund for canceled attacks | None; ordinary combat stamina recovery applies |

### 2.2 Active blocking

| Setting | Regular Block | Hasty Block |
|---|---:|---:|
| Active duration | 600 ms | 450 ms (75% of regular) |
| Nominal reuse interval | 1800 ms | 1800 ms |
| Nominal post-window cooldown | 1200 ms | 1350 ms |
| Pre-activation grace | Existing 66 ms | Existing 66 ms |
| Communication slip | Existing behavior | 66 ms, matching existing attack preparation |
| Weapon resistance effectiveness | 100% | 75% of regular |
| Shield resistance effectiveness | 100% | 100% of regular |
| Defensive arc effectiveness | 100% | 100% of regular |
| Movement and rotation penalties | Existing selected profile | Same selected profile |
| Attacker attack recovery increase | 30% | 15% |
| Defender remaining attack cooldown reduction | 50% | 25% |
| Attacker refundable stamina loss | 50% | 25% |
| Defender immediate stamina recovery | 25% of blocked attack cost | 12.5% of blocked attack cost |
| Consecutive hit linger | Existing behavior | Existing behavior |
| Counterattack after successful block | Allowed | Allowed |
| Off Balance on failure | Yes | Yes |
| Additional stamina cost on failure | None | None |

The nominal reuse interval and post-window cooldowns describe a full, uninterrupted block without linger. Existing linger-related cooldown adjustments are retained. Counterattacking must not provide a new means of resetting or shortening the block cooldown.

### 2.3 Off Balance

| Setting | Initial value |
|---|---:|
| Duration | 600 ms |
| Incoming poise damage multiplier | **1.15× (temporary placeholder)** |
| Attack restriction | Enabled for entire duration |
| Movement penalty | Retained from failed block |
| Rotation penalty | Retained from failed block |
| Additional attack recovery | None |
| Direct health, poise or stamina damage on entry | None |
| Parrying | Allowed |
| Passive shield stance | Temporarily disabled |
| Shield stance restoration | Automatic when eligible |

### 2.4 Parrying

| Setting | Initial value |
|---|---:|
| Normal-before window | 33 ms (unchanged) |
| Perfect window | 66 ms (unchanged) |
| Normal-after window | 166 ms |
| Total nominal parry window | 265 ms |

Only the normal-after window is extended. Existing weapon modifiers, input timing, grace, cooldowns and tick-rounding behavior remain unchanged.

## 3. Feinting — shared rules

A feint temporarily pauses an attack rather than immediately canceling it. The player must actively recommit to complete the attack; doing nothing eventually cancels it.

### 3.1 Input and timing

- Feinting and recommitment use context-sensitive attack inputs rather than requiring a separate dedicated feint key.
- Fresh attack-button presses are required to initiate a feint or recommit. Merely holding an input must not trigger either action repeatedly.
- A light feint begins with a **slip** equal to 40% of the original light strike wind-up, capped by the configurable light slip cap. A charged feint begins with a separate hardcoded 100 ms communication delay, then uses a 70% false strike wind-up as its feint slip. There is no additional deception window.
- The player chooses when to attempt a feint. There is no additional arbitrary timing window that accepts or rejects an otherwise eligible attempt.
- A light feint fails if the original strike occurs before or at slip completion. A charged feint fails if maximum charge is reached before or at completion of its 100 ms preparation. Neither failure retroactively pauses or cancels an attack.
- Once successfully paused, an attack may be recommitted immediately; there is no minimum pause time. A successful recommitment ends the pause and starts the 66 ms communication preparation before the resumed strike wind-up.
- The maximum pause is equal to the Regular Block duration. Changing the Regular Block duration therefore also changes the feint timeout. The timeout begins when the light slip or charged false wind-up finishes, not when the feint is requested.
- If the attack is not recommitted before the pause expires, it is canceled. There is no automatic recommitment.
- Each attack may feint only once. Recommitment is manual, with no scheduled recommitment, separate quick/delayed modes or additional decision deadline.
- Existing attack targeting behavior remains unchanged, including during feinting and pausing.

### 3.2 Stamina

The original attack's committed stamina expenditure is not refunded immediately on cancellation. Existing combat stamina recovery already handles the refundable portion.

Starting a feint costs no additional stamina. Recommitting costs an additional percentage of the original committed attack cost, depending on attack type.

Recommitment consumes available combat stamina first at a 1:1 ratio, then normal stamina for the remainder. The additional expenditure is non-refundable and does not generate a new combat stamina refund.

If the player cannot afford the full recommitment cost, the attack remains paused. The player may try again before expiration; an unsuccessful payment attempt does not recommit the attack or partially spend its cost.

### 3.3 Interruption

Hasty Block cancels paused and ongoing attacks. Parry activation does not cancel the player's own attack or paused feint. Being successfully parried still interrupts the affected attacker's pending attacks as under the existing combat rules.

Existing cancellation conditions (such as losing the ability to continue the attack or losing the weapon) remain applicable. Switching the selected hand alone must not cancel an otherwise valid independent weapon timeline.

## 4. Light attack feinting

Light attacks can feint during their visible strike wind-up. The original wind-up continues during the slip.

- If the original strike occurs before or at completion of the slip, the attack goes through normally.
- If the slip finishes first, the attack pauses and preserves the remaining wind-up.
- Recommitting resumes the original attack rather than starting a new attack from the beginning.
- A minimum resumed wind-up prevents attacks from being recommitted with almost no warning.
- Health damage and poise damage are unchanged by a light feint.
- Recommitment costs 20% of the original committed attack stamina expenditure, with a minimum cost of 2 stamina.

Record successful light feints that leave exactly one simulation tick of original wind-up remaining, and unusually consistent feint timing, for future anti-cheat diagnostics. These records are diagnostic only, not automatic proof of cheating.

### 4.1 Timing formula

Let:

- `W` = original light attack wind-up, excluding initial preparation.
- `R` = remaining wind-up at the instant the attack successfully pauses.
- `B` = current Regular Block duration.
- `L` = configured light feint slip cap (200 ms by default).

```text
Feint slip            = min(W × 0.40, L)
Feint input deadline  = W − Feint slip (exclusive, from visible wind-up start)
Maximum pause         = B
Minimum resumed time  = max(W × 0.40, 300 ms)
Resumed wind-up       = max(R, minimum resumed time)
Initial input to strike (without feint) = 66 ms + W
Recommit input to strike = 66 ms + Resumed wind-up
```

### 4.2 Example: sword

For a sword with an 800 ms light wind-up and the default 200 ms slip cap:

| Event | Time from initial attack input |
|---|---:|
| Initial attack input | 0 ms |
| Initial communication preparation ends; wind-up begins | 66 ms |
| Feint input (250 ms into wind-up) | 316 ms |
| Slip finishes (200 ms later) | 516 ms |
| Original remaining wind-up | 350 ms |
| Player recommits after 200 ms pause | 716 ms |
| Recommitment preparation ends | 782 ms |
| Actual resumed wind-up | 350 ms |
| Strike | 1132 ms |

Without a feint, the strike occurs at 866 ms from the initial attack input. If the player instead feints 600 ms into the wind-up (666 ms from input), the slip finishes at 866 ms, exactly when the original strike is due. The original attack wins and executes normally. Any later feint also fails.

Examples include the nominal 66 ms communication preparation intervals but exclude tick rounding, actual network latency and interruptions.

## 5. Charged attack feinting

Charged attacks (heavy attacks) may only feint during their **charge-up phase**, after minimum charge is reached. Once the player commits to a real final strike, it cannot be feinted. A charged feint is a predictive false release: it presents an apparent strike to bait defenses before revealing the pause. The player chooses between a real and false release before observing the opponent's response to that release.

### 5.1 Eligibility

| Charged attack phase | Feint allowed? |
|---|---|
| Initial preparation | No |
| Charging before minimum charge | No |
| Charging after minimum charge | Yes, provided the 100 ms delay can complete before maximum charge |
| Charged feint preparation (100 ms) | No second feint |
| False strike wind-up / feint slip | No second feint |
| Paused charged attack | Await manual recommitment |
| Preparing the committed strike | No |
| Committed strike wind-up | No |
| Recovery | No |

The false wind-up duration is calculated from the original **final strike wind-up**, not the total charging duration. The 100 ms preparation is a hardcoded constant, not a runtime balance CVar.

### 5.2 Charge timer, charge power and false release

When the player initiates a charged feint:

1. The attack enters its independent feint timeline. Upon authoritative recognition of the feint request, earned charge power freezes. No additional charge power is earned during the following 100 ms, including health and poise charge bonuses.
2. The charge timer continues toward its original maximum for the hardcoded 100 ms preparation. Continuing to hold or releasing the original charge input does not change this timeline. Releasing the charge button cannot stop charging or commit a strike during this delay.
3. If maximum charge is reached before or at completion of the 100 ms delay, the feint fails. The normal charged strike proceeds using the frozen earned charge power, the existing 66 ms strike preparation and its normal final wind-up. It cannot return to the paused state. No recommitment cost or damage-retention penalty applies.
4. Otherwise, when the 100 ms delay completes, the charge timer stops entirely, automatic maximum-charge release is disabled, and the apparent final strike wind-up begins. No further charge power can be earned.
5. The false strike wind-up progresses at the apparent normal strike rate for 70% of the original final strike wind-up. It must initially resemble a genuine charged release, without a distinct early feint indicator. The false wind-up is the charged feint slip; there is no separate deception window or extra 66 ms preparation before it.
6. At completion of the false wind-up, the feint is revealed and the attack visibly pauses with its frozen charge power. The pause timeout begins at this point. The player may recommit immediately or at any time strictly before the timeout expires; doing nothing cancels the attack.

The false wind-up never resolves an attack, displays a completed fake impact, performs an attack raycast, deals damage, or generates a block/parry confirmation. A genuine strike remains irreversible once committed. The late-feint race involves only the 100 ms preparation, not the subsequent 70% false wind-up.

### 5.3 Recommitting a charged attack

- A successfully paused charged attack forfeits the ability to continue charging.
- Recommitting immediately commits it to the strike timeline, with 66 ms of communication preparation followed by the accelerated final strike wind-up; the charged swing cannot be paused again.
- The full original final strike wind-up is used as the timing base; unlike a light feint, there is no preserved final swing progress from the false release.
- Recommitment retains 40% of the earned **health damage charge bonus**. Base health damage is retained.
- Earned poise damage is unaffected by the recommitment penalty.
- Recommitment costs 25% of the original committed charged attack stamina expenditure.
- Recommitted charged strike wind-up is 65% of the original, clamped between 300 ms and 600 ms. The upper cap affects only the Claymore, Zweihander and War Hammer among the illustrative timings below. It does not change normal charged attacks or light attack feints.
- The accelerated strike rewards successful deception and compensates for charge time, the false wind-up, reduced health damage bonus and additional non-refundable stamina. A baited defense need not remain active long enough to protect against every immediate recommitment.

### 5.4 Timing and damage formulas

Let `Wc` be the original final charged strike wind-up, `C` the charge timer at the authoritative feint request, `Cmin` and `Cmax` the minimum and maximum charge durations, and `P` the chosen pause (strictly less than the Regular Block duration).

```text
Charged feint preparation      = 100 ms (hardcoded)
Successful feint eligibility   = Cmin <= C < Cmax − 100 ms
Charged feint slip             = Wc × 0.70 (false wind-up)
Warning before apparent impact = Wc − Charged feint slip
Recommitted strike wind-up     = clamp(Wc × 0.65, 300 ms, 600 ms)
Recommit input to strike       = 66 ms + Recommitted strike wind-up
Feint request to strike        = 100 ms + Charged feint slip + P + 66 ms + Recommitted strike wind-up
Normal charged input to strike = 66 ms + Charge duration + 66 ms + Wc
Maximum pause                  = Regular Block duration
Recommitted health damage      = Base health damage + Frozen earned health damage bonus × 0.40
Recommitted poise damage       = Frozen earned charged poise damage
```

For example, an attack with 30 base health damage and 30 earned bonus damage normally deals 60 health damage before mitigation. After a successful charged feint and recommitment, it deals `30 + 30 × 0.40 = 42`, while preserving its earned poise damage.

The 40% health damage bonus retention applies only after successful pause and recommitment. A failed feint uses the frozen charge power without this extra reduction.

### 5.5 Illustrative weapon timings

These examples use the weapon timings discussed during design. Actual values must derive from the applicable weapon's existing wind-up settings, including overrides. Light slip uses the default 200 ms cap.

| Weapon | Original light wind-up | Light slip | Minimum light resume | Original charged strike wind-up | Charged false wind-up | Charged recommit wind-up |
|---|---:|---:|---:|---:|---:|---:|
| Dagger | 400 ms | 160 ms | 300 ms | 600 ms | 420 ms | 390 ms |
| Rapier | 550 ms | 200 ms | 300 ms | 650 ms | 455 ms | 422.5 ms |
| Sword | 800 ms | 200 ms | 320 ms | 800 ms | 560 ms | 520 ms |
| Mace | 850 ms | 200 ms | 340 ms | 850 ms | 595 ms | 552.5 ms |
| Claymore | 1000 ms | 200 ms | 400 ms | 1000 ms | 700 ms | 600 ms |
| Zweihander | 1100 ms | 200 ms | 440 ms | 1100 ms | 770 ms | 600 ms |
| War Hammer | 1150 ms | 200 ms | 460 ms | 1150 ms | 805 ms | 600 ms |

The table above contains gameplay wind-ups only. Including communication preparation gives these nominal input-to-strike timings:

| Weapon | Normal light input to strike | Minimum light recommit input to strike | Normal charged commitment to strike | Charged recommit input to strike |
|---|---:|---:|---:|---:|
| Dagger | 466 ms | 366 ms | 666 ms | 456 ms |
| Rapier | 616 ms | 366 ms | 716 ms | 488.5 ms |
| Sword | 866 ms | 386 ms | 866 ms | 586 ms |
| Mace | 916 ms | 406 ms | 916 ms | 618.5 ms |
| Claymore | 1066 ms | 466 ms | 1066 ms | 666 ms |
| Zweihander | 1166 ms | 506 ms | 1166 ms | 666 ms |
| War Hammer | 1216 ms | 526 ms | 1216 ms | 666 ms |

Normal charged commitment to strike is measured from release or automatic maximum-charge commitment, not the initial charge input. The initial charge preparation and actual charging duration precede it.

| Weapon | Light feint deadline (exclusive, from wind-up start) | Earliest light feint request to hit | Charged reveal warning before apparent hit | Earliest charged feint request to hit |
|---|---:|---:|---:|---:|
| Dagger | 240 ms | 526 ms | 180 ms | 976 ms |
| Rapier | 350 ms | 566 ms | 195 ms | 1043.5 ms |
| Sword | 600 ms | 586 ms | 240 ms | 1246 ms |
| Mace | 650 ms | 606 ms | 255 ms | 1313.5 ms |
| Claymore | 800 ms | 666 ms | 300 ms | 1466 ms |
| Zweihander | 900 ms | 706 ms | 330 ms | 1536 ms |
| War Hammer | 950 ms | 726 ms | 345 ms | 1571 ms |

Earliest feint-to-hit values assume successful feint initiation, immediate manual recommitment and, for light attacks, a sufficiently late feint to reach the minimum resumed wind-up. Charged values include the 100 ms preparation and all recommitment values include the 66 ms preparation. Charge-up time before the request is excluded. Light recommitment can take longer than the listed minimum if more wind-up remains when paused.

### 5.6 Example: successful and late charged sword feints

A sword with an 800 ms minimum charge, 2200 ms maximum charge and 800 ms final strike wind-up reaches minimum charge at 866 ms and maximum charge at 2266 ms from initial input. Released at minimum charge, it strikes at 1732 ms; charged to maximum, it strikes at 3132 ms. These normal totals include both 66 ms preparation intervals.

For a successful feint requested 1900 ms into charge-up:

| Event | Time from initial attack input |
|---|---:|
| Charge begins after initial preparation | 66 ms |
| Feint request; earned charge power freezes | 1966 ms |
| 100 ms preparation ends; charge timer stops; false wind-up starts | 2066 ms |
| False wind-up ends after 560 ms; feint revealed | 2626 ms |
| Player immediately recommits | 2626 ms |
| Recommitment preparation ends | 2692 ms |
| Actual strike after 520 ms wind-up | 3212 ms |

The original maximum-charge time of 2266 ms no longer matters once the false wind-up starts. Charge power remains the amount earned at the recognized request (1900 ms of charge-up), not at 2000 ms.

If the feint is instead requested 2100 ms into charge-up (2166 ms from input), its 100 ms delay ends exactly at maximum charge (2266 ms). The normal charged attack wins, prepares for 66 ms, and strikes at 3132 ms with the charge power frozen at the request. A request later than 2100 ms also fails. Releasing the charge input during the pending delay does not change either outcome.

### 5.7 Defensive timing and counterplay

For the illustrative sword, a real strike would hit 800 ms after its visible final wind-up starts. A false strike reveals itself at 560 ms and, with immediate recommitment, hits at 1146 ms from that same visual reference. A defender whose effective 265 ms parry window starts at 550 ms covers 800 ms but not 1146 ms. A Regular Block starting at 550 ms remains active until 1150 ms, so the immediate recommitment is nominally blocked; a 100 ms manual pause moves the hit to 1246 ms, inside the failed block's Off Balance window. Tick rounding and grace can change boundary outcomes.

A successfully baited defense may be bypassed by immediate heavy recommitment, particularly for slower weapons. This is an intended possible reward, not a guarantee: the defender can use spacing, offensive pressure, passive shield stance or a subsequent eligible defense. Heavy feints retain manual inputs and do not require choosing a preset recommitment delay. The longer warning before the apparent hit on slower weapons is a playtesting concern rather than an additional restriction.

## 6. Regular Block

Active blocking and attacking are mutually exclusive. If a player is not attacking, an eligible block input initiates a Regular Block.

Regular Block provides the full resistance, defensive arc, movement penalty and rotation penalty of the selected blocking profile. Existing shield and weapon profile values remain unchanged.

The default active duration is 600 ms. Successful blocks reward the defender and penalize the attacker. A block that fails to intercept any eligible attack triggers Off Balance when the active block ends.

The active block duration must be adjustable during testing through a runtime CVar. Hasty Block duration and maximum feint pause derive from this value automatically.

## 7. Hasty Block

When a player initiates a valid block while an attack is pending, the attack is immediately canceled and the player enters the Hasty Block transition. This includes charging attacks, attacks in their feint slip, paused attacks and recommitted attacks that have not resolved.

- Hasty Block always cancels the player's pending attacks, regardless of how close they are to their scheduled strike. It cannot undo a strike that has already resolved authoritatively.
- Cancellation is immediate; the short 66 ms communication slip exists to accommodate networking and prediction, not to determine whether the cancellation succeeds. The scheduled 450 ms active window begins after the slip. Existing pre-activation grace remains separate.
- The active Hasty Block duration is 75% of Regular Block duration (450 ms at default settings).
- Weapon Hasty Block retains 75% of the corresponding regular resistance values.
- Shield Hasty Block retains 100% of the corresponding regular resistance values. Shields do not convert Hasty Blocks into Regular Blocks.
- Defensive arc, movement and rotation penalties remain those of the selected profile.
- Both attacker penalties and defender rewards are 50% as effective as Regular Block.
- Hasty Block shares the regular block reuse rules and existing linger behavior.
- A failed Hasty Block causes Off Balance.

Hasty Block is intended to reward recognizing and correcting an offensive mistake, not to be as rewarding as prepared defense.

## 8. Selecting a blocking profile

Blocking uses the strongest eligible equipped blocking profile, regardless of the currently selected hand.

Approved priority:

```text
Shield > Heavy weapon > Medium weapon > Light weapon
```

A shield can be used for active blocking whether or not shield stance is enabled. If no eligible shield is equipped, the strongest eligible weapon profile is used.

The profile is selected as a whole: resistance, defensive arc, movement penalty and rotation penalty come from the same profile. Players cannot combine heavy weapon resistance with light weapon mobility.

The failed block's movement and rotation penalties persist for the full Off Balance duration even if the player changes weapons. Existing restrictions on the availability of a valid defensive item remain applicable.

The approved priority does not specify a new tie-break between two items of the same rank; existing selection behavior should be preserved where applicable.

## 9. Successful blocking — rewards and penalties

Only successful **active** blocks grant the following effects. Passive shield stance protection does not grant these rewards or impose these penalties.

| Effect | Regular Block | Hasty Block |
|---|---:|---:|
| Attacker attack recovery increase | +30% | +15% |
| Defender remaining attack cooldown reduction | −50% | −25% |
| Attacker refundable attack expenditure lost | 50% | 25% |
| Defender immediate stamina restoration | 25% of blocked attack cost | 12.5% of blocked attack cost |

No additional direct stamina damage, poise damage or health damage is inflicted on the attacker simply for being blocked. Existing attack damage mitigation continues to apply.

### 9.1 Attack recovery and cooldown

- The attacker receives an increase to the blocked attack's recovery.
- The defender receives a reduction to the remaining attack cooldown of **both held weapons**, not just the active weapon.
- Each weapon's remaining cooldown is reduced independently.
- If a weapon has no remaining cooldown, it receives no stored or future benefit.
- Consecutive successful blocks reduce the then-remaining cooldown multiplicatively.
- Rewards apply once per distinct blocked attack, not once per ray or per held weapon.

For example, if the defender's two weapons have 1000 ms and 600 ms of remaining cooldown, a Regular Block reduces them to 500 ms and 300 ms. A Hasty Block instead reduces them to 750 ms and 450 ms.

### 9.2 Counterattacking

Once a block successfully intercepts an attack, the defender may end the remaining block window by initiating an otherwise eligible attack.

- This applies to both Regular and Hasty Blocks, including during linger.
- Starting the counterattack ends active block protection immediately. The new attack retains its normal 66 ms preparation before light wind-up or charge-up; charged attacks also retain the later strike preparation.
- Existing attack readiness and other restrictions still apply.
- The defender retains earned rewards.
- Ending a successful block early does not cause Off Balance.
- Counterattacking does not provide a way to reset or shorten the established block cooldown.
- An unsuccessful block cannot be canceled into an attack to bypass the failure punishment.

In shield stance, ending active block protection does not by itself remove the separately permitted passive stance protection.

### 9.3 Linger and consecutive attacks

Retain the existing active block linger behavior for both Regular and Hasty Blocks. The discussed remote baseline used a 100 ms linger after the first confirmed active hit; the design requirement is to preserve the existing behavior rather than independently redefine that duration or its cooldown effects.

Each consecutive distinct attack that is actively blocked grants its own rewards and penalties. Multiple ray intersections belonging to the same attack do not grant duplicate rewards.

Retain existing linger-related block cooldown adjustments. Linger does not prevent an eligible counterattack from ending the block.

## 10. Combat stamina interactions

### 10.1 Existing baseline (unchanged)

The following values were used as the existing combat stamina baseline during the design discussion. They are not new balance changes; the existing live values remain the source of truth if they differ.

| Setting | Existing discussed value |
|---|---:|
| Unarmored recovery fraction | 80% |
| Light armor recovery fraction | 80% |
| Medium armor recovery fraction | 65% |
| Heavy armor recovery fraction | 50% |
| Recovery delay | 6 s |
| Recovery rate | 3 stamina/s |
| Sprint combat stamina consumption multiplier | 1.8× |
| Poise break refund | 50% of remaining combat stamina |

### 10.2 Attacker penalty

The loss from being blocked is based on the refundable expenditure generated by the specific blocked attack, not a flat stamina amount. This ensures that players in heavier armor do not lose a disproportionately large share of their recoverable expenditure.

Let:

- `C` = original actual committed attack stamina cost.
- `F` = actual refundable expenditure generated by that attack when paid (normally `C × armor refund fraction`, subject to existing recovery rules).
- `P` = regular attacker loss multiplier, 0.50.
- `E` = block effect multiplier, 1.0 for Regular Block or 0.50 for Hasty Block.

```text
Attacker recovery loss = min(available attacker combat stamina, F × P × E)
```

The attack's original refundable amount is determined when the expenditure is made; later armor changes do not recalculate it. The penalty cannot spill into normal stamina or create an additional ordinary stamina damage event.

Example for an attack costing 20 actual stamina:

| Armor class | Refundable expenditure | Regular Block loss | Hasty Block loss |
|---|---:|---:|---:|
| Unarmored / Light | 16 | 8 | 4 |
| Medium | 13 | 6.5 | 3.25 |
| Heavy | 10 | 5 | 2.5 |

### 10.3 Defender reward

The defender immediately recovers a portion of the blocked attack's actual stamina cost from their **own existing combat stamina pool**.

```text
Requested restoration = C × 0.25 × E
Actual restoration    = min(requested restoration,
                            available defender combat stamina,
                            recoverable normal stamina deficit)
```

The reward converts existing refundable stamina into normal usable stamina. It does not generate new stamina from nothing. If the defender has no available combat stamina, there is no immediate stamina restoration.

### 10.4 Recommitment costs

```text
Light recommitment cost   = max(C × 0.20, 2 stamina)
Charged recommitment cost = C × 0.25
Combat stamina spent      = min(available combat stamina, recommitment cost)
Normal stamina spent      = recommitment cost − combat stamina spent
```

The normal-stamina remainder must be affordable before payment succeeds. Recommitment expenditure is non-refundable. No additional penalty is imposed for a failed block, an expired feint, or a failed recommitment payment beyond the rules already stated.

## 11. Off Balance

Off Balance punishes an unsuccessful active defensive commitment. It occurs when a Regular or Hasty Block ends without successfully intercepting an attack. A successfully blocked attack prevents that block from being classified as a failure.

### 11.1 Effects

For 600 ms after the failed block ends:

- The player cannot initiate attacks with either weapon.
- The movement and rotation penalties from the failed blocking profile remain active.
- The expired active block provides no damage mitigation or active block protection.
- Incoming poise damage is multiplied by 1.15 before final damage rounding, in addition to existing applicable mitigation. This is a temporary placeholder for later balance testing.
- Existing weapon attack cooldowns continue progressing normally. Off Balance does not add attack recovery or reset cooldowns.
- Parrying remains available, subject to normal parry requirements.
- Switching weapons is allowed, but cannot remove the retained penalties.
- Passive shield stance protection is temporarily suspended.
- No additional stamina, health or poise damage is inflicted merely for entering Off Balance.

### 11.2 Shield stance suspension

During Off Balance, shield stance is effectively disabled. The player loses passive shield stance protection, including associated passive defensive behavior, while the failed block's movement and rotation penalties remain.

The player may parry during this period even if shield stance was enabled before the failed block.

When Off Balance expires, shield stance automatically reengages if it is still desired, the shield remains equipped and the normal stance requirements are met. If the player toggled stance off, it does not automatically return.

### 11.3 Example timelines

Times are measured from the block input. The Hasty Block cancellation happens immediately; its active window is scheduled after its communication slip. Existing historical grace is not added to the active window.

| Phase | Failed Regular Block | Failed Hasty Block |
|---|---:|---:|
| Communication slip | Existing behavior; no new slip | 0–66 ms |
| Scheduled active block | 0–600 ms | 66–516 ms |
| Off Balance | 600–1200 ms | 516–1116 ms |
| Combined active block and Off Balance penalties (excluding slip) | 1200 ms | 1050 ms |
| Nominal input to Off Balance expiration | 1200 ms | 1116 ms |
| Earliest nominal block reuse, absent linger or other restrictions | 1800 ms | 1866 ms |

The reuse interval is measured from scheduled active activation, not the beginning of the Hasty Block slip. The separate restriction on initiating a new attack during the Hasty Block transition preserves the cancellation; exact movement and rotation during that short transition follow the existing predicted defense behavior.

Off Balance duration remains an independent balance setting. It is not automatically shortened when the Regular Block duration is reduced.

## 12. Parrying

Parrying is the precision defense that permits continued offensive commitments.

- Players may parry while attacking, charging, feinting or awaiting recommitment.
- Activating a parry does not cancel the player's own pending attack.
- Players cannot parry during active Regular or Hasty Blocking, including active linger. Active defenses must not overlap.
- Players cannot parry while passive shield stance is effectively active.
- Players can parry during Off Balance because shield stance is suspended and the active block has ended.
- Successful parries continue to interrupt the opponent's pending attacks and retain existing normal/perfect parry rewards and penalties.
- Extend the nominal base parry duration from 199 ms to 265 ms by increasing only the normal-after window. Preserve the normal-before and perfect windows.

| Parry phase | Previous | Revised |
|---|---:|---:|
| Normal-before | 33 ms | 33 ms |
| Perfect | 66 ms | 66 ms |
| Normal-after | 100 ms | 166 ms |
| Total | 199 ms | 265 ms |

These are nominal base balance values, before the existing upward tick rounding and weapon-specific modifiers. Existing low-TPS handling, grace, cooldown and confirmation behavior remain unchanged. The longer normal-after window makes predictable attacks easier to parry without extending the perfect window or the normal-before window.

## 13. Shield stance

Shield stance and active shield blocking are separate mechanics. A shield does not need to be in stance to perform either a Regular or Hasty shield block.

| Interaction | Desired behavior |
|---|---|
| Enter shield stance while attacking | Allowed |
| Attack while shield stance is active | Allowed |
| Parry while shield stance is active | Prohibited |
| Active shield block without stance | Allowed |
| Active shield block while in stance | Allowed |
| Block while attacking in stance | Hasty Block |
| Passive shield protection | Existing profile behavior |
| Passive protection grants active block rewards | No |
| Passive protection penalizes attackers as an active block | No |
| Passive stance alone triggers Off Balance | No |
| Failed active block in stance | Off Balance; stance suspended |
| Stance after Off Balance | Automatically reengages if eligible |

Existing shield resistance, defensive arcs, movement, rotation and collision behavior remain unchanged except for the temporary suspension during Off Balance. Existing rules governing active versus passive protection continue to apply; the two do not gain new stacking benefits.

The shield's unique Hasty Block advantage is full resistance effectiveness, not a longer duration or stronger counterattack rewards.

## 14. Dual-wielding

- Both weapons retain independent attack and feint timelines. Each pending attack may be feinted once independently.
- A selected-hand change alone does not cancel another valid pending attack.
- Hasty Block cancels both pending weapon attacks, including paused and charging attacks.
- Active blocking and Off Balance prevent attacking with either weapon.
- Successful blocking reduces the remaining cooldown of both held weapons independently.
- Block stamina restoration is awarded once per distinct incoming blocked attack, not once per held weapon.
- Blocking uses the strongest eligible equipped blocking profile, regardless of hand selection.
- Changing weapons during Off Balance is allowed, but cannot remove the original movement, rotation or attack restrictions.

## 15. Mathematical dependencies and balance controls

Define independent balance values only where they serve an independent gameplay purpose. Derive related quantities from those values rather than maintaining separate copies of the same settings.

### 15.1 Derived values

| Derived quantity | Calculation |
|---|---|
| Hasty Block duration | Regular Block duration × 0.75 |
| Maximum feint pause | Regular Block duration |
| Nominal regular post-window cooldown | Block reuse interval − Regular Block duration |
| Nominal Hasty post-window cooldown | Block reuse interval − Hasty Block duration |
| Hasty attacker penalties | Regular attacker penalties × 0.50 |
| Hasty defender rewards | Regular defender rewards × 0.50 |
| Hasty weapon resistance | Regular weapon resistance × 0.75 |
| Hasty shield resistance | Regular shield resistance × 1.0 |
| Failed block movement and rotation restriction duration | Actual block duration + Off Balance duration, excluding any separate slip |
| Shared communication preparation | Existing 66 ms delay |
| Initial light input to strike | Communication preparation + original light wind-up |
| Normal charged input to strike | Initial preparation + charge duration + strike preparation + original charged strike wind-up |
| Light feint slip | min(original light strike wind-up × 0.40, configured light slip cap) |
| Light feint deadline | Original light wind-up − light feint slip (exclusive) |
| Charged feint preparation | Hardcoded 100 ms (no charge power gain) |
| Charged feint deadline | Maximum charge duration − 100 ms (exclusive) |
| Charged feint slip / false wind-up | Original charged strike wind-up × 0.70 |
| Charged reveal warning | Original charged strike wind-up − false wind-up |
| Charged feint request to strike | 100 ms + false wind-up + manual pause + 66 ms + charged recommitted wind-up |
| Total nominal parry duration | 33 ms + 66 ms + 166 ms = 265 ms |
| Light resumed wind-up | max(remaining wind-up, original light wind-up × 0.40, 300 ms) |
| Charged recommitted wind-up | clamp(original charged strike wind-up × 0.65, 300 ms, 600 ms) |
| Recommit input to strike | Communication preparation + applicable resumed wind-up |
| Hasty Block input to active-window end | Communication slip + Hasty Block duration |
| Hasty Block input to Off Balance expiration on failure | Communication slip + Hasty Block duration + Off Balance duration |
| Light recommitment cost | max(original committed stamina cost × 0.20, 2 stamina) |
| Charged recommitment cost | Original committed stamina cost × 0.25 |
| Attacker stamina penalty | Original refundable expenditure × block loss multiplier, capped by available pool |
| Defender stamina reward | Actual blocked attack cost × block reward multiplier, capped by available pool and deficit |
| Recommitted charged health damage | Base damage + earned charge bonus × 0.40 |
| Recommitted charged poise damage | Frozen earned charged poise damage, unchanged |

Nominal post-window cooldown calculations do not replace the existing linger-specific adjustments. Configurable timing combinations should remain valid; a post-window cooldown cannot be negative.

### 15.2 Runtime balance controls

The Regular Block duration must be exposed as a runtime CVar so that several values can be tested without rebuilding. The agreed working balance configuration also included the following independent experimental controls; names are illustrative labels, not requirements for code or actual registered CVars.

| Balance control | Initial value |
|---|---:|
| Regular Block duration | 0.6 s |
| Nominal block reuse interval | 1.8 s |
| Hasty Block duration multiplier | 0.75 |
| Hasty Block reward / penalty effectiveness | 0.50 |
| Light feint slip multiplier | 0.40 |
| Light feint slip cap (required runtime CVar) | 0.2 s |
| Charged false wind-up multiplier (recommended runtime control) | 0.70 |
| Charged recommitment multiplier (recommended runtime control) | 0.65 |
| Charged recommitment cap (recommended runtime control) | 0.6 s |
| Off Balance duration | 0.6 s |
| Off Balance poise multiplier | 1.15 (placeholder) |

Hasty Block's communication slip uses the existing attack preparation duration (66 ms in the discussed baseline). Block grace remains a separate concept and retains its existing behavior. Maximum feint pause is derived directly from Regular Block duration and does not need an independent setting.

Other values, including the minimum light resume fraction, health damage retention and stamina costs, remain independently balanceable. The light slip cap must be a runtime CVar; the additional charged timing controls are recommended for testing, not mandatory CVar registrations. The charged feint preparation is explicitly hardcoded at 100 ms and must not be a CVar. Off Balance duration must not be derived from block duration.

## 16. Networking and timing design requirements

The approved approach is to reuse the existing networking strategies for combat and defense. No separate networking architecture is part of this design.

- Light feint slips support communication and prediction. Charged feints use a distinct hardcoded 100 ms preparation followed by the 70% false wind-up. Retain the existing 66 ms preparation for initial attacks, genuine charged strike commitment and both recommitments. Do not add another 66 ms to the charged feint preparation or the false wind-up, or confuse preparation with block grace or the perfect parry window.
- Local prediction should remain responsive while authoritative outcomes remain consistent with existing combat and defense behavior.
- Hasty Block cancels pending attacks immediately; its short slip is not a gameplay cancellation deadline.
- Light feint timing may naturally fail when the strike precedes completion of the slip.
- Charged feint power freezes when the server recognizes the request; only the charge timer advances during the 100 ms delay. Maximum charge wins on a tie. After successful preparation, both the timer and power are frozen and automatic maximum-charge release is disabled.
- Real and false charged releases must initially use matching apparent strike presentation; the 66 ms genuine preparation and 100 ms false preparation are distinct authoritative timings. Presentation must not introduce a fake impact or defensive confirmation. Validate the visual transition and any latency-related tells in testing.
- Pausing, recommitting and canceling must not cause extra attacks, duplicated stamina expenditure or duplicated defensive rewards.
- Delayed input must not revive expired attacks or retroactively undo already resolved strikes.
- Successful blocks must not be incorrectly classified as failed because their hit confirmation is delayed.
- Incoming poise vulnerability should reflect whether the defender was Off Balance at the actual attack impact, not simply when a delayed result becomes visible.
- Preserve existing tick rounding and weapon-specific parry modifiers while applying the revised 265 ms nominal base parry window. Nominal design timings are not guarantees of exact wall-clock durations at every tick rate; test the 100 ms boundary, false wind-up reveal and recommitment at 15, 30 and 60 TPS.

The detailed networking, prediction and presentation design is outside the scope of this gameplay specification.

## 17. Intended combat roles

| Mechanic | Primary role | Main trade-off |
|---|---|---|
| Light attack | Responsive offense | Can be punished when predictably committed |
| Light feint | Manipulate imminent attack timing | Additional stamina on recommit; limited slip and pause |
| Charged attack | Higher damage and poise pressure | Charging and irreversible committed strike |
| Charged feint | Predict a defensive response through a false release and deliver a fast real strike | Charge and false wind-up investment, forfeited further charging, reduced health damage bonus, higher recommitment cost |
| Regular Block | Prepared defense and counterattack initiative | Failed defense causes Off Balance |
| Hasty Block | Correct an offensive mistake | Shorter protection and weaker rewards; cancels all pending attacks |
| Shield Hasty Block | Strong emergency protection | Shorter duration and weaker rewards remain |
| Parry | Precise defense while maintaining offense | Narrow timing and existing parry restrictions |
| Shield stance | Sustained defensive fighting style | Existing mobility / rotation trade-offs, no parrying while active |
| Off Balance | Punish an unsuccessful defensive commitment | Temporary attack restriction, mobility penalties and increased poise vulnerability |
| Combat stamina | Reward efficient decisions across exchanges | Recommitment and blocked attacks sacrifice future recovery |

## 18. Balance status and remaining validation

The initial gameplay design and the discussed edge-case decisions are settled for initial testing. The 1.15× Off Balance poise multiplier is explicitly a placeholder and must be evaluated against weapon poise damage, armor protection and hits-to-break thresholds before being treated as final.

Other playtesting priorities are the configurable light slip cap, charged false-release readability (especially the longer reveal warning for slow weapons), accelerated recommitment, the revised 265 ms parry window, offensive pressure and subsequent defenses, alternate block durations, Off Balance punishment opportunities, repeated block rewards and the relative value of blocking versus parrying. Keep input complexity low; scheduled recommitment and separate deception timers are not part of this design.

### Clarifications preserved from the discussion

- The light minimum resume fraction is 40%, as recorded in the final simplified mock configuration; the earlier 60% alternative was not retained. The shared 300 ms floor remains the working value.
- Charged damage retention is interpreted as 40% of the earned **bonus**, not 40% of total health damage, as established in the preceding design review.
- The 600 ms cap applies to recommitted charged strike wind-up only, not all heavy weapon attacks. With the separate 66 ms preparation, the nominal recommit-input-to-strike maximum is 666 ms.
- The 100 ms charged feint preparation is hardcoded. Charge power freezes at request recognition; releasing the charge input does not end the delay. The charge timer continues until maximum charge or successful preparation completion. The subsequent 70% false wind-up is uncapped and replaces the old charge-up slip.
- The normal-after parry window is 166 ms; normal-before and perfect remain 33 ms and 66 ms respectively, giving 265 ms nominal total.
- The light recommitment cost is 20% of the original committed cost, with a minimum of 2 stamina; earlier 10% references are superseded.
- The exact fresh-button mapping for charged feint/recommit was not fully specified. The established behavior is context-sensitive input, no further charge control after the feint preparation starts, and explicit recommitment after the pause. Existing targeting is not being redesigned.
- The strongest-profile priority is settled; equal-rank tie-breaking and nonstandard attack edge cases were not separately redesigned.
- Numerical examples and unchanged baseline values are from the design discussion, not a verification of the user's latest uncommitted local build.

No repository changes, code recommendations, prototype schemas, method names or implementation plan are included in this specification.
