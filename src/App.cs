using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.IO;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyProduct("FontViewMax2")]

static class NativeLibraries {
    [DllImport("kernel32.dll",ExactSpelling=true,SetLastError=true)]
    static extern bool SetDefaultDllDirectories(uint flags);

    internal static void RestrictSearch(){
        const uint LOAD_LIBRARY_SEARCH_SYSTEM32=0x00000800;
        if(!SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_SYSTEM32))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
}

class AboutDialog : Form {
    internal AboutDialog(){
        var assembly=typeof(App).Assembly;
        Text="FontViewMax2 のバージョン情報";
        Font=new Font("Yu Gothic UI",10);
        StartPosition=FormStartPosition.CenterParent;
        ShowInTaskbar=false;
        MinimizeBox=false;
        AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(640,540);
        MinimumSize=new Size(360,280);
        Padding=new Padding(16);
        BackColor=Color.White;
        var heading=new Label{Dock=DockStyle.Top,Height=46,Font=new Font("Segoe UI",15,FontStyle.Bold),
            ForeColor=Color.FromArgb(24,41,65),Text="FontViewMax2   v"+assembly.GetName().Version.ToString(3)};
        var license=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,BackColor=Color.White,
            ScrollBars=ScrollBars.Vertical,AccessibleName="MIT ライセンス",TabStop=true};
        using(var reader=new StreamReader(assembly.GetManifestResourceStream("LICENSE")))
            license.Text=reader.ReadToEnd().Replace("\r\n","\n").Replace("\n","\r\n");
        var footer=new Panel{Dock=DockStyle.Bottom,Height=44};
        var close=new Button{Text="閉じる",DialogResult=DialogResult.OK,Size=new Size(96,32),
            Anchor=AnchorStyles.Right|AnchorStyles.Bottom};
        footer.Controls.Add(close);
        close.Location=new Point(footer.ClientSize.Width-close.Width,footer.ClientSize.Height-close.Height);
        Controls.Add(license);Controls.Add(heading);Controls.Add(footer);
        AcceptButton=CancelButton=close;
        ActiveControl=close;
    }
}

