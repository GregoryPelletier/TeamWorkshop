#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityMeshSimplifier;

public class QuickMeshSimplifier
{
    [MenuItem("Tools/Simplify Selected Mesh (20% Quality)")]
    static void SimplifySelected()
    {
        GameObject selected = Selection.activeGameObject;
        if (selected == null)
        {
            Debug.LogWarning("Select Boy1 in the Hierarchy first.");
            return;
        }

        SkinnedMeshRenderer smr = selected.GetComponent<SkinnedMeshRenderer>();
        if (smr == null || smr.sharedMesh == null)
        {
            Debug.LogWarning("No SkinnedMeshRenderer found on the selected object.");
            return;
        }

        var simplifier = new MeshSimplifier();
        simplifier.Initialize(smr.sharedMesh);
        simplifier.SimplifyMesh(0.2f); // 0.2 = 20% of 50k (~10k tris)

        Mesh newMesh = simplifier.ToMesh();
        string meshName = smr.sharedMesh.name + "_LowPoly";
        newMesh.name = meshName;

        // Save the reduced mesh permanently into your Assets folder
        string assetPath = $"Assets/{meshName}.asset";
        AssetDatabase.CreateAsset(newMesh, assetPath);
        AssetDatabase.SaveAssets();

        smr.sharedMesh = newMesh;
        Debug.Log($"Saved {assetPath} with {newMesh.triangles.Length / 3} triangles.");
    }
}
#endif