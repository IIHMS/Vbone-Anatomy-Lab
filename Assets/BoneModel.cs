using UnityEngine;

public static class BoneModel
{
    public static GameObject Create(int index, Transform parent, Material ivory)
    {
        float[][] widths = {
            new float[] { .27f,.35f,.29f,.19f,.12f,.11f,.105f,.13f,.23f,.29f,.23f },
            new float[] { .12f,.19f,.14f,.09f,.09f,.10f,.13f,.15f,.19f,.27f,.21f },
            new float[] { .20f,.29f,.24f,.18f,.14f,.12f,.10f,.085f,.09f,.115f,.09f }
        };
        float[] radii = widths[index];
        const int sides = 32;
        var vertices = new Vector3[(radii.Length + 2) * sides];
        int rings = radii.Length + 2;
        for (int ring = 0; ring < rings; ring++)
        {
            float t = ring / (float)(rings - 1);
            float radius = ring == 0 || ring == rings - 1 ? .008f : radii[ring - 1];
            for (int side = 0; side < sides; side++)
            {
                float a = side * Mathf.PI * 2 / sides;
                float curve = index == 1 ? .13f * Mathf.Sin(t * Mathf.PI) :
                    index == 2 ? .19f * Mathf.Pow(1 - t, 4) : -.12f * Mathf.Pow(1 - t, 5);
                float ridge = 1 + .10f * Mathf.Cos(3 * a + t * 5);
                vertices[ring * sides + side] = new Vector3(curve + radius * ridge * Mathf.Cos(a),
                    (1 - 2 * t) * (index == 0 ? 1.24f : 1.03f),
                    radius * ridge * Mathf.Sin(a) * .8f);
            }
        }
        var triangles = new int[(rings - 1) * sides * 6];
        int k = 0;
        for (int ring = 0; ring < rings - 1; ring++)
        for (int side = 0; side < sides; side++)
        {
            int a = ring * sides + side;
            int b = ring * sides + (side + 1) % sides;
            triangles[k++] = a; triangles[k++] = b; triangles[k++] = a + sides;
            triangles[k++] = b; triangles[k++] = b + sides; triangles[k++] = a + sides;
        }
        var mesh = new Mesh { name = LabSession.Bones[index] + " teaching model" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var bone = new GameObject(LabSession.Bones[index]);
        bone.transform.SetParent(parent, false);
        bone.AddComponent<MeshFilter>().sharedMesh = mesh;
        bone.AddComponent<MeshRenderer>().sharedMaterial = ivory;
        var collider = bone.AddComponent<BoxCollider>();
        collider.center = mesh.bounds.center;
        collider.size = mesh.bounds.size + new Vector3(.1f, .02f, .1f);
        return bone;
    }

}
