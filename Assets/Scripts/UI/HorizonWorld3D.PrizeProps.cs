// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        private void Table(Transform parent,Vector3 at,float width,float height,Material top)
        {
            Box(parent,"Surface",at+Vector3.up*height,new Vector3(width,.10f,.83f),top);
            foreach(float x in new[]{-.39f,.39f})
                Box(parent,"Support",at+new Vector3(width*x,height*.5f,0),new Vector3(.13f,height,.6f),dark);
        }
        private void DressPracticeSet(PracticeSet set)
        {
            switch(set)
            {
                case PracticeSet.Street: case PracticeSet.Track:
                    Table(practiceStage,new Vector3(1.5f,0,1.15f),1.5f,.48f,wood);
                    Box(practiceStage,"Bench back",new Vector3(1.5f,.89f,1.45f),new Vector3(1.55f,.36f,.08f),wood);
                    for(int i=-3;i<=3;i++)
                    {
                        float x=i*1.42f;
                        if(set==PracticeSet.Street)
                        {
                            Box(practiceStage,"River rail",new Vector3(x,.43f,3),new Vector3(.08f,.86f,.08f),dark);
                            Box(practiceStage,"Distant building",new Vector3(x,1.0f,6+Mathf.Abs(i)%2),new Vector3(1.18f,2.4f+Mathf.Abs(i)%3,1.3f),floor);
                        }
                        else Box(practiceStage,"Painted lane",new Vector3(x,.006f,0),new Vector3(.045f,.015f,9),ivory);
                    }
                    if(set==PracticeSet.Street)
                    {
                        Box(practiceStage,"River",new Vector3(0,-.01f,5),new Vector3(15,.08f,3.4f),teal);
                        Box(practiceStage,"Handrail",new Vector3(0,.9f,3),new Vector3(10,.08f,.08f),wood);
                    }
                    break;
                case PracticeSet.Bedroom:
                    Table(practiceStage,new Vector3(1.67f,0,1.25f),2.2f,.42f,wood);
                    Box(practiceStage,"Quilt",new Vector3(1.59f,.59f,1.25f),new Vector3(1.85f,.28f,.95f),cloth);
                    Box(practiceStage,"Pillow",new Vector3(2.48f,.71f,1.24f),new Vector3(.55f,.23f,.78f),ivory);
                    break;
                case PracticeSet.Library: case PracticeSet.Shop: case PracticeSet.Workshop:
                    for(int s=0;s<3;s++)
                    {
                        Table(practiceStage,new Vector3(1.64f,s*.63f,2.68f),2.65f,.49f,wood);
                        for(int j=0;j<7;j++)
                            Box(practiceStage,"Stock",new Vector3(.67f+j*.31f,.72f+s*.63f,2.61f),
                                set==PracticeSet.Library ? new Vector3(.17f,.4f,.28f) : new Vector3(.25f,.26f,.34f),j%3==0?ivory:j%3==1?teal:wood);
                    }
                    break;
                case PracticeSet.Garden:
                    for(int j=0;j<4;j++)
                    { var plant=PracticeObject(practiceStage,PracticeProp.Flower); plant.localPosition=new Vector3(-1.65f+j,1.14f,2.78f); }
                    Table(practiceStage,new Vector3(0,0,2.7f),4.6f,1.08f,wood); break;
                case PracticeSet.Stage:
                    for(int j=-1;j<=1;j+=2)
                    {
                        Box(practiceStage,"Speaker cabinet",new Vector3(j*2,.80f,2),new Vector3(.76f,1.6f,.63f),dark);
                        Disc(practiceStage,"Driver",new Vector3(j*2,.9f,1.65f),.46f,glass,true);
                    }
                    break;
                case PracticeSet.Kitchen: case PracticeSet.Cafe:
                    for(int k=0;k<3;k++)
                    {
                        Table(practiceStage,new Vector3(-3+k*2.4f,0,2.3f),1.3f,.72f,wood);
                        var cup=PracticeObject(practiceStage,PracticeProp.Cup); cup.localPosition=new Vector3(-3+k*2.4f,.79f,2.34f);
                    }
                    break;
                default:
                    Box(practiceStage,"Pinboard",new Vector3(1.6f,2f,3.02f),new Vector3(2.1f,1.35f,.09f),wood);
                    for(int k=0;k<4;k++) Box(practiceStage,"Pinned sheet",new Vector3(.95f+k*.41f,2.03f,2.96f),new Vector3(.32f,.57f,.02f),ivory);
                    break;
            }
            if(set!=PracticeSet.Street && set!=PracticeSet.Track)
                Table(actionTable,new Vector3(.12f,0,0),1.65f,.82f,wood);
        }

        private Transform Disc(Transform parent,string name,Vector3 pos,float diameter,Material material,bool upright=false)
        {
            Transform d=Shape(parent,name,PrimitiveType.Cylinder,pos,new Vector3(diameter,.035f,diameter),material);
            if(upright) d.localRotation=Quaternion.Euler(90,0,0);
            return d;
        }
        private Transform PracticeObject(Transform parent, PracticeProp prop)
        {
            Transform obj=Group(prop.ToString(),parent);
            switch(prop)
            {
                case PracticeProp.Map: case PracticeProp.Book: case PracticeProp.Folder: case PracticeProp.Note: case PracticeProp.Ticket:
                    Box(obj,"Binding",Vector3.zero,new Vector3(.58f,.046f,.39f),prop==PracticeProp.Book?teal:wood);
                    for(int i=0;i<2;i++)
                    {
                        Transform page=Box(obj,"Paper",new Vector3((i-.5f)*.27f,.036f,0),new Vector3(.266f,.023f,.37f),ivory);
                        for(int l=0;l<3;l++)
                            Box(page,"Printed line",new Vector3(0,.52f,-.29f+l*.23f),new Vector3(.77f,.09f,.038f),prop==PracticeProp.Map?teal:dark);
                    }
                    break;
                case PracticeProp.Phone:
                    Box(obj,"Handset",Vector3.zero,new Vector3(.28f,.045f,.5f),dark);
                    Box(obj,"Screen",Vector3.up*.032f,new Vector3(.245f,.012f,.43f),teal); break;
                case PracticeProp.Clock:
                    Disc(obj,"Clock face",new Vector3(0,.24f,0),.47f,ivory,true);
                    Box(obj,"Minute hand",new Vector3(.014f,.31f,-.047f),new Vector3(.019f,.15f,.012f),dark);
                    Box(obj,"Hour hand",new Vector3(.06f,.24f,-.05f),new Vector3(.13f,.023f,.012f),dark); break;
                case PracticeProp.Flower:
                    Shape(obj,"Clay pot",PrimitiveType.Cylinder,new Vector3(0,.13f,0),new Vector3(.31f,.14f,.31f),wood);
                    Box(obj,"Stem",new Vector3(0,.47f,0),new Vector3(.03f,.45f,.03f),foliage);
                    for(int j=0;j<5;j++) Shape(obj,"Petal",PrimitiveType.Sphere,new Vector3(Mathf.Sin(j*1.257f)*.1f,.7f+Mathf.Cos(j*1.257f)*.085f,0),new Vector3(.14f,.14f,.08f),pink);
                    break;
                case PracticeProp.Cup:
                    Shape(obj,"Cup",PrimitiveType.Cylinder,new Vector3(0,.15f,0),new Vector3(.26f,.14f,.26f),ivory);
                    Disc(obj,"Tea",Vector3.up*.292f,.22f,wood);
                    Box(obj,"Handle",new Vector3(.15f,.15f,0),new Vector3(.12f,.12f,.07f),ivory);break;
                case PracticeProp.Record: case PracticeProp.Coin:
                    Disc(obj,"Disc",Vector3.zero,prop==PracticeProp.Coin?.32f:.60f,prop==PracticeProp.Coin?gold:dark);
                    Disc(obj,"Stamped centre",Vector3.up*.045f,.16f,prop==PracticeProp.Coin?wood:pink);break;
                case PracticeProp.Model:
                    Box(obj,"Base",Vector3.zero,new Vector3(.54f,.1f,.38f),wood);
                    Box(obj,"Frame",new Vector3(-.13f,.18f,0),new Vector3(.09f,.4f,.19f),teal);
                    Disc(obj,"Flywheel",new Vector3(.03f,.29f,-.04f),.35f,gold,true);break;
                case PracticeProp.Shoe:
                    Shape(obj,"Leather upper",PrimitiveType.Sphere,new Vector3(0,.078f,-.042f),new Vector3(.23f,.14f,.39f),cloth);
                    Shape(obj,"Heel cup",PrimitiveType.Sphere,new Vector3(0,.12f,.12f),new Vector3(.22f,.21f,.19f),cloth);
                    Shape(obj,"Ankle opening",PrimitiveType.Sphere,new Vector3(0,.209f,.105f),new Vector3(.15f,.034f,.115f),dark);
                    Shape(obj,"Running sole",PrimitiveType.Sphere,new Vector3(0,.019f,-.023f),new Vector3(.25f,.066f,.46f),ivory);
                    for(int j=0;j<3;j++)
                    {
                        var lace=Box(obj,"Lace",new Vector3(0,.143f+j*.009f,-.072f+j*.043f),new Vector3(.134f,.014f,.016f),ivory);
                        lace.localRotation=Quaternion.Euler(0,j%2==0?14:-14,0);
                    }
                    break;
                default:
                    Box(obj,"Container",new Vector3(0,.135f,0),new Vector3(.51f,.27f,.38f),wood);
                    Box(obj,"Banded rim",new Vector3(0,.28f,0),new Vector3(.53f,.045f,.40f),prop==PracticeProp.Basket?teal:ivory);break;
            }
            return obj;
        }

    }
}
