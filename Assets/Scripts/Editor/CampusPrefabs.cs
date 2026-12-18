using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static CampusGridMapper;
using Object = UnityEngine.Object;

// Editor-only import and scene assembly. All artwork lives in the source PNGs.
// Rectangles use top-left, half-open pixel coordinates. The pad uses its own source.
internal static class CampusPrefabs
{
    const string Art="Assets/Art/Campus/";
    const string Library="Assets/Prefabs/Campus/";
    const int Ppu=18;
    static readonly string[] Layers={"0_GroundAndLake","1_RoadsAndBridge","2_Buildings",
        "3_DecorAndTrees","4_LightingAndAtmosphere"};
    static readonly Color32 Dusk=new Color32(36,32,78,82);
    static readonly Vector2 Bottom=new Vector2(.5f,0);
    static readonly Vector3 PlanScale=new Vector3(1,18f/21f,1);

    [Serializable] sealed class Inventory { public Part[] parts; }
    [Serializable] sealed class Part
    {
        public string file;
        public int x0,y0,x1,y1;
        public float ax,ay;
        public string Key => Path.GetFileNameWithoutExtension(file);
        public string Source => Art+file;
        public string PathName => Library+Name+".prefab";
        public int Site => Array.FindIndex(Sites,s=>s.art==Key);
        public bool Building => file.StartsWith("Buildings/",StringComparison.Ordinal);
        public bool Landmark => file.StartsWith("Landmarks/",StringComparison.Ordinal);
        public bool Ripple => Key.StartsWith("lake_ripple_",StringComparison.Ordinal);
        public bool Pad => Key=="delivery_pad";
        public bool Wash => Key=="daylight";
        public Vector3 Scale => Pad ? new Vector3(.51f,.51f,1) : PlanScale;
        public Vector3 Position => (Vector3)Plan(ax,ay)+(Key=="campus_ground_base"?Vector3.forward*.1f:Vector3.zero);
        public int Layer => Building?2:Wash?4:Order<=1?0:Order<=3?1:3;
        public int Order
        {
            get
            {
                switch(Key)
                {
                    case "campus_ground_base": case "furong_lake": return 0;
                    case "lake_ripple_0": case "lake_ripple_1": return 1;
                    case "campus_roads": return 2;
                    case "sports_courts": case "running_track": case "crimson_bridge": return 3;
                    case "delivery_pad": return 6;
                    case "daylight": return 8;
                    default: return Building?4:5;
                }
            }
        }
        public string Name
        {
            get
            {
                if(Building) return "Building_"+Key.ToUpperInvariant();
                if(Wash) return "CampusLight";
                string label=string.Concat(Key.Split('_').Select(t=>char.ToUpperInvariant(t[0])+t.Substring(1)));
                return Landmark && !Pad ? "Landmark_"+label : label;
            }
        }
    }

    static Part[] Parts() => JsonUtility.FromJson<Inventory>(File.ReadAllText(Art+"Placement.json")).parts;
    static void Require(bool ok,string detail)
    {
        if(!ok) throw new InvalidOperationException("Campus assembly: "+detail);
    }

