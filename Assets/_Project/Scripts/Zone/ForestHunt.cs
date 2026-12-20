using UnityEngine;

namespace DongHwa.Zone
{
    // Patrol, suspicion and pursuit belong to the forest phase only.
    sealed class ForestHunt
    {
        const float Range=5.4f, Sine=.61566f;
        const int Rays=53, Count=6;
        readonly PackRoutes routes=new();
        readonly Material ground;
        readonly Vector4[] cones=new Vector4[Count];
        readonly float[] heat=new float[Count];
        readonly byte[] rays=new byte[Count*Rays];
        readonly Texture2D sight;
        readonly Player player;
        readonly Camera camera;
        readonly Enemy[] reserve=new Enemy[12];
        readonly Enemy[] scouts=new Enemy[Count];
        readonly Vector2[] left=new Vector2[Count], right=new Vector2[Count];
        readonly bool[] east=new bool[Count];
        readonly float[] pause=new float[Count];
        float nextScan,nextWave;
        int deployed;
        public bool Alert {get; private set;}
        public float Suspicion {get; private set;}
        public int Deployed => deployed;

        public ForestHunt(Player hero,Camera view,Material mat,System.Func<PackRank,Enemy> create)
        {
            player=hero;
            camera=view;
            ground=mat;
            sight=new Texture2D(Rays,Count,TextureFormat.R8,false,true) {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
            if(ground) ground.SetTexture("_Sight",sight);
            // Short patrols alternate with clear crossings and optional bypasses.
            Vector3[] beats={
                new(250,298,518),new(367,438,451),new(463,546,351),
                new(632,708,259),new(753,824,257),new(851,909,210)
            };
            for(int i=0;i<Count;i++)
            {
                var b=beats[i];
                left[i]=WoodlandMask.World(new(b.x,b.z));
                right[i]=WoodlandMask.World(new(b.y,b.z));
                east[i]=i%2==0;
                var wolf=scouts[i]=create(PackRank.Wolf);
                wolf.transform.position=east[i]?left[i]:right[i];
                wolf.ActivateScout(this,hero);
            }
            for(int i=0;i<reserve.Length;i++)
            {
                var wolf=reserve[i]=create(i%4==0 ? PackRank.Commander : PackRank.Wolf);
                wolf.gameObject.SetActive(false);
            }
        }

        public void Alarm()
        {
            if(Alert || player.InStory || player.Dead) return;
            Alert=true;
            if(ground) ground.SetFloat("_Hunt",1);
            routes.Refresh(player.transform.position);
            Reinforce();
        }

        void Reinforce()
        {
            int end=Mathf.Min(deployed+4,reserve.Length);
            while(deployed<end && Enemy.Alive.Count<15)
            {
                if(!routes.Spawn(camera.transform.position,deployed,out var point)) break;
                var wolf=reserve[deployed++];
                wolf.transform.position=point;
                wolf.gameObject.SetActive(true);
                wolf.ActivateScout(this,player);
            }
            nextWave=Time.time+2.6f;
        }

        public Vector2 Track(Vector2 pos)=>routes.Direction(pos);

        public void Tick()
        {
            if (Alert)
            {
                routes.Refresh(player.transform.position);
                if(deployed<reserve.Length && Time.time>=nextWave) Reinforce();
                return;
            }
            bool sample=Time.time>=nextScan;
            if(sample) nextScan=Time.time+.065f;
            Suspicion=0;
            for(int i=0;i<Count;i++)
            {
                var wolf=scouts[i];
                if(!wolf || wolf.Dead) {cones[i]=default;continue;}
                Vector2 dest=east[i]?right[i]:left[i];
                Vector2 pos=wolf.transform.position;
                if(Time.time>=pause[i])
                {
                    if((dest-pos).sqrMagnitude<.005f)
                    {
                        east[i]=!east[i];
                        pause[i]=Time.time+.85f;
                        sample=true;
                    }
                    else if(heat[i]<=0)
                        wolf.Patrol(Vector2.MoveTowards(pos,dest,Time.deltaTime*1.16f)-pos);
                }
                pos=wolf.transform.position;
                float sign=east[i]?1:-1;
                wolf.LookEast(east[i],Time.time<pause[i] || heat[i]>0);
                cones[i]=new(pos.x,pos.y,sign,Range);
                Vector2 delta=(Vector2)player.transform.position-pos;
                bool seen=delta.sqrMagnitude<Range*Range &&
                    delta.x*sign>0 && Mathf.Abs(delta.y)<=Sine*delta.magnitude
                    && ForestRoutes.Clear(pos,player.transform.position);
                heat[i]=Mathf.Clamp01(heat[i]+Time.deltaTime*(seen?2.25f:-1.75f));
                Suspicion=Mathf.Max(Suspicion,heat[i]);
                if(heat[i]>=1){Alarm();return;}
                if(!sample) continue;
                for(int j=0;j<Rays;j++)
                {
                    float y=Sine*(2f*j/(Rays-1)-1);
                    var dir=new Vector2(sign*Mathf.Sqrt(1-y*y),y);
                    float distance=ForestRoutes.Ray(pos,dir,Range);
                    rays[i*Rays+j]=(byte)Mathf.RoundToInt(255*distance/Range);
                }
            }
            if(!ground) return;
            if(sample)
            {
                sight.SetPixelData(rays,0);
                sight.Apply(false,false);
            }
            ground.SetVectorArray("_Cones",cones);
            ground.SetFloatArray("_Heat",heat);
        }

        public void Dispose()
        {
            // A dying wolf has already left Enemy.Alive and may still be fading.
            foreach (var scout in scouts)
                if (scout && scout.Dead) scout.gameObject.SetActive(false);
            for (int i=0; i<deployed; i++)
                if (reserve[i] && reserve[i].Dead) reserve[i].gameObject.SetActive(false);
            if (ground)
            {
                ground.SetFloat("_Hunt",0);
                System.Array.Clear(cones,0,cones.Length);
                ground.SetVectorArray("_Cones",cones);
            }
            for(int i=deployed;i<reserve.Length;i++)
                if(reserve[i]) Object.Destroy(reserve[i].gameObject);
            Object.Destroy(sight);
        }
    }
}
