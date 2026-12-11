using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// One-click builder. Menu: Haunted House > 1 - Build Entire Game
/// Creates folders, sounds, animations, prefabs, materials and the 3 scenes.
/// </summary>
public static class HauntedHouseBuilder
{
    const float H = 3.2f, T = 0.4f;
    static AudioClip ambientClip, growlClip, keyClip, doorClip;
    static AnimationClip walkClip, doorOpenClip;
    static RuntimeAnimatorController monsterCtrl, doorCtrl;
    static GameObject keyPrefab, batteryPrefab, monsterPrefab, doorPrefab;

    static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), TC = new Vector2(0.5f, 1),
                            BC = new Vector2(0.5f, 0), C = new Vector2(0.5f, 0.5f);

    // ------------------------------------------------------------ MENU ITEMS
    [MenuItem("Haunted House/1 - Build Entire Game")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PlayerSettings.productName = "Haunted House - The Last Escape";
        CreateFolders();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateAudio();
        CreateAnimations();
        CreatePrefabs();

        BuildMainMenu();
        BuildGameplay();
        BuildGameOver();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Gameplay.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/GameOver.unity", true),
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        Debug.Log("Haunted House build complete! Open MainMenu scene and press Play.");
    }

    [MenuItem("Haunted House/2 - Build Windows EXE")]
    public static void BuildWindows()
    {
        Directory.CreateDirectory("Builds/HauntedHouse");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Gameplay.unity", "Assets/Scenes/GameOver.unity" },
            locationPathName = "Builds/HauntedHouse/HauntedHouse.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildPipeline.BuildPlayer(opts);
    }

    // ------------------------------------------------------------ FOLDERS
    static void CreateFolders()
    {
        foreach (string f in new[] { "Scenes", "Scripts", "Prefabs", "Materials", "Models", "Audio", "Animations", "UI", "Textures", "Editor" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f)) AssetDatabase.CreateFolder("Assets", f);
    }

    // ------------------------------------------------------------ AUDIO (generated procedurally)
    static void CreateAudio()
    {
        var rnd = new System.Random(7);
        ambientClip = MakeWav("Horror_Ambient", 16f, (t, d) =>
        {
            float lfo = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 0.25f * t);
            float s = 0.35f * Mathf.Sin(2 * Mathf.PI * 55f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * 82.5f * t) + 0.12f * Mathf.Sin(2 * Mathf.PI * 110f * t);
            s *= lfo;
            float whisper = 0.05f * Mathf.Sin(2 * Mathf.PI * 440f * t) * Mathf.Pow(Mathf.Sin(2 * Mathf.PI * 0.125f * t), 2);
            s += whisper + 0.02f * ((float)rnd.NextDouble() * 2f - 1f);
            return s * 0.8f;
        });

        float ph = 0f;
        growlClip = MakeWav("Monster_Growl", 1.8f, (t, d) =>
        {
            float f = 65f + 15f * Mathf.Sin(2 * Mathf.PI * 7f * t);
            ph += f / 22050f;
            float saw = 2f * (ph - Mathf.Floor(ph)) - 1f;
            float env = Mathf.Sqrt(Mathf.Sin(Mathf.PI * t / d));
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            return (0.6f * saw + 0.4f * noise) * env * 0.7f;
        });

        keyClip = MakeWav("Key_Collect", 0.9f, (t, d) =>
        {
            float s = Mathf.Sin(2 * Mathf.PI * 880f * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 1320f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * 1760f * t);
            float s2 = t > 0.12f ? (t - 0.12f) : 0f;
            float second = t > 0.12f ? Mathf.Sin(2 * Mathf.PI * 1320f * t) * Mathf.Exp(-5f * s2) : 0f;
            return (s * Mathf.Exp(-4f * t) * 0.35f) + second * 0.3f;
        });

        float ph2 = 0f;
        doorClip = MakeWav("Door_Open", 1.6f, (t, d) =>
        {
            float f = 140f - 70f * (t / d) + 8f * Mathf.Sin(2 * Mathf.PI * 11f * t);
            ph2 += f / 22050f;
            float saw = 2f * (ph2 - Mathf.Floor(ph2)) - 1f;
            float env = Mathf.Sin(Mathf.PI * t / d);
            float noise = (float)rnd.NextDouble() * 2f - 1f;
            return (saw * 0.5f + noise * 0.1f) * env;
        });
    }

    static AudioClip MakeWav(string name, float dur, System.Func<float, float, float> gen)
    {
        const int sr = 22050;
        int n = (int)(dur * sr);
        string assetPath = "Assets/Audio/" + name + ".wav";
        string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
        using (var fs = new FileStream(full, FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + n * 2);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(sr); w.Write(sr * 2); w.Write((short)2); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(n * 2);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float s = Mathf.Clamp(gen(t, dur), -1f, 1f);
                w.Write((short)(s * 30000));
            }
        }
        AssetDatabase.ImportAsset(assetPath);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
    }

    // ------------------------------------------------------------ ANIMATIONS
    static Keyframe K(float t, float v) { return new Keyframe(t, v); }

    static void CreateAnimations()
    {
        // 1) Monster walking
        walkClip = new AnimationClip { name = "Monster_Walk", frameRate = 30 };
        walkClip.SetCurve("Body", typeof(Transform), "localPosition.y", new AnimationCurve(K(0, 0), K(0.2f, 0.08f), K(0.4f, 0), K(0.6f, 0.08f), K(0.8f, 0)));
        walkClip.SetCurve("Body", typeof(Transform), "localEulerAnglesRaw.z", new AnimationCurve(K(0, 0), K(0.2f, 3), K(0.4f, 0), K(0.6f, -3), K(0.8f, 0)));
        walkClip.SetCurve("Body/ArmL", typeof(Transform), "localEulerAnglesRaw.x", new AnimationCurve(K(0, 35), K(0.4f, -35), K(0.8f, 35)));
        walkClip.SetCurve("Body/ArmR", typeof(Transform), "localEulerAnglesRaw.x", new AnimationCurve(K(0, -35), K(0.4f, 35), K(0.8f, -35)));
        var s1 = AnimationUtility.GetAnimationClipSettings(walkClip); s1.loopTime = true; AnimationUtility.SetAnimationClipSettings(walkClip, s1);
        SaveAsset(walkClip, "Assets/Animations/Monster_Walk.anim");

        // 2) Door opening (panel sinks into the floor)
        doorOpenClip = new AnimationClip { name = "Door_Open", frameRate = 30 };
        doorOpenClip.SetCurve("Panel", typeof(Transform), "localPosition.y", new AnimationCurve(K(0, 1.6f), K(1.5f, -1.7f)));
        SaveAsset(doorOpenClip, "Assets/Animations/Door_Open.anim");

        // Controllers
        AssetDatabase.DeleteAsset("Assets/Animations/MonsterController.controller");
        var mc = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/MonsterController.controller");
        mc.AddParameter("Walking", AnimatorControllerParameterType.Bool);
        var msm = mc.layers[0].stateMachine;
        var idle = msm.AddState("Idle");
        var walk = msm.AddState("Walk"); walk.motion = walkClip;
        msm.defaultState = idle;
        var t1 = idle.AddTransition(walk); t1.hasExitTime = false; t1.duration = 0.1f; t1.AddCondition(AnimatorConditionMode.If, 0, "Walking");
        var t2 = walk.AddTransition(idle); t2.hasExitTime = false; t2.duration = 0.1f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Walking");
        monsterCtrl = mc;

        AssetDatabase.DeleteAsset("Assets/Animations/DoorController.controller");
        var dcA = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/DoorController.controller");
        dcA.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        var dsm = dcA.layers[0].stateMachine;
        var closed = dsm.AddState("Closed");
        var opening = dsm.AddState("Opening"); opening.motion = doorOpenClip;
        dsm.defaultState = closed;
        var t3 = closed.AddTransition(opening); t3.hasExitTime = false; t3.duration = 0f; t3.AddCondition(AnimatorConditionMode.If, 0, "Open");
        doorCtrl = dcA;
    }

    static void SaveAsset(Object o, string path)
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(o, path);
    }

    // ------------------------------------------------------------ MATERIALS / PRIMITIVES
    static Shader LitShader()
    {
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;
        }
        return Shader.Find("Standard");
    }

    static Material Mat(string name, Color c, Color? emission = null)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(LitShader()); AssetDatabase.CreateAsset(m, path); }
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // ------------------------------------------------------------ PREFABS
    static void CreatePrefabs()
    {
        // ---- Monster
        var m = new GameObject("Monster");
        var cc = m.AddComponent<CharacterController>();
        cc.height = 2.2f; cc.radius = 0.4f; cc.center = new Vector3(0, 1.1f, 0);
        var body = new GameObject("Body"); body.transform.SetParent(m.transform, false);
        var skin = Mat("MonsterSkin", new Color(0.18f, 0.22f, 0.16f));
        var eyeMat = Mat("MonsterEyes", Color.red, new Color(3f, 0f, 0f));
        Prim(PrimitiveType.Capsule, "Torso", body.transform, new Vector3(0, 1.0f, 0), new Vector3(0.8f, 0.9f, 0.5f), skin, false);
        Prim(PrimitiveType.Sphere, "Head", body.transform, new Vector3(0, 2.05f, 0.05f), Vector3.one * 0.5f, skin, false);
        Prim(PrimitiveType.Sphere, "EyeL", body.transform, new Vector3(-0.1f, 2.08f, 0.25f), Vector3.one * 0.08f, eyeMat, false);
        Prim(PrimitiveType.Sphere, "EyeR", body.transform, new Vector3(0.1f, 2.08f, 0.25f), Vector3.one * 0.08f, eyeMat, false);
        Prim(PrimitiveType.Cube, "LegL", body.transform, new Vector3(-0.2f, 0.3f, 0), new Vector3(0.22f, 0.6f, 0.22f), skin, false);
        Prim(PrimitiveType.Cube, "LegR", body.transform, new Vector3(0.2f, 0.3f, 0), new Vector3(0.22f, 0.6f, 0.22f), skin, false);
        foreach (var side in new[] { "ArmL", "ArmR" })
        {
            var arm = new GameObject(side); arm.transform.SetParent(body.transform, false);
            arm.transform.localPosition = new Vector3(side == "ArmL" ? -0.55f : 0.55f, 1.6f, 0);
            Prim(PrimitiveType.Cube, "Mesh", arm.transform, new Vector3(0, -0.45f, 0), new Vector3(0.18f, 1.0f, 0.18f), skin, false);
        }
        var anim = m.AddComponent<Animator>();
        anim.runtimeAnimatorController = monsterCtrl; anim.applyRootMotion = false;
        var src = m.AddComponent<AudioSource>();
        src.playOnAwake = false; src.spatialBlend = 1f; src.maxDistance = 18f; src.rolloffMode = AudioRolloffMode.Linear;
        var ai = m.AddComponent<MonsterAI>();
        ai.animator = anim; ai.audioSource = src; ai.growlClip = growlClip;
        monsterPrefab = SavePrefab(m, "Assets/Prefabs/Monster.prefab");

        // ---- Door
        var d = new GameObject("ExitDoor");
        var panel = Prim(PrimitiveType.Cube, "Panel", d.transform, new Vector3(0, 1.6f, 0), new Vector3(0.4f, 3.2f, 3.2f),
            Mat("DoorLocked", new Color(0.45f, 0.05f, 0.05f), new Color(0.35f, 0f, 0f)));
        var dAnim = d.AddComponent<Animator>(); dAnim.runtimeAnimatorController = doorCtrl; dAnim.applyRootMotion = false;
        var dSrc = d.AddComponent<AudioSource>(); dSrc.playOnAwake = false; dSrc.spatialBlend = 1f;
        var dc = d.AddComponent<DoorController>();
        dc.animator = dAnim; dc.audioSource = dSrc; dc.openClip = doorClip;
        dc.blockingCollider = panel.GetComponent<Collider>(); dc.panelRenderer = panel.GetComponent<Renderer>();
        doorPrefab = SavePrefab(d, "Assets/Prefabs/ExitDoor.prefab");

        // ---- Key
        var k = new GameObject("Key");
        var kv = new GameObject("Visual"); kv.transform.SetParent(k.transform, false); kv.transform.localPosition = new Vector3(0, 0.9f, 0);
        var gold = Mat("KeyGold", new Color(1f, 0.8f, 0.1f), new Color(0.8f, 0.55f, 0f));
        Prim(PrimitiveType.Cube, "Shaft", kv.transform, Vector3.zero, new Vector3(0.06f, 0.45f, 0.06f), gold, false);
        var head = Prim(PrimitiveType.Cylinder, "Head", kv.transform, new Vector3(0, 0.25f, 0), new Vector3(0.22f, 0.025f, 0.22f), gold, false);
        head.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Prim(PrimitiveType.Cube, "Tooth1", kv.transform, new Vector3(0.07f, -0.15f, 0), new Vector3(0.14f, 0.05f, 0.04f), gold, false);
        Prim(PrimitiveType.Cube, "Tooth2", kv.transform, new Vector3(0.07f, -0.05f, 0), new Vector3(0.14f, 0.05f, 0.04f), gold, false);
        SetupItem(k, ItemType.Key, new Color(1f, 0.8f, 0.2f), keyClip);
        keyPrefab = SavePrefab(k, "Assets/Prefabs/Key.prefab");

        // ---- Battery
        var b = new GameObject("Battery");
        var bv = new GameObject("Visual"); bv.transform.SetParent(b.transform, false); bv.transform.localPosition = new Vector3(0, 0.9f, 0);
        Prim(PrimitiveType.Cylinder, "Cell", bv.transform, Vector3.zero, new Vector3(0.14f, 0.18f, 0.14f), Mat("BatteryGreen", new Color(0.1f, 0.7f, 0.2f), new Color(0f, 0.5f, 0.1f)), false);
        Prim(PrimitiveType.Cylinder, "Cap", bv.transform, new Vector3(0, 0.2f, 0), new Vector3(0.07f, 0.02f, 0.07f), Mat("BatteryCap", Color.gray), false);
        SetupItem(b, ItemType.Battery, new Color(0.3f, 1f, 0.4f), keyClip);
        batteryPrefab = SavePrefab(b, "Assets/Prefabs/Battery.prefab");
    }

    static void SetupItem(GameObject root, ItemType type, Color lightColor, AudioClip clip)
    {
        var sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true; sc.center = new Vector3(0, 0.9f, 0); sc.radius = 0.8f;
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var kc = root.AddComponent<KeyCollect>(); kc.type = type; kc.pickupClip = clip;
        var lg = new GameObject("Glow"); lg.transform.SetParent(root.transform, false); lg.transform.localPosition = new Vector3(0, 1.1f, 0);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = lightColor; l.range = 4f; l.intensity = 1.5f;
    }

    static GameObject SavePrefab(GameObject go, string path)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return p;
    }

    // ------------------------------------------------------------ WALL HELPERS
    static void WallAlongX(Transform p, string n, float z, float x0, float x1, float[] gaps, float gapW, Material m)
    {
        System.Array.Sort(gaps);
        float cur = x0; int i = 0;
        foreach (float gc in gaps) { XSeg(p, n + "_" + (i++), z, cur, gc - gapW / 2, m); cur = gc + gapW / 2; }
        XSeg(p, n + "_" + i, z, cur, x1, m);
    }
    static void XSeg(Transform p, string n, float z, float s, float e, Material m)
    {
        if (e - s < 0.01f) return;
        Prim(PrimitiveType.Cube, n, p, new Vector3((s + e) / 2, H / 2, z), new Vector3(e - s, H, T), m);
    }
    static void WallAlongZ(Transform p, string n, float x, float z0, float z1, float[] gaps, float gapW, Material m)
    {
        System.Array.Sort(gaps);
        float cur = z0; int i = 0;
        foreach (float gc in gaps) { ZSeg(p, n + "_" + (i++), x, cur, gc - gapW / 2, m); cur = gc + gapW / 2; }
        ZSeg(p, n + "_" + i, x, cur, z1, m);
    }
    static void ZSeg(Transform p, string n, float x, float s, float e, Material m)
    {
        if (e - s < 0.01f) return;
        Prim(PrimitiveType.Cube, n, p, new Vector3(x, H / 2, (s + e) / 2), new Vector3(T, H, e - s), m);
    }

    static Light PointLight(Transform p, string n, Vector3 pos, Color c, float intensity, float range, bool flicker)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.position = pos;
        var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        if (flicker) { var f = g.AddComponent<LightFlicker>(); f.minIntensity = intensity * 0.3f; f.maxIntensity = intensity; }
        return l;
    }

    static GameObject Place(GameObject prefab, Vector3 pos, Quaternion? rot = null)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.transform.position = pos;
        if (rot.HasValue) g.transform.rotation = rot.Value;
        return g;
    }

    // ------------------------------------------------------------ GAMEPLAY SCENE
    static void BuildGameplay()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // dark atmosphere
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.025f, 0.025f, 0.035f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.black;
        RenderSettings.fogDensity = 0.05f;

        var wallMat = Mat("WallMat", new Color(0.22f, 0.18f, 0.15f));
        var floorMat = Mat("FloorMat", new Color(0.14f, 0.09f, 0.06f));
        var ceilMat = Mat("CeilingMat", new Color(0.08f, 0.07f, 0.07f));
        var tableMat = Mat("TableMat", new Color(0.3f, 0.18f, 0.08f));
        var outMat = Mat("OutsideMat", new Color(0.2f, 0.22f, 0.25f));

        var env = new GameObject("Environment").transform;
        Prim(PrimitiveType.Cube, "Floor", env, new Vector3(0, -0.1f, 0), new Vector3(24.4f, 0.2f, 24.4f), floorMat);
        Prim(PrimitiveType.Cube, "OutsideFloor", env, new Vector3(15f, -0.1f, 0), new Vector3(6f, 0.2f, 8.4f), outMat);
        Prim(PrimitiveType.Cube, "Ceiling", env, new Vector3(0, H + 0.1f, 0), new Vector3(24.4f, 0.2f, 24.4f), ceilMat);

        var none = new float[0];
        WallAlongX(env, "Wall_South", -12f, -12.2f, 12.2f, none, 0, wallMat);
        WallAlongX(env, "Wall_North", 12f, -12.2f, 12.2f, none, 0, wallMat);
        WallAlongZ(env, "Wall_West", -12f, -12f, 12f, none, 0, wallMat);
        WallAlongZ(env, "Wall_East", 12f, -12f, 12f, new[] { 0f }, 3.2f, wallMat);          // exit gap
        WallAlongX(env, "Hall_North", 2f, -12f, 12f, new[] { -6f, 6f }, 2.4f, wallMat);     // doorways
        WallAlongX(env, "Hall_South", -2f, -12f, 12f, new[] { -6f, 6f }, 2.4f, wallMat);
        WallAlongZ(env, "Divider_North", 0f, 2f, 12f, none, 0, wallMat);
        WallAlongZ(env, "Divider_South", 0f, -12f, -2f, none, 0, wallMat);
        WallAlongZ(env, "Fence_East", 18f, -4f, 4f, none, 0, wallMat);
        WallAlongX(env, "Fence_North", 4f, 12f, 18f, none, 0, wallMat);
        WallAlongX(env, "Fence_South", -4f, 12f, 18f, none, 0, wallMat);

        // furniture (decoration)
        Prim(PrimitiveType.Cube, "Table_1", env, new Vector3(-4f, 0.4f, 10.5f), new Vector3(1.6f, 0.8f, 0.8f), tableMat);
        Prim(PrimitiveType.Cube, "Table_2", env, new Vector3(4f, 0.4f, 10.5f), new Vector3(1.6f, 0.8f, 0.8f), tableMat);
        Prim(PrimitiveType.Cube, "Table_3", env, new Vector3(-4f, 0.4f, -10.5f), new Vector3(1.6f, 0.8f, 0.8f), tableMat);
        Prim(PrimitiveType.Cube, "Table_4", env, new Vector3(4f, 0.4f, -10.5f), new Vector3(1.6f, 0.8f, 0.8f), tableMat);
        Prim(PrimitiveType.Cube, "Crate_1", env, new Vector3(-11f, 0.5f, 6f), new Vector3(1f, 1f, 1f), tableMat);
        Prim(PrimitiveType.Cube, "Crate_2", env, new Vector3(11f, 0.5f, -6f), new Vector3(1f, 1f, 1f), tableMat);

        // lights
        var lights = new GameObject("Lights").transform;
        var warm = new Color(1f, 0.55f, 0.35f);
        PointLight(lights, "Light_NW", new Vector3(-6, 2.8f, 7), warm, 0.9f, 11f, true);
        PointLight(lights, "Light_NE", new Vector3(6, 2.8f, 7), warm, 0.9f, 11f, true);
        PointLight(lights, "Light_SW", new Vector3(-6, 2.8f, -7), warm, 0.9f, 11f, false);
        PointLight(lights, "Light_SE", new Vector3(6, 2.8f, -7), warm, 0.9f, 11f, true);
        PointLight(lights, "Light_Hall1", new Vector3(-6, 2.8f, 0), warm, 0.7f, 9f, false);
        PointLight(lights, "Light_Hall2", new Vector3(6, 2.8f, 0), warm, 0.7f, 9f, true);
        PointLight(lights, "Light_Exit", new Vector3(15, 3f, 0), new Color(0.7f, 0.85f, 1f), 2.5f, 12f, false);

        // player
        var player = new GameObject("Player"); player.tag = "Player";
        player.transform.position = new Vector3(-10f, 0.05f, 0f);
        player.transform.rotation = Quaternion.Euler(0, 90, 0);
        var pcc = player.AddComponent<CharacterController>();
        pcc.height = 1.8f; pcc.radius = 0.35f; pcc.center = new Vector3(0, 0.9f, 0); pcc.stepOffset = 0.3f;
        var camGO = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener));
        camGO.tag = "MainCamera"; camGO.transform.SetParent(player.transform, false); camGO.transform.localPosition = new Vector3(0, 1.6f, 0);
        var cam = camGO.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = 0.05f; cam.fieldOfView = 70f;
        var flGO = new GameObject("Flashlight"); flGO.transform.SetParent(camGO.transform, false);
        var spot = flGO.AddComponent<Light>();
        spot.type = LightType.Spot; spot.range = 20f; spot.spotAngle = 55f; spot.intensity = 3f; spot.color = new Color(1f, 0.96f, 0.85f); spot.shadows = LightShadows.Soft;
        var fc = flGO.AddComponent<FlashlightController>(); fc.spot = spot;
        var pc = player.AddComponent<PlayerController>(); pc.cameraTransform = camGO.transform;

        // keys, batteries
        var items = new GameObject("Items").transform;
        PlaceChild(keyPrefab, items, "Key_1", new Vector3(-9f, 0, 9.5f));
        PlaceChild(keyPrefab, items, "Key_2", new Vector3(9f, 0, 9.5f));
        PlaceChild(keyPrefab, items, "Key_3", new Vector3(9f, 0, -9.5f));
        PlaceChild(batteryPrefab, items, "Battery_1", new Vector3(-9f, 0, -9f));
        PlaceChild(batteryPrefab, items, "Battery_2", new Vector3(0f, 0, 1.2f));

        // waypoints
        var wps = new GameObject("Waypoints").transform;
        foreach (var p in new[] {
            new Vector3(-9,0,0), new Vector3(-6,0,0), new Vector3(0,0,0), new Vector3(6,0,0), new Vector3(9,0,0),
            new Vector3(-6,0,7), new Vector3(6,0,7), new Vector3(-6,0,-7), new Vector3(6,0,-7),
            new Vector3(-9,0,9), new Vector3(9,0,9), new Vector3(9,0,-9), new Vector3(-9,0,-9) })
        { var w = new GameObject("WP"); w.transform.SetParent(wps, false); w.transform.position = p; }

        // monster
        var monster = Place(monsterPrefab, new Vector3(6f, 0.05f, 7f));
        var ai = monster.GetComponent<MonsterAI>(); ai.waypointRoot = wps;

        // exit door + escape zone
        Place(doorPrefab, new Vector3(12f, 0f, 0f));
        var ez = new GameObject("EscapeZone"); ez.transform.position = new Vector3(15f, 1.5f, 0f);
        var bc = ez.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(3f, 3f, 6f);
        ez.AddComponent<EscapeZone>();

        // ambient music
        var music = new GameObject("AmbientMusic");
        var ms = music.AddComponent<AudioSource>(); ms.clip = ambientClip; ms.loop = true; ms.playOnAwake = true; ms.volume = 0.5f;

        // game manager
        new GameObject("GameManager").AddComponent<GameManager>();

        BuildGameplayUI();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Gameplay.unity");
    }

    static void PlaceChild(GameObject prefab, Transform parent, string name, Vector3 pos)
    {
        var g = Place(prefab, pos); g.name = name; g.transform.SetParent(parent, true);
    }

    static void BuildGameplayUI()
    {
        var canvas = MakeCanvas("GameCanvas");
        var ui = canvas.gameObject.AddComponent<UIManager>();
        MakeEventSystem();

        var hbBg = MakeImage(canvas.transform, "HealthBar_BG", new Color(0, 0, 0, 0.6f), TL, new Vector2(30, -30), new Vector2(360, 34));
        var fill = MakeImage(hbBg.transform, "HealthBar_Fill", new Color(0.2f, 0.8f, 0.2f), Vector2.zero, Vector2.zero, Vector2.zero);
        var frt = fill.rectTransform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.pivot = new Vector2(0, 0.5f);
        frt.offsetMin = new Vector2(3, 3); frt.offsetMax = new Vector2(-3, -3);
        var hText = MakeText(hbBg.transform, "HealthText", "100", 22, TextAnchor.MiddleCenter, C, Vector2.zero, Vector2.zero);
        Stretch(hText.rectTransform);

        var keyText = MakeText(canvas.transform, "KeyText", "KEYS: 0/3", 30, TextAnchor.MiddleLeft, TL, new Vector2(30, -80), new Vector2(360, 40));
        var batText = MakeText(canvas.transform, "BatteryText", "BATTERY: 100%", 26, TextAnchor.MiddleLeft, TL, new Vector2(30, -125), new Vector2(360, 36));
        var timerText = MakeText(canvas.transform, "TimerText", "TIME 05:00", 40, TextAnchor.MiddleCenter, TC, new Vector2(0, -30), new Vector2(360, 50));
        MakeImage(canvas.transform, "Crosshair", Color.white, C, Vector2.zero, new Vector2(6, 6));
        var hint = MakeText(canvas.transform, "HintText", "", 28, TextAnchor.MiddleCenter, C, new Vector2(0, -60), new Vector2(900, 40));
        var msg = MakeText(canvas.transform, "MessageText", "", 36, TextAnchor.MiddleCenter, BC, new Vector2(0, 120), new Vector2(1500, 60));

        var flash = MakeImage(canvas.transform, "DamageFlash", new Color(0.7f, 0, 0, 0), C, Vector2.zero, Vector2.zero);
        Stretch(flash.rectTransform); flash.raycastTarget = false;

        var pauseBtn = MakeButton(canvas.transform, "PauseButton", "PAUSE (Esc)", TR, new Vector2(-30, -30), new Vector2(190, 50));
        UnityEventTools.AddPersistentListener(pauseBtn.onClick, new UnityAction(ui.TogglePause));

        var panel = MakeImage(canvas.transform, "PausePanel", new Color(0, 0, 0, 0.85f), C, Vector2.zero, Vector2.zero);
        Stretch(panel.rectTransform);
        MakeText(panel.transform, "PausedTitle", "PAUSED", 90, TextAnchor.MiddleCenter, C, new Vector2(0, 200), new Vector2(800, 120));
        var resume = MakeButton(panel.transform, "ResumeButton", "RESUME", C, new Vector2(0, 40), new Vector2(360, 70));
        var menu = MakeButton(panel.transform, "MenuButton", "MAIN MENU", C, new Vector2(0, -60), new Vector2(360, 70));
        UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(ui.TogglePause));
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(ui.GoToMenu));

        ui.healthFillImage = fill; ui.healthText = hText; ui.keyText = keyText; ui.timerText = timerText;
        ui.messageText = msg; ui.hintText = hint; ui.batteryText = batText; ui.damageFlash = flash; ui.pausePanel = panel.gameObject;
    }

    // ------------------------------------------------------------ MENU SCENES
    static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeMenuCamera();
        var canvas = MakeCanvas("MenuCanvas");
        MakeEventSystem();
        var bg = MakeImage(canvas.transform, "Background", new Color(0.03f, 0.02f, 0.02f), C, Vector2.zero, Vector2.zero);
        Stretch(bg.rectTransform);

        var mc = new GameObject("MenuController").AddComponent<MenuController>();

        var main = new GameObject("MainPanel", typeof(RectTransform)); main.transform.SetParent(canvas.transform, false);
        Stretch(main.GetComponent<RectTransform>());
        var title = MakeText(main.transform, "Title", "HAUNTED HOUSE\nTHE LAST ESCAPE", 80, TextAnchor.MiddleCenter, C, new Vector2(0, 230), new Vector2(1600, 260));
        title.color = new Color(0.75f, 0.05f, 0.05f);
        MakeText(main.transform, "Subtitle", "A 3D First-Person Horror Escape", 32, TextAnchor.MiddleCenter, C, new Vector2(0, 80), new Vector2(1000, 50));
        var play = MakeButton(main.transform, "PlayButton", "PLAY", C, new Vector2(0, -20), new Vector2(380, 70));
        var instr = MakeButton(main.transform, "InstructionsButton", "INSTRUCTIONS", C, new Vector2(0, -120), new Vector2(380, 70));
        var quit = MakeButton(main.transform, "ExitButton", "EXIT", C, new Vector2(0, -220), new Vector2(380, 70));

        var ip = MakeImage(canvas.transform, "InstructionsPanel", new Color(0.03f, 0.02f, 0.02f, 1f), C, Vector2.zero, Vector2.zero);
        Stretch(ip.rectTransform);
        MakeText(ip.transform, "InstructionsText",
            "OBJECTIVE\nFind 3 keys hidden in the house, unlock the exit door and escape\nbefore the monster catches you or time runs out.\n\n" +
            "CONTROLS\nW A S D  -  Move          Shift  -  Run\nMouse  -  Look around          E  -  Open exit door\nF  -  Flashlight on/off          Esc  -  Pause\n\n" +
            "TIP: Collect batteries to keep your flashlight alive!",
            34, TextAnchor.MiddleCenter, C, new Vector2(0, 60), new Vector2(1500, 650));
        var back = MakeButton(ip.transform, "BackButton", "BACK", C, new Vector2(0, -330), new Vector2(300, 70));

        mc.mainPanel = main; mc.instructionsPanel = ip.gameObject;
        UnityEventTools.AddPersistentListener(play.onClick, new UnityAction(mc.Play));
        UnityEventTools.AddPersistentListener(instr.onClick, new UnityAction(mc.ShowInstructions));
        UnityEventTools.AddPersistentListener(quit.onClick, new UnityAction(mc.QuitGame));
        UnityEventTools.AddPersistentListener(back.onClick, new UnityAction(mc.HideInstructions));

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
    }

    static void BuildGameOver()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MakeMenuCamera();
        var canvas = MakeCanvas("GameOverCanvas");
        MakeEventSystem();
        var bg = MakeImage(canvas.transform, "Background", new Color(0.03f, 0.02f, 0.02f), C, Vector2.zero, Vector2.zero);
        Stretch(bg.rectTransform);
        var mc = new GameObject("MenuController").AddComponent<MenuController>();

        mc.resultText = MakeText(canvas.transform, "ResultText", "GAME OVER", 110, TextAnchor.MiddleCenter, C, new Vector2(0, 230), new Vector2(1500, 160));
        mc.scoreText = MakeText(canvas.transform, "ScoreText", "FINAL SCORE: 0", 54, TextAnchor.MiddleCenter, C, new Vector2(0, 90), new Vector2(1200, 80));
        mc.detailText = MakeText(canvas.transform, "DetailText", "", 32, TextAnchor.MiddleCenter, C, new Vector2(0, -10), new Vector2(1200, 100));
        var restart = MakeButton(canvas.transform, "RestartButton", "RESTART", C, new Vector2(0, -140), new Vector2(380, 70));
        var menu = MakeButton(canvas.transform, "MainMenuButton", "MAIN MENU", C, new Vector2(0, -240), new Vector2(380, 70));
        UnityEventTools.AddPersistentListener(restart.onClick, new UnityAction(mc.Restart));
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(mc.LoadMainMenu));

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/GameOver.unity");
    }

    // ------------------------------------------------------------ UI HELPERS
    static void MakeMenuCamera()
    {
        var g = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); g.tag = "MainCamera";
        var c = g.GetComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
    }

    static Canvas MakeCanvas(string name)
    {
        var g = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = g.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        var s = g.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
        return c;
    }

    static void MakeEventSystem()
    {
        var g = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
        var m = g.AddComponent<InputSystemUIInputModule>();
        m.AssignDefaultActions();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void PlaceRect(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static Font UiFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    static Image MakeImage(Transform parent, string name, Color col, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        PlaceRect(g.GetComponent<RectTransform>(), anchor, pos, size);
        var i = g.GetComponent<Image>(); i.color = col;
        return i;
    }

    static Text MakeText(Transform parent, string name, string s, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 sz)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Text));
        g.transform.SetParent(parent, false);
        PlaceRect(g.GetComponent<RectTransform>(), anchor, pos, sz);
        var t = g.GetComponent<Text>();
        t.font = UiFont(); t.text = s; t.fontSize = size; t.alignment = align; t.color = Color.white; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var img = MakeImage(parent, name, new Color(0.3f, 0.06f, 0.06f, 1f), anchor, pos, size);
        var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
        var t = MakeText(img.transform, "Label", label, 30, TextAnchor.MiddleCenter, C, Vector2.zero, Vector2.zero);
        Stretch(t.rectTransform);
        return b;
    }
}
