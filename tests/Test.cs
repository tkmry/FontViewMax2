using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using System.Reflection;
class Test {
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr SendMessage(IntPtr window,int message,IntPtr wParam,IntPtr lParam);
 [STAThread] static void Main(){
 NativeLibraries.RestrictSearch();
 var policy=typeof(App).Assembly.GetCustomAttribute<System.Runtime.InteropServices.DefaultDllImportSearchPathsAttribute>();
 if(policy==null||policy.Paths!=System.Runtime.InteropServices.DllImportSearchPath.System32)
    throw new Exception("DLL search policy");
 using(var d=new Drawing())
 using(var b=new Bitmap(400,200))
 using(var g=Graphics.FromImage(b)){
 var all=d.Scan();
 Console.WriteLine("faces {0}, user {1}, skipped {2}",all.Count,all.Count(f=>f.User),d.Skipped);
 var groups=Entry.SelectFonts(all,true,true,false);
 if(groups.Sum(e=>e.Count)!=all.Count || Entry.SelectFonts(all,false,false,true).Any())throw new Exception();
 var f1=all.First(f=>f.English=="Arial"&&f.Weight==400&&f.Slant==0);
 Console.WriteLine("Path: "+f1.File);
 d.Paint(g,new Rectangle(0,0,400,200),()=>{
 d.Rect(0,0,400,200,0xffffff);
 d.Text("ABC日本語",0,0,100,90,24,0,f1,true);
 d.Text("日本語",0,100,200,90,16,0);
 });
 if(!Enumerable.Range(0,90).Any(y=>Enumerable.Range(0,100).Any(x=>b.GetPixel(x,y).R<100)))throw new Exception("blank");
 if(all.Any(f=>!System.IO.Path.IsPathRooted(f.File)))throw new Exception("path");
 var simulated=new[]{new Face{English="Demo",Family="デモ",Style="Regular",Weight=400},new Face{English="Demo",Family="デモ",Style="Bold",Full="Demo Bold",Post="Demo-Bold",Weight=700,User=true}};
 if(Entry.SelectFonts(simulated,true,true,false).Single().Font.Weight!=400 ||
 Entry.SelectFonts(simulated,false,true,true).Single().Font.Weight!=700 ||
 Entry.SelectFonts(simulated,true,false,false).Single().Font.User)throw new Exception("filter");
 System.Windows.Forms.Application.EnableVisualStyles();
 using(var process=System.Diagnostics.Process.GetCurrentProcess()){
    foreach(string dll in new[]{"kernel32.dll","user32.dll","dwrite.dll","d2d1.dll"}){
       var module=process.Modules.Cast<System.Diagnostics.ProcessModule>()
           .Single(m=>String.Equals(m.ModuleName,dll,StringComparison.OrdinalIgnoreCase));
       if(!String.Equals(module.FileName,Path.Combine(Environment.SystemDirectory,dll),StringComparison.OrdinalIgnoreCase))
          throw new Exception("Unexpected DLL path: "+module.FileName);
       Console.WriteLine(module.FileName);
    }
 }
 using(var about=new AboutDialog()){
    var license=about.Controls.OfType<TextBox>().Single();
    if(!license.ReadOnly||license.Text.Replace("\r\n","\n")!=File.ReadAllText("../LICENSE").Replace("\r\n","\n"))
       throw new Exception("License text");
    if(!about.Controls.OfType<Label>().Single().Text.Contains(typeof(App).Assembly.GetName().Version.ToString(3)))
       throw new Exception("Product version");
 }
 string folder=Path.Combine(Path.GetTempPath(),"FontViewMax test "+Guid.NewGuid());
 string path=Path.Combine(folder,"favorites.txt");
 using(var app=new App(path)){
 var openFolder=app.FavoritesFolderStartInfo();
 if(!Directory.Exists(folder)||File.Exists(path)||openFolder.Arguments!="\""+folder+"\""||
    openFolder.FileName!=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"))
    throw new Exception("Empty favorites folder");
 var grid=app.Controls.OfType<Grid>().Single();
 using(var panel=new System.Windows.Forms.Panel{Size=app.ClientSize,Font=app.Font}){panel.Controls.AddRange(app.Controls.Cast<System.Windows.Forms.Control>().ToArray()); panel.CreateControl();
 panel.PerformLayout();
 app.SetFonts(all);
 var toolbar=panel.Controls.OfType<TableLayoutPanel>().Single(p=>p.Controls.OfType<Button>().Any());
 var search=panel.Controls.OfType<TableLayoutPanel>().Single(p=>p!=toolbar);
 var filter=search.Controls.OfType<TextBox>().Single();
 var favorites=search.Controls.OfType<CheckBox>().Single();
 var toast=panel.Controls.OfType<Toast>().Single();
 var input=toolbar.Controls.OfType<TextBox>().Single();
 input.Text="The quick brown fox jumps over the lazy dog.";
 grid.Preview(input.Text);
 var button=toolbar.Controls.OfType<Button>().Single();
 var sidebar=panel.Controls.OfType<Panel>().Single(p=>p.Dock==DockStyle.Left);
 var side=sidebar.Controls.OfType<FlowLayoutPanel>().Single();
 var aboutLink=sidebar.Controls.OfType<LinkLabel>().Single(l=>l.Text=="バージョン情報");
 var folderLink=sidebar.Controls.OfType<LinkLabel>().Single(l=>l.Text=="お気に入りフォルダ");
 int originalHeight=panel.Height;
 foreach(int height in new[]{450,960,originalHeight}){
    panel.Height=height;
    if(aboutLink.Bottom!=height-sidebar.Padding.Bottom||folderLink.Bottom!=aboutLink.Top||
       side.Bottom>folderLink.Top||side.Controls.Cast<Control>().Any(c=>c.Bottom>side.ClientSize.Height))
       throw new Exception("Sidebar links");
 }
 var checks=side.Controls.OfType<CheckBox>().ToArray();
 var modes=side.Controls.OfType<RadioButton>().ToArray();
 const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 var resultCount=(Label)search.GetControlFromPosition(0,0);
 if(resultCount.ForeColor!=SystemColors.WindowText||!resultCount.Font.Equals(filter.Font))throw new Exception("count style");
 var tip=panel.Controls.OfType<Label>().Single(l=>l.AccessibleRole==AccessibleRole.ToolTip);
 var help=side.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Label>())
     .Where(l=>l.Text=="?").ToArray();
 if(help.Length!=2)throw new Exception("help icons");
 foreach(var icon in help){
    SendMessage(icon.Handle,0x200,IntPtr.Zero,new IntPtr(0x00090009)); // WM_MOUSEMOVE
    if(!tip.Visible||panel.GetChildAtPoint(tip.Location)!=tip||!panel.ClientRectangle.Contains(tip.Bounds)||
       (icon==help[0]?tip.Text!="フォントのインストール範囲で絞り込みます。\n\nシステム：すべてのユーザーが利用できるフォント\nユーザー：現在のユーザーだけが利用できるフォント"
                     :!tip.Text.Contains("ファミリー別")||!tip.Text.Contains("スタイル別")))
       throw new Exception("help display "+tip.Text);
    SendMessage(icon.Handle,0x2A3,IntPtr.Zero,IntPtr.Zero); // WM_MOUSELEAVE
    if(tip.Visible)throw new Exception("help hide");
 }
 if(toolbar.Controls.OfType<CheckBox>().Any())throw new Exception("wrap toggle");
 int originalWidth=panel.Width,fieldWidth=filter.Width;
 panel.Width=864;
 if(resultCount.Left<0||resultCount.Right>=search.GetControlFromPosition(1,0).Left||
    resultCount.Width<resultCount.PreferredWidth)throw new Exception("count layout");
 panel.Width=originalWidth;
 panel.Width+=200;
 if(filter.Width!=fieldWidth||favorites.Left-filter.Right>15)throw new Exception("filter width");
 if(Math.Abs(search.GetControlFromPosition(1,0).Left+favorites.Right-search.Width)>2)throw new Exception("center");
 panel.Width=originalWidth;
 foreach(Control group in new Control[]{side,toolbar,search})
 foreach(Control c in group.Controls)
 if((c is CheckBox||c is RadioButton)&&c.Cursor!=Cursors.Hand)throw new Exception("cursor");
 var bounds=(Rectangle)typeof(Grid).GetMethod("Card",flags).Invoke(grid,new object[]{0});
 Action<int,int,Cursor> hover=(x,y,expected)=>{
 typeof(Grid).GetMethod("OnMouseMove",flags).Invoke(grid,new object[]{new MouseEventArgs(MouseButtons.None,0,x,y,0)});
 if(grid.Cursor!=expected)throw new Exception("card cursor");
 };
 hover(bounds.Left+20,bounds.Top+15,Cursors.Hand);
 hover(bounds.Left+20,bounds.Top+42,Cursors.Hand);
 hover(bounds.Left+4,bounds.Top+15,Cursors.Default);
 hover(bounds.Left+8,bounds.Top+15,Cursors.Hand);
 hover(bounds.Left+8,bounds.Top+42,Cursors.Hand);
 hover(bounds.Left+20,bounds.Top+6,Cursors.Hand);
 hover(bounds.Left+20,bounds.Top+4,Cursors.Default);
 hover(bounds.Right-60,bounds.Top+15,Cursors.Default);
 hover(bounds.Right-60,bounds.Top+42,Cursors.Default);
 hover(bounds.Right-17,bounds.Top+14,Cursors.Hand);
 hover(bounds.Left+20,bounds.Top+100,Cursors.Default);
 hover(0,0,Cursors.Default);
 Func<Entry> first=()=>((System.Collections.Generic.List<Entry>)typeof(Grid).GetField("rows",flags).GetValue(grid)).First();
 Action star=()=>{
 var card=(Rectangle)typeof(Grid).GetMethod("Card",flags).Invoke(grid,new object[]{0});
 typeof(Grid).GetMethod("OnMouseDown",flags).Invoke(grid,new object[]{new MouseEventArgs(MouseButtons.Left,1,card.Right-17,card.Top+14,0)});
 };
 star();
 if(first().Stars!=first().Members.Length)throw new Exception("family");
 if(app.FavoritesFolderStartInfo().Arguments!="/select,\""+path+"\"")throw new Exception("Select favorites.txt");
 toast.Position(250);
 if(!toast.Visible||toast.Top!=8||!toast.Text.Contains("追加"))throw new Exception("toast");
 toast.Position(2400);
 if(toast.Visible)throw new Exception("hide");
 using(var screen=new Bitmap(app.Width,app.Height)){
 panel.DrawToBitmap(screen,new Rectangle(0,0,screen.Width,screen.Height));
 screen.Clone(panel.ClientRectangle,screen.PixelFormat).Save("preview.png");
 foreach(var icon in help){
 SendMessage(icon.Handle,0x200,IntPtr.Zero,new IntPtr(0x00090009));
 using(var detail=new Bitmap(720,250)){
    if(!tip.Visible||panel.GetChildAtPoint(tip.Location)!=tip)throw new Exception("repeat hover");
    // DrawToBitmap paints overlapping children in reverse z-order.
    panel.DrawToBitmap(detail,panel.ClientRectangle);
    tip.DrawToBitmap(detail,tip.Bounds);
    detail.Save(icon==help[0]?"preview-scope.png":"preview-help.png");
 }
 SendMessage(icon.Handle,0x2A3,IntPtr.Zero,IntPtr.Zero);
 }
 for(int i=0;i<30;i++){
 string old=input.Text;button.PerformClick();
 if(input.Text==old)throw new Exception("sample");
 }
 app.SetFonts(simulated.ToList());
 star();
 modes.Last().Checked=true;
 star();
 Func<int> count=()=>((System.Collections.Generic.List<Entry>)typeof(Grid).GetField("rows",flags).GetValue(grid)).Count;
 favorites.Checked=true;
 checks[1].Checked=false;
 if(!checks[0].Enabled||!checks[1].Enabled||count()!=0)throw new Exception("favorites");
 checks[1].Checked=true;
 filter.Text="  bOLd   デ  ";
 if(count()!=1||!first().Font.User)throw new Exception("style");
 if(resultCount.Text!="1 件を表示")throw new Exception("count");
 filter.Text="Demo Regular";
 if(count()!=0||resultCount.Text!="0 件を表示")throw new Exception("and");
 filter.Text="bOLd";
 modes.First().Checked=true;
 if(count()!=0)throw new Exception("family style leak");
 filter.Text="デ";
 if(first().Stars!=1||first().Members.Length!=2)throw new Exception("partial");
 star();
 if(first().Stars!=2)throw new Exception("all");
 star();
 if(count()!=0||!toast.Text.Contains("解除"))throw new Exception("remove");
 favorites.Checked=false;
 filter.Text="EM";
 if(first().Stars!=0||first().Font.Weight!=400)throw new Exception("restore");
 filter.Text="   ";
 if(count()!=1)throw new Exception("spaces");
 filter.Text="デ EM";
 if(count()!=1)throw new Exception("family and");
 filter.Text="デ　EM";
 if(count()!=0)throw new Exception("full-width space");
 var escape=Message.Create(filter.Handle,0x100,(IntPtr)Keys.Escape,IntPtr.Zero);
 if(!filter.PreProcessMessage(ref escape)||filter.Text!=""||count()!=1||resultCount.Text!="1 件を表示")
    throw new Exception("Escape");
 grid.Preview("");
 grid.DrawToBitmap(screen,grid.ClientRectangle);}
 }
 }
 using(var restored=new App(path)){
 restored.SetFonts(all);
 var grid=restored.Controls.OfType<Grid>().Single();
 var entries=(System.Collections.Generic.List<Entry>)typeof(Grid).GetField("rows",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(grid);
 if(entries.First().Stars==0)throw new Exception("reload");
 }
 File.Delete(path);
 Directory.Delete(folder);
 Console.WriteLine("OK");
 }
 }
}





