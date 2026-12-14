using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

// Draw complete silhouettes first, then cut on a 16 px grid. This lets ribs,
// diagonal rails, pitch lines and roof ridges cross tile boundaries exactly.
internal static partial class XmumPixelArchitect
{
    const int Ink=0x3B2731, White=0xFFF2D9, Cream=0xF6EEDF, Stone=0xE3D4BC,
        Shade=0xBC937B, Deep=0x2E4B4E, Teal=0x47838A, Gold=0xFFD166,
        Red=0xCA4C2B, Light=0xEC6E42, Dark=0x94301D, Coral=0xF38760;
    const string Atlas="Assets/Resources/UiArt/Xmum.png", Library="Assets/Tiles/Xmum.asset";
    static Color32 RGB(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);

    sealed class Canvas
    {
        public readonly int w,h;
        public readonly Color32[] pixels;
        public Canvas(int columns,int rows)
        {
            w=16*columns; h=16*rows;
            pixels=new Color32[w*h];
        }
        public void Dot(int x,int y,int c)
        {
            if(x>=0 && y>=0 && x<w && y<h) pixels[y*w+x]=RGB(c);
        }
        public void Box(int x,int y,int width,int height,int c)
        {
            for(int j=y;j<y+height;j++)
                for(int i=x;i<x+width;i++) Dot(i,j,c);
        }
        public void Frame(int x,int y,int width,int height,int border,int fill)
        {
            Box(x,y,width,height,border);
            Box(x+1,y+1,width-2,height-2,fill);
        }
        public void Line(int x,int y,int u,int v,int c)
        {
            int steps=Math.Max(Math.Abs(u-x),Math.Abs(v-y));
            if(steps==0) { Dot(x,y,c); return; }
            for(int i=0;i<=steps;i++)
                Dot(x+Mathf.RoundToInt((u-x)*(float)i/steps),y+Mathf.RoundToInt((v-y)*(float)i/steps),c);
        }
        public void Oval(int x,int y,int a,int b,int c)
        {
            for(int j=-b;j<=b;j++)
            {
                int r=Mathf.RoundToInt(a*Mathf.Sqrt(1f-j*j/(float)(b*b)));
                Box(x-r,y+j,2*r+1,1,c);
            }
        }
    }

    sealed class AtlasBuilder
    {
        readonly List<Color32[]> cuts=new List<Color32[]>();
        readonly List<string> names=new List<string>();
        readonly Dictionary<string,int> unique=new Dictionary<string,int>();
        readonly List<(string key,int columns,int rows,int[] cells)> stamps=new List<(string,int,int,int[])>();

        public void Add(string key,Canvas art)
        {
            int cols=art.w/16, rows=art.h/16;
            var indices=new int[cols*rows];
            for(int i=0;i<indices.Length;i++)
            {
                var cut=new Color32[256];
                for(int y=0;y<16;y++)
                    Array.Copy(art.pixels,(i/cols*16+y)*art.w+i%cols*16,cut,y*16,16);
                if(!cut.Any(c=>c.a!=0)) { indices[i]=-1; continue; }
                // Exact byte equality also shares unlit portions of evening facades.
                var bytes=new byte[1024];
                for(int p=0;p<cut.Length;p++)
                {
                    bytes[p*4]=cut[p].r; bytes[p*4+1]=cut[p].g;
                    bytes[p*4+2]=cut[p].b; bytes[p*4+3]=cut[p].a;
                }
                string hash=Convert.ToBase64String(bytes);
                if(!unique.TryGetValue(hash,out int id))
                {
                    unique.Add(hash,id=cuts.Count);
                    cuts.Add(cut);
                    names.Add(key+"_"+(i%cols)+"_"+(i/cols));
                }
                indices[i]=id;
            }
            stamps.Add((key,cols,rows,indices));
        }

        // Let lit panes shine through the wash while the surrounding walls stay in shade.
        public void WindowMasks()
        {
            foreach(var night in stamps.Where(s=>s.key.EndsWith("_lit",StringComparison.Ordinal)).ToArray())
            {
                string key=night.key.Substring(0,night.key.Length-4);
                var day=stamps.First(s=>s.key==key);
                var shade=new Canvas(night.columns,night.rows);
                for(int i=0;i<night.cells.Length;i++)
                {
                    if(night.cells[i]==day.cells[i]) continue;
                    var a=cuts[day.cells[i]];
                    var b=cuts[night.cells[i]];
                    int x=i%night.columns*16,y=i/night.columns*16;
                    for(int p=0;p<256;p++)
                        if(a[p].Equals(b[p])) shade.Dot(x+p%16,y+p/16,0xFFFFFF);
                }
                Add(key+"_shade",shade);
            }
        }

