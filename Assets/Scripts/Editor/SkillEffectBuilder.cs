using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

// 스킬 이펙트 프리팹 세 개를 만든다 (experiments/12). Unity 기본 Particle System으로 만든다.
// 손으로 Inspector에서 만들 수도 있지만, 13에서 오버드로우를 줄이며 입자 수와 크기를 바꿔 볼 것이라
// 값을 이 파일의 상수로 두고 메뉴를 다시 누르면 같은 결과가 나오게 했다.
// 결과: Assets/Materials/FX/*.mat, Assets/Prefabs/FX/*.prefab, 각 스킬 에셋의 EffectPrefab 칸.
public static class SkillEffectBuilder
{
    private const string TextureFolder = "Assets/Textures";
    private const string MaterialFolder = "Assets/Materials/FX";
    private const string PrefabFolder = "Assets/Prefabs/FX";
    private const string SkillFolder = "Assets/Data/Skills";

    // 고리 텍스처(FX_Ring)는 밝은 띠가 가로세로 크기의 78% 지름에 있다. 고리가 스킬 반경에 닿게 크기를 이만큼 키운다.
    private const float RingBandRatio = 0.78f;

    [MenuItem("Tools/FX/Build Skill Effects")]
    public static void BuildAll()
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "FX");
        if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "FX");

        Material glow = CreateOrUpdateMaterial("FX_Glow");
        Material ring = CreateOrUpdateMaterial("FX_Ring");
        Material streak = CreateOrUpdateMaterial("FX_Streak");

        // 편집 중인 씬을 건드리지 않도록 보이지 않는 미리보기 씬에서 만든다.
        scene = EditorSceneManager.NewPreviewScene();
        try
        {
            Save(BuildSpin(glow, ring), "Skill_Spin");
            Save(BuildArrowRain(streak, ring), "Skill_ArrowRain");
            Save(BuildHeal(glow, ring), "Skill_Heal");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
    }

    // 서바이벌 플레이어(메이지)의 스킬 이펙트. 실험 12 이펙트는 Battle 벤치마크의 적이 쓰므로 다시 만들지 않도록 메뉴를 나눴다.
    // 머티리얼도 새로 고치지 않고 이미 있는 것을 쓴다.
    [MenuItem("Tools/FX/Build Mage Skill Effects")]
    public static void BuildMage()
    {
        Material glow = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/FX_Glow.mat");
        Material ring = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/FX_Ring.mat");
        Material streak = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/FX_Streak.mat");

        scene = EditorSceneManager.NewPreviewScene();
        try
        {
            Save(BuildFrostNova(glow, ring), "Skill_FrostNova");
            Save(BuildLightning(glow, streak, ring), "Skill_Lightning");
            Save(BuildMeteor(glow, ring), "Skill_Meteor");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
    }

    // 서리 폭발: 바깥으로 퍼지는 하늘색 냉기와, 반경까지 퍼지는 고리
    private static GameObject BuildFrostNova(Material glow, Material ring)
    {
        float radius = Skill("Skill_FrostNova").Radius;
        var root = NewRoot("FX_FrostNova");
        var shards = AddSystem(root, glow, count: 24, lifetime: 0.45f, size: 0.35f, color: new Color(0.6f, 0.9f, 1f));
        var shape = shards.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        var main = shards.main;
        main.startSpeed = 7f;

        AddGroundRing(root, ring, radius, lifetime: 0.45f, color: new Color(0.5f, 0.85f, 1f));
        return root;
    }

    // 낙뢰: 위에서 내리꽂히는 번개 줄기 몇 개와, 땅에 튀는 빛과 고리
    private static GameObject BuildLightning(Material glow, Material streak, Material ring)
    {
        float radius = Skill("Skill_Lightning").Radius;
        var root = NewRoot("FX_Lightning");
        var bolts = AddSystem(root, streak, count: 4, lifetime: 0.15f, size: 0.6f, color: new Color(1f, 1f, 0.75f));
        var shape = bolts.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.4f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.position = new Vector3(0f, 8f, 0f);
        var velocity = bolts.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.y = new ParticleSystem.MinMaxCurve(-55f);
        var renderer = bolts.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 1f;
        renderer.velocityScale = 0.12f;

        var sparks = new GameObject("Sparks");
        sparks.transform.SetParent(root.transform, false);
        var sparkSystem = AddSystem(sparks, glow, count: 12, lifetime: 0.3f, size: 0.4f, color: new Color(1f, 0.95f, 0.5f));
        var sparkMain = sparkSystem.main;
        sparkMain.startSpeed = 5f;
        sparkMain.stopAction = ParticleSystemStopAction.None; // 지우는 일은 루트가 한다

        AddGroundRing(root, ring, radius, lifetime: 0.3f, color: new Color(1f, 0.95f, 0.55f));
        return root;
    }

    // 메테오: 10m 위에서 1초 동안 떨어지는 불덩이, 땅에 닿는 순간(1초) 터지는 불꽃과 큰 고리.
    // 피해도 1초 뒤(스킬의 HitTime)에 들어가 터지는 모습과 맞는다.
    private static GameObject BuildMeteor(Material glow, Material ring)
    {
        SkillDefinition skill = Skill("Skill_Meteor");
        float impact = skill.HitTime;
        var root = NewRoot("FX_Meteor");
        var rock = AddSystem(root, glow, count: 1, lifetime: impact, size: 2.2f, color: new Color(1f, 0.55f, 0.2f));
        var shape = rock.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.01f;
        shape.position = new Vector3(0f, 10f, 0f); // 10m 위에서 시작해 impact초 뒤 땅에 닿는다
        var velocity = rock.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.y = new ParticleSystem.MinMaxCurve(-10f / impact);
        // 떨어지는 동안은 투명해지지 않게 한다 (기본 설정은 끝으로 갈수록 투명)
        var fade = rock.colorOverLifetime;
        fade.enabled = false;

        var burst = new GameObject("Explosion");
        burst.transform.SetParent(root.transform, false);
        var burstSystem = AddSystem(burst, glow, count: 40, lifetime: 0.6f, size: 0.7f, color: new Color(1f, 0.5f, 0.15f));
        var burstMain = burstSystem.main;
        burstMain.startSpeed = 9f;
        burstMain.startDelay = impact;
        burstMain.stopAction = ParticleSystemStopAction.None;

        AddGroundRing(root, ring, skill.Radius, lifetime: 0.6f, color: new Color(1f, 0.45f, 0.1f), delay: impact);
        return root;
    }

    private static Scene scene;

    private static GameObject NewRoot(string name)
    {
        var root = new GameObject(name);
        SceneManager.MoveGameObjectToScene(root, scene);
        return root;
    }

    // 회전베기: 반경까지 퍼지는 주황 고리와, 바깥으로 튀는 불꽃
    private static GameObject BuildSpin(Material glow, Material ring)
    {
        float radius = Skill("Skill_Spin").Radius;
        var root = NewRoot("FX_Spin");
        var sparks = AddSystem(root, glow, count: 16, lifetime: 0.4f, size: 0.35f, color: new Color(1f, 0.6f, 0.2f));
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;
        shape.rotation = new Vector3(90f, 0f, 0f); // 원을 바닥(XZ)에 눕힌다. 방향은 바깥쪽이다
        var main = sparks.main;
        main.startSpeed = 6f;

        AddGroundRing(root, ring, radius, lifetime: 0.4f, color: new Color(1f, 0.5f, 0.15f));
        return root;
    }

    // 화살비: 범위 안으로 떨어지는 빛줄기와, 바닥에 퍼지는 노란 고리
    private static GameObject BuildArrowRain(Material streak, Material ring)
    {
        float radius = Skill("Skill_ArrowRain").Radius;
        var root = NewRoot("FX_ArrowRain");
        var arrows = AddSystem(root, streak, count: 20, lifetime: 0.3f, size: 0.3f, color: new Color(1f, 0.95f, 0.6f));
        var shape = arrows.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.radiusThickness = 1f; // 원 안 전체에서 고르게
        shape.rotation = new Vector3(90f, 0f, 0f);
        shape.position = new Vector3(0f, 6f, 0f); // 6m 위에서 떨어진다
        var velocity = arrows.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.y = new ParticleSystem.MinMaxCurve(-20f);
        var renderer = arrows.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch; // 떨어지는 방향으로 길게 늘린다
        renderer.lengthScale = 1f;
        renderer.velocityScale = 0.08f;

        AddGroundRing(root, ring, radius, lifetime: 0.35f, color: new Color(1f, 0.9f, 0.4f));
        return root;
    }

    // 치유: 범위 안에서 위로 떠오르는 초록 빛과, 범위에 맞춘 초록 고리
    private static GameObject BuildHeal(Material glow, Material ring)
    {
        float radius = Skill("Skill_Heal").Radius;
        var root = NewRoot("FX_Heal");
        var motes = AddSystem(root, glow, count: 20, lifetime: 1f, size: 0.4f, color: new Color(0.4f, 1f, 0.5f));
        var shape = motes.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.radiusThickness = 1f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        var velocity = motes.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.y = new ParticleSystem.MinMaxCurve(2f);

        AddGroundRing(root, ring, radius, lifetime: 0.6f, color: new Color(0.3f, 1f, 0.45f));
        return root;
    }

    // 입자를 한 번에 내뿜고 사라지는 파티클 시스템. 모든 이펙트가 이 설정으로 시작한다.
    // 반복하지 않고, 끝나면 오브젝트째 지운다(Stop Action: Destroy). 루트의 시스템이 자식이 끝날 때까지 기다린다.
    private static ParticleSystem AddSystem(GameObject go, Material material, int count, float lifetime, float size, Color color)
    {
        var system = go.AddComponent<ParticleSystem>();
        var main = system.main;
        main.duration = lifetime;
        main.loop = false;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.playOnAwake = true;

        var emission = system.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        // 끝으로 갈수록 투명해진다
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return system;
    }

    // 바닥에 눕힌 고리 하나. 작게 시작해 스킬 반경까지 퍼진다. 고리가 범위를 보여 준다.
    // delay: 이만큼 기다렸다 나타난다 (메테오처럼 떨어진 뒤 퍼지는 고리).
    private static void AddGroundRing(GameObject root, Material ring, float radius, float lifetime, Color color, float delay = 0f)
    {
        var child = new GameObject("Ring");
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = new Vector3(0f, 0.05f, 0f); // 원 그림자(0.01m) 위
        child.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        var system = AddSystem(child, ring, count: 1, lifetime: lifetime, size: radius * 2f / RingBandRatio, color: color);
        var main = system.main;
        main.stopAction = ParticleSystemStopAction.None; // 지우는 일은 루트가 한다
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startDelay = delay;

        var grow = system.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1f));

        // 카메라를 보지 않고 오브젝트의 방향(눕힌 방향)을 따른다
        child.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;
    }

    // URP 파티클 셰이더, 더하기 혼합(Additive). 빛나는 이펙트에 흔히 쓰고, 그리는 순서와 상관없이 같은 결과가 나온다.
    private static Material CreateOrUpdateMaterial(string name)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }

        string texturePath = $"{TextureFolder}/{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Surface", 1f); // Transparent
        material.SetFloat("_Blend", 2f);   // Additive
        material.SetFloat("_Cull", 0f);    // 양면. 바닥에 눕힌 고리를 어느 쪽에서 봐도 보이게
        BaseShaderGUI.SetMaterialKeywords(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static SkillDefinition Skill(string name) =>
        AssetDatabase.LoadAssetAtPath<SkillDefinition>($"{SkillFolder}/{name}.asset");

    // 프리팹으로 저장하고 스킬 에셋의 이펙트 칸에 넣는다. 같은 경로면 덮어써 GUID가 유지된다.
    private static void Save(GameObject root, string skillName)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
        Object.DestroyImmediate(root);

        var skill = new SerializedObject(Skill(skillName));
        skill.FindProperty("<EffectPrefab>k__BackingField").objectReferenceValue = prefab;
        skill.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[SkillEffectBuilder] {prefab.name} → {skillName}");
    }
}
