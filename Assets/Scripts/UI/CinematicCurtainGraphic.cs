// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    public sealed class CinematicCurtainGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r=rectTransform.rect;
            Color clear=new Color(.002f,.007f,.018f,0), mid=new Color(.002f,.007f,.018f,.62f),
                deep=new Color(.002f,.007f,.018f,.94f), side=new Color(.002f,.007f,.018f,.23f);
            // Two-stage falloff gives the three top text bands stable contrast
            // without becoming an opaque card over the cinematic subject.
            Quad(mesh,new Vector2(r.xMin,r.yMin+r.height*.62f),new Vector2(r.xMax,r.yMin+r.height*.78f),clear,mid);
            Quad(mesh,new Vector2(r.xMin,r.yMin+r.height*.78f),new Vector2(r.xMax,r.yMax),mid,deep);
            Quad(mesh,new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin+r.height*.34f),deep,clear);
            SideQuad(mesh,new Vector2(r.xMin,r.yMin),new Vector2(r.xMin+r.width*.12f,r.yMax),side,clear);
            SideQuad(mesh,new Vector2(r.xMax-r.width*.12f,r.yMin),new Vector2(r.xMax,r.yMax),clear,side);
        }

        private static void Quad(VertexHelper mesh,Vector2 min,Vector2 max,Color bottom,Color top)
        {
            int n=mesh.currentVertCount;
            Add(mesh,new Vector2(min.x,min.y),bottom); Add(mesh,new Vector2(min.x,max.y),top);
            Add(mesh,new Vector2(max.x,max.y),top); Add(mesh,new Vector2(max.x,min.y),bottom);
            mesh.AddTriangle(n,n+1,n+2); mesh.AddTriangle(n,n+2,n+3);
        }
        private static void SideQuad(VertexHelper mesh,Vector2 min,Vector2 max,Color left,Color right)
        {
            int n=mesh.currentVertCount;
            Add(mesh,new Vector2(min.x,min.y),left); Add(mesh,new Vector2(min.x,max.y),left);
            Add(mesh,new Vector2(max.x,max.y),right); Add(mesh,new Vector2(max.x,min.y),right);
            mesh.AddTriangle(n,n+1,n+2); mesh.AddTriangle(n,n+2,n+3);
        }
        private static void Add(VertexHelper mesh,Vector2 p,Color color)
        { UIVertex v=UIVertex.simpleVert; v.position=p; v.color=color; mesh.AddVert(v); }
    }
}
