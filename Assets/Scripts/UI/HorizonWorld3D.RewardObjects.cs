// Restored from HORIZON c283f7f. See docs/REVEAL_RESTORATION.md.
using System.Collections.Generic;
using Horizon.Game;
using UnityEngine;

namespace Horizon.UI
{
    public sealed partial class HorizonWorld3D
    {
        // Numeric order follows this branch's ResourceDelta, where relation precedes money.
        private enum RewardObjectKind { EnergyCell, WarmLamp, FocusLens, ConnectionRing, MoneyWallet, ToolKit }
        private enum RewardObjectForm { Default, Cell, ParallelCells, CellPack, BatteryPack, StorageUnit, EnergyCore,
        SingleLens, DoubleLens, OpticalDevice, Coin, Wallet, CashBundle, Vault, Tool, ToolBox }
        private Mesh rewardRing,embossedCoin,precisionRing,fineRing,knurledBody;
        private readonly Dictionary<Transform, Vector3> rewardRestPositions = new Dictionary<Transform, Vector3>();
        private bool[] usesDevice;

        private static RewardObjectForm FormFor(RewardObjectKind kind, long magnitude)
        {
            if (kind == RewardObjectKind.EnergyCell) return magnitude >= 100 ? RewardObjectForm.EnergyCore : magnitude >= 20 ? RewardObjectForm.StorageUnit :
                magnitude >= 10 ? RewardObjectForm.BatteryPack : magnitude >= 5 ? RewardObjectForm.CellPack : magnitude >= 2 ? RewardObjectForm.ParallelCells : RewardObjectForm.Cell;
            if (kind == RewardObjectKind.FocusLens) return magnitude >= 5 ? RewardObjectForm.OpticalDevice : magnitude >= 2 ? RewardObjectForm.DoubleLens : RewardObjectForm.SingleLens;
            if (kind == RewardObjectKind.MoneyWallet) return magnitude >= 20 ? RewardObjectForm.Vault : magnitude >= 5 ? RewardObjectForm.CashBundle : magnitude >= 2 ? RewardObjectForm.Wallet : RewardObjectForm.Coin;
            if (kind == RewardObjectKind.ToolKit) return magnitude >= 5 ? RewardObjectForm.ToolBox : RewardObjectForm.Tool;
            return RewardObjectForm.Default;
        }

        private Transform BuildRewardObject(RewardObjectKind kind,RewardObjectForm form)
        {
            if(embossedCoin==null) embossedCoin=Own(HorizonRewardMeshes.Coin());
            Transform item = Group(kind.ToString(), echoResult);
            if (rewardRing == null) rewardRing = Own(HorizonSculpt.Torus(.42f, .065f));
            switch (kind)
            {
                case RewardObjectKind.EnergyCell:
                    BuildEnergyDevice(item, form); break;
                case RewardObjectKind.FocusLens:
                    Sculpt(item, "Optical rim", rewardRing, Vector3.zero, Vector3.one, gold);
                    Sculpt(item, "Rear optical bevel", rewardRing, new Vector3(0,0,.09f), Vector3.one*.96f, teal);
                    Transform lens = Shape(item, "Glass lens", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.75f,.025f,.75f), archiveGlass);
                    lens.localRotation = Quaternion.Euler(90,0,0);
                    if (form == RewardObjectForm.OpticalDevice)
                    {
                        Box(item,"Optical rail",new Vector3(0,-.49f,.35f),new Vector3(.8f,.1f,1.2f),teal);
                        for(int i=1;i<=2;i++)
                        { Transform stage=Group("Optical stage "+i,item); stage.localPosition=new Vector3(0,0,i*.36f);
                            Sculpt(stage,"Lens rim",rewardRing,Vector3.zero,Vector3.one,ivory);
                            Shape(stage,"Focusing glass",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.75f,.025f,.75f),archiveGlass).localRotation=Quaternion.Euler(90,0,0); }
                    }
                    break;
                case RewardObjectKind.WarmLamp:
                    Shape(item, "Lamp base", PrimitiveType.Cylinder, new Vector3(0,-.36f,0),new Vector3(.42f,.04f,.42f),wood);
                    Box(item, "Lamp stem", new Vector3(0,-.16f,0), new Vector3(.055f,.4f,.055f), ivory);
                    Shape(item,"Warm globe",PrimitiveType.Sphere,new Vector3(0,.12f,0),Vector3.one*.48f,gold);
                    Sculpt(item,"Lamp protective rim",rewardRing,new Vector3(0,-.1f,0),Vector3.one*.5f,ivory).localRotation=Quaternion.Euler(90,0,0); break;
                case RewardObjectKind.MoneyWallet:
                    BuildMoneyDevice(item, form); break;
                case RewardObjectKind.ConnectionRing:
                    Sculpt(item,"Player link",rewardRing,new Vector3(-.2f,0,0),Vector3.one*.7f,teal);
                    Transform other=Sculpt(item,"Other link",rewardRing,new Vector3(.2f,0,0),Vector3.one*.7f,ivory);
                    other.localRotation=Quaternion.Euler(0,75,0); break;
                case RewardObjectKind.ToolKit:
                    BuildToolDevice(item, form); break;
            }
            DetailRewardObject(item,kind);
            foreach(Renderer renderer in item.GetComponentsInChildren<Renderer>())
            {
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            if(kind==RewardObjectKind.ToolKit)
                foreach(Transform part in item.GetComponentsInChildren<Transform>(true))
                    rewardRestPositions[part]=part.localPosition;
            return item;
        }

