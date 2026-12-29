using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private Rect filmArea = new Rect(0,0,1,1);
        private Renderer[] subjectMeshes, actionMeshes;
        private Renderer[][] itemMeshes;

        public void SetFilmArea(Vector2 min, Vector2 max)
        {
            filmArea = new Rect(min,max-min);
        }

        private Vector2 FilmPoint(float x,float y) => Rect.NormalizedToPoint(filmArea,new Vector2(x,y));

        private void PrepareActionFrame()
        {
            // Include user-supplied prefabs and the cast, not the skyline.
            actionMeshes=goalSet.GetComponentsInChildren<Renderer>(true);
        }

        private void PreparePrizeFrame(RevealReceipt draw)
        {
            subjectMeshes=revealSubject.Root.GetComponentsInChildren<Renderer>(true);
            itemMeshes=new Renderer[draw.Items][];
            for(int i=0;i<draw.Items;i++)
                itemMeshes[i]=(draw.Echo?echoActiveObjects[i]:prizePieces[i]).GetComponentsInChildren<Renderer>(true);
        }

        private void FitDrawFrame(float age,float detail,int focus)
        {
            if(age<.8f) FitMeshes(subjectMeshes,.23f,.77f,1-Smooth(.06f,.8f,age));
            if(age<2 || itemMeshes.Length==0) return;
            // A returning relic is shown alone during its tracking shot. The
            // closing wide shot contains all seats, even on a very tall phone.
            for(int i=0;i<itemMeshes.Length;i++)
            {
                if(focus>=0 && detail>.001f && i!=focus) continue;
                FitMeshes(itemMeshes[i],.23f,.77f);
            }
        }

        // Project the eight corners of each solid's *local* bounds onto the
        // four sides of the safe frustum. Dolly back only by the missing depth.
        // No allocations, no change of focal length or phase-dependent damping.
        private void FitMeshes(Renderer[] meshes,float bottom,float top,float weight=1)
        {
            Vector2 lo=FilmPoint(.055f,bottom), hi=FilmPoint(.945f,top);
            float slope=Mathf.Tan(WorldCamera.fieldOfView*.5f*Mathf.Deg2Rad);
            float horizontal=slope*WorldCamera.aspect;
            float left=Mathf.Max(.01f,(1-2*lo.x)*horizontal);
            float right=Mathf.Max(.01f,(2*hi.x-1)*horizontal);
            float up=Mathf.Max(.01f,(2*hi.y-1)*slope);
            float down=Mathf.Max(.01f,(1-2*lo.y)*slope);
            Transform lens=WorldCamera.transform;
            Matrix4x4 view=lens.worldToLocalMatrix;
            float pull=0;
            foreach(var mesh in meshes)
            {
                if(mesh==null || !mesh.enabled || !mesh.gameObject.activeInHierarchy ||
                    !(mesh is MeshRenderer || mesh is SkinnedMeshRenderer)) continue;
                Matrix4x4 m=view*mesh.transform.localToWorldMatrix;
                Bounds bounds=mesh.localBounds;
                Vector3 min=bounds.min,max=bounds.max;
                for(int i=0;i<8;i++)
                {
                    Vector3 p=m.MultiplyPoint3x4(P((i&1)==0?min.x:max.x,(i&2)==0?min.y:max.y,(i&4)==0?min.z:max.z));
                    float dx=p.x<0?-p.x/left:p.x/right;
                    float dy=p.y<0?-p.y/down:p.y/up;
                    pull=Mathf.Max(pull,Mathf.Max(dx,dy)-p.z);
                }
            }
            if(pull>0) lens.position-=lens.forward*(pull*weight);
        }
    }
}
