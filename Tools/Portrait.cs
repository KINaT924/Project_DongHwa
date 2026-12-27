// Native pixel drawings. Anchor at the nape, with the hem of the hair behind the scarf.
// Hair strands and the two asymmetric eyes are part of the drawing. No subpixel rotation.
static class Portrait
{
    static readonly string[] ThreeQuarter = {
        ".................kkk............",
        "...............kkhhhkkk.........",
        "............kkkkkkkhhkkkk.......",
        "...........kktttthhktttkkk......",
        "..........kktttthhkkkkthhkk.....",
        ".........kktttkkkkhhkkkhkhkk....",
        ".........ktttkkttttthhkkkkhk....",
        ".........kttkkttttthhkkttkkhk...",
        "........kttkkttttthhkkktthkktk..",
        ".......kktkkttttthhtthktthhkkk..",
        ".....kkktkkttttkktttthkhthhtkkk.",
        "....kk.kkkttkkkktttthhkhpkhttkk.",
        "....k.kkkttkkttttttkhhkhfkttthkk",
        "......kktkktttthttkttkktfpkktt.k",
        ".kkk..ktkkkkkhhkkkttkpktffkktk.k",
        "kk..hhttkkkkhtkkkttkpfkfmfpktkk.",
        ".kk.hhhhkktttkkkttkpktfffkkkttk.",
        "..kkkkkkkhhkkkttkkpffkffkrwkk.k.",
        ".kk..kkthhkkktttkpkkkffffbcktk..",
        ".k...kktkkktkkppkkwrbfffffktk...",
        "....kkktkkttkkppkpcbbfffffkktk..",
        "....kkttkttktkkkhkkffffmfkk.tk..",
        "......kkktkkk.kkhtkkpppkk..k....",
        ".......kk.kkk...kk.kkkk........."
    };

    static readonly string[] Profile = {
        ".................kkk............",
        "..............kkkhhhkkk.........",
        "...........kkkttkkkhhtkkk.......",
        "..........kktttthhkkttttkk......",
        ".........kkttthhkkkthhhkkhk.....",
        "........ktthtkkktttkktthkkhk....",
        ".......ktthkkkttttthhkkttkkhk...",
        ".......ktkktttttthhhkkttthktk...",
        "......ktkktttttthhkktttthhkkhk..",
        "....kkktktttkkkhttktttthhkkttk..",
        "...kk.ktttkkkttttkkttthhktkthtk.",
        "...k.kttkkkttttkkttttthkktpkthk.",
        ".....ktkkttttthkktttthkkhtfpktk.",
        "..k.kttttttthhkttttthkktktffktk.",
        ".k.khttttthhkktkttthkkptkffmpkk.",
        ".kkhtkkkkkkttkkttthktpftkfpkktk.",
        "..kkkkkthhtkkkttthkkpffkkfkkk.k.",
        ".kkttthhkkkttttthkppffftkfwrbk..",
        "..kkkkktttttkkthkppkfptkffcbbfk.",
        "....kkttkttktthkktppttkkfffffk..",
        "....kttkkttkttkttktkttkffffmk...",
        "....ktkkttkkktttkkkktkppfffkk...",
        ".....k.kkktkktkkkptkkppkkkk.....",
        ".......kk.kkk.kk.kkkkkk........."
    };

    static readonly string[] Front = {
        ".............kkkk.............",
        "..........kkktthhkkk..........",
        "........kktttkkkhhttkk........",
        ".......ktttthhkkkthtttk.......",
        "......ktthhhkkttkkhhttkk......",
        ".....ktthhkkktthhkkkhtthk.....",
        "....ktthkkktthhkkthkkthhhk....",
        "....kthkkttthhkkttthkktttk....",
        "...kttkkttthhkktttthhkkthtk...",
        "...ktkkttthhkkttkktthhkkttk...",
        "..ktktththktttkkthptthhkthtk..",
        ".kkkttthkkttkkkthkpptthkkttkk.",
        ".k.kttkkttthkttthpfpktttkht.k.",
        "..kttkkttthkkttpkfffpkttktthk.",
        ".kttkttthhkttkpfppfffpkttkkthk",
        "kttkktthkkthkppfffffpmpkttkttk",
        "k.kkthhkpkkpffffffffpmmpkthkk.",
        ".kttkktppkkkfffffffkkkfffkkthk",
        ".ktkkttfpwrbfffffffwrbfffktktk",
        "kktkttkpfcbbfffffffcbbffpktktk",
        ".kktttkkpfffffffffffffpkkkttk.",
        "..kkttktkkpffffmffffppkktttkk.",
        "..k.ktktk.kkppffffppkk.ktkk.k.",
        "....k.kkk...kkkkkkkk...kk.k..."
    };
    static readonly string[] Back = {
        ".............kkkk.............",
        "..........kkkhhhtkkk..........",
        "........kktthkkkhtttkk........",
        ".......ktthhkkttkkhhttk.......",
        "......ktthkkttthtkkthhtk......",
        ".....kttkkttthhhkttkkthtk.....",
        "....ktthkttthhkkttthtkthhk....",
        "....kthkttthhkttttthtkkttk....",
        "...ktthkttthktttttthhtktthk...",
        "...kttktthhkttttktthhtktttk...",
        "..ktttktthktttthktthttktthtk..",
        ".kkttktthktttthkkttktttktttkk.",
        ".kktthtttktttthktttkttthttttk.",
        "ktkthhktktttthkttttkttthtktktk",
        "k.kthkttkttthhkttthktttkthtk.k",
        ".kthkttkttthhktkttkkttktthttk.",
        "kktktttkttthktttttktttkttthtk.",
        ".kktthkttthkttttthktktktttktkk",
        "..kthkttthkktttthkttktkttktkk.",
        ".kkhkkttkktttttkktttkttkktttk.",
        "..kkkttktktttkkttttktkkkttkk..",
        "..k.ktktktkkkttttkkttktkkktk..",
        "....kk.kkkktttkkkttkkkktk.kk..",
        "......kk..kkkk.ktkk...kk......"
    };
    static readonly string[] RearSide = {
        ".................kkkk...........",
        "..............kkkthhhkk.........",
        "...........kkkttkkkthhkkk.......",
        "..........ktttthhhkktthhtk......",
        ".........kttthhkkttkkttthkk.....",
        "........kttthkkttthhkkktthhk....",
        ".......ktthhkkttthhkkttkkthtk...",
        "......kttthktttthhkkttthhkttk...",
        ".....kttthkkttthkkttttthhktthk..",
        "...kkkttkktttthkttttttthtkkttk..",
        "..kk.ktkkttthhkttttkktttkktthtk.",
        "..k.kthkkttthktttthkttttkktthtk.",
        "....kttkttthktttthktttthtktthtk.",
        "...kttkttthktttthktttthhktktttk.",
        "..kttkttthktttthhktttthkttktttk.",
        ".kttkttthktttthhktktthkttthkktk.",
        "kktktthhktkttthkttttthkttthktkk.",
        ".kkthhkkttttthkttttthktttkktktk.",
        "..kkktttttthhkkttttkkttttktktk..",
        ".kktttttthhkkttttkktttttktkkk...",
        "..kkttkkkktktttkkttttkkkktkk....",
        "....kkktttttkkktttkktkttkk......",
        ".....kkttkkkktkkkktttkkk........",
        ".......kkk..kk...kkkk..........."
    };

