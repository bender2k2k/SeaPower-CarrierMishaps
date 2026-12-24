#!/bin/bash
# quick build without the SDK targets: build.sh <folder with the references> <output dll>
R=$1; CSC=$(ls /usr/lib/dotnet/sdk/8*/Roslyn/bincore/csc.dll); refs=""; for f in $R/Managed/*.dll $R/core/*.dll $R/ac/*.dll; do refs="$refs -r:$f"; done
cd "$(dirname "$0")/src/CarrierMishaps" && dotnet $CSC -nologo -noconfig -nostdlib+ -target:library -optimize+ -deterministic+ -langversion:latest -nowarn:CS0649,CS0168,CS0219,CS1701,CS1702,CS0414 -out:$2 $refs AssemblyInfo.cs AnchorChainEntry.cs Plugin.cs Model.cs Data.cs Pass.cs States.cs Wreck.cs Barrier.cs Motors.cs Takeoff.cs Helicopters.cs Keys.cs RoughSea.cs Patches.cs