        public CampusTileSet Save()
        {
            // Extrude two copies of the outer texel on each edge. Fractional
            // camera zoom must never sample a neighbour in the packed atlas.
            const int columns=64, padding=2, pitch=16+padding*2;
            int height=pitch*((cuts.Count+columns-1)/columns);
            var texture=new Texture2D(pitch*columns,height,TextureFormat.RGBA32,false);
            texture.SetPixels32(new Color32[texture.width*height]);
            var slices=new SpriteRect[cuts.Count];
            for(int i=0;i<cuts.Count;i++)
            {
                int x=i%columns*pitch+padding,y=i/columns*pitch+padding;
                for(int j=-padding;j<16+padding;j++)
                for(int k=-padding;k<16+padding;k++)
                    texture.SetPixel(x+k,y+j,cuts[i][Mathf.Clamp(j,0,15)*16+Mathf.Clamp(k,0,15)]);
                slices[i]=new SpriteRect { name=names[i],rect=new Rect(x,y,16,16),
                    spriteID=new GUID(Hash128.Compute("XMUM/"+names[i]).ToString()),
                    pivot=Vector2.one*.5f,alignment=SpriteAlignment.Center };
            }
            texture.Apply();
            File.WriteAllBytes(Atlas,texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            if(!AssetImporter.GetAtPath(Atlas)) AssetDatabase.ImportAsset(Atlas);
            var importer=(TextureImporter)AssetImporter.GetAtPath(Atlas);
            PixelAndUiAssetGenerator.Configure(importer,16);
            importer.maxTextureSize=4096;
            importer.spriteImportMode=SpriteImportMode.Multiple;
            // The generated sheet owns every slice. Migrate the old shared
            // zero IDs once, then key both Unity tables by stable stamp names.
            var factories=new SpriteDataProviderFactories();
            factories.Init();
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var ids=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            var previous=provider.GetSpriteRects();
            // Rewriting thousands of unchanged SpriteRects through the
            // serialized inspector takes much longer than painting the map.
            var geometry=previous.ToDictionary(r=>r.name);
            if(previous.Length!=slices.Length || slices.Any(s=>
                !geometry.TryGetValue(s.name,out var r) || r.spriteID!=s.spriteID ||
                r.rect!=s.rect || r.alignment!=s.alignment || r.pivot!=s.pivot))
            {
                if(previous.Select(r=>r.spriteID).Distinct().Count()!=previous.Length)
                {
                    provider.SetSpriteRects(Array.Empty<SpriteRect>());
                    ids.SetNameFileIdPairs(Array.Empty<SpriteNameFileIdPair>());
                    provider.Apply();
                }
                provider.SetSpriteRects(slices);
                ids.SetNameFileIdPairs(slices.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)).ToArray());
                provider.Apply();
            }
            importer.SaveAndReimport();
            var sprites=AssetDatabase.LoadAllAssetsAtPath(Atlas).OfType<Sprite>().ToDictionary(s=>s.name);
            if(!AssetDatabase.IsValidFolder("Assets/Tiles")) AssetDatabase.CreateFolder("Assets","Tiles");
            var set=AssetDatabase.LoadAssetAtPath<CampusTileSet>(Library);
            if(!set)
            {
                set=ScriptableObject.CreateInstance<CampusTileSet>();
                AssetDatabase.CreateAsset(set,Library);
            }
            // Preserve local file IDs for existing tiles when rebaking.
            var old=AssetDatabase.LoadAllAssetsAtPath(Library).OfType<Tile>().ToDictionary(t=>t.name);
            var tiles=new Tile[names.Count];
            for(int i=0;i<tiles.Length;i++)
            {
                string name=names[i];
                if(!old.TryGetValue(name,out var tile))
                {
                    tile=ScriptableObject.CreateInstance<Tile>();
                    tile.name=name;
                    AssetDatabase.AddObjectToAsset(tile,set);
                }
                else old.Remove(name);
                tile.sprite=sprites[name];
                tile.flags=TileFlags.None;
                tile.colliderType=Tile.ColliderType.Grid;
                EditorUtility.SetDirty(tile);
                tiles[i]=tile;
            }
            set.stamps=stamps.Select(s=>new CampusTileSet.Stamp {
                name=s.key,width=s.columns,height=s.rows,
                cells=s.cells.Select(id=>id<0?null:tiles[id]).ToArray()
            }).ToArray();
            foreach(var unused in old.Values) Object.DestroyImmediate(unused,true);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            // Resolve the persisted sub-assets before creating any scenes.
            AssetDatabase.ImportAsset(Library,ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            set=AssetDatabase.LoadAssetAtPath<CampusTileSet>(Library);
            set.RefreshIndex();
            foreach(var stamp in set.stamps)
                if(!stamp.cells.Any(tile=>tile && tile.sprite))
                    throw new InvalidOperationException("Empty XMUM stamp "+stamp.name);
            Debug.Log($"Baked {tiles.Length} distinct XMUM tiles in {stamps.Count} stamps.");
            return set;
        }
    }

    internal static CampusTileSet Bake()
    {
        var atlas=new AtlasBuilder();
        foreach(bool night in new[]{false,true})
        {
            string suffix=night?"_lit":"";
            foreach(int n in new[]{1,2,4,5}) atlas.Add("a"+n+suffix,Academic(n,night));
            for(int n=1;n<=5;n++) atlas.Add("d"+n+suffix,Residence(n,night));
            atlas.Add("acc"+suffix,Conference(night));
            atlas.Add("ly3"+suffix,LanyuanCentre(night));
            atlas.Add("ly"+suffix,Lanyuan(night));
            atlas.Add("a3"+suffix,LibraryCourt(night));
            atlas.Add("d6"+suffix,Rotunda(night));
            atlas.Add("b1"+suffix,B1(night));
            atlas.Add("cafe"+suffix,CafeTerrace(night));
        }
        atlas.Add("pavilion",Pavilion());
        atlas.Add("duck",Duck());
        atlas.Add("palm_royal",Palm());
        atlas.Add("raintree",RainTree());
        atlas.Add("woodland",Woodland());
        atlas.Add("shrub",Shrub());
        atlas.Add("gate",Gate());
        atlas.Add("sports",Sports());
        Grounds(atlas);
        atlas.WindowMasks();
        return atlas.Save();
    }
}
