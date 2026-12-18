using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using P=System.IntPtr;

class Drawing : Fonts {
    [DllImport("d2d1.dll")] static extern int D2D1CreateFactory(int type,ref Guid id,P options,out P factory);
    struct Props { public int type,format,alpha; public float x,y; public int usage,level; }
    struct ColorF {public float r,g,b,a;}
    struct Box {public float left,top,right,bottom;}
    delegate int Target(P o,ref Props props,out P target);
    delegate int Bind(P o,P dc,ref Rectangle bounds);
    delegate int Brush(P o,ref ColorF c,P props,out P brush);
    delegate void Fill(P o,ref Box box,P brush);
    delegate void Begin(P o);
    delegate int End(P o,P tag1,P tag2);
    delegate void Draw(P o,PointF origin,P layout,P brush,int options);
    [UnmanagedFunctionPointer(CallingConvention.StdCall,CharSet=CharSet.Unicode)]
    delegate int Format(P o,string family,P collection,int weight,int style,int stretch,float size,string locale,out P result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall,CharSet=CharSet.Unicode)]
    delegate int Layout(P o,string text,int length,P format,float width,float height,out P result);
    P d2d,target,fallback;
    readonly Dictionary<int,P> brushes=new Dictionary<int,P>();
    readonly Dictionary<Tuple<Face,string,float,float,float,bool>,P> layouts=new Dictionary<Tuple<Face,string,float,float,float,bool>,P>();
    public Drawing(){
        P f=As(factory,"0439fc60-ca44-4994-8dee-3a9af7b732ec"),builder=P.Zero;
        try{builder=Read(f,27);fallback=Read(builder,5);}
        finally{Drop(ref builder);Drop(ref f);}
        Guid id=new Guid("06152247-6f50-465a-9245-118bfd3b6007");
        Check(D2D1CreateFactory(0,ref id,P.Zero,out d2d));
    }
    void ResetTarget(){
        foreach(P p in brushes.Values)Marshal.Release(p);
        brushes.Clear();Drop(ref target);
    }
    public void Clear(){
        foreach(P p in layouts.Values)Marshal.Release(p);
        layouts.Clear();
    }
    public override void Dispose(){
        Clear();ResetTarget();Drop(ref d2d);Drop(ref fallback);base.Dispose();
    }
    public bool Paint(Graphics graphics,Rectangle bounds,Action render){
        if(target==P.Zero){
            var props=new Props{type=0,usage=0,level=0,format=87,alpha=3,x=96,y=96};
            Check(Call<Target>(d2d,16)(d2d,ref props,out target));
        }
        P dc=graphics.GetHdc();
        int hr;
        try{
            // Bounds start at (0,0), so width and height are also RECT right and bottom.
            Check(Call<Bind>(target,57)(target,dc,ref bounds));
            Call<Begin>(target,48)(target);
            try{render();}finally{hr=Call<End>(target,49)(target,P.Zero,P.Zero);}
        }finally{graphics.ReleaseHdc(dc);}
        if(hr==unchecked((int)0x8899000C)){ResetTarget();return false;}
        Check(hr);return true;
    }
    P Ink(int rgb){
        P p;
        if(!brushes.TryGetValue(rgb,out p)){
            var c=new ColorF{r=(rgb>>16)/255f,g=((rgb>>8)&255)/255f,b=(rgb&255)/255f,a=1};
            Check(Call<Brush>(target,8)(target,ref c,P.Zero,out p));brushes.Add(rgb,p);
        }
        return p;
    }
    public void Rect(float x,float y,float w,float h,int color){
        var box=new Box{left=x,top=y,right=x+w,bottom=y+h};
        Call<Fill>(target,17)(target,ref box,Ink(color));
    }
    P GetLayout(string text,float w,float h,float size,Face face,bool wrap){
        var key=Tuple.Create(face,text,w,h,size,wrap);
        P layout;
        if(!layouts.TryGetValue(key,out layout)){
            P format=P.Zero,extended=P.Zero;
            try{
                Check(Call<Format>(factory,15)(factory,face==null?"Yu Gothic UI":face.English,collection,
                    face==null?400:face.Weight,face==null?0:face.Slant,face==null?5:face.Stretch,size,"ja-jp",out format));
                Check(Call<Set>(format,5)(format,wrap?0:1));
                if(face!=null){
                    extended=As(format,"5F174B49-0D8B-4CFB-8BCA-F1CCE9D06C67");
                    Check(Call<Link>(extended,34)(extended,fallback));
                }
                Check(Call<Layout>(factory,18)(factory,text,text.Length,format,w,h,out layout));
                if(layouts.Count>=768)Clear();
                layouts.Add(key,layout);
            }finally{Drop(ref extended);Drop(ref format);}
        }
        return layout;
    }
    // IDWriteTextLayout::GetMetrics, DWRITE_TEXT_METRICS
    [StructLayout(LayoutKind.Sequential)]
    struct TextMetrics {
        public float left,top,width,widthWithSpaces,height,layoutWidth,layoutHeight;
        public int maxBidiDepth,lineCount;
    }
    delegate int GetMetrics(P layout,out TextMetrics metrics);
    public bool OnText(string text,Rectangle bounds,float size,Point point,int padX,int padY){
        if(String.IsNullOrEmpty(text)||bounds.Width<=0||!Rectangle.Inflate(bounds,padX,padY).Contains(point))return false;
        P layout=GetLayout(text,bounds.Width,bounds.Height,size,null,false);
        TextMetrics m;
        Check(Call<GetMetrics>(layout,60)(layout,out m));
        var area=new RectangleF(bounds.X+m.left,bounds.Y+m.top,m.width,m.height);
        area.Inflate(padX,padY);
        return area.Contains(point);
    }
    public void Text(string text,float x,float y,float w,float h,float size,int color,Face face=null,bool wrap=false){
        if(w<=0||h<=0||String.IsNullOrEmpty(text))return;
        P layout=GetLayout(text,w,h,size,face,wrap);
        Call<Draw>(target,28)(target,new PointF(x,y),layout,Ink(color),2);
    }
}