        private Mesh energyCellMesh;
        private void BuildEnergyDevice(Transform item, RewardObjectForm form)
        {
            if(energyCellMesh==null) energyCellMesh=Own(HorizonSculpt.Profile("Rounded energy cell",new[] {
                new Vector2(0,-.5f),new Vector2(.42f,-.5f),new Vector2(.5f,-.42f),
                new Vector2(.5f,.41f),new Vector2(.42f,.5f),new Vector2(0,.5f) },24));
            bool storage=form==RewardObjectForm.StorageUnit || form==RewardObjectForm.EnergyCore;
            int count=form==RewardObjectForm.BatteryPack?6:storage?4:1;
            if(count>1) Box(item,"Battery carrier",new Vector3(0,-.37f,0),new Vector3(.85f,.1f,.58f),ivory);
            for(int i=0;i<count;i++)
            {
                Vector3 at=count==1?Vector3.zero:new Vector3((i%3-1)*.24f,0,(i/3-.5f)*.28f);
                Sculpt(item,"Energy cell "+i,energyCellMesh,at,new Vector3(.2f,.64f,.2f),teal);
                Sculpt(item,"Cell metal collar "+i,rewardRing,at+Vector3.up*.27f,Vector3.one*.25f,gold).localRotation=Quaternion.Euler(90,0,0);
                Shape(item,"Cell terminal "+i,PrimitiveType.Cylinder,at+Vector3.up*.34f,new Vector3(.08f,.035f,.08f),gold);
                Box(item,"Cell charge "+i,at+new Vector3(0,0,-.105f),new Vector3(.08f,.36f,.025f),portalLight);
            }
            if(storage)
            {
                Box(item,"Storage enclosure",new Vector3(0,-.05f,.18f),new Vector3(.95f,.9f,.12f),dark);
                Ring(item,"Storage induction ring",new Vector3(0,.55f,0),.48f,portalLight,false);
            }
            if(form==RewardObjectForm.EnergyCore)
            {
                Shape(item,"Energy core",PrimitiveType.Sphere,new Vector3(0,.65f,0),Vector3.one*.48f,warmLight);
                Ring(item,"Core rotor",new Vector3(0,.65f,0),.65f,gold,true);
            }
        }
        private void BuildMoneyDevice(Transform item, RewardObjectForm form)
        {
            Transform coins=Group("Money arriving",item);
            int count=form==RewardObjectForm.Coin?1:form==RewardObjectForm.Wallet?3:5;
            for(int i=0;i<count;i++)
            {
                if(form==RewardObjectForm.CashBundle || form==RewardObjectForm.Vault)
                    Box(coins,"Cash note "+i,new Vector3(0,i*.04f,0),new Vector3(.42f,.025f,.21f),ivory);
                else Sculpt(coins,"Coin "+i,embossedCoin,new Vector3(i*.09f,0,0),Vector3.one*.4f,gold).localRotation=Quaternion.Euler(90,0,0);
            }
            if(form==RewardObjectForm.Vault)
            {
                Box(item,"Vault body",new Vector3(0,-.12f,.19f),new Vector3(.85f,.85f,.3f),dark);
                Transform hinge=Group("Money opening",item); hinge.localPosition=new Vector3(-.43f,-.12f,0);
                Box(hinge,"Vault door",new Vector3(.43f,0,0),new Vector3(.85f,.83f,.09f),ivory);
                Ring(hinge,"Vault wheel",new Vector3(.43f,0,-.08f),.17f,gold,true);
            }
            else
            {
                Box(item,"Wallet receiving pocket",new Vector3(0,-.28f,.1f),new Vector3(.65f,.36f,.24f),wood);
                Transform hinge=Group("Money opening",item); hinge.localPosition=new Vector3(-.32f,-.1f,0);
                Box(hinge,"Wallet flap",new Vector3(.32f,0,0),new Vector3(.65f,.3f,.035f),dark);
            }
        }
        private void BuildToolDevice(Transform item, RewardObjectForm form)
        {
            bool box=form==RewardObjectForm.ToolBox || form==RewardObjectForm.Default;
            if(box)
            {
                Box(item,"Tool case",new Vector3(0,-.3f,.08f),new Vector3(.84f,.35f,.48f),ivory);
                Box(item,"Toolbox handle",new Vector3(0,-.05f,.13f),new Vector3(.34f,.06f,.08f),gold);
            }
            int count=box?3:1;
            for(int i=0;i<count;i++)
            {
                Transform tool=Group("Assembled tool "+i,item); tool.localPosition=new Vector3((i-(count-1)*.5f)*.25f,.15f,0);
                Box(tool,"Tool shaft",Vector3.zero,new Vector3(.065f,.43f,.065f),wood);
                Box(tool,"Tool head",new Vector3(0,.22f,0),new Vector3(.23f,.13f,.12f),ivory);
                Box(tool,"Tool joint",new Vector3(0,.15f,0),new Vector3(.10f,.07f,.09f),gold);
            }
        }
        private void DetailRewardObject(Transform item,RewardObjectKind kind)
        {
            if(precisionRing==null)
            {
                precisionRing=Own(HorizonSculpt.Torus(.42f,.022f));
                fineRing=Own(HorizonSculpt.Torus(.42f,.009f));
                knurledBody=Own(HorizonSculpt.Profile("Machined bevel collar",new[] {
                    new Vector2(.32f,-.06f),new Vector2(.4f,-.06f),new Vector2(.44f,-.025f),
                    new Vector2(.44f,.025f),new Vector2(.4f,.06f),new Vector2(.32f,.06f) },48));
            }
            if(kind==RewardObjectKind.EnergyCell)
            {
                float radius=.22f;
                for(int row=0;row<3;row++)
                {
                    Transform collar=Sculpt(item,"Machined energy collar "+row,knurledBody,
                        new Vector3(0,-.25f+row*.25f,0),Vector3.one*(radius/.42f),gold);
                    for(int tick=0;tick<8;tick++)
                    {
                        float a=tick*Mathf.PI/4;
                        Soft(collar,"Collar cooling flute "+tick,new Vector3(Mathf.Cos(a)*.43f,0,Mathf.Sin(a)*.43f),new Vector3(.035f,.09f,.035f),ivory);
                    }
                }
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    Transform hinge=Group("Cinematic casing leaf "+i,item);
                    hinge.localPosition=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                    hinge.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);
                    Soft(hinge,"Enamel energy shield",Vector3.zero,new Vector3(.15f,.5f,.035f),enamel);
                    Soft(hinge,"Energy shield inlay",new Vector3(0,0,-.025f),new Vector3(.035f,.33f,.015f),portalLight);
                }
            }
            if(kind==RewardObjectKind.FocusLens)
            {
                for(int side=0;side<2;side++)
                {
                    Sculpt(item,"Polished optical bezel "+side,precisionRing,new Vector3(0,0,side==0?-.055f:.13f),Vector3.one*1.14f,gold);
                    for(int tick=0;tick<12;tick++)
                    {
                        float a=tick*Mathf.PI/6;
                        Soft(item,"Focus calibration tooth "+side+" "+tick,new Vector3(Mathf.Cos(a)*.46f,Mathf.Sin(a)*.46f,side==0?-.06f:.14f),
                            new Vector3(.027f,.085f,.055f),tick%3==0?gold:ivory).localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);
                    }
                }
                Sculpt(item,"Glass optical reticle",fineRing,new Vector3(0,0,-.075f),Vector3.one*.74f,portalLight);
            }
            if(kind==RewardObjectKind.WarmLamp)
            {
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    Soft(item,"Lantern protective rib "+i,new Vector3(Mathf.Cos(a)*.25f,.1f,Mathf.Sin(a)*.25f),new Vector3(.024f,.5f,.024f),gold);
                }
                for(int row=0;row<2;row++)
                    Sculpt(item,"Warm lamp machined trim "+row,precisionRing,new Vector3(0,-.13f+row*.48f,0),Vector3.one*.64f,gold).localRotation=Quaternion.Euler(90,0,0);
                Shape(item,"Warm filament",PrimitiveType.Sphere,new Vector3(0,.13f,-.18f),new Vector3(.13f,.25f,.13f),warmLight);
            }
            if(kind==RewardObjectKind.MoneyWallet || kind==RewardObjectKind.ToolKit)
            {
                Transform shell=Soft(item,"Bevelled fitted case",new Vector3(0,-.28f,.13f),new Vector3(.87f,.43f,.49f),kind==RewardObjectKind.MoneyWallet?wood:enamel);
                for(int side=-1;side<=1;side+=2)
                {
                    Soft(item,"Case metallic corner "+side,new Vector3(side*.38f,-.28f,-.11f),new Vector3(.075f,.38f,.055f),gold);
                    Soft(item,"Case latch "+side,new Vector3(side*.24f,-.14f,-.135f),new Vector3(.1f,.085f,.035f),ivory);
                }
                for(int stitch=0;stitch<9;stitch++)
                    Soft(shell,"Fitted case stitch "+stitch,new Vector3((stitch-4)*.09f,-.34f,-.53f),new Vector3(.045f,.017f,.015f),gold);
            }
            if(kind==RewardObjectKind.ConnectionRing)
            {
                foreach(Transform link in item.GetComponentsInChildren<Transform>())
                {
                    if(!link.name.Contains("link") || link.GetComponent<MeshFilter>()==null) continue;
                    Sculpt(link,"Engraved outer link band",fineRing,new Vector3(0,0,-.08f),Vector3.one*1.12f,gold);
                    for(int stud=0;stud<8;stud++)
                    {
                        float a=stud*Mathf.PI/4;
                        Shape(link,"Link coordinate stud "+stud,PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*.42f,Mathf.Sin(a)*.42f,-.06f),Vector3.one*.055f,ivory);
                    }
                }
            }
        }

        private void PoseResourceMechanism(Transform item,RewardObjectKind kind,float assembled)
        {
            float gap=1-assembled;
            switch(kind)
            {
                case RewardObjectKind.FocusLens:
                    Transform lens=item.Find("Glass optical reticle");
                    lens.localPosition=Vector3.back*.075f+Vector3.back*(gap*.28f);
                    lens.localScale=Vector3.one*.74f*(1+gap*.45f);
                    Transform rear=item.Find("Rear optical bevel");
                    rear.localPosition=Vector3.forward*.09f+Vector3.forward*(gap*.31f);
                    break;
                case RewardObjectKind.ConnectionRing:
                    Transform left=item.Find("Player link"), right=item.Find("Other link");
                    left.localPosition=Vector3.left*.2f+Vector3.left*(gap*.16f);
                    right.localPosition=Vector3.right*.2f+new Vector3(gap*.36f,gap*.16f,-gap*.18f);
                    right.localRotation=Quaternion.Euler(0,75,0)*Quaternion.Euler(gap*35,-gap*55,0);
                    break;
            }

            if(kind!=RewardObjectKind.ToolKit || !item.gameObject.activeInHierarchy) return;
            foreach(var pair in rewardRestPositions)
            {
                Transform part=pair.Key;
                if(!part.IsChildOf(item)) continue;
                Vector3 rest=pair.Value;
                if(part.name=="Tool head") part.localPosition=rest+new Vector3(.35f,.4f,0)*gap;
                if(part.name=="Tool joint") part.localPosition=rest+new Vector3(-.4f,.15f,0)*gap;
                if(part.name.StartsWith("Assembled tool"))
                {
                    int index=part.GetSiblingIndex();
                    float filled=Mathf.Clamp01((assembled-Mathf.Max(0,index-2)*.16f)/.65f);
                    part.localPosition=rest+Vector3.up*(1-filled)*.9f;
                }
            }
        }
    }
}
