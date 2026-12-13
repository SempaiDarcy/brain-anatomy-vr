using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Makes the structures of a brain model look solid. Each structure of the model is a surface; seen from inside
/// (a lobe taken out and turned round, or a gap between two structures) its back faces were culled, so the part
/// looked hollow and torn. Every structure gets an "Inside" child: the same mesh with reversed triangles and normals,
/// drawn in a darker tissue colour of its region. It only ever shows where the outer surface faces away.
/// </summary>
public static class BrainLabSolidParts
{
    public const string InsideName = "Inside";

    static readonly Dictionary<Mesh, Mesh> InsideMeshes = new();

    /// <summary>Adds the inner side to every structure under <paramref name="root"/> (once).</summary>
    public static int MakeSolid(Transform root)
    {
        if (root == null)
            return 0;

        var added = 0;
        var renderers = new List<MeshRenderer>();
        root.GetComponentsInChildren(true, renderers);
        foreach (var outer in renderers)
        {
            if (outer.name == InsideName || outer.transform.Find(InsideName) != null || outer.GetComponent<TMPro.TMP_Text>() != null)
                continue;
            var filter = outer.GetComponent<MeshFilter>();
            var mesh = filter != null ? InsideOf(filter.sharedMesh) : null;
            if (mesh == null)
                continue;

            var inside = new GameObject(InsideName, typeof(MeshFilter), typeof(MeshRenderer));
            inside.transform.SetParent(outer.transform, false);
            inside.layer = outer.gameObject.layer;
            inside.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = inside.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = outer.lightProbeUsage;
            BrainLabBrainColors.RegisterInside(renderer, BrainLabBrainColors.RegionOf(outer.name));
            added++;
        }
        return added;
    }

    /// <summary>The mesh seen from inside: reversed triangles, normals pointing inwards. Cached per mesh.</summary>
    public static Mesh InsideOf(Mesh mesh)
    {
        if (mesh == null)
            return null;
        if (InsideMeshes.TryGetValue(mesh, out var cached) && cached != null)
            return cached;
        if (!mesh.isReadable)
        {
            Debug.LogWarning($"Mesh '{mesh.name}' is not readable, its inner side cannot be built.");
            return null;
        }

        var inside = new Mesh { name = mesh.name + " (inside)", indexFormat = mesh.indexFormat };
        var vertices = new List<Vector3>();
        mesh.GetVertices(vertices);
        inside.SetVertices(vertices);

        var normals = new List<Vector3>();
        mesh.GetNormals(normals);
        if (normals.Count == vertices.Count)
        {
            for (var i = 0; i < normals.Count; i++)
                normals[i] = -normals[i];
            inside.SetNormals(normals);
        }

        var uv = new List<Vector2>();
        mesh.GetUVs(0, uv);
        if (uv.Count == vertices.Count)
            inside.SetUVs(0, uv);

        inside.subMeshCount = mesh.subMeshCount;
        var triangles = new List<int>();
        for (var sub = 0; sub < mesh.subMeshCount; sub++)
        {
            mesh.GetTriangles(triangles, sub);
            for (var i = 0; i + 2 < triangles.Count; i += 3)
                (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            inside.SetTriangles(triangles, sub, false);
        }

        if (normals.Count != vertices.Count)
            inside.RecalculateNormals();
        inside.bounds = mesh.bounds;
        InsideMeshes[mesh] = inside;
        return inside;
    }
}
