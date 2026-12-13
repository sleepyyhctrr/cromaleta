using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using Studio.App;
using Studio.Art;
using Studio.Core;

internal static class Bench
{
    internal static void Run(Workspace vm, MainWindow window, TextBox search,string root)
    {
        static void Timed(string label,Action work)
        {
            work();
            var samples=new List<(double Ms,long Bytes)>();
            for(int i=0;i<5;i++)
            {
                var before=GC.GetAllocatedBytesForCurrentThread();
                long start=Stopwatch.GetTimestamp();
                work();
                samples.Add((Stopwatch.GetElapsedTime(start).TotalMilliseconds,GC.GetAllocatedBytesForCurrentThread()-before));
            }
            Console.WriteLine($"{label} | {samples.OrderBy(s=>s.Ms).ElementAt(2).Ms:F2} ms | {samples.OrderBy(s=>s.Bytes).ElementAt(2).Bytes/1024d:F1} KiB");
        }
        var dir=Directory.CreateDirectory(Path.Combine(root,"plan"));
        for(int i=0;i<100;i++)dir.CreateSubdirectory(i.ToString());
        var journal=vm.Engine.History;
        for(int i=0;i<1000;i++)
        {
            var id=Guid.NewGuid();
            var e=new Entry(id,id,DateTimeOffset.UtcNow,dir.FullName,"test",0,0,null,
                DesktopIni.WithIcon(null,$"cm-{id:N}.ico"),"hash","sample",Phase.Restored);
            File.WriteAllBytes(Path.Combine(journal.Root,$"{id:N}.json"),JsonSerializer.SerializeToUtf8Bytes(e));
        }
        Timed("Plan 101",()=>{if(vm.Engine.Plan([dir.FullName],true).Count!=101)throw new Exception();});
        Timed("History 1000",()=>{if(journal.List().Count!=1000)throw new Exception();});
        Timed("Search 8",()=>{foreach(var value in new[]{"f","fo","fot","fotos","fot","fo","f",""}) {search.Text=value;window.UpdateLayout();}});
        Timed("Edit 20",()=>{for(int i=0;i<20;i++){vm.Edit(vm.Current with{Angle=i*9});window.UpdateLayout();}});
        var png=Painter.Png(Painter.Draw(vm.Current,512));
        var image=vm.Current with{Image=png};
        Timed("ICO with PNG",()=>Painter.Ico(image));
        Timed("Grain 20",()=>{for(int i=0;i<20;i++)Painter.Draw(vm.Current with{Texture=Texture.Grain,Angle=i},256);});
    }
}
