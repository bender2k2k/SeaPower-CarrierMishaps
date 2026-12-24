# The landing model

`src/CarrierMishaps/Model.cs`. Height error, pilot, turbulence, deck motion and the landing signal officer over the last 18 to 25 seconds of an approach, in steps of 0.15 s.

The 15 constants were fitted to historical ratios (F7U to F-4, F-8 to F-4, 1950s to 1960s, night to day, Essex to Forrestal). Known defects: the F2H and the F3H come out too dangerous, the F4D too safe.

`StallSpeed` in the files is sometimes at full load, sometimes at landing weight. If the lift coefficient at landing weight would be below 1.28, it is taken as full load and brought to landing weight: checked against 14 Standard Aircraft Characteristics sheets, the mean error falls from 13% to 4%.
