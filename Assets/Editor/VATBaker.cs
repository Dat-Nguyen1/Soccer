// Editor Tool: Bake SkinnedMeshRenderer animation into a Texture2D
using UnityEngine;
using UnityEditor;

public class VATBaker : EditorWindow
{
    public SkinnedMeshRenderer skinnedMesh;
    public AnimationClip clip;
    public int frameCount = 60;

    [MenuItem("Tools/VAT Baker")]
    static void Open() => GetWindow<VATBaker>();

    void OnGUI()
    {
        skinnedMesh = (SkinnedMeshRenderer)EditorGUILayout.ObjectField("Skinned Mesh", skinnedMesh, typeof(SkinnedMeshRenderer), true);
        clip = (AnimationClip)EditorGUILayout.ObjectField("Clip", clip, typeof(AnimationClip), false);
        frameCount = EditorGUILayout.IntField("Frame Count", frameCount);

        if (GUILayout.Button("Bake VAT")) BakeVAT();
    }

    void BakeVAT()
    {
        Mesh mesh = skinnedMesh.sharedMesh;
        int vertCount = mesh.vertexCount;

        // Texture: width = vertices, height = frames
        Texture2D vatTex = new Texture2D(vertCount, frameCount, TextureFormat.RGBAHalf, false);
        vatTex.filterMode = FilterMode.Bilinear;

        // Sample bounding box across all frames first
        float posMin = float.MaxValue, posMax = float.MinValue;
        Mesh bakedMesh = new Mesh();

        for (int f = 0; f < frameCount; f++)
        {
            float time = clip.length * f / (frameCount - 1);
            clip.SampleAnimation(skinnedMesh.gameObject, time);
            skinnedMesh.BakeMesh(bakedMesh);
            foreach (var v in bakedMesh.vertices)
            {
                posMin = Mathf.Min(posMin, v.x, v.y, v.z);
                posMax = Mathf.Max(posMax, v.x, v.y, v.z);
            }
        }

        // Bake positions into texture
        for (int f = 0; f < frameCount; f++)
        {
            float time = clip.length * f / (frameCount - 1);
            clip.SampleAnimation(skinnedMesh.gameObject, time);
            skinnedMesh.BakeMesh(bakedMesh);

            for (int v = 0; v < vertCount; v++)
            {
                Vector3 pos = bakedMesh.vertices[v];
                float r = Mathf.InverseLerp(posMin, posMax, pos.x);
                float g = Mathf.InverseLerp(posMin, posMax, pos.y);
                float b = Mathf.InverseLerp(posMin, posMax, pos.z);
                vatTex.SetPixel(v, f, new Color(r, g, b, 1));
            }
        }

        vatTex.Apply();

        // Save texture
        byte[] bytes = vatTex.EncodeToEXR(Texture2D.EXRFlags.OutputAsFloat);
        System.IO.File.WriteAllBytes("Assets/VAT_output.exr", bytes);

        // Encode vertex ID into UV2
        Vector2[] uv2 = new Vector2[vertCount];
        for (int v = 0; v < vertCount; v++)
            uv2[v] = new Vector2((v + 0.5f) / vertCount, 0); // half-pixel offset
        mesh.uv2 = uv2;

        AssetDatabase.Refresh();
        Debug.Log($"VAT baked! Bounds: {posMin} to {posMax}");
    }
}