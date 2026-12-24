using System; using CarrierMishaps;
static class Tables {
 static (string n,Figures f,double land)[] A={
 ("ad-6",new Figures{EmptyMass=5430,MaxFuel=1040,Thrust=0,ThrustWet=0,Power=2.014e+06,Engines=1,Stall=75,Span=15.24,PlanArea=45,Year=1953,LastYear=1975},85),
 ("f9f-5",new Figures{EmptyMass=4603,MaxFuel=2730,Thrust=27800,ThrustWet=0,Power=0,Engines=1,Stall=114,Span=11.57,PlanArea=38,Year=1951,LastYear=1958},0.2),
 ("f9f-8",new Figures{EmptyMass=5382,MaxFuel=3143,Thrust=32250,ThrustWet=0,Power=0,Engines=1,Stall=115,Span=10.52,PlanArea=38,Year=1954,LastYear=1974},0.2),
 ("f2h-3",new Figures{EmptyMass=5980,MaxFuel=3400,Thrust=14460,ThrustWet=0,Power=0,Engines=2,Stall=108,Span=12.73,PlanArea=42,Year=1952,LastYear=1959},0.2),
 ("f3h-2",new Figures{EmptyMass=10039,MaxFuel=4645,Thrust=43150,ThrustWet=65610,Power=0,Engines=1,Stall=125,Span=10.77,PlanArea=62,Year=1956,LastYear=1964},0.2),
 ("f4d-1",new Figures{EmptyMass=7270,MaxFuel=1975,Thrust=45370,ThrustWet=71170,Power=0,Engines=1,Stall=115,Span=10.21,PlanArea=52,Year=1956,LastYear=1964},0.2),
 ("f7u-3",new Figures{EmptyMass=8260,MaxFuel=3592,Thrust=20460,ThrustWet=27100,Power=0,Engines=2,Stall=97,Span=12.09,PlanArea=58,Year=1954,LastYear=1957},0.2),
 ("f11f-1",new Figures{EmptyMass=6036,MaxFuel=2943,Thrust=33140,ThrustWet=46710,Power=0,Engines=1,Stall=133,Span=9.65,PlanArea=33,Year=1957,LastYear=1969},0.2),
 ("fj-4",new Figures{EmptyMass=5992,MaxFuel=2575,Thrust=34250,ThrustWet=0,Power=0,Engines=1,Stall=112,Span=11.92,PlanArea=40,Year=1956,LastYear=1962},0.2),
 ("a-3b",new Figures{EmptyMass=17876,MaxFuel=5896.7,Thrust=47000,ThrustWet=0,Power=0,Engines=2,Stall=113,Span=22.1,PlanArea=105,Year=1956,LastYear=1991},0.2),
 ("f-8a",new Figures{EmptyMass=7335,MaxFuel=3753,Thrust=45372,ThrustWet=71171,Power=0,Engines=1,Stall=135,Span=10.87,PlanArea=56.8,Year=1957,LastYear=1968},140),
 ("a-4c",new Figures{EmptyMass=4149,MaxFuel=2468,Thrust=34250,ThrustWet=0,Power=0,Engines=1,Stall=93,Span=8.38,PlanArea=33.9,Year=1960,LastYear=1975},0.2),
 ("f-4j",new Figures{EmptyMass=13900,MaxFuel=6162,Thrust=52400,ThrustWet=79440,Power=0,Engines=2,Stall=120,Span=11.71,PlanArea=67.9,Year=1966,LastYear=1997},0.21),
 ("a-7e",new Figures{EmptyMass=8676,MaxFuel=4600,Thrust=66750,ThrustWet=0,Power=0,Engines=1,Stall=105,Span=11.8,PlanArea=48.1,Year=1967,LastYear=1993},0.21),
 ("a-6e",new Figures{EmptyMass=12093,MaxFuel=7224,Thrust=41370,ThrustWet=0,Power=0,Engines=2,Stall=95,Span=16.15,PlanArea=70.9,Year=1979,LastYear=1997},0.2),
 ("f-14a",new Figures{EmptyMass=18100,MaxFuel=7348,Thrust=54960,ThrustWet=93000,Power=0,Engines=2,Stall=105,Span=19.545,PlanArea=109,Year=1975,LastYear=1991},0.36),
 ("fa-18a",new Figures{EmptyMass=10000,MaxFuel=4930,Thrust=47100,ThrustWet=71250,Power=0,Engines=2,Stall=120,Span=11.71,PlanArea=70.1,Year=1984,LastYear=1997},0.21),
 };
 public static void Run(Random r) {
  Console.WriteLine("\nper 10,000 sorties: launch day/night (engine share), single-engine climb-outs, launch sea 9, engine out per 10,000 h, landing 3/4 day 1/4 night, TOTAL, trouble");
  foreach (var (n,f,land) in A) { f.Derive(0,land); int ym=Math.Max(1956,f.Year), N=600000; double L=ym<1966?270:325;
   double Lau(bool night,int sea,out double eng,out double fly){ int b=0,e=0,k=0; int M=night?N/2:N; for(int i=0;i<M;i++){ var s=Launch.Fly(f,new Scene{Sea=sea,Length=L,Night=night,MissionYear=ym},f.EmptyMass+f.MaxFuel,2,true,r); if(s==Sortie.EngineOutFlies)k++; else if(s!=Sortie.Fine){b++; if(s==Sortie.EngineOut)e++;} } eng=1e4*e/M; fly=1e4*k/M; return 1e4*b/M; }
   double d=Lau(false,2,out double ed,out double fl), nn=Lau(true,2,out _,out _), s9=Lau(false,9,out _,out _);
   double Land(bool night){ int b=0,M=300000; for(int i=0;i<M;i++) if(Landing.Fly(f,new Scene{Sea=2,Length=300,Night=night,MissionYear=ym},r)>=Outcome.RampStrike) b++; return 1e4*b/M; }
   double la=.75*Land(false)+.25*Land(true), h=1e4*f.Engines*Engines.PerHour(f,2), lost=f.Engines==1?1.5*h:0, tot=.75*d+.25*nn+la+lost;
   Console.WriteLine($"{n,-8} {d,5:0.0}/{nn,5:0.0} ({ed:0.0}) {fl:0.00} sea9 {s9,5:0.0} engine {h:0.00} landing {la,5:0.0} TOTAL {tot,5:0.0} trouble {f.Trouble:0.0}"); }
  foreach (int y in new[]{1954,1958,1962,1966,1975,1990}) { var f=A[2].f; int b=0; for(int i=0;i<500000;i++) if(Launch.Fly(f,new Scene{Sea=2,Length=270,MissionYear=y},f.EmptyMass+f.MaxFuel,2,true,r)!=Sortie.Fine) b++; Console.Write($"f9f-8 {y}: {b/50.0:0.00}  "); } Console.WriteLine();
  Console.WriteLine("helicopters: goes away % / accidents per 10,000, sea 2 4 5 6 7 8 9");
  foreach (var (n,m,len) in new[]{("Wasp 110 m",2300.0,110.0),("SH-2F FF-1052",4400,127),("SH-60 DD-963",9000,162),("SH-3 carrier",6500,320)}) foreach (bool ni in new[]{false,true}) { Console.Write($"{n,-14} {(ni?"night":"day  ")}"); foreach (int sea in new[]{2,4,5,6,7,8,9}) { int no=0,b=0,N=250000; for(int i=0;i<N;i++){ var t=Hover.Fly(m,new Scene{Sea=sea,Length=len,Night=ni},false,r); if(t==Touch.NotNow)no++; else if(t!=Touch.Down)b++; } Console.Write($"  {100.0*no/N:0}%/{1e4*b/Math.Max(1,N-no):0.0}"); } Console.WriteLine(); }
 }
}
