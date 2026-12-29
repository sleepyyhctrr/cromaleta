using System.Windows; using System.Windows.Media; using System.Globalization; using System.IO; using System.Text; using System.Text.Json;
// Letters whose width on screen differs from plain rounding, by weight and size in eighths of a pixel, for every half-point size at every display scale. Run on Windows 11.
static class P{[STAThread] static void Main(string[] a){
 var W=JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,int>>>(File.ReadAllText(a[0]+"/widths.json"))!;
 var o=new StringBuilder(); int n=0,all=0;
 foreach(var (name,w) in new[]{("Regular",FontWeights.Normal),("SemiBold",FontWeights.SemiBold),("Bold",FontWeights.Bold)}){
  var tf=new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"),FontStyles.Normal,w,FontStretches.Normal);
  var sizes=(from half in Enumerable.Range(18,63) from quarter in new[]{4,5,6,7,8,9,10,12} select half*quarter).Distinct().Where(e=>e<=800).Order();
  foreach(int eighths in sizes){ double px=eighths/8.0; double whole=Math.Floor(px+.5); var line=new StringBuilder();
   foreach(var (k,d) in W[name]){ char c=(char)int.Parse(k); if(c<33&&c!=32||c==0xAD||c>0x17F&&c<0x2000)continue; all++;
    // Spaces at the end are not counted, so letters are measured between two bars.
    double Width(string t)=>new FormattedText(t,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,tf,px,Brushes.Black,null,TextFormattingMode.Display,1).WidthIncludingTrailingWhitespace;
    int real=(int)Math.Round((Width("|"+new string(c,10)+"|")-Width("||"))/10), plain=(int)Math.Floor(d*whole/2048.0+.5);
    if(real!=plain&&Math.Abs(real-plain)<4){ n++; line.Append(c).Append(real>plain?(char)('0'+real-plain):(char)('a'+plain-real-1)); } }
   if(line.Length>0) o.Append(name).Append(' ').Append(eighths).Append(' ').Append(line).Append('\n'); }}
 File.WriteAllText(a[0]+"/hinted.txt",o.ToString(),new UTF8Encoding(false)); Console.WriteLine($"{n} de {all}, {o.Length}"); }}
