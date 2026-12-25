using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws everything in a room that only stands there as one thing. A headset pays for each thing it draws, hardly for its size.
// In the prefab the parts stay apart, so they can still be moved around. The player stands still in the middle of the level,
// so the parts are put in order from near to far once, and what is hidden behind something never gets drawn over.
// It can also sit on something that moves. Then it leaves alone whatever moves or reacts on its own.
public class StageSet : MonoBehaviour
{
    private readonly List<Mesh> made = new List<Mesh>();
    private bool merged;

    private void Awake()
    {
        Merge();
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in made)
        {
            Destroy(mesh);
        }
    }

    public void Merge()
    {
        if (merged)
        {
            return;
        }
        merged = true;
        List<MeshRenderer> left = new List<MeshRenderer>();
        foreach (MeshRenderer item in GetComponentsInChildren<MeshRenderer>())
        {
            MeshFilter filter = item.GetComponent<MeshFilter>();
            if (item.enabled && item.sharedMaterials.Length == 1 && filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable
                && IsMine(item.transform))
            {
                left.Add(item);
            }
        }
        while (left.Count > 0)
        {
            Material look = left[0].sharedMaterial;
            ShadowCastingMode shadows = left[0].shadowCastingMode;
            List<MeshRenderer> same = left.FindAll(item => item.sharedMaterial == look && item.shadowCastingMode == shadows);
            left.RemoveAll(same.Contains);
            Merge(same, look, shadows);
        }
    }

    private bool IsMine(Transform item)
    {
        for (; item != null && item != transform; item = item.parent)
        {
            if (item.GetComponent<RangeMover>() != null || item.GetComponent<RangeReaction>() != null || item.GetComponent<StageSet>() != null
                || item.GetComponent<RangeControl>() != null || item.GetComponent<Animator>() != null || item.GetComponent<TMPro.TMP_Text>() != null)
            {
                return false;
            }
        }
        return true;
    }

    private float Away(MeshRenderer item)
    {
        return (item.bounds.ClosestPoint(transform.root.position + Vector3.up * 1.5f) - transform.root.position - Vector3.up * 1.5f).sqrMagnitude;
    }

    private void Merge(List<MeshRenderer> items, Material look, ShadowCastingMode shadows)
    {
        if (items.Count == 1)
        {
            return;
        }
        items.Sort((a, b) => Away(a).CompareTo(Away(b)));
        CombineInstance[] parts = new CombineInstance[items.Count];
        Matrix4x4 here = transform.worldToLocalMatrix;
        for (int i = 0; i < parts.Length; i++)
        {
            MeshFilter filter = items[i].GetComponent<MeshFilter>();
            parts[i].mesh = filter.sharedMesh;
            parts[i].transform = here * items[i].transform.localToWorldMatrix;
            DestroyImmediate(items[i]); // now, because others look for renderers in this same frame
            DestroyImmediate(filter);
        }
        Mesh mesh = new Mesh();
        mesh.name = "Merged " + look.name;
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.CombineMeshes(parts, true, true);
        mesh.UploadMeshData(true);
        made.Add(mesh);
        GameObject whole = new GameObject(mesh.name);
        whole.transform.SetParent(transform, false);
        whole.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer view = whole.AddComponent<MeshRenderer>();
        view.sharedMaterial = look;
        view.shadowCastingMode = shadows;
    }
}
