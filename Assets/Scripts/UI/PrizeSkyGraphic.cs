using Horizon.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    // A portrait astrolabe. All points are in canvas units, so the orbital
    // tracks stay circular on tall phones and the trails terminate on the HUD.
    public sealed class PrizeSkyGraphic : MaskableGraphic
    {
        public const float OriginY = .711f, BankY = .247f;
        private static readonly Color Amber = new Color(1,.54f,.09f);
        private static readonly Color Pearl = new Color(1,.94f,.68f);
        private static readonly Color Ice = new Color(.27f,.86f,1);
        private static readonly Color Lilac = new Color(.65f,.42f,1);
        private float clock, age, heat, finish;
        private DrawTiming timing;
        private bool playing;
        private int picked;
        private bool foreground;
        private static Vector2 Ray(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        private static Color Tint(Color c,float a) { c.a = Mathf.Clamp01(a); return c; }

        public static PrizeSkyGraphic Make(RectTransform parent,bool top)
        {
            var surface = View.Rect(parent,top?"Incoming prizes":"Star dial",0,0,1,1);
            var graphic = surface.gameObject.AddComponent<PrizeSkyGraphic>();
            graphic.raycastTarget = false;
            graphic.foreground = top;
            return graphic;
        }

        public void Sample(float time, bool animating, DrawTiming cue, float elapsed, float finalAge, int index)
        {
            var fx = VisualPreferences.Draw;
            float t = fx.Light+fx.Sparks>0 ? time : 0;
            if(clock == t && playing == animating && picked == index && finish == finalAge && !animating) return;
            clock=t; timing=cue; playing=animating; picked=index; finish=finalAge;
            age=animating ? elapsed-cue.Impact : 10;
            heat=animating && age<0 ? Mathf.SmoothStep(0,1,elapsed/(cue.Impact-.14f)) : 0;
            SetVerticesDirty();
        }

        private static void Quad(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color first,Color last)
        {
            int n=v.currentVertCount;
            v.AddVert(a,first,Vector2.zero); v.AddVert(b,first,Vector2.zero);
            v.AddVert(c,last,Vector2.zero); v.AddVert(d,last,Vector2.zero);
            v.AddTriangle(n,n+1,n+2); v.AddTriangle(n,n+2,n+3);
        }

        private static void Beam(VertexHelper v,Vector2 start,Vector2 end,float width,float taper,Color c,Color tail)
        {
            Vector2 delta=end-start;
            Vector2 side=new Vector2(-delta.y,delta.x).normalized;
            Quad(v,start-side*width,start+side*width,end+side*taper,end-side*taper,c,tail);
        }

        private static void Gem(VertexHelper v, Vector2 p, float size, float turn, Color shade)
        {
            Vector2 x=Vector2.right*(size*(.25f+.59f*Mathf.Abs(Mathf.Cos(turn)))), y=Vector2.up*size;
            Quad(v,p-y,p-x,p+y,p+x,shade,Pearl);
            Quad(v,p-y*.71f,p-x*.68f,p+y*.71f,p+x*.68f,new Color(.85f,.23f,.035f),Amber);
            Quad(v,p-y*.23f,p-x*.55f,p+y*.76f,p+x*.2f,Pearl,Color.white);
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect r=rectTransform.rect;
            float unit=Mathf.Min(r.width,r.height*.56f);
            if(unit<=1) return;
            var fx=VisualPreferences.Draw;
            Vector2 hub=r.center+Vector2.up*r.height*(OriginY-.5f);
            Vector2 bank=r.center+Vector2.up*r.height*(BankY-.5f);
            if(foreground)
            {
                if(playing && timing.Hits>0 && fx.Sparks>0)
                    Flight(v,hub,bank,unit,fx.Sparks);
                return;
            }
            Color tone=playing && age>=0 ? timing.Hits==0 ? Lilac : timing.Step.Multiplier ? Amber : Ice : Lilac;
            float hit=age>=0 ? Mathf.Exp(-age*4)*fx.Light : 0;
            float win=finish<0 ? 0 : Mathf.Exp(-finish*1.4f)*fx.Light;
            float pulse=hit+win;
            float spin=clock*.18f+.51f*heat*fx.Light;
            float radius=unit*(.176f+fx.Light*.009f*Mathf.Sin(clock*2)-.036f*heat*fx.Light+.048f*pulse);
            for(int i=0;i<68;i++)
            {
                float angle=i*2.399963f;
                float k=Mathf.Repeat(.61803f*i+clock*.009f,1);
                Vector2 point=r.center+Vector2.Scale(r.size,new Vector2(Mathf.Cos(angle)*.49f,k-.5f));
                float blink=.46f+.38f*Mathf.Sin(3*clock+i);
                Beam(v,point,point+Vector2.up*unit*.006f,unit*.002f,0,Tint(Ice,blink),Color.clear);
            }
            for(int i=0;i<80;i++)
            {
                float a=i*Mathf.PI/40+spin;
                Vector2 d=Ray(a), next=Ray(a+Mathf.PI/40);
                float haze=.22f+.23f*heat*fx.Light+.31f*pulse;
                Quad(v,hub,hub,hub+d*unit*.59f,hub+next*unit*.59f,Tint(tone,haze),Tint(tone,0));
                float blade=(.09f+heat*.13f)*fx.Light+pulse*.46f;
                if(blade>.003f && i%2==0)
                    Beam(v,hub+d*radius*.35f,hub+d*unit*(.42f+.21f*Mathf.Sin(i*17)+.27f*pulse),
                        unit*.003f,unit*(i%6==0?.082f:.02f),Tint(i%4==0?Amber:tone,blade),Color.clear);
                Vector2 skew=new Vector2(d.x,d.y*.78f+.27f*d.x);
                Vector2 skewNext=new Vector2(next.x,next.y*.78f+.27f*next.x);
                float size=radius*1.42f;
                Quad(v,hub+skew*size,hub+skewNext*size,hub+skewNext*(size+unit*.003f),hub+skew*(size+unit*.003f),
                    Tint(Ice,.39f),Tint(tone,.62f));
                float alpha=.55f+.32f*Mathf.Cos(4*a-clock*1.7f);
                if(i%10!=9)
                    Quad(v,hub+d*radius,hub+next*radius,hub+next*(radius+unit*.009f),hub+d*(radius+unit*.009f),
                        Tint(Amber,alpha),Tint(Pearl,alpha));
                Beam(v,hub+d*(radius+unit*.015f),hub+d*(radius+unit*(i%5==0?.038f:.022f)),
                    unit*.002f,unit*.001f,Tint(Pearl,alpha),Tint(Amber,.44f));
                if(i%10==0) Gem(v,hub+skew*size,unit*.016f,clock+i,Amber);
                if(heat>0 && fx.Sparks>0 && i%2==0)
                {
                    float travel=Mathf.Repeat(i*.38f+clock*.88f+heat,1);
                    float distance=unit*(.09f+.45f*(1-travel));
                    Beam(v,hub+d*distance,hub+d*(distance+unit*.09f),unit*.004f,0,
                        Tint(Pearl,heat*fx.Sparks*Mathf.Sin(Mathf.PI*travel)),Color.clear);
                }
            }
            // The dark enamel face keeps white/gold text legible through the flash.
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12;
                Vector2 d=Ray(a), n=Ray(a+Mathf.PI/12);
                Quad(v,hub,hub,hub+d*radius*.94f,hub+n*radius*.94f,
                    new Color(.052f,.028f,.155f,.99f),Tint(tone,i%2==0?.29f:.16f));
            }
            if(pulse>.004f && fx.Sparks>0)
            {
                float t=finish>=0?finish:age;
                int count=Mathf.RoundToInt(62*fx.Sparks);
                for(int i=0;i<count;i++)
                {
                    Vector2 d=Ray(i*2.39996f+picked);
                    float speed=.46f+.07f*(i%9);
                    Vector2 p=hub+unit*(d*(.081f+speed*t)+Vector2.down*.54f*t*t);
                    Beam(v,p,p-d*unit*.093f,unit*.005f,0,Tint(i%3==0?tone:Pearl,pulse),Color.clear);
                }
            }
        }

        private void Flight(VertexHelper v,Vector2 hub,Vector2 bank,float unit,float density)
        {
            int count=Mathf.Max(1,Mathf.RoundToInt(11*density));
            for(int hit=0;hit<timing.Hits;hit++)
            for(int i=0;i<count;i++)
            {
                float t=age+timing.Impact-timing.Contact(hit)-(i%6)*.023f;
                float p=1+t/.49f;
                if(p<0 || p>1.10f) continue;
                float x=unit*(i%2==0?1:-1)*(.22f+.049f*(i%5));
                float s=Mathf.Clamp01(p);
                float size=unit*(.014f+.005f*(i%3))*(1-Mathf.Clamp01((p-1)*10));
                Vector2 pos=Vector2.Lerp(hub,bank,s*s)+new Vector2(x,unit*(.068f+.02f*(i%7)))*Mathf.Sin(s*Mathf.PI);
                float prev=Mathf.Max(0,s-.075f);
                Vector2 tail=Vector2.Lerp(hub,bank,prev*prev)+new Vector2(x,unit*(.068f+.02f*(i%7)))*Mathf.Sin(prev*Mathf.PI);
                Beam(v,pos,tail,size*.53f,0,Tint(Amber,.82f),Color.clear);
                Gem(v,pos,size,clock*13+i,Amber);
            }
        }
    }
}
