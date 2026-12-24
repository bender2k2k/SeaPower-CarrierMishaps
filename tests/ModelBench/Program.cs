using System; using System.Collections.Generic; using CarrierMishaps;
// Runs the landing model without the game. Expected values: the C program the calibration was made with.
var P = new Dictionary<string, Figures> {
  ["F-4J"] = new Figures{EmptyMass=13900,MaxFuel=6162,Thrust=T("usn_f-4j",0),ThrustWet=T("usn_f-4j",1),Engines=2,Stall=120,Span=T("usn_f-4j",2),PlanArea=67.9,Year=1966},
  ["F7U-3"] = new Figures{EmptyMass=8260,MaxFuel=3592,Thrust=20460,ThrustWet=27100,Engines=2,Stall=97,Span=12.09,PlanArea=58,Year=1954},
  ["F9F-5"] = new Figures{EmptyMass=4603,MaxFuel=2730,Thrust=T("usn_f9f-5",0),Engines=1,Stall=114,Span=T("usn_f9f-5",2),PlanArea=38,Year=1951},
  ["AD-6"] = new Figures{EmptyMass=5430,MaxFuel=1040,Power=T("usn_ad-6",3),Engines=1,Stall=75,Span=T("usn_ad-6",2),PlanArea=45,Year=1953} };
var land = new Dictionary<string,double>{["F-4J"]=.21,["F7U-3"]=.2,["F9F-5"]=.2,["AD-6"]=85};
int bad = 0; var r = new Random(7);
foreach (var row in Expected.Rows) {
  var f = P[row.a]; f.Derive(0, land[row.a]); var c = new Scene{Sea=row.sea,Length=row.len,Night=row.night,StraightDeck=row.ax,MissionYear=row.ym,Skill=row.sk};
  int n = 400000; var k = new int[5]; for (int i=0;i<n;i++) k[(int)Landing.Fly(f,c,r)]++;
  double acc=100.0*(k[3]+k[4])/n, wave=100.0*k[1]/n, miss=100.0*k[2]/n;
  bool ok = Near(acc,row.acc,n) && Near(wave,row.wave,n) && Near(miss,row.miss,n); if(!ok) bad++;
  Console.WriteLine($"{(ok?"ok  ":"DIFF")} {row.a,-6} sea {row.sea} {row.len} m {(row.night?"night":"day")} {(row.ax?"straight":"")}: accidents {acc:0.000}% ({row.acc:0.000}) waved off {wave:0.0} ({row.wave:0.0}) missed {miss:0.0} ({row.miss:0.0})");
}
foreach (Level lv in Enum.GetValues(typeof(Level))) { if (lv==Level.Showcase) continue; var f=P["F7U-3"]; var c=new Scene{Sea=5,Length=270,MissionYear=1956,StraightDeck=false}; var k=new int[5]; for(int i=0;i<200000;i++) k[(int)Landing.Decide(f,c,lv,r)]++; Console.WriteLine($"{lv}: trap {k[0]/2000.0:0.0}% wave-off {k[1]/2000.0:0.0}% miss {k[2]/2000.0:0.0}% ramp {k[3]/2000.0:0.000}% deck crash {k[4]/2000.0:0.000}%"); }
Tables.Run(r);
Console.WriteLine(bad==0?"ALL PASSED":bad+" FAILED"); return bad;
static bool Near(double a,double b,int n){ double p=Math.Max(b/100,1e-5); return Math.Abs(a-b)/100 < 4.5*Math.Sqrt(2*p*(1-p)/n)+1e-5; }
static double T(string k,int i)=>Expected.Num[k][i];
