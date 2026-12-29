using System.Windows; using System.Windows.Media; using System.Globalization; using System.IO; using System.Text; using System.Text.Json;
// Pair spacing of the Windows 11 interface font, in 1/2048 em, by weight. Run on Windows 11.
static class P{[STAThread] static void Main(string[] a){
 const string Set="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;-…·'\"()«»“”’/&¿?¡!ÁÉÍÓÚÜÑáéíóúüñ%+→#";
 var o=new StringBuilder(); int n=0; var kern=new Dictionary<(string,char,char),int>();
 foreach(var (name,w) in new[]{("Regular",FontWeights.Normal),("SemiBold",FontWeights.SemiBold),("Bold",FontWeights.Bold)}){
  var tf=new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"),FontStyles.Normal,w,FontStretches.Normal);
  double Width(string t,double px)=>new FormattedText(t,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,tf,px,Brushes.Black,null,TextFormattingMode.Display,1).WidthIncludingTrailingWhitespace;
  var one=Set.ToDictionary(c=>c,c=>Width(c.ToString(),2048));
  foreach(char x in Set){ var line=new StringBuilder(); foreach(char y in Set){ int k=(int)Math.Round(Width($"{x}{y}",2048)-one[x]-one[y]); if(k==0)continue; n++; kern[(name,x,y)]=k; line.Append(y).Append(k).Append('\t'); } if(line.Length>0)o.Append(name).Append('\t').Append(x).Append('\t').Append(line.ToString().TrimEnd('\t')).Append('\n'); }
  foreach(int px in new[]{17,18,20,22,39}){ int ok=0,bad=0; var ex=""; foreach(var ((q,x,y),k) in kern.Where(e=>e.Key.Item1==name&&e.Key.Item2!=' '&&e.Key.Item3!=' ')){ double real=Width($"{x}{y}",px)-Width(x.ToString(),px)-Width(y.ToString(),px); double p=Math.Floor(k*px/2048.0+.5); if(real==p)ok++; else {bad++; if(ex.Length<150)ex+=$"{x}{y}:{k*px/2048.0:0.00}→{real} ";} } Console.WriteLine($"{name} {px}: ok {ok} mal {bad} {ex}"); }}
 File.WriteAllText(a[0]+"/pairs.txt",o.ToString(),new UTF8Encoding(false)); Console.WriteLine($"{n} pares, {o.Length}"); }}
