# The landing model

`src/CarrierMishaps/Model.cs`. Height error, pilot, turbulence, deck motion and the landing signal officer over the last 18 to 25 seconds of an approach, in steps of 0.15 s.

The 15 constants were fitted to historical ratios (F7U to F-4, F-8 to F-4, 1950s to 1960s, night to day, Essex to Forrestal). Known defects: the F2H and the F3H come out too dangerous, the F4D too safe.

`StallSpeed` in the files is sometimes at full load, sometimes at landing weight. If the lift coefficient at landing weight would be below 1.28, it is taken as full load and brought to landing weight: checked against 14 Standard Aircraft Characteristics sheets, the mean error falls from 13% to 4%.

## Launches, engines, helicopters

Less well founded than the landings: no figures per launch or per helicopter landing were found, so the levels are estimates, tied to the overall accident rates of the US Navy (54 major accidents per 100,000 hours in 1954, 19 in 1961, 9 in 1970).

- Engines: per launch 7e-5 in 1954, 1.3e-5 in 1970; per hour 1.7 times as much. Multiplied by the maintenance on board and by `Figures.Trouble`.
- `Trouble`: (8.5 / years of service)^1.15, between 1 and 3, only for types born before 1964, fading out from 1958.
- Helicopters: deck motion from the length of the ship, checked against the share of time FFG-7, FF-1052, DD-963 and CG-26 could operate in the North Atlantic (USNI Proceedings, March 1978).

`tests/ModelBench` prints the tables.