    internal static void Import()
    {
        Directory.CreateDirectory(Library);
        AssetDatabase.Refresh();
        foreach(var part in Parts())
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(part.Source);
            Require(importer,part.Source);
            PixelAndUiAssetGenerator.Configure(importer,Ppu);
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;
            importer.filterMode=FilterMode.Bilinear;
            importer.maxTextureSize=2048;
            var settings=new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment=(int)SpriteAlignment.Custom;
            settings.spritePivot=Bottom;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(part.Source);
            var owner=new GameObject(part.Name);
            try
            {
                owner.transform.localScale=part.Scale;
                var renderer=owner.AddComponent<SpriteRenderer>();
                renderer.sprite=sprite;
                renderer.sortingOrder=part.Order;
                if(part.Wash) renderer.color=Day(false);
                if(part.Ripple) renderer.color=new Color(1,1,1,.18f);
                if(part.Building || part.Landmark)
                {
                    var collider=owner.AddComponent<BoxCollider2D>();
                    var size=(Vector2)sprite.bounds.size;
                    var box=BaseRect(part);
                    collider.size=Vector2.Scale(size,box.size);
                    collider.offset=Vector2.Scale(size,box.center-Vector2.right*.5f);
                    collider.isTrigger=true;
                }
                if(part.Building)
                {
                    Require(part.Site>=0,"Unknown site "+part.Key);
                    var building=owner.AddComponent<CampusBuilding>();
                    building.siteIndex=part.Site;
                    building.artKey=part.Key;
                    building.baseScale=part.Scale;
                    building.roofAnchorFraction=part.Key=="d5"?.60f:part.Key=="d1"?.32f:.55f;
                }
                Require(PrefabUtility.SaveAsPrefabAsset(owner,part.PathName),part.PathName);
            }
            finally { Object.DestroyImmediate(owner); }
        }
        var glow=new GameObject("DuskLantern");
        try
        {
            var light=glow.AddComponent<SpriteRenderer>();
            light.sprite=Resources.Load<Sprite>("UiArt/glow");
            light.sortingOrder=9;
            Require(PrefabUtility.SaveAsPrefabAsset(glow,Library+"DuskLantern.prefab"),"Lantern");
        }
        finally { Object.DestroyImmediate(glow); }
    }

    // Footings measured within the cropped image, normalized from its lower left.
    static Rect BaseRect(Part part)
    {
        switch(part.Key)
        {
            case "acc": return new Rect(.05f,.18f,.70f,.20f);
            case "a1": return new Rect(.16f,.18f,.64f,.16f);
            case "a2": return new Rect(.15f,.14f,.67f,.15f);
            case "a3": return new Rect(.09f,.04f,.72f,.13f);
            case "a4": return new Rect(.07f,.05f,.68f,.13f);
            case "a5": return new Rect(.09f,.13f,.70f,.15f);
            case "d1": case "d2": case "d3": case "d4": case "d5":
                return new Rect(.12f,.30f,.76f,.18f);
            case "crimson_bridge": return new Rect(.06f,.44f,.88f,.12f);
            case "running_track": case "sports_courts": case "delivery_pad":
                return new Rect(.08f,.08f,.84f,.84f);
            default: return new Rect(.13f,.10f,.74f,.16f);
        }
    }

    static Color32 Day(bool morning) => morning?new Color32(255,198,86,22):new Color32(255,249,200,7);
    static IEnumerable<int> Pads(CampusTerrain terrain)
    {
        if(terrain.diorama) yield break;
        for(int i=0;i<(terrain.sector==2?Sites.Length:4);i++)
        {
            int index=Master(terrain.sector,i);
            if(Sites[index].art!=null) yield return index;
        }
    }

    // Bridge balusters, café terrace, entrances, avenue and rotunda.
    static readonly Vector3[] Lamps={
        new Vector3(661,502,2),new Vector3(692,471,2),new Vector3(734,448,2),
        new Vector3(774,435,2),new Vector3(801,430,2),new Vector3(675,514,2),
        new Vector3(706,487,2),new Vector3(752,458,2),new Vector3(807,440,2),
        new Vector3(517,431,3),new Vector3(572,418,3),new Vector3(654,772,5),
        new Vector3(1115,272,4),new Vector3(580,261,4),new Vector3(1185,521,5),
        new Vector3(380,823,3),new Vector3(516,788,3),new Vector3(785,763,3),
        new Vector3(898,778,3),new Vector3(303,917,3),new Vector3(646,950,3),
        new Vector3(681,950,3),new Vector3(1060,688,3),new Vector3(1048,444,3),
        new Vector3(992,379,3),new Vector3(880,337,3),new Vector3(750,322,3),
        new Vector3(522,318,3),new Vector3(1054,241,3),new Vector3(1176,245,3)
    };

    static SpriteRenderer Place(string path,Transform parent,Vector3 position)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
        instance.transform.localPosition=position;
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        return instance.GetComponent<SpriteRenderer>();
    }

    static Vector3 PadPosition(int index,Part part) =>
        (Vector3)Sites[index].pad-Vector3.up*((part.y1-part.y0)*part.Scale.y/(2*Ppu));

    internal static void Assemble(CampusTerrain terrain)
    {
        var parents=Layers.Select(label=>new GameObject(label).transform).ToArray();
        foreach(var root in parents) root.SetParent(terrain.transform,false);
        terrain.ground=parents[0]; terrain.roads=parents[1]; terrain.buildingRoot=parents[2];
        terrain.decor=parents[3]; terrain.atmosphere=parents[4];
        terrain.buildings=new CampusBuilding[Sites.Length];
        terrain.lakeRipples=new SpriteRenderer[2];
        bool dusk=terrain.sector==2 && !terrain.diorama;
        foreach(var part in Parts())
        {
            if(part.Pad)
            {
                foreach(int index in Pads(terrain))
                {
                    var pad=Place(part.PathName,terrain.decor,PadPosition(index,part));
                    pad.name=part.Name+"_"+Sites[index].art.ToUpperInvariant();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(pad.gameObject);
                }
                continue;
            }
            var renderer=Place(part.PathName,parents[part.Layer],part.Position);
            if(part.Building) terrain.buildings[part.Site]=renderer.GetComponent<CampusBuilding>();
            if(part.Ripple) terrain.lakeRipples[part.Key.EndsWith("0")?0:1]=renderer;
            if(part.Wash)
            {
                renderer.color=dusk?Dusk:Day(terrain.sector==0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }
        if(dusk)
            foreach(var lamp in Lamps)
            {
                var light=Place(Library+"DuskLantern.prefab",terrain.atmosphere,Plan(lamp.x,lamp.y));
                light.transform.localScale=Vector3.one*lamp.z;
                PrefabUtility.RecordPrefabInstancePropertyModifications(light.transform);
            }
    }
    internal static void VerifyLibrary()
    {
        foreach(string path in new[]{"Assets/Scripts/Editor/XmumPixelArchitect.cs","Assets/Scripts/Editor/XmumBuildings.cs",
            "Assets/Scripts/Editor/XmumLandmarks.cs","Assets/Scripts/Editor/XmumGrounds.cs","Assets/Scripts/World2D/CampusTileSet.cs",
            "Assets/Resources/UiArt/Xmum.png","Assets/Tiles/Xmum.asset"})
            Require(!File.Exists(path) && !File.Exists(path+".meta"),"Obsolete asset "+path);

        var parts=Parts();
        var expected=Sites.Where(s=>s.art!=null).Select(s=>s.art).Concat(new[]{"campus_ground_base","furong_lake",
            "lake_ripple_0","lake_ripple_1","campus_roads","daylight","crimson_bridge","lakeside_cafe",
            "red_pavilion","sports_courts","running_track","delivery_pad"});
        Require(!expected.Except(parts.Select(p=>p.Key)).Any() && parts.Count(p=>p.Building)==22 &&
            parts.Count(p=>p.Key.StartsWith("woodland_"))>=2 && parts.Count(p=>p.Key.StartsWith("tree_"))>=2 &&
            parts.Select(p=>p.Key).Distinct().Count()==parts.Length &&
            Directory.GetFiles(Art,"*.png",SearchOption.AllDirectories).Length==parts.Length,"Incomplete inventory");
        foreach(var part in parts)
        {
            var importer=AssetImporter.GetAtPath(part.Source) as TextureImporter;
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(part.Source);
            // Unity may discard the constant alpha channel on the opaque paper.
            using(var png=File.OpenRead(part.Source))
            {
                png.Position=25; // PNG IHDR colour type 6 = RGBA.
                Require(png.ReadByte()==6,"Expected RGBA in "+part.Source);
            }
            Require(importer && sprite && importer.alphaIsTransparency &&
                (part.Key=="campus_ground_base" || importer.DoesSourceTextureHaveAlpha()) &&
                importer.textureType==TextureImporterType.Sprite && importer.spriteImportMode==SpriteImportMode.Single &&
                importer.filterMode==FilterMode.Bilinear && importer.wrapMode==TextureWrapMode.Clamp && !importer.mipmapEnabled &&
                importer.textureCompression==TextureImporterCompression.Uncompressed && importer.maxTextureSize==2048 &&
                sprite.pixelsPerUnit==Ppu && sprite.rect.size==new Vector2(part.x1-part.x0,part.y1-part.y0) &&
                sprite.pivot==Bottom*sprite.rect.width && part.ax==(part.x0+part.x1)*.5f && part.ay==part.y1,part.Source);
            var settings=new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            Require(settings.spriteMeshType==SpriteMeshType.FullRect,part.Source);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(part.PathName);
            Require(prefab && prefab.GetComponent<SpriteRenderer>() && prefab.GetComponent<SpriteRenderer>().sprite==sprite &&
                prefab.transform.localScale==part.Scale && prefab.GetComponent<SpriteRenderer>().sortingOrder==part.Order &&
                (!(part.Building || part.Landmark) || prefab.GetComponent<BoxCollider2D>()),part.PathName);
            if(part.Building) CheckBuilding(prefab.GetComponent<CampusBuilding>(),part);
        }
        VerifyWalks(parts.Single(p=>p.Key=="furong_lake"),parts.Single(p=>p.Key=="crimson_bridge"));
        var lamp=AssetDatabase.LoadAssetAtPath<SpriteRenderer>(Library+"DuskLantern.prefab");
        Require(lamp && lamp.sprite==Resources.Load<Sprite>("UiArt/glow") && lamp.sortingOrder==9,"DuskLantern");
        Debug.Log($"Verified {parts.Length} campus sprites and {parts.Length+1} linked prefab assets.");
    }

    // Check the actual water cutout as well as CampusVerification's analytic shore.
    static void VerifyWalks(Part lake,Part deck)
    {
        var texture=new Texture2D(2,2);
        try
        {
            Color32[] Read(Part part)
            {
                Require(texture.LoadImage(File.ReadAllBytes(part.Source)),part.Source);
                return texture.GetPixels32();
            }
            var water=Read(lake);
            var bridge=Read(deck);
            bool Opaque(Part part,Color32[] pixels,int x,int y) =>
                x>=part.x0 && x<part.x1 && y>=part.y0 && y<part.y1 &&
                pixels[(part.y1-1-y)*(part.x1-part.x0)+x-part.x0].a>=128;
            foreach(var walk in Walks)
            for(int i=1;i<walk.Length;i++)
            {
                int samples=Mathf.CeilToInt(Vector2.Distance(walk[i-1],walk[i])*42);
                for(int j=0;j<=samples;j++)
                {
                    var p=Vector2.Lerp(walk[i-1],walk[i],(float)j/samples);
                    int x=Mathf.FloorToInt(p.x*18+720), y=Mathf.FloorToInt(546-p.y*21);
                    if(Opaque(lake,water,x,y))
                        Require(walk==Bridge && Opaque(deck,bridge,x,y),$"Walker off deck at ({x},{y})");
                }
            }
            Debug.Log("Verified walker feet against lake and bridge PNG alpha.");
        }
        finally { Object.DestroyImmediate(texture); }
    }

    static void CheckBuilding(CampusBuilding b,Part part)
    {
        Require(b && b.siteIndex==part.Site && b.artKey==part.Key && b.baseScale==part.Scale &&
            b.roofAnchorFraction>0 && b.roofAnchorFraction<1 && b.GetComponent<BoxCollider2D>().enabled &&
            b.GetComponent<BoxCollider2D>().size.sqrMagnitude>0,part.Name);
    }

    internal static void VerifyScene(CampusTerrain terrain,int sceneIndex)
    {
        string path=terrain.gameObject.scene.path;
        Transform[] roots={terrain.ground,terrain.roads,terrain.buildingRoot,terrain.decor,terrain.atmosphere};
        Require(terrain.name=="Campus" && terrain.transform.childCount==5 && terrain.diorama==(sceneIndex==0) &&
            terrain.sector==(sceneIndex==1?0:sceneIndex==2?1:2) && terrain.buildings.Length==Sites.Length &&
            terrain.lakeRipples.Length==2 && !terrain.buildings[1] && terrain.buildingRoot.childCount==22 &&
            terrain.GetComponentsInChildren<CampusBuilding>(true).Length==22,path);
        for(int i=0;i<roots.Length;i++)
            Require(roots[i] && roots[i]==terrain.transform.GetChild(i) && roots[i].name==Layers[i],path+" / "+Layers[i]);

        bool dusk=sceneIndex>=3;
        var parts=Parts();
        var pads=Pads(terrain).ToArray();
        var sprites=terrain.GetComponentsInChildren<SpriteRenderer>(true);
        Require(sprites.Length==parts.Length-1+pads.Length+(dusk?Lamps.Length:0),path+" / inventory");
        foreach(var part in parts)
        {
            var instances=sprites.Where(s=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(s)==part.PathName).ToArray();
            Require(instances.Length==(part.Pad?pads.Length:1),path+" / "+part.Name);
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(part.Source);
            foreach(var s in instances)
                Require(s.sprite==sprite && s.enabled && s.gameObject.activeInHierarchy &&
                    s.transform.parent==roots[part.Layer] && s.sortingOrder==part.Order &&
                    s.transform.localScale==part.Scale && PrefabUtility.GetPrefabInstanceStatus(s)==PrefabInstanceStatus.Connected,
                    path+" / "+s.name);
            if(part.Pad)
            {
                foreach(int index in pads)
                    Require(instances.Count(p=>Vector2.Distance(p.bounds.center,Sites[index].pad)<.001f)==1,path+" / pad "+index);
                continue;
            }
            var renderer=instances.Single();
            Require(Vector2.Distance(renderer.bounds.min,Plan(part.x0,part.y1))<.001f &&
                Vector2.Distance(renderer.bounds.max,Plan(part.x1,part.y0))<.001f,path+" / registration "+part.Name);
            if(part.Ripple) Require(terrain.lakeRipples[part.Key.EndsWith("0")?0:1]==renderer,path+" / ripple");
            if(part.Wash) Require(renderer.color==(Color)(dusk?Dusk:Day(terrain.sector==0)),path+" / light");
            if(part.Building)
            {
                var building=terrain.buildings[part.Site];
                CheckBuilding(building,part);
                Require(building.gameObject==renderer.gameObject,path+" / site "+part.Site);
            }
        }
        if(dusk)
            foreach(var lamp in Lamps)
                Require(sprites.Any(s=>s.sortingOrder==9 && s.sprite==Resources.Load<Sprite>("UiArt/glow") &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(s)==Library+"DuskLantern.prefab" &&
                    s.transform.parent==terrain.atmosphere && Vector2.Distance(s.transform.position,Plan(lamp.x,lamp.y))<.001f &&
                    s.transform.localScale==Vector3.one*lamp.z),path+" / lantern");
        Debug.Log($"Verified {path}: 22 buildings, {pads.Length} pads, {sprites.Length} static instances.");
    }
}
