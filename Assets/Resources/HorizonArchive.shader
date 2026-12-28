// Port of the c283f7f archive finish. Keep the built-in pipeline's point lights.
Shader "HORIZON/Archive"
{
    Properties
    {
        _Color ("Color",Color) = (1,1,1,1)
        _Emission ("Emission",Color) = (0,0,0,1)
        _ArchiveFinish ("Engraved finish",2D) = "white" {}
        _Metallic ("Metallic",Range(0,1)) = 0
        _Smoothness ("Smoothness",Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        half4 _Color, _Emission;
        sampler2D _ArchiveFinish;
        half _Metallic, _Smoothness;
        struct Input
        {
            float2 uv_ArchiveFinish;
            float3 worldNormal;
            float3 worldPos;
        };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            half3 normal=normalize(i.worldNormal);
            half3 view=normalize(UnityWorldSpaceViewDir(i.worldPos));
            half4 detail=tex2D(_ArchiveFinish,i.uv_ArchiveFinish*3);
            half3 axis=normalize(cross(abs(normal.y)>.94?half3(0,0,1):half3(0,1,0),normal));
            half3 across=cross(normal,axis);
            normal=normalize(normal+(detail.b-.5)*axis*.47+(detail.a-.5)*across*.47);
            half3 baseColor=_Color.rgb*lerp(.60,1.16,detail.r);
            half3 reflected=reflect(-view,normal);
            half3 sky=lerp(half3(.045,.07,.12),half3(.68,.79,1),saturate(reflected.y*.5+.5));
            half studio=pow(saturate(dot(reflected,normalize(half3(-.5,.8,-.3)))),lerp(4,32,_Smoothness));
            half strip=saturate(1-abs((reflected.x+.24)*4));
            strip=strip*strip*strip*strip*smoothstep(-.12,.65,reflected.y);
            half fill=saturate(1-abs((reflected.x-.68)*6));
            fill=fill*fill*fill*fill*smoothstep(-.6,.2,reflected.y)*.45;
            half rim=pow(1-saturate(dot(normal,view)),3);
            o.Albedo=baseColor;
            o.Metallic=_Metallic;
            o.Smoothness=_Smoothness;
            o.Occlusion=detail.g;
            o.Emission=(baseColor*(sky*.22+studio*.65+strip*.65)+half3(1,.91,.7)*(strip+fill)*.3)*_Metallic*detail.g
                +half3(.025,.06,.065)*rim+_Emission.rgb;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
