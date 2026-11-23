using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 합친 모델 프리팹에서 뼈 애니메이션 텍스처를 쓰는 모델 프리팹을 만든다 (experiments/07).
// 원본(`<이름>_Merged`)은 그대로 두고 `Visual_<이름>_Bone` 프리팹과 진영 머티리얼 두 개를 새로 만든다.
// 발밑에는 원 그림자 쿼드를 붙인다 (experiments/09).
// 메뉴를 다시 누르면 같은 경로의 에셋을 다시 채운다. 머티리얼 GUID가 유지되어 프리팹의 참조가 끊기지 않는다.
// 굽기(Tools/Units/Bake Bone Animations)를 먼저 해야 한다.
public static class BoneVisualBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/Units";
    private const string MaterialFolder = "Assets/Materials/Units";
    private const string BakedFolder = "Assets/Animation/Baked";
    private static readonly string[] Characters = { "Knight", "Barbarian", "Ranger" };

    // 발밑 원 그림자 (experiments/09). 실시간 그림자 대신 쓴다.
    private const string BlobMaterialPath = "Assets/Materials/BlobShadow.mat";
    // 지름(m). 카메라가 위에서 내려다봐 원의 가운데는 몸에 가려지므로, 몸(반지름 0.5m) 밖으로 테두리가 보이게 크게 둔다.
    // 1.3m는 넓은 화면에서 거의 보이지 않았다 (experiments/09).
    private const float BlobSize = 1.6f;
    private const float BlobHeight = 0.01f;  // 바닥(y = 0)과 같은 높이면 깊이 값이 겹쳐 깜빡인다

    [MenuItem("Tools/Units/Build Bone Visuals")]
    public static void BuildAll()
    {
        foreach (string character in Characters)
            Build(character);
        AssetDatabase.SaveAssets();
    }

    private static void Build(string character)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Visual_{character}_Merged.prefab");
        var data = AssetDatabase.LoadAssetAtPath<BoneAnimationData>($"{BakedFolder}/{character}_BoneAnim.asset");

        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var oldView = root.GetComponent<AnimatorView>();
            var animator = root.GetComponentInChildren<Animator>();
            var skinned = root.GetComponentInChildren<SkinnedMeshRenderer>();

            // 진영 머티리얼은 Animator 버전의 것(URP Lit)에서 색과 텍스처를 옮겨 만든다.
            var oldFields = new SerializedObject(oldView);
            Material ally = CreateOrUpdateMaterial($"{MaterialFolder}/BoneAnim_{character}_Ally.mat",
                (Material)oldFields.FindProperty("allyMaterial").objectReferenceValue);
            Material enemy = CreateOrUpdateMaterial($"{MaterialFolder}/BoneAnim_{character}_Enemy.mat",
                (Material)oldFields.FindProperty("enemyMaterial").objectReferenceValue);

            // SkinnedMeshRenderer를 같은 오브젝트의 MeshRenderer로 바꾼다.
            // 구운 행렬이 이 오브젝트 기준 좌표라 자리를 옮기면 안 된다 (BoneAnimationBaker).
            GameObject body = skinned.gameObject;
            Mesh mesh = skinned.sharedMesh;
            var shadowCasting = skinned.shadowCastingMode;
            bool receiveShadows = skinned.receiveShadows;
            Transform skeleton = TopBone(skinned.rootBone, animator.transform);
            Object.DestroyImmediate(skinned);

            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = body.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ally; // 에디터에서 프리팹을 볼 때의 모습. 게임에서는 BoneAnimView가 바꾼다
            renderer.shadowCastingMode = shadowCasting;
            renderer.receiveShadows = receiveShadows;

            // 뼈대와 Animator는 이제 아무도 움직이거나 읽지 않는다. 남겨 두면 유닛마다 Transform 23개를 만들고 들고 있다.
            Object.DestroyImmediate(skeleton.gameObject);
            Object.DestroyImmediate(animator);

            AddBlobShadow(root.transform);

            Object.DestroyImmediate(oldView);
            var view = new SerializedObject(root.AddComponent<BoneAnimView>());
            view.FindProperty("animationData").objectReferenceValue = data;
            view.FindProperty("body").objectReferenceValue = renderer;
            view.FindProperty("allyMaterial").objectReferenceValue = ally;
            view.FindProperty("enemyMaterial").objectReferenceValue = enemy;
            view.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Visual_{character}_Bone.prefab");
            Debug.Log($"[BoneVisualBuilder] Visual_{character}_Bone: 정점 {mesh.vertexCount}개, 뼈대와 Animator 제거");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // 모델 루트(유닛 발밑) 바로 아래에 원 그림자 쿼드를 눕혀 붙인다. 모든 유닛이 같은 머티리얼을 써서 SRP Batcher가 이어 그린다.
    private static void AddBlobShadow(Transform root)
    {
        var blob = new GameObject("BlobShadow");
        blob.transform.SetParent(root, false);
        blob.transform.localPosition = new Vector3(0f, BlobHeight, 0f);
        blob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // 기본 쿼드는 -Z 쪽을 보고 서 있다. 눕혀서 위를 보게 한다
        blob.transform.localScale = new Vector3(BlobSize, BlobSize, 1f);

        blob.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var renderer = blob.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(BlobMaterialPath);
        // 그림자 자체이므로 그림자를 만들지도 받지도 않는다. 조명을 쓰지 않는 Unlit이라 라이트 프로브도 끈다.
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    // 뼈대 계층의 맨 위 오브젝트(Animator 오브젝트의 바로 아래 자식)를 찾는다. KayKit 모델에서는 Rig_Medium이다.
    private static Transform TopBone(Transform bone, Transform animatorRoot)
    {
        while (bone.parent != animatorRoot)
            bone = bone.parent;
        return bone;
    }

    // URP Lit 머티리얼의 기본 텍스처, 색, 매끄러움, 금속성을 JM3D/BoneAnimLit 머티리얼로 옮긴다.
    // 뼈 애니메이션 텍스처와 클립 값은 BoneAnimView가 게임 중에 넣으므로 여기서 채우지 않는다.
    private static Material CreateOrUpdateMaterial(string path, Material lit)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("JM3D/BoneAnimLit"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetTexture("_BaseMap", lit.GetTexture("_BaseMap"));
        material.SetColor("_BaseColor", lit.GetColor("_BaseColor"));
        material.SetFloat("_Smoothness", lit.GetFloat("_Smoothness"));
        material.SetFloat("_Metallic", lit.GetFloat("_Metallic"));
        EditorUtility.SetDirty(material);
        return material;
    }
}
