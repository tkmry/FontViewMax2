using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using P = System.IntPtr;

// Windows SDK dwrite.h / dwrite_2.h. Slots include IUnknown.
class Com : IDisposable {
    protected static T Call<T>(P obj,int slot) where T:class {
        P address=Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*P.Size);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(address,typeof(T));
    }
    protected static void Check(int result){ if(result<0) Marshal.ThrowExceptionForHR(result); }
    protected static void Drop(ref P p){ if(p!=P.Zero){Marshal.Release(p);p=P.Zero;} }
    protected static P As(P p,string id){
        Guid g=new Guid(id); P q;
        Check(Marshal.QueryInterface(p,ref g,out q)); return q;
    }
    protected delegate int Get(P o,out P value);
    protected delegate int Number(P o);
    protected delegate int Set(P o,int value);
    protected delegate int Link(P o,P value);
    protected static P Read(P o,int slot){P p;Check(Call<Get>(o,slot)(o,out p));return p;}
    public virtual void Dispose(){}
}

class Face {
    public string Family,English,Style,Full,Post,Typographic,Designer,Copyright,Vendor,File;
    public int Weight,Stretch,Slant;
    public bool User;
    public string Group {get{return String.IsNullOrEmpty(Typographic)?English:Typographic;}}
    public string InternalName {get{return String.IsNullOrEmpty(Full)?English+" "+Style:Full;}}
    public string Credits {get{return "作成者　"+(Designer??"記載なし")+"\n著作権　"+(Copyright??"記載なし");}}
    public override string ToString(){
        return String.Format("ファミリー　{0}\r\n英語名　{1}\r\nスタイル　{2}\r\nフルネーム　{3}\r\nPostScript　{4}\r\nTypographic Family　{5}\r\n製造元　{6}\r\n{7}\r\n\r\n{8}",Family,English,Style,Full,Post,Typographic,Vendor,Credits.Replace("\r\n","\n").Replace("\n","\r\n"),File);
    }
}
class Entry {
    public Face Font;
    public int Count;
    public Face[] Members;
    public int Stars;
    public static List<Entry> SelectFonts(IEnumerable<Face> source,bool system,bool user,bool styles){
        var filtered=source.Where(f=>f.User?user:system).OrderBy(f=>f.Group,StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(f=>f.Weight).ThenBy(f=>f.Slant).ThenBy(f=>f.Stretch);
        if(styles)return filtered.Select(f=>new Entry{Font=f,Count=1}).ToList();
        return filtered.GroupBy(f=>f.Group,StringComparer.OrdinalIgnoreCase)
            .Select(g=>new Entry{Count=g.Count(),Font=g.OrderBy(f=>Math.Abs(f.Weight-400)+Math.Abs(f.Stretch-5)*100+f.Slant*500).First()}).ToList();
    }
}
class Fonts : Com {
    [DllImport("dwrite.dll")] static extern int DWriteCreateFactory(int type,ref Guid iid,out P result);
    protected P factory,collection;
    delegate int SystemFonts(P o,out P c,int refresh);
    delegate int Item(P o,int index,out P p);
    delegate int Info(P o,int id,out P p,out int exists);
    delegate int Find(P o,[MarshalAs(UnmanagedType.LPWStr)]string locale,out int index,out int found);
    delegate int Length(P o,int i,out int length);
    [UnmanagedFunctionPointer(CallingConvention.StdCall,CharSet=CharSet.Unicode)]
    delegate int Copy(P o,int index,StringBuilder text,int length);
    delegate int Files(P o,ref int count,P files);
    delegate int Key(P o,out P key,out int size);
    delegate int PathLength(P o,P key,int size,out int length);
    [UnmanagedFunctionPointer(CallingConvention.StdCall,CharSet=CharSet.Unicode)]
    delegate int FilePath(P o,P key,int size,StringBuilder path,int length);
    public Fonts(){
        Guid iid=new Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");
        Check(DWriteCreateFactory(0,ref iid,out factory));
        Check(Call<SystemFonts>(factory,3)(factory,out collection,0));
    }
    public override void Dispose(){Drop(ref collection);Drop(ref factory);}
    static string Name(P strings,string locale){
        int i,found,n;
        Check(Call<Find>(strings,4)(strings,locale,out i,out found));
        if(found==0 && locale!="en-us")return Name(strings,"en-us");
        if(found==0)i=0;
        Check(Call<Length>(strings,7)(strings,i,out n));
        var b=new StringBuilder(n+1);
        Check(Call<Copy>(strings,8)(strings,i,b,n+1));
        return b.ToString().Trim();
    }
    static string Metadata(P font,int id){
        P names;int exists;
        if(Call<Info>(font,9)(font,id,out names,out exists)<0 || exists==0)return null;
        try{return Name(names,"en-us");}finally{Drop(ref names);}
    }
    static string Location(P font){
        P face=Read(font,13),file=P.Zero,loader=P.Zero,local=P.Zero,buffer=P.Zero;
        int count=0;
        try{
            var files=Call<Files>(face,4);
            Check(files(face,ref count,P.Zero));
            if(count==0)return "";
            buffer=Marshal.AllocHGlobal(count*P.Size);
            Check(files(face,ref count,buffer));
            file=Marshal.ReadIntPtr(buffer);
            for(int i=1;i<count;i++)Marshal.Release(Marshal.ReadIntPtr(buffer,i*P.Size));
            P key;int size,n;
            Check(Call<Key>(file,3)(file,out key,out size));
            loader=Read(file,4);
            local=As(loader,"b2d9f3ec-c9fe-4a11-a2ec-d86208f7c0a2");
            Check(Call<PathLength>(local,4)(local,key,size,out n));
            var b=new StringBuilder(n+1);
            Check(Call<FilePath>(local,5)(local,key,size,b,n+1));return b.ToString();
        }finally{
            if(buffer!=P.Zero)Marshal.FreeHGlobal(buffer);
            Drop(ref local);Drop(ref loader);Drop(ref file);Drop(ref face);
        }
    }
    public int Skipped;
    public List<Face> Scan(){
        var registered=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Fonts")){
            if(key!=null)foreach(string k in key.GetValueNames()){
                string path=key.GetValue(k) as string;
                if(path!=null)registered.Add(path);
            }
        }
        string profile=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)+"\\";
        var list=new List<Face>();
        int total=Call<Number>(collection,3)(collection);
        for(int i=0;i<total;i++){
            P family=P.Zero,names=P.Zero;
            try{
                Check(Call<Item>(collection,4)(collection,i,out family));
                names=Read(family,6);
                string ja=Name(names,"ja-jp"),en=Name(names,"en-us");
                int count=Call<Number>(family,4)(family);
                for(int j=0;j<count;j++){
                    P font=P.Zero,styles=P.Zero;
                    try{
                        Check(Call<Item>(family,5)(family,j,out font));
                        if(Call<Number>(font,10)(font)!=0)continue;
                        styles=Read(font,8);
                        string path=Location(font);
                        list.Add(new Face{Family=ja,English=en,Style=Name(styles,"en-us"),File=path,
                            User=registered.Contains(path)||path.StartsWith(profile,StringComparison.OrdinalIgnoreCase),
                            Weight=Call<Number>(font,4)(font),Stretch=Call<Number>(font,5)(font),Slant=Call<Number>(font,6)(font),
                            Copyright=Metadata(font,1),Designer=Metadata(font,5),Vendor=Metadata(font,4),
                            Typographic=Metadata(font,13),Full=Metadata(font,16),Post=Metadata(font,17)});
                    }catch(COMException){Skipped++;}finally{Drop(ref styles);Drop(ref font);}
                }
            }catch(COMException){Skipped++;}finally{Drop(ref names);Drop(ref family);}
        }
        return list;
    }
}

