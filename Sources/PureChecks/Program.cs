using Meitou.Data;
using Meitou.Data.World;
using Meitou.Content;
using System.Numerics;
using System.Text.RegularExpressions;
using DynamicShipwrecks;

if (args is ["catalog", var game]) {
    var data=Path.Combine(game,"data");
    var order=new LoadOrder();
    foreach(var name in LoadOrder.BaseFiles) order.Entries.Add(new(name,Path.Combine(data,name)));
    var db=GameDatabase.Load(order);
    var levels=WorldLevelData.Load(Path.Combine(data,WorldLevelData.RelativeDirectory), order.Entries);
    using var terrain=TerrainHeightmap.Open(Path.Combine(data,TerrainHeightmap.RelativePath));
    var placements=levels.Buildings().ToDictionary(p=>p.Key);
    foreach(var site in WreckSite.All){
        var key=$"{site.Zone.X}.{site.Zone.Y}:{site.Instance}";
        if(!placements.TryGetValue(key,out var found) || found.BuildingId!=site.Building || Vector2.Distance(new(found.Position.X,found.Position.Z),site.Position)>1 || db.Find(site.Cargo)==null) throw new Exception("Missing or moved stock record: "+site.Name);
        Console.Error.WriteLine("PASS stock placement and cargo: "+site.Name+" "+db.Find(site.Cargo)!.Name);
    }
    foreach(var p in levels.Buildings()) {
        var r=db.Find(p.BuildingId);
        if(r==null || !r.Name.Contains("Barge Wreck",StringComparison.OrdinalIgnoreCase)) continue;
        var pos=new Vector2(p.Position.X,p.Position.Z);
        var points=Enumerable.Range(0,32).SelectMany(i=>new[]{100,200,300,375}.Select(d=>pos+d*new Vector2(MathF.Cos(MathF.Tau*i/32),MathF.Sin(MathF.Tau*i/32)))).ToArray(); var dry=points.FirstOrDefault(at=>terrain.HeightAt(at.X,at.Y)>WorldWater.Height+5); var wet=points.FirstOrDefault(at=>terrain.HeightAt(at.X,at.Y)<WorldWater.Height); if(dry==default || wet==default) continue;
        Console.WriteLine(FormattableString.Invariant($"{p.Key}\t{p.BuildingId}\t{r.Name}\t{pos.X:R}\t{pos.Y:R}\t{dry.X:R}\t{dry.Y:R}"));
    }
    return;
}
int checks=0;
void Check(bool ok,string title){if(!ok) throw new Exception(title); Console.WriteLine("PASS "+title); checks++;}
Check(WreckSite.All.Length==8 && WreckSite.All.Select(s=>s.Flag).Distinct().Count()==8,"eight unique byte flags");
Check(WreckSite.All.Sum(s=>s.Flag)==255,"eight sites fit historical schema");
Check(WreckSite.All.Take(3).Select(s=>s.Instance).SequenceEqual(new[]{"2-Newwworld-INGAME","2-Newwworld-INGAME","2-Newwworld-INGAME"}),"old site identity preserved");
foreach(var site in WreckSite.All){
    double start=site.FirstLowTide+24;
    Check(!site.IsLowTide(start-.001)&&site.IsLowTide(start)&&site.IsLowTide(start+2.99)&&!site.IsLowTide(start+3),site.Name+": tide boundaries");
    Check(site.CanRecover(start+2.9)&&!site.CanRecover(start+2.95),site.Name+": sufficient salvage window");
    Check(!site.CanRecoverInDisplayedMinute(start-1d/60)&&site.CanRecoverInDisplayedMinute(start)&&!site.CanRecoverInDisplayedMinute(start+2.95),site.Name+": menu never offers premature or closing recovery");
}
Console.WriteLine($"{checks} pure checks passed; no engine invoked");