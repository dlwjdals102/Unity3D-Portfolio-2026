using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 부위로 나뉜 모델 프리팹에서 부위를 하나로 합친 모델 프리팹을 만든다 (experiments/05).
// 원본 프리팹은 그대로 두고 `<원본>_Merged` 프리팹을 새로 만든다. 어느 쪽을 쓸지는 UnitDefinition의 모델 칸이 정한다.
// 에셋이 바뀌면 메뉴를 다시 누르면 된다. 같은 경로의 메시 에셋은 내용만 바꿔, 프리팹의 참조가 끊기지 않는다.
public static class MergedVisualBuilder
{
    private const string SourceFolder = "Assets/Prefabs/Units";
    private const string MeshFolder = "Assets/Meshes/Units";
    private static readonly string[] Sources = { "Visual_Knight", "Visual_Barbarian", "Visual_Ranger", "Visual_Mage" };

    [MenuItem("Tools/Units/Build Merged Visuals")]
    public static void BuildAll()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Meshes", "Units");

        foreach (string source in Sources)
            Build(source);
        AssetDatabase.SaveAssets();
    }

    private static void Build(string sourceName)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{SourceFolder}/{sourceName}.prefab");

        // 편집 중인 씬을 건드리지 않도록, 보이지 않는 미리보기 씬에서 작업한다.
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
            // 원본 프리팹 안의 FBX 모델은 중첩 프리팹이라 부위를 지울 수 없다. 연결을 풀어 일반 오브젝트로 만든다.
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            SkinnedMeshRenderer[] skinnedParts = root.GetComponentsInChildren<SkinnedMeshRenderer>();
            MeshRenderer[] rigidParts = root.GetComponentsInChildren<MeshRenderer>(); // KayKit 모델에서는 무기와 방패뿐이다
            SkinnedMeshRenderer first = skinnedParts[0];

            // 합친 렌더러는 부위들과 같은 부모 아래 원점에 둔다. 렌더러 설정은 첫 부위를 따른다.
            var mergedObject = new GameObject(sourceName.Replace("Visual_", "") + "_Merged");
            mergedObject.transform.SetParent(first.transform.parent, false);
            var merged = mergedObject.AddComponent<SkinnedMeshRenderer>();
            merged.bones = first.bones;
            merged.rootBone = first.rootBone;
            merged.sharedMaterial = first.sharedMaterial;
            merged.shadowCastingMode = first.shadowCastingMode;
            merged.receiveShadows = first.receiveShadows;
            merged.quality = first.quality;

            Mesh mesh = LoadOrCreateMesh($"{MeshFolder}/{mergedObject.name}.asset");
            SkinnedMeshMerger.Merge(mesh, merged, first.bones, skinnedParts, rigidParts);
            EditorUtility.SetDirty(mesh); // 표시하지 않으면 SaveAssets가 바뀐 내용을 파일에 쓰지 않을 수 있다
            merged.sharedMesh = mesh;
            merged.localBounds = CombinedBounds(first.rootBone, skinnedParts, rigidParts);

            foreach (SkinnedMeshRenderer part in skinnedParts) Object.DestroyImmediate(part.gameObject);
            foreach (MeshRenderer part in rigidParts) Object.DestroyImmediate(part.gameObject);

            // 진영 색을 입힐 렌더러 목록을 합친 렌더러 하나로 바꾼다. AnimatorView 코드는 그대로다.
            var view = new SerializedObject(root.GetComponent<AnimatorView>());
            SerializedProperty list = view.FindProperty("bodyRenderers");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = merged;
            view.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{SourceFolder}/{sourceName}_Merged.prefab");
            Debug.Log($"[MergedVisualBuilder] {sourceName}: 렌더러 {skinnedParts.Length + rigidParts.Length}개 → 1개, 정점 {mesh.vertexCount}개");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // 이미 있으면 그 에셋을 돌려줘 내용만 다시 채운다. 에셋 GUID가 유지되어, 이 메시를 가리키던 프리팹의 참조가 끊기지 않는다.
    private static Mesh LoadOrCreateMesh(string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        var mesh = new Mesh();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // 화면 밖 판정(컬링)에 쓰는 상자. 원래 부위들의 상자를 모두 덮게 하고, 무기는 지금 자세의 위치로 더한다.
    // 루트 뼈 기준 좌표라 모든 부위의 상자를 그대로 합칠 수 있다.
    private static Bounds CombinedBounds(Transform rootBone, SkinnedMeshRenderer[] skinnedParts, MeshRenderer[] rigidParts)
    {
        Bounds bounds = skinnedParts[0].localBounds;
        foreach (SkinnedMeshRenderer part in skinnedParts)
            bounds.Encapsulate(part.localBounds);

        foreach (MeshRenderer part in rigidParts)
        {
            Bounds world = part.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? world.min.x : world.max.x,
                    (i & 2) == 0 ? world.min.y : world.max.y,
                    (i & 4) == 0 ? world.min.z : world.max.z);
                bounds.Encapsulate(rootBone.InverseTransformPoint(corner));
            }
        }
        return bounds;
    }
}
