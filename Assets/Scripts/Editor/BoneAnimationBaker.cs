using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 합친 모델 프리팹의 애니메이션을 뼈 행렬 텍스처로 굽는다 (experiments/07).
// Animator가 실제로 재생하는 클립을 초당 30프레임으로 샘플링하고, 프레임마다 뼈 23개의 스키닝 행렬을 저장한다.
// 결과는 Assets/Animation/Baked/<이름>_BoneAnim.asset (BoneAnimationData + 텍스처 하위 에셋).
public static class BoneAnimationBaker
{
    private const string OutputFolder = "Assets/Animation/Baked";
    private static readonly string[] Sources = { "Visual_Knight_Merged", "Visual_Barbarian_Merged", "Visual_Ranger_Merged", "Visual_Mage_Merged" };

    // UnitState 번호 순서. 컨트롤러의 상태 이름과 같아야 한다.
    private static readonly string[] StateOrder = { "Idle", "Move", "Attack", "Dead", "Skill" };

    [MenuItem("Tools/Units/Bake Bone Animations")]
    public static void BakeAll()
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder)) AssetDatabase.CreateFolder("Assets/Animation", "Baked");

        foreach (string source in Sources)
            Bake(source);
        AssetDatabase.SaveAssets();
    }

    private static void Bake(string prefabName)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Units/{prefabName}.prefab");
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var animator = root.GetComponentInChildren<Animator>();
            var skinned = root.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform[] bones = skinned.bones;
            Matrix4x4[] bindposes = skinned.sharedMesh.bindposes;
            AnimationClip[] clips = ClipsInStateOrder(animator);

            // 클립마다 줄 수를 정한다. 반복 클립은 끝 프레임이 첫 프레임과 같아 빼고, 한 번 재생하는 클립은 끝 자세를 넣는다.
            var infos = new BoneAnimationData.Clip[clips.Length];
            int rows = 0;
            for (int c = 0; c < clips.Length; c++)
            {
                bool loop = AnimationUtility.GetAnimationClipSettings(clips[c]).loopTime;
                int frames = Mathf.RoundToInt(clips[c].length * BoneAnimationData.FramesPerSecond) + (loop ? 0 : 1);
                infos[c] = new BoneAnimationData.Clip { startRow = rows, frameCount = frames, loop = loop };
                rows += frames;
            }

            int width = bones.Length * 3;
            var pixels = new Color[width * rows];
            var posed = new Mesh(); // 프레임마다 SkinnedMeshRenderer가 스키닝한 결과. 상자 계산에만 쓴다
            Bounds bounds = default;
            for (int c = 0; c < clips.Length; c++)
            {
                for (int f = 0; f < infos[c].frameCount; f++)
                {
                    clips[c].SampleAnimation(animator.gameObject, f / BoneAnimationData.FramesPerSecond);

                    skinned.BakeMesh(posed);
                    posed.RecalculateBounds();
                    if (c == 0 && f == 0) bounds = posed.bounds;
                    else bounds.Encapsulate(posed.bounds);

                    // 스키닝 행렬: 정점을 바인드 자세에서 지금 자세로 옮겨, 렌더러 기준 좌표로 돌려준다.
                    // 07 모델 프리팹의 MeshRenderer는 이 SkinnedMeshRenderer와 같은 자리에 있으므로 그 좌표가 셰이더의 오브젝트 좌표다.
                    Matrix4x4 toRenderer = skinned.transform.worldToLocalMatrix;
                    int row = infos[c].startRow + f;
                    for (int b = 0; b < bones.Length; b++)
                    {
                        Matrix4x4 m = toRenderer * bones[b].localToWorldMatrix * bindposes[b];
                        int i = row * width + b * 3;
                        pixels[i] = new Color(m.m00, m.m01, m.m02, m.m03);
                        pixels[i + 1] = new Color(m.m10, m.m11, m.m12, m.m13);
                        pixels[i + 2] = new Color(m.m20, m.m21, m.m22, m.m23);
                    }
                }
            }

            Object.DestroyImmediate(posed);

            Save(prefabName.Replace("Visual_", "").Replace("_Merged", ""), width, rows, pixels, bones.Length, infos, bounds);
            Debug.Log($"[BoneAnimationBaker] {prefabName}: 뼈 {bones.Length}개, {rows}프레임, 텍스처 {width} × {rows}, 상자 {bounds}");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    // 오버라이드 컨트롤러가 상태마다 실제로 재생하는 클립을 UnitState 순서로 모은다.
    private static AnimationClip[] ClipsInStateOrder(Animator animator)
    {
        var overrides = animator.runtimeAnimatorController as AnimatorOverrideController;
        var controller = (overrides != null ? overrides.runtimeAnimatorController : animator.runtimeAnimatorController) as AnimatorController;

        var clips = new AnimationClip[StateOrder.Length];
        foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
        {
            int index = System.Array.IndexOf(StateOrder, child.state.name);
            if (index < 0) continue;
            var clip = (AnimationClip)child.state.motion;
            clips[index] = overrides != null ? overrides[clip] : clip;
        }
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] == null)
                throw new System.InvalidOperationException($"{animator.name}: '{StateOrder[i]}' 상태의 클립이 없다");
        }
        return clips;
    }

    // 이미 있으면 같은 에셋과 텍스처를 다시 채운다. 새로 만들면 이 데이터를 가리키던 프리팹의 참조가 끊긴다.
    private static void Save(string name, int width, int rows, Color[] pixels, int boneCount, BoneAnimationData.Clip[] clips, Bounds bounds)
    {
        string path = $"{OutputFolder}/{name}_BoneAnim.asset";
        var data = AssetDatabase.LoadAssetAtPath<BoneAnimationData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BoneAnimationData>();
            AssetDatabase.CreateAsset(data, path);
        }

        Texture2D texture = data.Texture;
        if (texture == null)
        {
            // 행렬 값이라 색 공간 변환(linear: true)과 필터링, 밉맵을 모두 끈다. 정밀도를 위해 32비트 실수로 둔다.
            texture = new Texture2D(width, rows, TextureFormat.RGBAFloat, false, true);
            AssetDatabase.AddObjectToAsset(texture, data);
        }
        else
        {
            texture.Reinitialize(width, rows, TextureFormat.RGBAFloat, false);
        }
        texture.name = $"{name}_BoneAnimTexture";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels(pixels);
        texture.Apply(false);

        data.SetBaked(texture, boneCount, clips, bounds);
        EditorUtility.SetDirty(texture);
        EditorUtility.SetDirty(data);
    }
}