class Grid : Control {
    public event Action<Entry> StarClicked;
    Rectangle Star(Rectangle card){
        return new Rectangle(card.Right-Px(36),card.Top+Px(2),Px(34),Px(32));
    }
    const int CardHeight=168, Gap=12, SampleSize=25;
    readonly Drawing draw=new Drawing();
    readonly VScrollBar scroll=new VScrollBar{Dock=DockStyle.Right,Cursor=Cursors.Default};
    List<Entry> rows=new List<Entry>();
    int columns=3;
    bool styles;
    string sample="";
    float scale;
    int Px(int value){return (int)Math.Round(value*scale);}
    int Pitch {get{return Px(CardHeight+Gap);}}
    int Area {get{return Width-scroll.Width-Px(Gap);}}
    public Grid(float dpi){
        scale=dpi;
        DoubleBuffered=true;
        ResizeRedraw=true;
        Controls.Add(scroll);
        scroll.ValueChanged+=delegate{RefreshPointer();Invalidate();};
    }
    protected override void Dispose(bool disposing){if(disposing)draw.Dispose();base.Dispose(disposing);}
    public void UpdateView(List<Entry> list,int count,bool byStyle){
        int first=scroll.Value/Pitch*columns;
        Face old=first<rows.Count?rows[first].Font:null;
        rows=list;columns=count;styles=byStyle;
        int index=old==null?0:rows.FindIndex(e=>e.Font==old);
        if(index<0)index=rows.FindIndex(e=>e.Font.Group==old.Group);
        ResizeRange(Math.Max(0,index)/columns*Pitch);
        RefreshPointer();
    }
    public void Preview(string value){
        sample=value;draw.Clear();Invalidate();
    }
    void ResizeRange(int top){
        int height=((rows.Count+columns-1)/columns)*Pitch+Px(Gap);
        scroll.Maximum=Math.Max(0,height-1);
        scroll.LargeChange=Math.Max(1,Height);
        scroll.SmallChange=Px(36);
        scroll.Enabled=height>Height;
        scroll.Value=Math.Min(top,Math.Max(0,height-Height));
        Invalidate();
    }
    protected override void OnResize(EventArgs e){
        base.OnResize(e);
        if(scale>0)ResizeRange(scroll.Value);
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        scroll.Value=Math.Max(0,Math.Min(scroll.Maximum-scroll.LargeChange+1,scroll.Value-e.Delta*Pitch/120));
    }
    Rectangle Card(int i){
        int c=i%columns,g=Px(Gap);
        return new Rectangle(g+c*Area/columns,g+i/columns*Pitch-scroll.Value,(c+1)*Area/columns-c*Area/columns-g,Pitch-g);
    }
    IEnumerable<int> VisibleCards(){
        for(int i=scroll.Value/Pitch*columns;i<rows.Count && i/columns*Pitch<scroll.Value+Height;i++)yield return i;
    }
    protected override void OnPaint(PaintEventArgs e){
        if(Area<=0||Height<=0)return;
        if(!draw.Paint(e.Graphics,ClientRectangle,Render))Invalidate();
    }
    string Title(Entry item){
        return item.Font.Family+(styles?"  "+item.Font.Style:item.Count>1?"  ("+item.Count+")":"");
    }
    Rectangle NameBox(Rectangle r,bool upper){
        return new Rectangle(r.X+Px(13),r.Y+Px(upper?8:34),
            r.Width-Px(26)-(upper?Px(25):0),Px(upper?25:21));
    }
    void Render(){
        draw.Rect(0,0,Width,Height,0xf0f3f7);
        foreach(int i in VisibleCards()){
            Entry item=rows[i];Face f=item.Font;
            Rectangle r=Card(i);
            int x=r.X+Px(13),y=r.Y,w=r.Width-Px(26);
            draw.Rect(r.X,r.Y,r.Width,r.Height,0xdce3eb);
            draw.Rect(r.X+1,r.Y+1,r.Width-2,r.Height-2,0xffffff);
            Rectangle upper=NameBox(r,true),lower=NameBox(r,false);
            draw.Text(Title(item),upper.X,upper.Y,upper.Width,upper.Height,16*scale,0x182941);
            Rectangle star=Star(r);
            int sx=star.Left+Px(5);
            bool full=item.Stars==item.Members.Length;
            draw.Text(full?"★":"☆",sx,star.Top,Px(28),star.Height,21*scale,full?0xd48a00:0x78899e);
            if(!full && item.Stars>0)
                draw.Text("★",sx,star.Top,Px(11),star.Height,21*scale,0xd48a00);
            draw.Text(f.InternalName,lower.X,lower.Y,lower.Width,lower.Height,13*scale,0x176d79);
            if(w>0)draw.Rect(x,y+Px(60),w,1,0xe5eaf0);
            if(sample.Length==0)draw.Text(f.Credits,x,y+Px(69),w,Px(89),13*scale,0x45566a,null,true);
            else draw.Text(sample,x,y+Px(69),w,Px(89),SampleSize*scale,0x14263b,f,true);
        }
    }
    public event Action<string> Notify;
    void CopyName(string name){
        try{Clipboard.SetText(name);}
        catch(ExternalException){Notify("クリップボードを使用できません。");return;}
        Notify(name+" をコピーしました");
    }
    enum Target { None, Star, Family, Internal }
    Target Hit(int index,Point point){
        Rectangle card=Card(index);
        if(!card.Contains(point))return Target.None;
        if(Star(card).Contains(point))return StarClicked==null?Target.None:Target.Star;
        Entry item=rows[index];
        bool upper=point.Y-card.Top<Px(33);
        string name=upper?item.Font.Family:item.Font.InternalName;
        if(!draw.OnText(name,NameBox(card,upper),(upper?16:13)*scale,point,Px(6),Px(3)))return Target.None;
        return upper?Target.Family:Target.Internal;
    }
    void RefreshPointer(){
        if(IsHandleCreated)UpdatePointer(PointToClient(MousePosition));
    }
    void UpdatePointer(Point point){
        bool hand=VisibleCards().Any(i=>Hit(i,point)!=Target.None);
        Cursor=hand?Cursors.Hand:Cursors.Default;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        UpdatePointer(e.Location);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        Focus();
        foreach(int i in VisibleCards()){
            Rectangle r=Card(i);
            if(!r.Contains(e.Location))continue;
            Target target=Hit(i,e.Location);
            Face f=rows[i].Font;
            if(e.Button==MouseButtons.Left){
                if(target==Target.Star)StarClicked(rows[i]);
                else if(target==Target.Family)CopyName(f.Family);
                else if(target==Target.Internal)CopyName(f.InternalName);
            }else if(e.Button==MouseButtons.Right){
                var menu=new ContextMenuStrip();
                string[] labels={"ファミリー名","英語名","フルネーム","PostScript 名","Typographic Family 名"};
                string[] names={f.Family,f.English,f.Full,f.Post,f.Typographic};
                for(int j=0;j<names.Length;j++){
                    string value=names[j];
                    if(!String.IsNullOrWhiteSpace(value))menu.Items.Add(labels[j]+" をコピー",null,delegate{CopyName(value);});
                }
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("詳細を表示",null,delegate{
                    using(var dialog=new Form{Text=f.InternalName,Size=new Size(Px(620),Px(460)),StartPosition=FormStartPosition.CenterParent}){
                        dialog.Controls.Add(new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=f.ToString(),Font=Font});
                        dialog.ShowDialog(this);
                    }
                });
                menu.Closed+=delegate{menu.Dispose();};
                menu.Show(this,e.Location);
            }
            return;
        }
    }
}

