using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(Camera))]
public class GrayscaleEffect : MonoBehaviour
{
    private Material _material;

    private readonly string _shaderCode = @"
        Shader ""Hidden/Grayscale"" {
            Properties { _MainTex(""Texture"", 2D) = ""white"" {} }
            SubShader {
                Pass {
                    CGPROGRAM
                    #pragma vertex vert_img
                    #pragma fragment frag
                    #include ""UnityCG.cginc""
                    sampler2D _MainTex;
                    fixed4 frag(v2f_img i) : SV_Target {
                        fixed4 col = tex2D(_MainTex, i.uv);
                        float gray = dot(col.rgb, float3(0.299, 0.587, 0.114));
                        return fixed4(gray, gray, gray, col.a);
                    }
                    ENDCG
                }
            }
        }";

    void OnEnable()
    {
        Shader shader = Shader.Find("Hidden/Grayscale");
        if (shader != null)
            _material = new Material(shader);
    }

    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        if (_material != null)
            Graphics.Blit(src, dest, _material);
        else
            Graphics.Blit(src, dest);
    }
}