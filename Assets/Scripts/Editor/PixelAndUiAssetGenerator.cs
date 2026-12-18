using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// All colors are authored here. Tile coordinates use a bottom-left origin.
internal static class PixelAndUiAssetGenerator
{
    const string Sheet = "Assets/Sprites/KenneyTinyCity/tilemap_packed.png";
    const string Folder = "Assets/Resources/UiArt/";
    internal static readonly string[] Couriers={"swift","cargo","cruise"};
    internal const int CourierPPU=72;

    internal static Sprite[] Bake(out CampusTileSet kit)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        Configure(importer, 16);
        importer.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 0618
        importer.spritesheet = Enumerable.Range(0,132).Select(i => new SpriteMetaData {
            name = "tilemap_packed_" + i, rect = new Rect(i%12*16, (10-i/12)*16, 16,16),
            pivot = Vector2.one*.5f, alignment = (int)SpriteAlignment.Center
        }).ToArray();
#pragma warning restore 0618
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToDictionary(s=>s.name);
        if (sprites.Count!=132) throw new InvalidOperationException("Tiny City slice count");
        foreach(string art in Couriers)
        {
            var courier=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/CampusArt/"+art+".png");
            if(!courier) throw new InvalidOperationException("Missing courier "+art);
            Configure(courier,CourierPPU);
            courier.spriteImportMode=SpriteImportMode.Single;
            courier.alphaIsTransparency=true;
            courier.filterMode=FilterMode.Bilinear;
            courier.SaveAndReimport();
        }
        Directory.CreateDirectory(Folder);
        kit=XmumPixelArchitect.Bake();
        Lights();
        Interface();
        return Enumerable.Range(0,132).Select(i=>sprites["tilemap_packed_"+i]).ToArray();
    }

    internal static void Configure(TextureImporter importer,int ppu)
    {
        importer.textureType=TextureImporterType.Sprite;
        importer.spritePixelsPerUnit=ppu;
        importer.filterMode=FilterMode.Point;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        var settings=new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType=SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }

    static Color Hex(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    static void Make(string name,Func<int,int,Color> paint,int size=16,int border=0)
    {
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++) texture.SetPixel(x,y,paint(x,y));
        texture.Apply();
        string path=name=="particle-dot" ? "Assets/Resources/CampusArt/particle-dot.png" : Folder+name+".png";
        File.WriteAllBytes(path,texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        Configure(importer,border>0 ? 100 : 16);
        importer.spriteImportMode=SpriteImportMode.Single;
        importer.spriteBorder=Vector4.one*border;
        if(size>16) importer.filterMode=FilterMode.Bilinear;
        importer.SaveAndReimport();
    }

    static void Lights()
    {
        Make("glow",(x,y)=>new Color(1,.73f,.25f,.64f*Mathf.Pow(Mathf.Clamp01(1-Radius(x,y,16)/8),2)));
    }

    static float Radius(int x,int y,int size) => new Vector2(x+.5f-size/2,y+.5f-size/2).magnitude;

    static void Interface()
    {
        foreach(string shape in new[]{"card","pill","rim"})
            Make(shape,(x,y)=>{
                int radius=shape=="pill"?31:18;
                var corner=new Vector2(Mathf.Max(0,Mathf.Abs(x-31.5f)-32+radius),
                    Mathf.Max(0,Mathf.Abs(y-31.5f)-32+radius));
                float edge=radius-corner.magnitude;
                float alpha=shape=="rim"?Mathf.Clamp01(3-edge):1;
                return new Color(1,1,1,Mathf.Clamp01(edge)*alpha);
            },64,shape=="pill"?31:19);
        Make("ring",(x,y)=>new Color(1,1,1,Mathf.Clamp01(3.2f-Mathf.Abs(Radius(x,y,64)-28))),64);
        Make("particle-dot",(x,y)=>new Color(1,1,1,Mathf.Clamp01(8-Radius(x,y,16))));
        Make("coin",(x,y)=>{
            float r=Radius(x,y,16);
            if(r>7.4f) return Color.clear;
            return Hex(r>6.4f ? 0xad5627 : r>5 ? 0xffea77 : r>4 ? 0xf49a18 :
                x>6 && x<9 && y>4 && y<11 ? 0xfff9cd : 0xffc12b);
        });
        Make("star",(x,y)=>{
            float angle=Mathf.Atan2(x-31.5f,y-31.5f);
            float sector=Mathf.Repeat(angle,Mathf.PI*.4f);
            float a=Mathf.Min(sector,Mathf.PI*.4f-sector);
            return Radius(x,y,64)*(Mathf.Cos(a)+1.76f*Mathf.Sin(a))<31 ? Color.white : Color.clear;
        },64);
        Make("bolt",(x,y)=>y>=7 && x>=y-5 && x<=(y+6)/2 || y<=8 && x>=y/2+5 && x<=y+5
            ? Color.white : Color.clear);
        Make("burger",(x,y)=>{
            int dx=Mathf.Abs(2*x-15);
            if(dx>13 || y<2 || y>12 || y>=11 && dx>11-(y-11)*4) return Color.clear;
            return Hex(y==5||y==6?0x80332c:y==7?0xffde50:y==8?0x52ab4b:y==9?0xe9492f:
                y==11 && x%3==0?0xffedac:0xffae4a);
        });
        Make("rice",(x,y)=>{
            if(Radius(x,y,16)>7.5f) return Color.clear;
            if(new Vector2(x-6,y-9).magnitude<3.7f) return Hex(x>4 && x<8 && y>7 && y<11?0xffb129:0xfffbed);
            if(new Vector2(x-10,y-6).magnitude<3) return Hex(0xe3442c);
            return Hex(Radius(x,y,16)>6?0x338d58:0xffe7a6);
        });
        foreach(string drink in new[]{"coffee","boba"})
            Make(drink,(x,y)=>{
                if(y>11) return x==10||x==11 ? Hex(0xe95345):Color.clear;
                int dx=Mathf.Abs(2*x-15);
                if(y<1 || dx>(y>=10?13:y>=6?9:7)) return Color.clear;
                if(y>=10 || y==1) return Hex(0xfffbdf);
                if(drink=="boba") return Hex(y<=5 && (x+y*2)%4<2 && y%2==0 ? 0x4d2944:0xe19ecc);
                return Hex(y<4 ? 0xf4c888 : y>=7 && (x+y)%5<2 ? 0xecc494 : 0x904833);
            });
    }
}
