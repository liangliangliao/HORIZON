// Post-impact renderer extracted from HORIZON c283f7f. See docs/GOAL_STUDIO.md.
using Horizon.Game;
using UnityEngine;
using UnityEngine.UI;

namespace Horizon.UI
{
    // One untextured mesh, no particle GameObjects. Every trail, glint and
    // receipt accent is sampled, so pause, skip and video capture agree.
    public sealed class PrizeFlightGraphic : MaskableGraphic
    {
        private PrizeFlight frame;
        private DrawTuning tuning;
        private Text title;
        private Vector2 anchor;
        private Color accent;
        private float seed, opacity, width, height;
        private VertexHelper buffer;
        private Vector2 origin;
        private static readonly Color Sun=new Color(1,.69f,.12f);
        private static readonly Color WhiteGold=new Color(1,.986f,.745f);
        private static readonly Color Fire=new Color(1,.238f,.035f);
        private static readonly Color Wine=new Color(.42f,.046f,.075f);
        private static readonly Color Night=new Color(.047f,.018f,.124f);

        public static PrizeFlightGraphic Attach(RectTransform parent,int index)
        {
            var r=View.Rect(parent,"Action and score",0,0,1,1);
            r.SetSiblingIndex(index);
            var g=r.gameObject.AddComponent<PrizeFlightGraphic>();
            g.raycastTarget=false;
            g.title=View.Label(r,"Revealed gain count","",143,Sun,TextAnchor.MiddleCenter,.10f,.334f,.90f,.466f);
            var shadow=g.title.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(1,-5);
            shadow.effectColor=Night;
            g.title.gameObject.SetActive(false);
            r.gameObject.SetActive(false);
            return g;
        }

        public void Sample(PrizeFlight sample,Color tint,Vector2 source,float variation,float alpha=1)
        {
            frame=sample;
            tuning=VisualPreferences.Draw;
            opacity=alpha;
            seed=variation;
            anchor=source;
            if(!gameObject.activeSelf) gameObject.SetActive(true);
            accent=tint;
            bool shown=frame.Title>.001f;
            if(shown!=title.gameObject.activeSelf)
            {
                if(shown)
                {
                    title.text=frame.Gains==0?"暂无新增":frame.Gains+(frame.Echo?" 项回声":" 项收获");
                    title.resizeTextMaxSize=frame.Gains==0?83:143;
                }
                title.gameObject.SetActive(shown);
            }
            if(shown)
            {
                Color c=frame.Gains>0?Sun:Palette.Text;
                c.a=frame.Title*opacity;
                title.color=c;
                title.rectTransform.localScale=Vector3.one*TitleScale();
            }
            SetVerticesDirty();
        }

        private float TitleScale() => frame.Gains==0?1:
            1+Mathf.Min(1,tuning.Kick)*(.39f*ImmersiveMotion.Punch(frame.Age-.096f,.49f)-.46f*(1-frame.Title));

        private static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        private static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        private static Color Fade(Color c,float opacity) { c.a*=Mathf.Clamp01(opacity); return c; }

        private void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int i=buffer.currentVertCount;
            buffer.AddVert(a,Fade(ca,opacity),Vector2.zero);
            buffer.AddVert(b,Fade(cb,opacity),Vector2.zero);
            buffer.AddVert(c,Fade(cc,opacity),Vector2.zero);
            buffer.AddVert(d,Fade(cd,opacity),Vector2.zero);
            buffer.AddTriangle(i,i+1,i+2);
            buffer.AddTriangle(i,i+2,i+3);
        }

        private void Beam(Vector2 from,Vector2 to,float start,float end,Color a,Color b)
        {
            Vector2 edge=Vector2.Perpendicular(to-from).normalized;
            Quad(from-edge*start,from+edge*start,to+edge*end,to-edge*end,a,a,b,b);
        }

        private void Glint(Vector2 p,float r,Color color,float power)
        {
            float size=r*width;
            var x=Vector2.right*size;
            var y=Vector2.up*size*1.37f;
            Color center=Fade(WhiteGold,power),far=Fade(color,0);
            float edge=size*.14f;
            Beam(p,p-x,edge,0,center,far);
            Beam(p,p+x,edge,0,center,far);
            Beam(p,p-y,edge,0,center,far);
            Beam(p,p+y,edge,0,center,far);
            Quad(p-x*.23f,p+y*.18f,p+x*.23f,p-y*.18f,center,center,center,center);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(opacity<=0 || frame.Still) return;
            buffer=vh;
            Rect bounds=rectTransform.rect;
            width=bounds.width; height=bounds.height;
            origin=bounds.min+Vector2.Scale(anchor,bounds.size);
            if(frame.Gains>0) DrawScore(bounds);
            buffer=null;
        }

