// Port of the c283f7f CinematicTypography sweep from TMP to the uGUI font atlas.
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    public sealed class PrizeLettering : BaseMeshEffect
    {
        private float time;

        public static PrizeLettering Attach(Text text)
        {
            text.supportRichText=false;
            var face=text.gameObject.AddComponent<PrizeLettering>();
            var shadow=text.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(.11f,.041f,.009f,.94f);
            shadow.effectDistance=new Vector2(3,-7);
            var edge=text.gameObject.AddComponent<Outline>();
            edge.effectColor=new Color(.19f,.073f,.016f,.92f);
            edge.effectDistance=new Vector2(2,-2);
            return face;
        }

        public void Sweep(float seconds)
        {
            time=seconds;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive() || vh.currentVertCount==0) return;
            float shine=time<0?-1:Mathf.Repeat(time*.42f,1.8f)-.3f;
            var bounds=graphic.rectTransform.rect;
            UIVertex vertex=default;
            for(int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref vertex,i);
                Color ink=vertex.color;
                Color face=i%4<2?Color.Lerp(ink,Color.white,.76f):ink*.90f;
                float x=Mathf.InverseLerp(bounds.xMin,bounds.xMax,vertex.position.x);
                float glint=Mathf.Clamp01(1-Mathf.Abs(x-shine)/.16f);
                face=Color.Lerp(face,Color.white,glint*.92f);
                face.a=ink.a;
                vertex.color=face;
                vh.SetUIVertex(vertex,i);
            }
        }
    }
}
