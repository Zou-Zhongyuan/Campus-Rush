using System;
using System.Linq;
using UnityEditor;
using UnityEngine.Tilemaps;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CreateScenes
{
    public static string[] ScenePaths => GameSession.Scenes.Select(name => "Assets/Scenes/" + name + ".unity").ToArray();

    [MenuItem("Campus Rush/Verify reference shifts")]
    public static void Verify()
    {
        VerifySceneAssets();
        VerifyVisualAssets();
        VerifyAudioSources();
        CampusTypography.Verify();
        var simulation=new DispatchSimulation();
        simulation.VerifyReferenceShifts();
        simulation.VerifyMilestoneTwo();
        VerifyV3Arcade();
        VerifyCamera();
        CampusVerification.Run();
        Localization.Load();
        if(Resources.Load<TextAsset>(Localization.ResourceName).text!=System.IO.File.ReadAllText(LocalizationBake.Source))
            throw new InvalidOperationException("Runtime localization mirror is stale.");
        var testOwner=new GameObject("Isolated demo verification");
        testOwner.SetActive(false);
        try { testOwner.AddComponent<Dispatch>().VerifyDemoAndReset(); }
        finally { Object.DestroyImmediate(testOwner); }
        Debug.Log($"Verified {Localization.Count} bilingual keys, demo records and guided career reset.");
        foreach(string name in new[]{"MorningDormLoop","LunchRushLoop","DinnerPeakLoop","FeverRushOverlay",
            "slingshot_send","coin_pop","dash_boost","bell_scatter","fever_trigger","clutch_save","perk_pick","click","send",
            "late","select","star","incoming","deliver","win","focus_on","focus_off","hazard_alert","contract_earned","countdown_tick"})
        {
            var clip=Resources.Load<AudioClip>("Audio/"+name);
            if(!clip || clip.samples<=0 || !clip.LoadAudioData() || clip.loadState!=AudioDataLoadState.Loaded)
                throw new InvalidOperationException("Invalid audio resource: "+name);
        }
        var fx=AssetDatabase.LoadAssetAtPath<ParticleSystem>(BurstPath);
        if(!fx || !fx.GetComponent<ParticleSystemRenderer>() || !Resources.Load<Shader>("RouteFlow")
            || !System.IO.File.Exists("Assets/ASSET_CREDITS.md"))
            throw new InvalidOperationException("Missing M3 feedback assets or credits.");
        foreach(string scene in ScenePaths)
            if(!AssetDatabase.GetDependencies(scene).Contains(BurstPath))
                throw new InvalidOperationException("Unbound delivery burst in "+scene);
        Debug.Log("Verified all 24 audio resources, route shader, delivery burst and asset credits.");
    }

    public static void VerifyV3Arcade() => ArcadeVerification.Run();

    static void VerifyAudioSources()
    {
        const string folder="Assets/Resources/Audio";
        var digests=System.IO.File.ReadAllLines("Tools/shift_audio.sha256")
            .Select(line=>line.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(pair=>pair[1],pair=>pair[0]);
        var paths=System.IO.Directory.GetFiles(folder,"*.wav");
        if(paths.Length!=24 || digests.Count!=24 || Resources.LoadAll<AudioClip>("Audio").Length!=24)
            throw new InvalidOperationException("Unexpected audio inventory.");
        using(var sha=System.Security.Cryptography.SHA256.Create())
        {
            foreach(string path in paths)
            {
                var bytes=sha.ComputeHash(System.IO.File.ReadAllBytes(path));
                string hash=BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
                if(!digests.TryGetValue(System.IO.Path.GetFileName(path),out string expected) || hash!=expected)
                    throw new InvalidOperationException("Audio differs from the generator manifest: "+path);
            }
        }
        Debug.Log("Verified SHA-256 of all 24 generated WAVs.");
    }

    static void VerifyVisualAssets()
    {
        foreach(string art in PixelAndUiAssetGenerator.Couriers)
        {
            var sprite=Resources.Load<Sprite>("CampusArt/"+art);
            var source=AssetImporter.GetAtPath("Assets/Resources/CampusArt/"+art+".png") as TextureImporter;
            if(!sprite || !source || sprite.rect.size!=Vector2.one*144 ||
                sprite.pixelsPerUnit!=PixelAndUiAssetGenerator.CourierPPU || !source.DoesSourceTextureHaveAlpha() ||
                source.textureType!=TextureImporterType.Sprite || source.spriteImportMode!=SpriteImportMode.Single ||
                !source.alphaIsTransparency || source.mipmapEnabled || source.filterMode!=FilterMode.Bilinear ||
                source.wrapMode!=TextureWrapMode.Clamp)
                throw new InvalidOperationException("Invalid courier sprite "+art);
            var settings=new TextureImporterSettings();
            source.ReadTextureSettings(settings);
            if(settings.spriteMeshType!=SpriteMeshType.FullRect)
                throw new InvalidOperationException("Expected full courier sprite rectangle for "+art);
        }
        var prefab=AssetDatabase.LoadAssetAtPath<SpriteRenderer>("Assets/Prefabs/RiderUnit.prefab");
        if(!prefab || prefab.sprite!=Resources.Load<Sprite>("CampusArt/swift"))
            throw new InvalidOperationException("RiderUnit must default to Naiwa.");
        Debug.Log("Verified swift, cargo and cruise sprites and RiderUnit default.");
        const string sheet="Assets/Sprites/KenneyTinyCity/tilemap_packed.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(sheet);
        var sprites=AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>().ToDictionary(s=>s.name);
        if(importer.spritePixelsPerUnit!=16 || importer.filterMode!=FilterMode.Point ||
           importer.textureCompression!=TextureImporterCompression.Uncompressed || sprites.Count!=132)
            throw new InvalidOperationException("Invalid Tiny City import settings.");
        for(int i=0;i<132;i++)
            if(sprites["tilemap_packed_"+i].rect!=new Rect(16*(i%12),16*(10-i/12),16,16))
                throw new InvalidOperationException("Wrong sprite bounds at "+i);
        foreach(var name in new[]{"RiderUnit","Pedestrian"})
        {
            var controller=AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                "Assets/Animations/"+name+".controller");
            var states=controller.layers[0].stateMachine.states.Select(s=>s.state).ToArray();
            if(!states.Select(s=>s.name).OrderBy(n=>n).SequenceEqual(new[]{"Dash","Idle","Move"}) ||
                states.Any(s=>!s.motion || !s.motion.isLooping || s.transitions.Length!=2 ||
                    s.transitions.Any(t=>t.hasExitTime || t.conditions.Length==0)))
                throw new InvalidOperationException("Invalid animation graph "+name);
        }
        Debug.Log("Verified Tiny City 12 x 11 slices, point filtering and two Idle/Move/Dash controllers.");
    }

    static void VerifySceneAssets()
    {
        var kit=AssetDatabase.LoadAssetAtPath<CampusTileSet>("Assets/Tiles/Xmum.asset");
        var tiles=kit.stamps.SelectMany(stamp=>stamp.cells).Where(tile=>tile).Distinct().ToArray();
        var ids=new System.Collections.Generic.HashSet<long>();
        foreach(var tile in tiles)
        {
            if(!tile.sprite || tile.name!=tile.sprite.name ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(tile.sprite,out string _,out long id) ||
                id==0 || !ids.Add(id))
                throw new InvalidOperationException("Unstable atlas reference for "+tile.name);
        }
        Debug.Log($"Verified {ids.Count} unique XMUM tile and sprite references.");
        var paths = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (!paths.SequenceEqual(ScenePaths))
            throw new InvalidOperationException("Enable the five Campus Rush scenes in campaign order, with MainMenu first.");

        foreach (var path in paths)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool alreadyOpen = scene.isLoaded;
            if (!alreadyOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                if (!scene.isLoaded || roots.SelectMany(root => root.GetComponentsInChildren<GameSession>(true)).Count() != 1 ||
                    roots.SelectMany(root => root.GetComponentsInChildren<CampusWorld>(true)).Count() != 1)
                    throw new InvalidOperationException("Missing or duplicate scene controllers in " + path);
                foreach (var root in roots) VerifyHierarchy(root, path);
                var world=roots.SelectMany(r=>r.GetComponentsInChildren<CampusWorld>()).Single();
                var terrain=world.terrain;
                if(!terrain || !terrain.GetComponent<Grid>() || terrain.GetComponentsInChildren<Tilemap>().Length!=5
                    || !terrain.buildings.GetComponent<TilemapCollider2D>() || terrain.city.Length!=132 || terrain.city.Any(s=>!s)
                    || !world.riderPrefab.GetComponent<Animator>().runtimeAnimatorController || !world.pedestrian)
                    throw new InvalidOperationException("Invalid pixel campus in "+path);
                if(!terrain.kit || terrain.kit["a3"].width!=9 || terrain.kit["a3"].height!=7 ||
                    terrain.kit["d6"].width!=7 || terrain.kit["d6"].height!=6)
                    throw new InvalidOperationException("Invalid XMUM kit in "+path);
                foreach(var map in terrain.GetComponentsInChildren<Tilemap>())
                {
                    int count=map.GetUsedTilesCount();
                    var assets=new TileBase[count];
                    if(count==0 || map.GetUsedTilesNonAlloc(assets)!=count || assets.Any(t=>
                        !(t is Tile tile) || !tile.sprite || tile.sprite.rect.size!=Vector2.one*16 ||
                        tile.sprite.pixelsPerUnit!=16 || tile.sprite.texture.filterMode!=FilterMode.Point ||
                        !AssetDatabase.GetAssetPath(t).StartsWith("Assets/Tiles/",StringComparison.Ordinal)))
                        throw new InvalidOperationException("Invalid serialized tiles in "+path+" / "+map.name);
                }
                string suffix=terrain.sector==2 && !terrain.diorama?"_lit":"";
                void CheckStamp(Tilemap layer,string key,Vector2Int origin)
                {
                    var art=terrain.kit[key];
                    for(int y=0;y<art.height;y++)
                    for(int x=0;x<art.width;x++)
                        if(art[x,y] && layer.GetTile(new Vector3Int(origin.x+x,origin.y+y,0))!=art[x,y])
                            throw new InvalidOperationException($"Incorrect {key} tile at {x},{y} in {path}");
                }
                var sites=CampusGridMapper.Sites;
                var active=Enumerable.Range(0,terrain.sector==2?sites.Length:4)
                    .Select(node=>CampusGridMapper.Master(terrain.sector,node)).ToHashSet();
                var pad=terrain.kit["pad"][0,0];
                for(int i=0;i<sites.Length;i++)
                {
                    var site=sites[i];
                    if(site.art==null) continue;
                    var art=terrain.kit[site.art];
                    var center=(Vector2)site.origin+new Vector2(art.width-1,art.height-1)*.5f;
                    if(Vector2.Distance(center,site.center)>.71f)
                        throw new InvalidOperationException($"Misaligned {site.art} in {path}");
                    CheckStamp(terrain.buildings,site.art+suffix,site.origin);
                    if(suffix=="_lit") CheckStamp(terrain.atmosphere,site.art+"_shade",site.origin);
                    var cell=(Vector3Int)site.pad;
                    var street=site.pad-CampusGridMapper.RoadOrigin;
                    if(terrain.roads.GetTile(cell)!=terrain.kit["streets"][street.x,street.y])
                        throw new InvalidOperationException($"Replaced street under {site.art} in {path}");
                    bool expected=!terrain.diorama && active.Contains(i);
                    if((terrain.decor.GetTile(cell)==pad)!=expected)
                        throw new InvalidOperationException($"Incorrect delivery pad at {site.pad} in {path}");
                }
                var gate=CampusGridMapper.Gate;
                var cafe=CampusGridMapper.Cafe;
                if(gate.x+2!=CampusGridMapper.Sites[19].pad.x || gate.y!=-21 ||
                    Vector2.Distance((Vector2)cafe+new Vector2(3.5f,2),CampusGridMapper.Plan(528,410))>.71f ||
                    CampusGridMapper.Bank((Vector2)cafe+new Vector2(4,0))>=0 ||
                    CampusGridMapper.Bank((Vector2)cafe+new Vector2(4,3))<=0)
                    throw new InvalidOperationException($"Check A3 south gate and lakeside cafe in {path}");
                CheckStamp(terrain.buildings,"gate",gate);
                CheckStamp(terrain.buildings,"cafe"+suffix,cafe);
                if(suffix=="_lit") CheckStamp(terrain.atmosphere,"cafe_shade",cafe);
                CheckStamp(terrain.buildings,"pavilion",CampusGridMapper.Pavilion);
                CheckStamp(terrain.decor,"duck",CampusGridMapper.Duck);
                CheckStamp(terrain.roads,"sports",CampusGridMapper.Sports);
            }
            finally { if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true); }
        }
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
        foreach (var guid in prefabs)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            VerifyHierarchy(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
        }
        Debug.Log($"Verified {paths.Length} enabled scenes and {prefabs.Length} prefabs: zero missing scripts.");
    }

    static void VerifyHierarchy(GameObject root, string path)
    {
        if (!root) throw new InvalidOperationException("Cannot load " + path);
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) != 0)
                throw new InvalidOperationException($"Missing script in {path} on {child.name}");
    }

    const string BurstPath="Assets/Prefabs/DeliveryBurstFX.prefab";
    public static void CreateBurstPrefab()
    {
        var owner=new GameObject("DeliveryBurstFX");
        var fx=owner.AddComponent<ParticleSystem>();
        fx.Stop();
        var main=fx.main;
        main.loop=false;
        main.playOnAwake=false;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=fx.emission;
        emission.enabled=false;
        var shape=fx.shape;
        shape.enabled=false;
        var size=fx.sizeOverLifetime;
        size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        var renderer=fx.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=Resources.Load<Material>("CampusArt/ParticleDot");
        renderer.sortingOrder=9;
        SavePrefab(owner);
    }

    static void VerifyCamera()
    {
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var owner=new GameObject("Framing verification");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(owner,scene);
            var camera=owner.AddComponent<Camera>();
            camera.orthographic=true;
            var world=owner.AddComponent<CampusWorld>();
            for(int level=0;level<3;level++)
            {
                world.BeginFrame(level,true,true);
                float full=camera.orthographicSize;
                world.BeginFrame(level,false,true);
                if(camera.orthographicSize>=full) throw new InvalidOperationException("Missing sector zoom");
                var point=new Vector3(7,-2,0);
                if(Vector3.Distance(camera.ScreenToWorldPoint(camera.WorldToScreenPoint(point)),point)>.001f)
                    throw new InvalidOperationException("Camera projection failed");
            }
            Vector2 target=new Vector2(6,3);
            world.routesRoot=owner.transform;
            world.routePrefab=AssetDatabase.LoadAssetAtPath<LineRenderer>("Assets/Prefabs/RouteLine.prefab");
            world.burstPrefab=AssetDatabase.LoadAssetAtPath<ParticleSystem>(BurstPath);
            world.Segment(Vector2.zero,target,Color.white,4,3,.25f);
            world.Ring(target,.5f,true);
            world.Burst(target,8,Color.yellow,1);
            world.EndFrame();
            var particles=owner.GetComponentInChildren<ParticleSystem>();
            if(!particles || particles.particleCount!=8)
                throw new InvalidOperationException("Delivery burst did not emit.");
            world.BeginFrame(0,false,true);
            world.EndFrame();
            if(particles.particleCount!=0 || owner.GetComponentsInChildren<LineRenderer>().Any(line=>line.enabled))
                throw new InvalidOperationException("Reduced motion or world feedback cleanup failed.");
            Debug.Log("Campus overview and sector HUD projection verified.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static GameObject SavePrefab(GameObject source)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(source, "Assets/Prefabs/" + source.name + ".prefab");
        Object.DestroyImmediate(source);
        return prefab;
    }

    static Tilemap Layer(Transform parent,string name,int order)
    {
        var layer=new GameObject(name).AddComponent<Tilemap>();
        layer.transform.SetParent(parent,false);
        layer.gameObject.AddComponent<TilemapRenderer>().sortingOrder=order;
        return layer;
    }

    [MenuItem("Campus Rush/Create playable scenes")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath)) CreateBurstPrefab();
        var sheet=PixelAndUiAssetGenerator.Bake(out var kit);
        string tilePath=AssetDatabase.GetAssetPath(kit);
        CourierAnimations.Bake();
        CampusTypography.Bake();
        var courier=new GameObject("RiderUnit");
        var sprite=courier.AddComponent<SpriteRenderer>();
        sprite.sortingOrder=12;
        sprite.sprite=Resources.Load<Sprite>("CampusArt/swift");
        courier.AddComponent<Animator>().runtimeAnimatorController=
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/RiderUnit.controller");
        var rider=SavePrefab(courier);
        var source = new GameObject("RouteLine");
        var line = source.AddComponent<LineRenderer>();
        line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        line.positionCount = 2;
        line.startWidth = line.endWidth = .04f;
        line.sortingOrder = 3;
        var route = SavePrefab(source);

        foreach (var path in ScenePaths)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = Vector3.back * 10;
            camera.orthographic = true;
            camera.orthographicSize = 20f;
            camera.allowMSAA = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(149,206,120,255);
            camera.gameObject.AddComponent<AudioListener>();
            var world = camera.gameObject.AddComponent<CampusWorld>();
            world.riderPrefab = rider.GetComponent<SpriteRenderer>();
            world.burstPrefab=AssetDatabase.LoadAssetAtPath<ParticleSystem>(BurstPath);
            world.routePrefab = route.GetComponent<LineRenderer>();
            world.ridersRoot = new GameObject("Riders").transform;
            world.routesRoot = new GameObject("Route Lines").transform;
            world.pedestrian=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Pedestrian.controller");
            var grid=new GameObject("Campus").AddComponent<Grid>();
            grid.transform.position=new Vector3(-.5f,-.5f);
            var terrain=world.terrain=grid.gameObject.AddComponent<CampusTerrain>();
            terrain.sector=path==ScenePaths[1]?0:path==ScenePaths[2]?1:2;
            terrain.diorama=path==ScenePaths[0];
            terrain.city=sheet;
            // Creating a new scene can unload otherwise unreferenced assets.
            terrain.kit=AssetDatabase.LoadAssetAtPath<CampusTileSet>(tilePath);
            terrain.kit.RefreshIndex();
            terrain.ground=Layer(grid.transform,"0_GroundAndLake",0);
            terrain.roads=Layer(grid.transform,"1_RoadsAndBridge",1);
            terrain.buildings=Layer(grid.transform,"2_Buildings",2);
            terrain.buildings.gameObject.AddComponent<TilemapCollider2D>();
            terrain.decor=Layer(grid.transform,"3_DecorAndTrees",3);
            terrain.atmosphere=Layer(grid.transform,"4_LightingAndAtmosphere",8);
            terrain.Paint();
            foreach(var map in terrain.GetComponentsInChildren<Tilemap>())
                Debug.Log($"Baked {map.name} unique {map.GetUsedTilesCount()} size {map.size}");
            if(terrain.GetComponentsInChildren<Tilemap>().Any(map=>map.GetUsedTilesCount()==0))
                throw new InvalidOperationException("Empty XMUM layer in "+path);
            world.BeginFrame(terrain.sector,false,true);
            new GameObject("Game Session").AddComponent<GameSession>();
            if (!EditorSceneManager.SaveScene(scene,path)) throw new InvalidOperationException("Cannot save " + path);
        }
        EditorBuildSettings.scenes = ScenePaths.Select(path => new EditorBuildSettingsScene(path,true)).ToArray();
        EditorSceneManager.OpenScene(ScenePaths[0]);
    }
}