class Toast : Label {
    readonly Timer timer=new Timer{Interval=16};
    readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
    public Toast(){
        Visible=false;
        Height=42;
        BackColor=Color.FromArgb(20,91,102);
        ForeColor=Color.White;
        TextAlign=ContentAlignment.MiddleCenter;
        AutoEllipsis=true;
        UseMnemonic=false;
        timer.Tick+=delegate{Position(clock.ElapsedMilliseconds);};
    }
    public void ShowMessage(string message){
        Text=message;
        Width=Math.Min(Parent.ClientSize.Width-20,TextRenderer.MeasureText(message,Font).Width+48);
        clock.Restart();
        Position(0);
        BringToFront();
        Visible=true;
        timer.Start();
    }
    internal void Position(long elapsed){
        if(elapsed>=2400){
            timer.Stop();Visible=false;return;
        }
        double progress=Math.Min(1,Math.Min(elapsed,2400-elapsed)/200.0);
        Location=new Point((Parent.ClientSize.Width-Width)/2,
            8-(int)((Height+8)*(1-progress)*(1-progress)));
    }
    protected override void WndProc(ref Message m){
        // HTTRANSPARENT lets clicks reach controls underneath.
        if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing){
        if(disposing)timer.Dispose();
        base.Dispose(disposing);
    }
}

class FilterBox : TextBox {
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
        if(keyData!=Keys.Escape)return base.ProcessCmdKey(ref msg,keyData);
        Clear();
        return true;
    }
}

