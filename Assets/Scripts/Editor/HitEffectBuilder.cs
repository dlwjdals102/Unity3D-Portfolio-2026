using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 서바이벌의 맞은 자리 불꽃 프리팹(FX_Hit)을 만든다 (19-2). 값은 비교 그림에서 고른 'D 둥근 섬광 + 조각'과 같다.
// 스킬 이펙트(SkillEffectBuilder)와 달리 한 번 터지고 사라지는 프리팹이 아니라, 씬에 하나 두고 계속 뿌리는 파티클 둘이다.
// 머티리얼은 메이지 스킬과 같은 '적 위에 그리는' 것(FX_Glow_OnTop)을 그대로 쓴다. 벤치마크 머티리얼은 건드리지 않는다.
public static class HitEffectBuilder
{
    private const string PrefabPath = "Assets/Prefabs/FX/FX_Hit.prefab";
    private const string GlowMaterialPath = "Assets/Materials/FX/FX_Glow_OnTop.mat";

    [MenuItem("Tools/FX/Build Hit Effects")]
    public static void Build()
    {
        var glow = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);

        // 편집 중인 씬을 건드리지 않도록 보이지 않는 미리보기 씬에서 만든다.
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("FX_Hit");
            SceneManager_Move(root, scene);

            // 둥근 섬광: 맞은 자리에 하나, 짧게 밝았다가 작아지며 사라진다. 1보다 큰 색은 더하기 혼합에서 더 밝게 보인다.
            ParticleSystem flash = AddEmitter(root, "Flash", glow, new Color(3f, 2.8f, 2.2f), size: 1.9f, speedMin: 0f, speedMax: 0f, lifetime: 0.14f, maxParticles: 300);
            // 빛 조각: 사방으로 튀며 사라진다.
            ParticleSystem bits = AddEmitter(root, "Bits", glow, new Color(2.5f, 2.1f, 1.4f), size: 0.28f, speedMin: 4f, speedMax: 6f, lifetime: 0.2f, maxParticles: 2000);

            var effects = root.AddComponent<HitEffects>();
            var so = new SerializedObject(effects);
            so.FindProperty("flash").objectReferenceValue = flash;
            so.FindProperty("bits").objectReferenceValue = bits;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
    }

    private static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);

    // 스스로는 내뿜지 않고(초당 0개) HitEffects가 Emit으로 뿌릴 때만 입자를 만든다. 계속 재생 중이어야 뿌린 입자가 움직인다.
    private static ParticleSystem AddEmitter(GameObject root, string name, Material material, Color color,
        float size, float speedMin, float speedMax, float lifetime, int maxParticles)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var system = go.AddComponent<ParticleSystem>();

        var main = system.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = lifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = size;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;

        var emission = system.emission;
        emission.rateOverTime = 0f;

        // 한 점에서 사방으로 퍼진다
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        // 끝으로 갈수록 투명해지고 작아진다
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var shrink = system.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return system;
    }
}
