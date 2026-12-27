// BakeCombat.ps1 -Awakened. Body parts, handedness, ground pivot and the grip
// trace use the same 152 px rig as the original. Keys are ordered like Temper.
// Start/end keys match the stock clips so a second seal can change the next cut.
public static partial class CombatRig
{
    static int engraving=-1;
    static readonly int[] Enamel={
        0xf4a14d,0xff7731,0xc45647,0xffd377,0x85d8df,0xf08cac,0x85efcf,0x9995fc,
        0xe74066,0x9076df,0xe07ed0,0xf76b60
    };
    static readonly Clip[] SealClips={
        Clip.Cleave,Clip.Breaker,Clip.Rise,Clip.Charge,
        Clip.Breaker,Clip.Cleave,Clip.Rise,Clip.Cleave,
        Clip.Rise,Clip.Cleave,Clip.Breaker,Clip.Cleave
    };
    static readonly Key[][] SteelKeys={
        // Shatter. Plant both boots, then send the shoulder through the blow.
        new Key[]{
            Cleave[0],
            new(3,-4,5,-3,-12,0,10,5, 9,-6,-77,-12,.18),
            new(6,-8,3,-8,-18,0,17,9, 1,-17,-90,-15,.36),
            new(7,-4,1,0,-19,0,22,8, 12,-18,-66,-10,.32),
            new(8,6,4,9,-20,4,27,3, 29,-4,-29,-4,.22),
            new(9,12,13,14,-20,7,27,0, 30,18,24,4,-.44),
            new(11,11,15,12,-18,7,27,0, 20,25,47,11,-.6),
            new(14,7,10,6,-9,3,20,0, 5,23,108,13,0),
            Cleave[^1]},
        // Fault. Drag the point low, scoop upwards, carry to the shoulder.
        new Key[]{
            Breaker[0],
            new(4,-4,8,-2,10,0,-16,3, -7,6,-172,-19,0),
            new(8,-8,14,5,9,4,-21,0, -7,23,-232,-15,0),
            new(11,-5,15,9,17,10,-22,0, 6,25,-258,-12,0),
            new(13,7,11,13,26,3,-20,2, 27,22,-313,-2,0),
            new(14,12,7,12,28,0,-22,6, 34,8,-357,3,0),
            new(16,13,-2,3,26,0,-17,12, 25,-12,-409,8,0),
            new(19,7,-4,-5,22,0,-10,6, 10,-16,-442,6,0),
            new(23,1,3,0,14,0,-9,1, 16,8,-376,1,0),
            new(27,0,0,0,-4,0,5,0,10,23,-317,4,0)},
        // Headsman. A low bind and a flat cut across the exposed neck.
        new Key[]{
            Rise[0],
            new(4,-5,10,0,-14,3,19,0, -5,16,172,21,0),
            new(7,-3,9,5,7,13,15,0, 5,10,128,19,0),
            new(9,7,5,10,24,3,1,0, 26,3,43,12,0),
            new(10,12,4,13,27,0,-8,1, 36,1,0,-2,0),
            new(12,10,5,9,26,0,-14,8, 25,2,-35,-15,0),
            new(17,4,4,0,20,0,-12,0, 9,-6,-92,-18,0),
            Rise[^1]},
        // Coronation. Kneel to the king, stand under the weight of the sword.
        new Key[]{
            Charge[0],
            new(2,-5,10,7,-13,0,17,3, 22,12,6,4,0),
            new(4,-9,15,3,-19,0,20,2, 12,4,-39,-13,.4),
            new(5,-10,11,-4,-21,0,21,0, 7,-9,-51,-18,.53),
            new(6,-11,1,-8,-23,0,23,0, -7,-24,-42,-17,.98),
            new(7,-7,-3,-4,-22,0,24,6, 4,-24,-34,-12,1),
            new(9,11,7,12,-20,6,30,0, 34,-3,-16,0,.14),
            new(10,15,15,16,-19,9,30,0, 30,16,3,3,-1),
            new(12,12,16,14,-14,7,27,0, 24,21,9,5,-1),Charge[^1]},
        // Moonbeam. A wide wrist-led draw and an extended crescent.
        new Key[]{
            Breaker[0],
            new(5,-5,6,-7,10,0,-16,3, -3,9,-162,-18,0),
            new(10,-6,10,-1,11,7,-17,0, 3,14,-143,-21,0),
            new(12,1,8,5,19,10,-16,0, 9,3,-96,-14,0),
            new(14,10,5,9,27,0,-21,5, 35,0,-12,2,0),
            new(16,10,3,4,25,0,-18,10, 24,7,50,18,0),
            new(20,4,5,3,16,0,-9,5, -3,13,146,22,0),Breaker[^1]},
        // Rosethorn. A short fencing stop thrust, keeping the point on line.
        new Key[]{
            Cleave[0],new(2,-4,3,-4,-10,0,11,2, 13,0,-44,-2,0),
            new(5,-6,8,-1,-15,0,19,6, 5,6,-13,-8,0),
            new(7,1,8,8,-18,0,24,7, 22,5,-4,-3,0),
            new(9,14,10,15,-22,7,31,0, 38,0,-1,2,0),
            new(11,13,11,14,-20,5,29,0, 32,0,3,2,0),
            new(14,6,9,6,-8,3,21,0, 13,17,45,16,0),Cleave[^1]},
        // Blitz. Reverse the forearm from below, thrust and flick upright.
        new Key[]{
            Rise[0],new(4,-3,7,3,-11,4,15,0, 3,24,99,15,0),
            new(7,-5,8,6,6,11,15,0, 9,16,18,4,0),
            new(9,5,9,11,20,5,1,0, 27,8,3,0,0),
            new(10,13,8,16,29,0,-10,3, 39,5,-2,0,0),
            new(12,11,7,13,27,0,-13,6, 36,2,-6,-2,0),
            new(16,3,0,0,21,0,-13,7, 19,-8,-58,-8,0),Rise[^1]},
        // Phantom. A high feint followed by a low diagonal.
        new Key[]{
            Cleave[0],new(3,-2,0,-3,-9,0,9,5, 16,-9,-58,-10,0),
            new(5,-4,-4,-6,-12,0,14,10, 12,-18,-125,-16,0),
            new(7,2,2,2,-12,1,22,9, 23,-6,-54,-11,0),
            new(9,9,12,13,-14,7,25,0, 28,14,24,3,0),
            new(11,11,13,11,-11,9,24,0, 15,22,86,16,0),
            new(15,4,7,3,-4,2,17,0, 4,16,142,21,0),Cleave[^1]},
        // Plague. Cross the wrists, then open them in opposite directions.
        new Key[]{
            Rise[0],new(4,-2,8,1,-8,6,16,0, 7,12,70,20,0),
            new(7,0,11,7,5,12,15,0, 4,21,116,18,0),
            new(10,10,7,11,27,0,-10,0, 32,12,7,-2,0),
            new(12,8,-1,3,26,0,-14,7, 23,-4,-70,-14,0),
            new(15,2,-2,-4,20,0,-13,6, 3,-15,-139,-20,0),Rise[^1]},
        // Shade. From the roll, cut simultaneously in front and behind.
        new Key[]{
            Cleave[0],new(3,-3,13,7,-10,0,11,4, 9,22,92,2,0),
            new(5,-4,15,9,-14,0,16,11, 7,24,114,13,0),
            new(7,2,10,11,-17,4,25,7, 19,22,52,12,0),
            new(9,11,5,10,-20,9,28,0, 36,3,-9,-8,0),
            new(11,10,-2,3,-16,9,24,0, 21,-9,-64,-16,0),
            new(15,5,4,0,-7,3,17,0, 2,15,69,15,0),Cleave[^1]},
        // Cyclone. Load, pivot around the planted toe, follow through a full turn.
        new Key[]{
            Breaker[0],new(4,-3,9,0,12,0,-14,5, 2,7,-158,-18,0),
            new(8,-5,13,4,6,4,-20,0, -7,10,-197,-22,0),
            new(11,-1,8,2,11,11,-14,0, 11,-2,-135,-18,0),
            new(14,9,7,8,21,0,-16,10, 34,5,4,2,0),
            new(17,7,4,3,19,0,-8,15, 6,13,152,22,0),
            new(20,2,3,-3,12,0,-6,11, 5,-5,266,-12,0),
            new(23,0,7,2,9,0,-7,0, 19,6,351,-4,0),
            new(27,0,0,0,-4,0,5,0,10,23,403,4,0)},
        // Feast. A low paired stab with a hooked pullback.
        new Key[]{
            Cleave[0],new(3,-4,7,-2,-10,0,10,4, 6,15,-28,7,0),
            new(6,-5,11,1,-16,0,18,6, 4,7,-47,-7,0),
            new(9,11,12,14,-18,6,28,0, 35,9,4,0,0),
            new(11,9,9,11,-15,5,25,0, 20,8,39,7,0),
            new(14,4,8,7,-10,3,20,0, 9,17,99,14,0),Cleave[^1]}
    };

    public static void BakeSeals(string art,string output)
    {
        for(engraving=0;engraving<SealClips.Length;engraving++)
        {
            style=engraving/4;
            var clip=SealClips[engraving];
            int first=firstSwordFrame[(int)clip-(int)Clip.Cleave];
            int count=Curves[(int)clip][^1].t+1;
            if(count!=SteelKeys[engraving][^1].t+1)throw new InvalidDataException("clip duration");
            string name=Path.Combine(output,"Stroke"+engraving);
            using var writer=new BinaryWriter(File.Create(name+"Layout.bytes"));
            writer.Write(first);writer.Write(count);
            for(int hood=0;hood<2;hood++)
            {
                parts=new Pixel152Parts(art,hood==1);
                var frames=new Frame[8*count];
                Array.Clear(swordTrace,0,swordTrace.Length);
                for(int row=0;row<8;row++)BakeClip(frames,row*count,row,clip,count);
                SavePage(frames,2304,name+(hood==0?"":"Down")+".png",writer);
            }
            foreach(short coordinate in swordTrace)writer.Write(coordinate);
        }
        engraving=-1;
    }
}
