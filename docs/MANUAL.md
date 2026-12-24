# Carrier Mishaps 0.1.0

Landing on a carrier can go wrong. Every approach to a deck with arresting wires is flown by a small model in its last twenty seconds; how it ends depends on:

- **the aircraft**: spare thrust, approach speed, nose-high attitude, how quickly the engine answers (its first year of service). All of it comes from the files that already exist: nothing has to be added to aircraft or ships, of the game or of other mods;
- **the pilots**: the training of the squadron, Green to Ultra;
- **the surroundings**: sea state, night, length and speed of the ship, angled or straight deck, year of the mission.

The same rules hold for the player and for the AI.

## What can happen

| | |
|---|---|
| Waved off | Goes round for another approach. |
| Missed wires, angled deck | Touches, opens up and goes round. |
| Missed wires, straight deck | Stops in the barrier. The aircraft needs 4 to 24 hours of repairs, the deck is fouled for some minutes. |
| Ramp strike | Hits the edge of the deck: falls into the sea, or burns on the deck. |
| Deck crash | The landing gear gives way: she slides, stops, and is pushed over the side. |
| Out of fuel | After a failed approach the tanks count: when they are dry, the crew ejects. |

While the deck is fouled nobody lands: those on approach are waved off, the others wait, and catapults that share that part of the deck wait too. Crews who eject come down as usual and can be picked up. Ejection seats are less use at deck level the earlier the year.

## Settings

`BepInEx/config/com.silvio.seapower.carriermishaps.cfg`

- `Frequency`: Off, Rare, Realistic (default), Dramatic. Showcase makes every kind of landing happen in turn.
- `AlertEveryFailedPass`: a message also for wave-offs and missed wires.
- `FouledMinutesMin`, `FouledMinutesMax`.

A mission can choose for itself, and prevails, with a variable:

```
[CampaignVariables]
CarrierMishaps=Dramatic
```

## Not yet

Helicopters, launches, Harriers and decks without wires; fires and ammunition on deck; damage to the ship.

Every landing is written in `BepInEx/CarrierMishaps/CarrierMishaps.log`, with the figures used.
