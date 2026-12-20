using UnityEngine;

namespace DongHwa.Common
{
    // One yaw for the torso, independent distance-based steps in world space.
    public sealed class StrideView
    {
        const int Size=76, Rows=32, Columns=14;
        const float Sector=360f/Rows;
        readonly SpriteRenderer body;
        readonly SpriteRenderer[] boots=new SpriteRenderer[2];
        readonly Sprite[] frames=new Sprite[Rows*Columns];
        readonly Texture2D atlas;
        readonly float ppu;
        float angle, phase, weight;
        Vector2 axis;
        int row;
        bool initialized;

        public int Row => row;
        public StrideView(SpriteRenderer renderer,bool hood=false)
        {
            body=renderer;
            ppu=hood?32f:55.466667f;
            atlas=Resources.Load<Texture2D>(hood?"HoodStride":"HeroStride");
            for(int i=0;i<2;i++)
            {
                var boot=new GameObject(hood?"Hood boot":"Boot").AddComponent<SpriteRenderer>();
                boot.transform.SetParent(body.transform,false);
                boot.sortingLayerID=body.sortingLayerID;
                boot.enabled=false;
                boots[i]=boot;
            }
        }

        Sprite Frame(int heading,int column)
        {
            int index=heading*Columns+column;
            if(!frames[index])
            {
                var rect=new Rect(column*Size,(Rows-1-heading)*Size,Size,Size);
                var sprite=Sprite.Create(atlas,rect,new Vector2(.5f,8f/Size),ppu,0,SpriteMeshType.FullRect);
                sprite.name=$"{atlas.name}_{heading:00}_{column:00}";
                frames[index]=sprite;
            }
            return frames[index];
        }

        public void Reset(Vector2 look)
        {
            angle=Mathf.Atan2(look.y,look.x)*Mathf.Rad2Deg;
            row=(Mathf.RoundToInt(angle/Sector)+Rows)%Rows;
            weight=phase=0;
            axis=Vector2.zero;
            initialized=true;
        }

        // Keep the last displayed heading and gait across a swing. Windup borrows
        // the shortest arc from locomotion and ends exactly on the contact row.
        public void ActionPose(Vector2 aim,float progress)
        {
            foreach(var boot in boots) boot.enabled=false;
            if(!initialized) Reset(aim);
            float target=Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg;
            angle=Mathf.LerpAngle(angle,target,progress);
            row=(Mathf.RoundToInt(angle/Sector)+Rows)%Rows;
        }

        public void Draw(Vector2 look,Vector2 displacement,float dt)
        {
            if(!initialized) Reset(look);
            float target=Mathf.Atan2(look.y,look.x)*Mathf.Rad2Deg;
            float error=Mathf.DeltaAngle(angle,target);
            // Wrap through east. A small overlap between sectors suppresses cursor jitter.
            angle+=Mathf.Clamp(error*(1-Mathf.Exp(-32*dt)),-1080*dt,1080*dt);
            angle=Mathf.Repeat(angle,360);
            if(Mathf.Abs(Mathf.DeltaAngle(row*Sector,angle))>Sector*.61f)
                row=Mathf.RoundToInt(angle/Sector)%Rows;

            float distance=displacement.magnitude;
            bool walking=distance>.0001f;
            if(walking)
            {
                var next=displacement/distance;
                axis=weight==0?next:Vector2.Lerp(axis,next,1-Mathf.Exp(-24*dt));
                phase=Mathf.Repeat(phase+distance/1.42f,1);
            }
            weight=Mathf.MoveTowards(weight,walking?1:0,dt*12);
            int frame=weight>.05f?Mathf.FloorToInt(phase*12):12;
            body.flipX=false;
            body.sprite=Frame(row,frame);
            float yaw=angle*Mathf.Deg2Rad;
            Vector2 forward=new Vector2(Mathf.Cos(yaw),Mathf.Sin(yaw));
            float lateral=forward.x*axis.y-forward.y*axis.x;
            float side=Mathf.Abs(lateral)*weight;
            float reverse=Mathf.Max(0,-Vector2.Dot(forward,axis))*weight;
            float stride=weight*Mathf.Cos(phase*2*Mathf.PI);
            // Lift the returning foot. The other foot travels against the world step.
            float rise=-weight*Mathf.Sin(phase*2*Mathf.PI);
            float pixelScale=ppu<40 ? .78f : 1f;
            // Turn the toes partway into a strafe. A backstep still faces the target.
            int toes=(row+Mathf.RoundToInt(lateral*weight*3)+Rows)%Rows;
            Sprite shoe=Frame(toes,13);
            float front=Mathf.Abs(forward.y);
            float spread=2.6f+1.8f*front+.55f*side;
            float reach=Mathf.Lerp(6.3f,3.1f,front)*(1-.20f*reverse);
            for(int i=0;i<2;i++)
            {
                int sign=i==0?1:-1;
                float x=sign*(spread+axis.x*stride*reach);
                float y=sign*(axis.y*stride*(3.8f-.8f*reverse)-forward.x*1.15f)
                    +Mathf.Max(0,sign*rise)*(3f-.75f*side);
                var boot=boots[i];
                boot.transform.localPosition=new Vector3(Mathf.Round(x*pixelScale),Mathf.Round(y*pixelScale),0)/ppu;
                // Pivot at the ankle. Keep the top of the moving leg under the skirt when strafing.
                float ankleOffset = (x-sign*spread)*pixelScale;
                float lean = Mathf.Clamp(Mathf.Atan2(ankleOffset,13f)*Mathf.Rad2Deg,-23,23);
                boot.transform.localRotation = Quaternion.Euler(0,0,lean);
                boot.sortingOrder=body.sortingOrder-(y>0 ? 2:1);
                boot.color=body.color;
                boot.sprite=shoe;
                boot.enabled=true;
            }
        }

        public void Hide()
        {
            foreach(var boot in boots) if(boot) boot.enabled=false;
            initialized=false;
        }

        public void Dispose()
        {
            foreach(var boot in boots) if(boot) Object.Destroy(boot.gameObject);
            foreach(var frame in frames) if(frame) Object.Destroy(frame);
        }
    }
}