    // Wine-coloured lining, an ochre edge and a folded point over the back of the crown.
    static void Hood(Action<int,int,char> point,int facing) {
        bool away=facing>=1 && facing<=3;
        bool front=facing==6;
        bool profile=facing==0 || facing==4;
        bool straight=front || facing==2;
        int[] cut={4,7,9,10,11,12,13,13,14,14,14,15,15,15,15,15,15,15,15,15,14,14,13,13,12,10};
        for(int j=0;j<cut.Length;j++){
            int w=cut[j], off=straight?0:-2;
            if(!straight && j>=2 && j<13){
                int tip=-20+Abs(j-6)/2;
                for(int x=tip;x<off-w+2;x++)
                    point(x,j-25,x==tip||j==2||j==12?'K':j==3 || x==tip+1?'L':j>=8?'D':'R');
            }
            int gap=front?Max(0,(j-5)*4/3):Max(0,(j-5)*5/4);
            int center=front?0:profile?9:4;
            int edge=Min(gap,front?11:12)-Max(0,j-21);
            int seam=straight?0:-(j/4);
            for(int i=-w;i<=w;i++){
                int x=off+i, left=Abs(x-center)-edge;
                if(!away && j>=5 && left<0 && Abs(i)<w)continue;
                char c=i< -9?'L':i<2?'R':i<8?'S':'D';
                if(Abs(i)==w || j==0 || j==25)c='K';
                else if(!away && j>=5 && left<=0)c='K';
                else if(!away && j>=4 && left==1)c='G';
                else if(j==1||i==1-w && j<13)c='H';
                else if(j<4 || i==2-w && j<15)c='L';
                else if(away){
                    int hem=j+Abs(i-seam)*2/3;
                    if(hem>26)c='D';
                    else if(hem==26)c='K';
                    else if(hem==25)c='G';
                    else if(hem==24)c='L';
                    else if(i==seam || i==seam+1 && j>8)c='D';
                    else if(i==seam-1)c='L';
                    else if(i < -11+(j-6)/3 || i>11-(j-7)/4)c='S';
                }
                else if(j>20)c='D';
                else if(j>14 && i+4 < (j-15)*2 && i+9 > (j-15)*2)c='S';
                else if(i+Min(j,15)/2== -4)c='S';
                point(x,j-25,c);
            }
        }
    }

    public static void Paint(Action<int,int,Color> put,int facing,bool hood) {
        int sign=facing>=3 && facing<=5?-1:1;
        var art=facing==2?Back:facing==6?Front:facing==0||facing==4?Profile:
            facing==1||facing==3?RearSide:ThreeQuarter;
        int cx=facing==2||facing==6?15:19;
        void P(int x,int y,char c){if(c!='.')put(sign*x,y,Costume.Ink(c));}
        if(hood){
            // Deep lining behind the bangs, visible inside the side opening.
            for(int j=0;j<21;j++){
                int w=Min(13,Min(7+j,29-j));
                for(int x=-w;x<=w;x++)P(x,j-20,Abs(x)==w?'K':'D');
            }
        }
        for(int y=0;y<art.Length;y++)
        for(int x=0;x<art[y].Length;x++){
            if(hood && (x-cx < -13 || x-cx > 11 && y<12))continue;
            P(x-cx,y-23,art[y][x]);
        }
        if(hood)Hood(P,facing);
    }
}
