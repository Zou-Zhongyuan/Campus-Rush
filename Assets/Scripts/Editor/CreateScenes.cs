using System;
using System.Linq;
using UnityEditor;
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
        var simulation=new DispatchSimulation();
        simulation.VerifyReferenceShifts();
        simulation.VerifyMilestoneTwo();
        VerifyCamera();
        Localization.Load();
        if(Resources.Load<TextAsset>(Localization.ResourceName).text!=System.IO.File.ReadAllText(LocalizationBake.Source))
            throw new InvalidOperationException("Runtime localization mirror is stale.");
        var testOwner=new GameObject("Isolated demo verification");
        testOwner.SetActive(false);
        try { testOwner.AddComponent<Dispatch>().VerifyDemoAndReset(); }
        finally { Object.DestroyImmediate(testOwner); }
        Debug.Log("M4 verified runtime localization, bilingual key parity, demo records and guided career reset.");
        foreach(string name in new[]{"MorningDormLoop","LunchRushLoop","GrimyLuxuryBoomBap","click","send",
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
        Debug.Log("M3 verified all 16 audio resources, route shader, delivery burst and asset credits.");
    }

    static void VerifySceneAssets()
    {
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
            }
            finally { if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true); }
        }
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
        foreach (var guid in prefabs)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            VerifyHierarchy(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
        }
        Debug.Log($"M5 verified {paths.Length} enabled scenes and {prefabs.Length} prefabs: zero missing scripts.");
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
            float scale=Mathf.Min(Screen.width/1120f,Screen.height/810f);
            Vector2 point=new Vector2(386,506);
            for(int level=0;level<3;level++)
            {
                world.BeginFrame(level,true,true);
                float full=camera.orthographicSize;
                if(Vector2.Distance(world.Project(point),point)>.05f)
                    throw new InvalidOperationException("Overview does not align with the letterboxed HUD.");
                world.BeginFrame(level,false,true);
                if(level<2 && camera.orthographicSize>=full)
                    throw new InvalidOperationException("Missing sector zoom.");
                Vector2 gui=world.Project(point);
                var pixel=new Vector3(Screen.width*.5f+(gui.x-560)*scale,
                    Screen.height*.5f-(gui.y-405)*scale,-camera.transform.position.z);
                if(Vector3.Distance(camera.ScreenToWorldPoint(pixel),CampusWorld.Position(point))>.0001f)
                    throw new InvalidOperationException("Projected HUD anchor differs from its world position.");
            }
            world.routesRoot=owner.transform;
            world.routePrefab=AssetDatabase.LoadAssetAtPath<LineRenderer>("Assets/Prefabs/RouteLine.prefab");
            world.burstPrefab=AssetDatabase.LoadAssetAtPath<ParticleSystem>(BurstPath);
            world.Segment(Vector2.zero,point,Color.white,4,3,.25f);
            world.Ring(point,.5f,true);
            world.Burst(point,8,Color.yellow,1);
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

    static GameObject SpritePrefab(string name, string art, int order, bool collider = false)
    {
        var source = new GameObject(name);
        var renderer = source.AddComponent<SpriteRenderer>();
        renderer.sprite = Art(art);
        renderer.sortingOrder = order;
        if (collider) source.AddComponent<CircleCollider2D>().radius=.27f;
        return SavePrefab(source);
    }

    static Sprite Art(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/CampusArt/" + name + ".png");
        if (!sprite) throw new InvalidOperationException("Missing sprite: " + name);
        return sprite;
    }

    static GameObject SavePrefab(GameObject source)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(source, "Assets/Prefabs/" + source.name + ".prefab");
        Object.DestroyImmediate(source);
        return prefab;
    }

    static void Place(GameObject prefab, string name, string art, Vector2 center, Vector2 size, Transform parent = null)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
        instance.name = name;
        var renderer = instance.GetComponent<SpriteRenderer>();
        renderer.sprite = Art(art);
        var bounds = renderer.sprite.bounds.size;
        instance.transform.position = CampusWorld.Position(center);
        instance.transform.localScale = new Vector3(size.x / (100 * bounds.x), size.y / (100 * bounds.y), 1);
        var collider = instance.GetComponent<BoxCollider2D>();
        if (collider) {
            collider.size = bounds;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
    }

    [MenuItem("Campus Rush/Create playable scenes")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath)) CreateBurstPrefab();
        var map = SpritePrefab("CampusMap", "full-campus", 0);
        var building = SpritePrefab("BuildingNode", "node-pad", 1, true);
        var rider = SpritePrefab("RiderUnit", "swift", 5);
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
            camera.orthographicSize = 4.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(236,229,203,255);
            camera.gameObject.AddComponent<AudioListener>();
            var world = camera.gameObject.AddComponent<CampusWorld>();
            world.riderPrefab = rider.GetComponent<SpriteRenderer>();
            world.burstPrefab=AssetDatabase.LoadAssetAtPath<ParticleSystem>(BurstPath);
            world.routePrefab = route.GetComponent<LineRenderer>();
            var buildings = new GameObject("Building Nodes").transform;
            world.ridersRoot = new GameObject("Riders").transform;
            world.routesRoot = new GameObject("Route Lines").transform;
            Place(map, "Campus Map", "full-campus", new Vector2(560,405), new Vector2(1120,810));
            void Node(string code,float x,float y)
            {
                var point=new Vector2(x*1120/1448,y*810/1086);
                Place(building,code,"node-pad",point,new Vector2(22,22),buildings);
            }
            if(path==ScenePaths[1])
            {
                Node("D6",1114,278);
                Node("D1",1188,259);
                Node("D5",1000,139);
            }
            else if(path==ScenePaths[2])
            {
                Node("Conference",190,850);
                Node("A1",392,873);
                Node("A2",520,834);
                Node("A3",650,820);
            }
            else
            {
                Node("B1",1190,550);
                Node("LY3",577,323);
                Node("LY2",418,212);
                Node("LY5",865,324);
                Node("A1",392,873);
                Node("A2",520,834);
                Node("Conference",190,850);
            }
            new GameObject("Game Session").AddComponent<GameSession>();
            if (!EditorSceneManager.SaveScene(scene,path)) throw new InvalidOperationException("Cannot save " + path);
        }
        EditorBuildSettings.scenes = ScenePaths.Select(path => new EditorBuildSettingsScene(path,true)).ToArray();
        EditorSceneManager.OpenScene(ScenePaths[0]);
    }
}
