using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

// 같은 뼈대를 쓰는 부위 메시 여러 개를 SkinnedMeshRenderer 하나가 쓸 메시 하나로 합친다 (experiments/05).
// 에디터에서만 쓴다. 합친 결과는 에셋으로 저장해 게임 실행 중에는 비용이 없다.
// 전제: 모든 부위가 같은 뼈 배열(같은 순서)과 같은 머티리얼 하나를 쓴다. 그래서 합친 메시는 서브메시 하나다.
public static class SkinnedMeshMerger
{
    // into: 결과를 채울 메시. 기존 에셋을 넘기면 그 에셋의 내용을 바꾼다.
    // target: 합친 메시를 쓸 렌더러. 부위들과 같은 부모 아래에 있어야 하고, 그 위치가 합친 메시의 기준 공간이 된다.
    // skinnedParts: 뼈에 묶인 부위들. rigidParts: 뼈 아래에 붙어 따라다니는 일반 메시(무기, 방패).
    public static void Merge(Mesh into, SkinnedMeshRenderer target, Transform[] bones,
                             IList<SkinnedMeshRenderer> skinnedParts, IList<MeshRenderer> rigidParts)
    {
        // 합친 메시의 바인드포즈. 첫 부위의 바인드포즈를 합친 메시의 공간으로 옮겨 쓴다.
        // 지금 프리팹 자세가 바인드 자세라는 보장이 없어서, 뼈의 현재 위치로 새로 계산하지 않는다.
        Matrix4x4 firstToTarget = target.transform.worldToLocalMatrix * skinnedParts[0].transform.localToWorldMatrix;
        Matrix4x4[] bindposes = skinnedParts[0].sharedMesh.bindposes;
        for (int i = 0; i < bindposes.Length; i++)
            bindposes[i] = bindposes[i] * firstToTarget.inverse;

        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var tangents = new List<Vector4>();
        var uvs = new List<Vector2>();
        var indices = new List<int>();
        var bonesPerVertex = new List<byte>();
        var weights = new List<BoneWeight1>();

        foreach (SkinnedMeshRenderer part in skinnedParts)
        {
            Matrix4x4 toTarget = target.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            CheckSameSkeleton(part, bones, bindposes, toTarget);
            AppendGeometry(part.sharedMesh, toTarget, positions, normals, tangents, uvs, indices);

            // 뼈 순서가 같으므로 가중치는 그대로 이어 붙인다.
            using NativeArray<byte> perVertex = part.sharedMesh.GetBonesPerVertex();
            using NativeArray<BoneWeight1> partWeights = part.sharedMesh.GetAllBoneWeights();
            bonesPerVertex.AddRange(perVertex);
            weights.AddRange(partWeights);
        }

        foreach (MeshRenderer part in rigidParts)
        {
            // 무기는 가장 가까운 조상 뼈에 가중치 100%로 묶는다.
            // 스키닝 결과가 '뼈의 현재 위치 × 뼈 기준 무기 위치'와 같아지도록, 바인드포즈의 역행렬을 곱해 둔다.
            int bone = NearestBoneIndex(part.transform, bones);
            Matrix4x4 boneToPart = bones[bone].worldToLocalMatrix * part.transform.localToWorldMatrix;
            Matrix4x4 toTarget = bindposes[bone].inverse * boneToPart;

            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            AppendGeometry(mesh, toTarget, positions, normals, tangents, uvs, indices);
            for (int v = 0; v < mesh.vertexCount; v++)
            {
                bonesPerVertex.Add(1);
                weights.Add(new BoneWeight1 { boneIndex = bone, weight = 1f });
            }
        }

        // 기존 에셋을 통째로 복사해 덮지 않고 메시 API로 다시 채운다.
        // 에디터는 CopySerialized로 바뀐 메시의 GPU 사본을 새로 올리지 않아, 화면에 예전 모습이 남았다 (2026-11-18 활 회전 수정 때 확인).
        Mesh merged = into;
        merged.Clear();
        merged.name = target.name;
        merged.SetVertices(positions);
        merged.SetNormals(normals);
        merged.SetTangents(tangents);
        merged.SetUVs(0, uvs);
        merged.SetTriangles(indices, 0);
        using (var perVertex = new NativeArray<byte>(bonesPerVertex.ToArray(), Allocator.Temp))
        using (var allWeights = new NativeArray<BoneWeight1>(weights.ToArray(), Allocator.Temp))
            merged.SetBoneWeights(perVertex, allWeights);
        merged.bindposes = bindposes;
        merged.RecalculateBounds();
    }

    // 정점을 합친 메시의 공간으로 옮겨 이어 붙인다. 삼각형 번호는 앞에 쌓인 정점 수만큼 민다.
    private static void AppendGeometry(Mesh mesh, Matrix4x4 toTarget, List<Vector3> positions, List<Vector3> normals,
                                       List<Vector4> tangents, List<Vector2> uvs, List<int> indices)
    {
        int start = positions.Count;
        foreach (Vector3 p in mesh.vertices) positions.Add(toTarget.MultiplyPoint3x4(p));
        foreach (Vector3 n in mesh.normals) normals.Add(toTarget.MultiplyVector(n).normalized);
        foreach (Vector4 t in mesh.tangents)
        {
            Vector3 dir = toTarget.MultiplyVector(t).normalized;
            tangents.Add(new Vector4(dir.x, dir.y, dir.z, t.w));
        }
        uvs.AddRange(mesh.uv);
        foreach (int i in mesh.triangles) indices.Add(start + i);
    }

    // 부위가 같은 뼈대에 같은 바인드 자세로 묶였는지 확인한다. 다르면 합친 모델이 어긋나므로 멈춘다.
    private static void CheckSameSkeleton(SkinnedMeshRenderer part, Transform[] bones, Matrix4x4[] bindposes, Matrix4x4 toTarget)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (part.bones[i] != bones[i])
                throw new System.InvalidOperationException($"{part.name}: 뼈 순서가 다르다 ({i}번)");

            Matrix4x4 expected = bindposes[i] * toTarget;
            Matrix4x4 actual = part.sharedMesh.bindposes[i];
            for (int k = 0; k < 16; k++)
            {
                if (Mathf.Abs(expected[k] - actual[k]) > 1e-3f)
                    throw new System.InvalidOperationException($"{part.name}: 바인드 자세가 다르다 ({bones[i].name})");
            }
        }
    }

    private static int NearestBoneIndex(Transform t, Transform[] bones)
    {
        for (Transform p = t.parent; p != null; p = p.parent)
        {
            int index = System.Array.IndexOf(bones, p);
            if (index >= 0) return index;
        }
        throw new System.InvalidOperationException($"{t.name}: 조상 중에 뼈가 없다");
    }
}