class App : Form {
    readonly Toast toast=new Toast();
    readonly FilterBox filter=new FilterBox{AccessibleName="フィルタ",Width=240,Anchor=AnchorStyles.Left};
    readonly CheckBox favorites=new CheckBox{Text="お気に入り",AutoSize=true};
    readonly string savePath;
    internal System.Diagnostics.ProcessStartInfo FavoritesFolderStartInfo(){
        string folder=Path.GetDirectoryName(savePath);
        Directory.CreateDirectory(folder);
        string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
        string arguments=File.Exists(savePath)?"/select,\""+savePath+"\"":"\""+folder+"\"";
        return new System.Diagnostics.ProcessStartInfo(explorer,arguments){UseShellExecute=false};
    }
    void OpenFavoritesFolder(object sender,LinkLabelLinkClickedEventArgs args){
        try{
            using(var process=System.Diagnostics.Process.Start(FavoritesFolderStartInfo())){}
        }catch(Exception ex){
            MessageBox.Show(this,ex.Message,"お気に入りフォルダを開けません");
        }
    }
    HashSet<string> saved=new HashSet<string>(StringComparer.Ordinal);
    ILookup<string,Face> families;
    static string Id(Face f){
        return String.Join("\t",f.English,f.Style,f.Post,f.Weight,f.Stretch,f.Slant);
    }
    void Toggle(Entry entry){
        var next=new HashSet<string>(saved,StringComparer.Ordinal);
        foreach(var f in entry.Members){
            if(entry.Stars==entry.Members.Length)next.Remove(Id(f));
            else next.Add(Id(f));
        }
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            string temp=savePath+".tmp";
            File.WriteAllLines(temp,next);
            if(File.Exists(savePath))File.Replace(temp,savePath,null);
            else File.Move(temp,savePath);
            saved=next;
        }catch(Exception ex){
            MessageBox.Show(this,ex.Message,"お気に入りを保存できません");return;
        }
        string name=entry.Font.Family+(styles.Checked?" "+entry.Font.Style:"");
        toast.ShowMessage(name+(entry.Stars==entry.Members.Length?" をお気に入りから解除しました":" をお気に入りに追加しました"));
        RefreshList(null,null);
    }
    // Set to false to remove the selector and keep family mode.
    static readonly bool ShowModes=true;
    readonly CheckBox system=new CheckBox{Text="システム",Checked=true,AutoSize=true};
    readonly CheckBox user=new CheckBox{Text="ユーザー",Checked=true,AutoSize=true};
    readonly RadioButton styles=new RadioButton{Text="スタイル別",AutoSize=true};
    readonly NumericUpDown columns=new NumericUpDown{Minimum=1,Maximum=8,Value=3,Width=56};
    readonly Label status=new Label{AutoSize=true,Text="読み込み中…"};
    readonly Label resultCount=new Label{AutoSize=true,Anchor=AnchorStyles.Right,Margin=new Padding(0,0,14,0),ForeColor=SystemColors.WindowText};
    readonly Label helpTip=new Label{AutoSize=true,Visible=false,BackColor=SystemColors.Info,
        ForeColor=SystemColors.InfoText,BorderStyle=BorderStyle.FixedSingle,Padding=new Padding(8,5,8,5),
        AccessibleRole=AccessibleRole.ToolTip};
    Control Heading(string title,string description){
        var row=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
            WrapContents=false,Margin=new Padding(3,16,3,6)};
        var help=new Label{Text="?",Width=20,Height=20,TextAlign=ContentAlignment.MiddleCenter,
            Margin=new Padding(5,0,0,0),Cursor=Cursors.Help,AccessibleName=title+"の説明",AccessibleDescription=description};
        help.Paint+=delegate(object sender,PaintEventArgs e){
            e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int d=Math.Min(help.Width,help.Height)-3;
            using(var pen=new Pen(help.ForeColor))e.Graphics.DrawEllipse(pen,1,1,d,d);
        };
        help.MouseMove+=delegate{
            if(helpTip.Visible && helpTip.Text==description)return;
            var host=helpTip.Parent;
            var point=host.PointToClient(help.PointToScreen(new Point(help.Width+6,0)));
            helpTip.MaximumSize=new Size(Math.Max(1,host.ClientSize.Width-point.X-8),0);
            helpTip.Text=description;
            helpTip.Location=point;
            helpTip.BringToFront();
            helpTip.Show();
        };
        help.MouseLeave+=delegate{helpTip.Hide();};
        row.Controls.Add(new Label{Text=title,AutoSize=true,Margin=Padding.Empty,Anchor=AnchorStyles.Left});
        row.Controls.Add(help);
        return row;
    }
    protected override void Dispose(bool disposing){
        if(disposing)delay.Dispose();
        base.Dispose(disposing);
    }
    readonly Timer delay=new Timer{Interval=100};
    readonly Grid grid;
    List<Face> all;
    int skipped;
    static Label LabelFor(string text){return new Label{Text=text,AutoSize=true,Margin=new Padding(3,16,3,6)};}
    App():this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FontViewMax","favorites.txt")){}
    internal App(string path){
        savePath=path;
        try{if(File.Exists(path))saved.UnionWith(File.ReadAllLines(path));}
        catch(Exception ex){favorites.Enabled=false;MessageBox.Show(ex.Message,"お気に入りを読み込めません");}
        Text="FontViewMax";
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font=new Font("Yu Gothic UI",10);
        AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(1160,740);MinimumSize=new Size(880,490);
        StartPosition=FormStartPosition.CenterScreen;
        using(var g=CreateGraphics())grid=new Grid(g.DpiX/96f){Dock=DockStyle.Fill};
        var sidebar=new Panel{Dock=DockStyle.Left,Width=187,Padding=new Padding(13,4,0,16),
            BackColor=Color.FromArgb(24,41,65),ForeColor=Color.White};
        var side=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        var brand=LabelFor("FontViewMax");brand.Font=new Font("Segoe UI",15,FontStyle.Bold);
        side.Controls.AddRange(new Control[]{brand,Heading("表示対象",
            "フォントのインストール範囲で絞り込みます。\n\n"+
            "システム：すべてのユーザーが利用できるフォント\n"+
            "ユーザー：現在のユーザーだけが利用できるフォント"),system,user});
        if(favorites.Enabled)grid.StarClicked+=Toggle;
        favorites.CheckedChanged+=RefreshList;
        filter.TextChanged+=RefreshList;
        grid.Notify+=toast.ShowMessage;
        if(ShowModes)side.Controls.AddRange(new Control[]{Heading("表示単位",
            "ファミリー別では、同じフォントのスタイルを1枚のカードにまとめます。\nスタイル別では、標準・太字・斜体などを1枚ずつ表示します。"),
            new RadioButton{Text="ファミリー別",Checked=true,AutoSize=true},styles});
        var folderLink=new LinkLabel{Text="お気に入りフォルダ",Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(3,0,0,8),
            LinkColor=Color.PaleTurquoise,ActiveLinkColor=Color.White,LinkBehavior=LinkBehavior.HoverUnderline};
        folderLink.LinkClicked+=OpenFavoritesFolder;
        var about=new LinkLabel{Text="バージョン情報",Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(3,0,0,0),
            LinkColor=Color.PaleTurquoise,ActiveLinkColor=Color.White,LinkBehavior=LinkBehavior.HoverUnderline};
        about.LinkClicked+=delegate{using(var dialog=new AboutDialog())dialog.ShowDialog(this);};
        sidebar.Controls.Add(side);
        sidebar.Controls.Add(folderLink);
        sidebar.Controls.Add(about);
        status.Margin=new Padding(3,16,0,0);status.ForeColor=Color.PaleTurquoise;
        side.Controls.Add(status);
        var bar=new TableLayoutPanel{Dock=DockStyle.Top,Height=60,ColumnCount=4,RowCount=1,Padding=new Padding(10,0,10,0),BackColor=Color.White};
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<2;i++)bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var input=new TextBox{Anchor=AnchorStyles.Left|AnchorStyles.Right,AccessibleName="サンプルテキスト"};
        columns.Anchor=AnchorStyles.Left;
        var sample=new Button{Text="サンプル",AutoSize=true,Anchor=AnchorStyles.Left};
        var random=new Random();
        string[] examples={
            "いろはにほへと ちりぬるを わかよたれそ つねならむ",
            "春の海 ひねもすのたり のたりかな",
            "風に揺れる木漏れ日と、青い空。","東京発 7時25分のひかり号",
            "カフェでひと休み。珈琲とチーズケーキ",
            "The quick brown fox jumps over the lazy dog.",
            "Bright stars shine over the quiet lake.",
            "Sphinx of black quartz, judge my vow!",
            "Morning light on the river, 06:35 AM","ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz 0123456789"
        };
        sample.Click+=delegate{
            string value;
            do{value=examples[random.Next(examples.Length)];}while(value==input.Text);
            input.Text=value;
        };
        bar.Controls.AddRange(new Control[]{sample,input,new Label{AutoSize=true,Text="列数",Anchor=AnchorStyles.Left},columns});
        var search=new TableLayoutPanel{Dock=DockStyle.Top,Height=44,ColumnCount=5,RowCount=1,
            Padding=new Padding(10,0,10,10),BackColor=Color.White};
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        for(int i=0;i<3;i++)search.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        favorites.Anchor=AnchorStyles.Left;
        search.Controls.Add(resultCount,0,0);
        search.Controls.Add(new Label{Text="フィルタ",AutoSize=true,Anchor=AnchorStyles.Left},1,0);
        search.Controls.Add(filter,2,0);
        search.Controls.Add(favorites,3,0);
        Controls.Add(helpTip);Controls.Add(toast);Controls.Add(grid);Controls.Add(search);Controls.Add(bar);Controls.Add(sidebar);
        Deactivate+=delegate{helpTip.Hide();};
        foreach(Control group in new Control[]{side,bar,search})
            foreach(Control control in group.Controls)
                if(control is CheckBox || control is RadioButton)control.Cursor=Cursors.Hand;
        input.TextChanged+=delegate{delay.Stop();delay.Start();};
        delay.Tick+=delegate{delay.Stop();grid.Preview(input.Text);};
        system.CheckedChanged+=RefreshList;user.CheckedChanged+=RefreshList;
        styles.CheckedChanged+=RefreshList;columns.ValueChanged+=RefreshList;
        Shown+=LoadFonts;
    }
    async void LoadFonts(object sender,EventArgs args){
        try{
            var list=await Task.Run(()=>{using(var fonts=new Fonts()){var result=fonts.Scan();skipped=fonts.Skipped;return result;}});
            if(IsDisposed)return;
            SetFonts(list);
        }catch(Exception ex){if(!IsDisposed)status.Text="取得失敗\n"+ex.Message;}
    }
    internal void SetFonts(List<Face> list){
        all=list;families=all.ToLookup(f=>f.Group,StringComparer.OrdinalIgnoreCase);
        RefreshList(null,null);
    }
    static bool Matches(Face f,string query,bool byStyle){
        Func<string,bool> has=s=>s!=null && s.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
        return has(f.Family)||has(f.English)||has(f.Typographic)||
            (byStyle && (has(f.Style)||has(f.InternalName)||has(f.Post)));
    }
    void RefreshList(object sender,EventArgs args){
        if(all==null)return;
        bool only=favorites.Checked;
        var source=only?all.Where(f=>saved.Contains(Id(f))):all;
        var list=Entry.SelectFonts(source,system.Checked,user.Checked,styles.Checked);
        var terms=filter.Text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        foreach(string term in terms)list.RemoveAll(e=>!Matches(e.Font,term,styles.Checked));
        foreach(var item in list){
            item.Members=styles.Checked?new[]{item.Font}:families[item.Font.Group].ToArray();
            item.Stars=item.Members.Count(f=>saved.Contains(Id(f)));
        }
        grid.UpdateView(list,(int)columns.Value,styles.Checked);
        resultCount.Text=list.Count+" 件を表示";
        status.Text=skipped>0?"取得不可 "+skipped+" 件":"";
    }
    [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread] static void Main(){
        try{NativeLibraries.RestrictSearch();}
        catch(System.ComponentModel.Win32Exception ex){
            MessageBox.Show("DLL の検索先を制限できないため、起動を中止します。\n"+ex.Message,"FontViewMax2");
            return;
        }
        SetProcessDPIAware();Application.EnableVisualStyles();Application.Run(new App());
    }
}
