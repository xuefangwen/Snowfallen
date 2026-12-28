using Godot;

namespace SnowfallenMod.SnowfallenCode.Animation;

internal partial class MysticFoxSpiritRig : Node2D
{
    const string Folder="res://Snowfallen/Images/Vfx/MysticFox/Skeletal/";
    const float Cell=724;
    public const int BoneCount=10;
    public sealed class Tail
    {
        public Node2D Root; public Skeleton2D Skeleton; public Bone2D[] Bones;
        public float[] RestRotations; public Polygon2D Skin; public Line2D Wire; public Vector2 Tip;
    }
    public List<Tail> Tails=new();
    Polygon2D bodySkin;
    Vector2[] bodyRest, bodyUV, bodyDelta, bodyPose;
    public bool BodyBreathing=true;
    public int BodyVertexCount=>bodyRest.Length;
    public float BodyPhase {get;private set;}
    public static Vector2 BodyWarp(Vector2 p,float breath)
    {
        // Work in original source pixels. Feet and the tail/body attachment stay pinned.
        float feet=1-Mathf.SmoothStep(985,1045,p.Y);
        float attachment=1-Mathf.Exp(-p.DistanceSquaredTo(new Vector2(760,850))/5400f);
        float chest=Mathf.Exp(-Mathf.Pow((p.X-1010)/125f,2)-Mathf.Pow((p.Y-905)/130f,2));
        float belly=Mathf.Exp(-Mathf.Pow((p.X-850)/145f,2)-Mathf.Pow((p.Y-935)/95f,2));
        float head=Mathf.SmoothStep(890,1030,p.X)*(1-Mathf.SmoothStep(870,960,p.Y));
        Vector2 offset=new((p.X-950)*0.017f*chest+(p.X-840)*0.018f*belly,-7.5f*chest+4.5f*belly);
        // A small head/neck nod follows the chest without scaling the whole fox.
        var pivot=new Vector2(1010,900);
        offset+=head*((p-pivot).Rotated(0.006f)-(p-pivot)+new Vector2(0,-4.5f));
        return p+offset*(breath*feet*attachment);
    }
    void BuildBody(Vector2[] contour)
    {
        var triangles=Geometry2D.TriangulatePolygon(contour);
        var uv=new List<Vector2>();var faces=new Godot.Collections.Array();
        void AddTriangle(Vector2 a,Vector2 b,Vector2 c,int depth)
        {
            if(depth>0)
            {
                var ab=(a+b)/2;var bc=(b+c)/2;var ca=(c+a)/2;
                AddTriangle(a,ab,ca,depth-1);AddTriangle(ab,b,bc,depth-1);
                AddTriangle(ca,bc,c,depth-1);AddTriangle(ab,bc,ca,depth-1);return;
            }
            int n=uv.Count;uv.Add(a);uv.Add(b);uv.Add(c);faces.Add(new int[]{n,n+1,n+2});
        }
        for(int i=0;i<triangles.Length;i+=3)AddTriangle(contour[triangles[i]],contour[triangles[i+1]],contour[triangles[i+2]],3);
        bodyUV=uv.ToArray();bodyRest=bodyUV.Select(p=>p*(Cell/1254f)-Vector2.One*Cell/2).ToArray();
        bodyDelta=bodyUV.Select(p=>(BodyWarp(p,1)-p)*(Cell/1254f)).ToArray();bodyPose=new Vector2[bodyRest.Length];
        bodySkin=new Polygon2D{Name="OriginalFoxBody",Texture=LoadImage("original_fox.png"),Polygon=bodyRest,UV=bodyUV,Polygons=faces,TextureFilter=TextureFilterEnum.Linear};
        AddChild(bodySkin);
    }
    void PoseBody(float time)
    {
        BodyPhase=BodyBreathing?Mathf.Sin(time*Mathf.Tau/4.2f):0;
        // Precompute the spatial falloff once; only blend the reusable pose buffer per frame.
        for(int i=0;i<bodyPose.Length;i++)bodyPose[i]=bodyRest[i]+bodyDelta[i]*BodyPhase;
        bodySkin.Polygon=bodyPose;
    }
    public bool ShowBones; public Vector2 Home; public float BreathingOffset {get;private set;}
    static readonly Dictionary<string,Texture2D> Cache=new();
    static Texture2D LoadImage(string name)
    {
        if(!Cache.TryGetValue(name,out var t)) {using var im=Image.LoadFromFile(Folder+name);if(im is null||im.IsEmpty())throw new InvalidOperationException("Missing fox rig layer: "+Folder+name);t=ImageTexture.CreateFromImage(im);Cache[name]=t;}return t;
    }
    public void Build(float width,float opacity,bool wires=false)
    {
        Scale=Vector2.One*(width/Cell);Modulate=new Color(1,1,1,opacity);ShowBones=wires;
        // Original fan tip positions. Every layer has its own root transform and skeleton.
        Add("A",new(600,50),[new(700,1180),new(805,1040),new(650,890),new(620,760),new(780,600),new(835,440),new(720,250),new(520,90),new(365,55)]);
        Add("B",new(960,200),[new(330,660),new(370,585),new(330,485),new(345,395),new(470,330),new(590,270),new(535,140)],true);
        Add("C",new(1190,500),[new(560,1195),new(720,1100),new(685,970),new(520,810),new(560,650),new(820,515),new(1060,445),new(1160,300),new(1080,85)]);
        Add("D",new(680,1210),[new(815,1170),new(820,1020),new(560,920),new(440,800),new(495,610),new(700,520),new(850,400),new(790,270),new(660,180),new(650,50)]);
        Add("E",new(165,1060),[new(940,1185),new(980,1020),new(920,820),new(800,640),new(655,530),new(590,380),new(450,250),new(300,235),new(180,310)]);
        Add("F",new(30,790),[new(760,1190),new(850,1040),new(950,850),new(930,650),new(820,450),new(650,260),new(420,150),new(195,215)]);
        Add("G",new(60,470),[new(850,1190),new(950,1000),new(980,800),new(900,600),new(700,400),new(450,220),new(150,270)]);
        Add("H",new(205,230),[new(760,1190),new(840,1000),new(850,780),new(720,570),new(600,400),new(400,250),new(165,295)]);
        Vector2[] contour=[new(665,875),new(730,820),new(875,800),new(925,745),new(940,680),new(965,655),new(985,615),new(1005,580),new(1025,660),new(1070,735),new(1120,780),new(1140,820),new(1195,850),new(1210,875),new(1185,890),new(1100,880),new(1065,910),new(1070,960),new(1090,1005),new(1175,1015),new(1195,1060),new(1045,1075),new(955,1025),new(920,1040),new(950,1060),new(925,1080),new(800,1070),new(740,1020),new(625,1010),new(620,940)];
        BuildBody(contour);
    }
    void Add(string id,Vector2 target,Vector2[] path,bool atlas=false)
    {
        var texture=LoadImage(atlas?"two_tail_atlas.png":"tail_"+id+".png");
        // Coordinates measured on 1254px source, B retains its original 724px cell.
        float unit=atlas?1:Cell/1254f;
        // D's generated layer kept the original downward blue tip; its narrow top is the root.
        if(id=="D")path=path.Reverse().ToArray();
        path=path.Select(p=>p*unit).ToArray();
        var tail=BuildTail("Tail"+id,texture,atlas?new Vector2(Cell*2,0):Vector2.Zero,unit,path[0],new Rect2(0,0,Cell,Cell),path,Color.FromHsv(Tails.Count/8f,0.65f,1));
        var desired=(target-new Vector2(760,850))*(Cell/1254f);
        var source=path[^1]-path[0];
        tail.Root.Position=new Vector2(760,850)*(Cell/1254f)-Vector2.One*Cell/2;
        tail.Root.Rotation=desired.Angle()-source.Angle();
        tail.Root.Scale=Vector2.One*desired.Length()/source.Length();
        Tails.Add(tail);
    }
    Tail BuildTail(string name,Texture2D texture,Vector2 uvOffset,float unit,Vector2 rootPoint,Rect2 crop,Vector2[] path,Color wireColor)
    {
        path=SmoothPath(path,BoneCount+1);
        var tailRoot=new Node2D {Name=name,Position=Vector2.Zero};
        AddChild(tailRoot);
        var skeleton=new Skeleton2D {Name="Skeleton2D"};tailRoot.AddChild(skeleton);
        var bones=new Bone2D[BoneCount];var rest=new float[BoneCount];
        for(int i=0;i<BoneCount;i++)
        {
            float worldAngle=(path[i+1]-path[i]).Angle();
            float parentAngle=i==0?0:(path[i]-path[i-1]).Angle();
            var bone=new Bone2D {Name=$"Joint{i}",Position=i==0?Vector2.Zero:new Vector2(path[i].DistanceTo(path[i-1]),0),Rotation=worldAngle-parentAngle};
            bone.SetAutocalculateLengthAndAngle(false);bone.SetLength(path[i+1].DistanceTo(path[i]));bone.SetBoneAngle(0);
            if(i==0)skeleton.AddChild(bone);else bones[i-1].AddChild(bone);
            bone.Rest=bone.Transform;bones[i]=bone;rest[i]=bone.Rotation;
        }
        const int cols=32,rows=64;
        var vertices=new Vector2[(cols+1)*(rows+1)];var uv=new Vector2[vertices.Length];
        var triangles=new Godot.Collections.Array();
        var weights=new float[BoneCount][];for(int i=0;i<BoneCount;i++)weights[i]=new float[vertices.Length];
        for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++)
        {
            int v=y*(cols+1)+x;
            Vector2 p=crop.Position+crop.Size*new Vector2(x/(float)cols,y/(float)rows);
            vertices[v]=p-rootPoint;uv[v]=p/unit+uvOffset;
            float best=float.MaxValue,u=0;
            for(int b=0;b<BoneCount;b++)
            {
                var d=path[b+1]-path[b];float t=Mathf.Clamp((p-path[b]).Dot(d)/d.LengthSquared(),0,1);
                float distance=p.DistanceSquaredTo(path[b]+d*t);
                if(distance<best){best=distance;u=b+t;}
            }
            // Smoothly share deformation across neighboring bones; pin the root.
            int low=Math.Max(0,(int)u-1),high=Math.Min(BoneCount-1,(int)u+2);
            float total=0;
            for(int b=low;b<=high;b++){float d=(u-(b+0.25f))/0.78f;weights[b][v]=Mathf.Exp(-0.5f*d*d);total+=weights[b][v];}
            float pin=1-Mathf.SmoothStep(0,0.8f,u);
            for(int b=0;b<BoneCount;b++)weights[b][v]=weights[b][v]/total*(1-pin)+(b==0?pin:0);
            if(x<cols&&y<rows)
            {
                int w=v+cols+1;triangles.Add(new int[]{v,v+1,w});triangles.Add(new int[]{v+1,w+1,w});
            }
        }
        var skin=new Polygon2D {Name="WeightedTailSkin",Texture=texture,Polygon=vertices,UV=uv,Polygons=triangles,TextureFilter=TextureFilterEnum.Linear};
        tailRoot.AddChild(skin);skin.Skeleton=skin.GetPathTo(skeleton);
        for(int i=0;i<BoneCount;i++)skin.AddBone(skeleton.GetPathTo(bones[i]),weights[i]);
        var wire=new Line2D {Name="BoneGuide",Width=2,DefaultColor=wireColor,Antialiased=true,ZIndex=5};
        tailRoot.AddChild(wire);
        return new Tail {Root=tailRoot,Skeleton=skeleton,Bones=bones,RestRotations=rest,Skin=skin,Wire=wire,Tip=new Vector2(path[^1].DistanceTo(path[^2]),0)};
    }
    static Vector2[] SmoothPath(Vector2[] control,int count)
    {
        var dense=new List<Vector2>();
        for(int s=0;s<control.Length-1;s++)for(int n=0;n<32;n++)
        {
            float t=n/32f,t2=t*t,t3=t2*t;
            var a=control[Math.Max(0,s-1)];var b=control[s];var c=control[s+1];var d=control[Math.Min(control.Length-1,s+2)];
            dense.Add(0.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t2+(-a+3*b-3*c+d)*t3));
        }
        dense.Add(control[^1]);
        var distance=new float[dense.Count];for(int i=1;i<dense.Count;i++)distance[i]=distance[i-1]+dense[i].DistanceTo(dense[i-1]);
        var result=new Vector2[count];int at=1;
        for(int i=0;i<count;i++)
        {
            float target=distance[^1]*i/(count-1);
            while(at<distance.Length-1&&distance[at]<target)at++;
            float t=(target-distance[at-1])/Mathf.Max(0.0001f,distance[at]-distance[at-1]);
            result[i]=dense[at-1].Lerp(dense[at],t);
        }
        return result;
    }
    public void Pose(float time,int enabledMask=255)
    {
        PoseBody(time);
        BreathingOffset=Mathf.Sin(time*Mathf.Tau/4.2f)*3f;
        Position=Home+new Vector2(0,BreathingOffset);
        for(int i=0;i<Tails.Count;i++)Animate(Tails[i],time,8.4f/(2+i%3),i*1.31f,(enabledMask&(1<<i))!=0);
    }
    void Animate(Tail tail,float time,float period,float phase,bool move)
    {
        for(int i=0;i<BoneCount;i++)
        {
            float u=i/(float)(BoneCount-1);
            float amp=0.006f+0.080f*Mathf.Pow(u,1.2f);
            float wave=Mathf.Sin(time*Mathf.Tau/period+phase-u*5.1f);
            float secondary=Mathf.Sin(time*Mathf.Tau/(period*0.5f)+phase*0.7f-u*6.5f)*0.022f*u;
            tail.Bones[i].Rotation=tail.RestRotations[i]+(move?amp*wave+secondary:0);
        }
        tail.Wire.Visible=ShowBones;
        if(ShowBones)
        {
            var points=new Vector2[BoneCount+1];for(int i=0;i<BoneCount;i++)points[i]=tail.Root.ToLocal(tail.Bones[i].GlobalPosition);
            points[BoneCount]=tail.Root.ToLocal(tail.Bones[^1].ToGlobal(tail.Tip));tail.Wire.Points=points;
        }
    }
}