        private void DrawScore(Rect bounds)
        {
            float age=frame.Age;
            float shown=frame.Echo?RecordedEchoStory.RevealAt:PracticeRewardCinematic.GainTime;
            float next=frame.Time-shown;
            float pulse=frame.ScorePulse;
            float change=Ease(-.54f,-.06f,next);
            float rest=frame.Echo?RecordedEchoStory.SettleFor(frame.Gains):PracticeRewardCinematic.CostTime;
            float energy=1-.86f*Ease(rest-.25f,rest+.39f,frame.Time);
            bool tall=frame.Echo && frame.Gains>2;
            float center=frame.Echo?(tall?.3275f:.358f):.406f;
            Vector2 score=bounds.min+Vector2.Scale(bounds.size,new Vector2(.5f,Mathf.Lerp(.4f,center,change)));
            float power=Mathf.Min(1.3f,tuning.Light);
            float appear=Ease(.02f,.26f,age);
            float lift=(1-Ease(.25f,1.72f,age))*.48f;
            var focus=Vector2.Lerp(origin,score,Ease(.15f,1.42f,age));

            if(power>0)
            {
                float rays=power*appear*(.23f+.49f*pulse+lift)*energy;
                for(int i=0;i<32;i++)
                {
                    float a=i*2.39996f+age*(i%2==0?.14f:-.21f)+seed;
                    float r=width*(.32f+.093f*(i%6)+.14f*pulse);
                    Vector2 dir=Dir(a);
                    Beam(focus+dir*.057f*width,focus+dir*r,.001f*width,r*(i%3==0?.119f:.033f),
                        Fade(i%3==0?Sun:WhiteGold,rays),Fade(i%2==0?Fire:accent,0));
                }
            }

            int count=Mathf.RoundToInt(90*tuning.Sparks);
            for(int i=0;i<count;i++)
            {
                float speed=.25f+.052f*(i%8);
                float spin=seed*6.28f+i*2.39996f;
                float u=Mathf.Repeat(age*speed+i*.517f,1);
                float liftTime=Ease(.15f,1.29f,age);
                Vector2 start=origin+width*Dir(spin)*(.21f+u*.61f);
                Vector2 p=Vector2.Lerp(start,score+new Vector2(.53f*Mathf.Sin(spin+u*.7f),.92f*u-.29f)*width,liftTime);
                float fade=appear*energy*Ease(0,.18f,u)*(1-Ease(.75f,1,u));
                if(i%3==0) Glint(p,.017f+.039f*u,Sun,fade);
                else
                {
                    float s=width*(.006f+.012f*(i%4)/3f);
                    Vector2 axis=Dir(spin+4*age)*s;
                    Vector2 edge=Vector2.Perpendicular(axis)*(.61f*Mathf.Cos(i+age*9));
                    Quad(p-axis,p+edge,p+axis,p-edge,Fade(Fire,fade),Fade(Sun,fade),Fade(WhiteGold,fade),Fade(Sun,fade));
                }
            }

            if(power<=0) return;
            float panel=power*Mathf.Max(frame.Title,Ease(-.13f,.09f,next));
            float half=height*Mathf.Lerp(.055f,frame.Echo?(tall?.096f:.068f):.078f,change);
            float span=width*Mathf.Lerp(.379f*TitleScale(),.436f,change);
            float wing=appear*(1-Ease(-.49f,-.05f,next));
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<5;j++)
                {
                    float reach=width*(.5f-.036f*j)*wing;
                    Vector2 foot=score+new Vector2(side*width*(.16f+.019f*j),-half*.65f);
                    Vector2 end=score+new Vector2(side*reach,half*(1.85f-.44f*j+.13f*Mathf.Sin(age*4+j*.86f)));
                    Vector2 ridge=Vector2.Lerp(foot,end,.59f)+Vector2.up*width*.037f;
                    Color a=Fade(Sun,wing*power),b=Fade(WhiteGold,wing*power);
                    Quad(foot,ridge,end,ridge-Vector2.up*width*.043f,Fade(Wine,wing*power),b,a,Fade(Fire,wing*power));
                }
                Vector2 tip=score+Vector2.right*side*span;
                Vector2 bottom=score-Vector2.up*half,top=score+Vector2.up*half;
                Vector2 lo=bottom+new Vector2(side*span*.895f,half*.131f);
                Vector2 hi=top+new Vector2(side*span*.895f,-half*.131f);
                Color dark=Fade(Night,.93f*panel);
                Color rim=Fade(Color.Lerp(Wine,accent,.19f),.91f*panel);
                Quad(bottom,top,hi,lo,dark,dark,rim,rim);
                Quad(lo,hi,tip,tip,rim,rim,dark,dark);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var mid=sign>0?top:bottom;
                    var corner=sign>0?hi:lo;
                    Beam(mid,corner,width*.006f,width*.003f,Fade(WhiteGold,panel),Fade(Sun,panel));
                    Beam(corner,tip,width*.003f,width*.006f,Fade(Sun,panel),Fade(Fire,panel));
                }
                Glint(tip,.048f+.08f*pulse,Sun,panel);
                Glint(Vector2.Lerp(top,hi,Mathf.Repeat(age*.87f,1)),.051f,WhiteGold,panel*energy);
            }

            if(frame.HitAge>=0 && frame.HitAge<.57f && tuning.Sparks>0)
            {
                float u=frame.HitAge/.57f;
                for(int i=0;i<Mathf.RoundToInt(31*tuning.Sparks);i++)
                {
                    Vector2 ray=Dir(i*2.39996f);
                    float distance=.1f+.51f*Mathf.Sqrt(u);
                    Vector2 p=score+Vector2.Scale(ray,new Vector2(1,.53f))*width*distance;
                    Beam(p,p+ray*.14f*width*(1-u),.005f*width,0,Fade(Sun,(1-u)*.82f),Fade(WhiteGold,0));
                }
            }
        }
    }
}
