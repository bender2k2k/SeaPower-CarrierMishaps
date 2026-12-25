# Carrier Mishaps 1.0.0

Source code: https://github.com/bender2k2k/SeaPower-CarrierMishaps

Flying from a ship can go wrong. Every approach to a deck with arresting wires is flown by a small model in its last twenty seconds; how it ends depends on:

- **the aircraft**: spare thrust, approach speed, nose-high attitude, how quickly the engine answers (its first year of service). All of it comes from the files that already exist: nothing has to be added to aircraft or ships, of the game or of other mods;
- **the pilots**: the training of the squadron, Green to Ultra;
- **the surroundings**: sea state, night, length and speed of the ship, angled or straight deck, year of the mission.

The same rules hold for the player and for the AI.

## What can happen

| | |
|---|---|
| Waved off | Gear up, and round for another approach. |
| Missed wires, angled deck | Touches, opens up, gear up, and goes round. |
| Missed wires, straight deck | Stops in the barrier. The aircraft needs 4 to 24 hours of repairs, the deck is fouled for some minutes. |
| The barrier | On a straight deck it goes up when an aircraft is landing. It comes down once she has stopped in the wires or, if she ended in the net, when she is moved. It stays down while she taxies over it, even with another aircraft on approach. A wreck that slides up the deck is stopped by it too. |
| Ramp strike | Hits the edge of the deck: falls into the sea, or burns on the deck. |
| Deck crash | The landing gear gives way: she slides, stops, and is pushed over the side. |
| Out of fuel | After a failed approach the tanks count: when they are dry, the crew ejects. |

While the deck is fouled nobody lands: those on approach are waved off, the others wait, and catapults that share that part of the deck wait too. Crews who eject come down as usual and can be picked up. Ejection seats are less use at deck level the earlier the year.

## Launches

| | |
|---|---|
| Weak catapult | She leaves the deck too slowly and falls ahead of the ship. Common in the 1950s, almost unknown later. |
| Sinks off the bow | Heavy, little spare thrust, a deck that pitches down at the wrong moment, or a late pull-up at night. |
| Engine failure | With one engine she is lost. With two she may climb on the other: she turns back at once and lands with one engine, which is harder. Early engines may also catch fire. |

## Engines

The chance depends on the first year of the type and on the crew of the ship that maintains her (Green to Ultra), and is highest by far on the catapult. In flight an engine of the aircraft of a ship can stop too, much more rarely.

Some early jets were worse than others of their time. The files already say which: a type of the 1950s that the navy withdrew after three or four years (`ServiceDate` of its squadrons) breaks down up to three times as often, landing gear included.

## Helicopters

On every ship. The pilot waits for a quiet moment of the deck; if he finds none he goes round again. He can also topple over, and foul the deck until the wreck is pushed off, or slide overboard. Small ships, heavy seas, night and green crews make it worse; a haul-down system (`RecoveryAssistSystem`) makes it better.

## The AI in rough seas

Before launching, a ship of the AI asks the same model how her aircraft would come home. If more than 1.5 in a hundred would be lost, or half of the approaches would be in vain, she keeps them on board, ready, unless she is under attack (weapons coming at her, a hit, enemy aircraft within 90 miles or ships within 35, for a quarter of an hour afterwards) or knows of an important target within 300 miles: a carrier or a warship of 170 m or more. Launches ordered by the mission always go, and the player is never held back. Switch it off with `WaitsInRoughSea`.

## Accidents to order

Select an aircraft or a helicopter:

- **Ctrl+M** chooses how her next landing ends, or her launch if she is on deck. Press again for the next choice, until "left to chance".
- **Ctrl+Shift+M** stops one of her engines now (in flight).

They also work with `Frequency=Off`.

## Settings

`BepInEx/config/com.silvio.seapower.carriermishaps.cfg`

- `Frequency`: Off, Rare, Realistic (default), Dramatic. Showcase makes every kind of landing happen in turn.
- `Launches`, `Helicopters`, `EnginesInFlight`: each part can be switched off.
- `ForceNext`, `StopEngine`: the keys.
- `AlertEveryFailedPass`: a message also for wave-offs and missed wires.
- `FouledMinutesMin`, `FouledMinutesMax`.

A mission can choose for itself, and prevails, with a variable:

```
[CampaignVariables]
CarrierMishaps=Dramatic
```

## Missions that start with aircraft in the air

The game gives an airborne aircraft its home ship only if there is room for it on board. If the ship starts with a full hangar, give her a smaller air group in the mission (`CustomAirGroup=True` and the list of aircraft), or those aircraft will refuse to return.

## Not yet

Harriers and decks without wires (landings); fires and ammunition on deck; damage to the ship.

Every landing and launch is written in `BepInEx/CarrierMishaps/CarrierMishaps.log`, with the figures used.
