# Bake the directional art and frame table as one set. Use PowerShell 7.
# Optional staging folder lets artists preview the same export before Unity imports it.
param(
    [string]$ArtRoot = "$PSScriptRoot/../Assets/_Project/Art",
    [string]$OutputDirectory = "$ArtRoot/Flash",
    [string]$TraceDirectory = "",
    [ValidateRange(0,2)][int]$Style=0,
    [switch]$Awakened,
    [switch]$Carry,
    [switch]$Coda,
    [switch]$Proof,
    [switch]$Gilded
)
$ErrorActionPreference='Stop'
if($Coda -and !$PSBoundParameters.ContainsKey('OutputDirectory')){
    $OutputDirectory="$ArtRoot/Characters/Resources"
}
elseif($Carry -and !$PSBoundParameters.ContainsKey('OutputDirectory')){
    $OutputDirectory="$ArtRoot/Characters/Resources/Carry"
}
elseif($Gilded -and !$PSBoundParameters.ContainsKey('OutputDirectory')){
    $OutputDirectory="$ArtRoot/Characters/Resources/BrambleSteel"
}
elseif($Awakened -and !$PSBoundParameters.ContainsKey('OutputDirectory')){
    $OutputDirectory="$ArtRoot/Characters/Resources/Gloam"
}
elseif($Style -gt 0 -and !$PSBoundParameters.ContainsKey("OutputDirectory")){
    $OutputDirectory="$ArtRoot/Characters/Resources/"+@("","Rapier","Twins")[$Style]
}
Add-Type -AssemblyName System.Drawing
$source=@'
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using static System.Math;
namespace DongHwa.Tools.Combat
{
public static partial class CombatRig
{
    // Frame records are eight bytes: x, y (16 bits each), then width, height
    // and the pivot measured from the bottom-left. Keep transparent gutters.
    sealed class Frame
    {
        public int x,y,w,h,px,py;
        readonly int[] pixels;
        readonly bool signedPivot;
        public Frame(bool fullPose=false){
            signedPivot=finish!=0 && !fullPose;
            if(signedPivot)CropSteel();
            w=right-left+1; h=bottom-top+1;
            px=Origin-left; py=bottom-Origin+1;
            if(w>255 || h>255 || px>255 || py>255)
                throw new InvalidOperationException($"Frame {w}x{h} at pivot ({px},{py})");
            pixels=new int[w*h];
            for(int row=0;row<h;row++)
                Array.Copy(tile,(top+row)*Stride+left,pixels,row*w,w);
        }
        public void Write(BitmapData page,BinaryWriter writer){
            writer.Write((ushort)x); writer.Write((ushort)y);
            writer.Write((byte)w); writer.Write((byte)h);
            if(signedPivot){writer.Write((short)px);writer.Write((short)py);}
            else {writer.Write((byte)px); writer.Write((byte)py);}
            for(int j=0;j<h;j++)
                Marshal.Copy(pixels,j*w,page.Scan0+(j+y)*page.Stride+x*4,w);
        }
    }

    // Sort *only* the packing order. The binary lookup keeps the gameplay
    // order and permits a tall backswing and a low strike on the same page.
    static void SavePage(Frame[] frames,int width,string path,BinaryWriter writer){
        int[] order=new int[frames.Length];
        for(int i=0;i<order.Length;i++)order[i]=i;
        Array.Sort(order,(a,b)=> {
            int d=frames[b].h-frames[a].h;
            return d!=0 ? d : a-b;
        });
        int[] lineY=new int[frames.Length],lineWidth=new int[frames.Length];
        int lines=0,height=0;
        foreach(int index in order){
            var f=frames[index];
            int j=0;
            while(j<lines && lineWidth[j]+f.w+2>width)j++;
            if(j==lines){
                lineY[lines++]=height;
                height+=f.h+2;
            }
            f.x=lineWidth[j]+1;
            f.y=lineY[j]+1;
            lineWidth[j]+=f.w+2;
        }
        height=(height+3)/4*4;
        if(height>4096)throw new InvalidOperationException($"{path} too tall ({height})");
        using var sheet=new Bitmap(width,height,PixelFormat.Format32bppArgb);
        var locked=sheet.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,sheet.PixelFormat);
        try { foreach(var f in frames)f.Write(locked,writer); }
        finally { sheet.UnlockBits(locked); }
        sheet.Save(path,ImageFormat.Png);
    }

    static void BakeClip(Frame[] dst,int start,int row,Clip clip,int count){
        for(int i=0;i<count;i++){
            Clear();
            Pose(row,clip,i);
            dst[start+i]=new Frame();
        }
    }

    static int style;
    public static void Bake(string art,string output,string traceDirectory,int weapon){
        style=weapon;
        string[] names={"E","NE","N","NW","W","SW","S","SE"};
        using var bytes=new MemoryStream();
        using var writer=new BinaryWriter(bytes);
        parts=new Pixel152Parts(art);
        if(style==0) for(int i=0;i<8;i++){
            var f=new Frame[117];
            BakeClip(f, 0,i,Clip.Lunge,20);
            BakeClip(f,20,i,Clip.Kick,26);
            BakeClip(f,46,i,Clip.Stab,22);
            BakeClip(f,68,i,Clip.Crescent,28);
            BakeClip(f,96,i,Clip.Dodge,12);
            BakeClip(f,108,i,Clip.Landing,3);
            // These six cells in the original effect sheet contain only the
            // impact sparks. Their display density stays at the original PPU.
            using(var old=new Bitmap(Path.Combine(art,"HeroCombat","Dagger_"+names[i]+".png"))){
                for(int k=104;k<110;k++){
                    Clear();
                    for(int y=0;y<160;y++)for(int x=0;x<160;x++){
                        var c=old.GetPixel(k%10*160+x,k/10*160+y);
                        if(c.A>0)Put(R((x-80)*.75),R((y-80)*.75),c.ToArgb());
                    }
                    f[111+k-104]=new Frame();
                }
            }
            SavePage(f,1600,Path.Combine(output,"Dagger_"+names[i]+".png"),writer);
        }
        for(int hood=0;hood<2;hood++){
            if(hood==1)parts=new Pixel152Parts(art,true);
            var f=new Frame[8*96];
            for(int i=0;i<8;i++){
                int first=i*96;
                BakeClip(f,first,   i,Clip.Cleave,20);
                BakeClip(f,first+20,i,Clip.Rise,22);
                BakeClip(f,first+42,i,Clip.Breaker,28);
                BakeClip(f,first+70,i,Clip.Parry,8);
                BakeClip(f,first+78,i,Clip.Charge,18);
            }
            SavePage(f,4096,Path.Combine(output,hood==0?"Crimson.png":"CrimsonDown.png"),writer);
        }
        writer.Flush();
        File.WriteAllBytes(Path.Combine(output,"CombatFrames.bytes"),bytes.ToArray());
        using var trail=new BinaryWriter(File.Create(Path.Combine(traceDirectory,"CrimsonTips.bytes")));
        foreach(short value in swordTrace)trail.Write(value);
    }
}
'@
foreach($file in 'Pixel152Parts.cs','CombatPoses.cs','CombatInk.cs','ForgePoses.cs','GildedSteel.cs','CarryPoses.cs','CodaPoses.cs'){
    $source += "`n" + [IO.File]::ReadAllText("$PSScriptRoot/$file")
}
Add-Type -ReferencedAssemblies 'System.Collections','System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition ($source + "`n}")
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
if($Coda){
    [DongHwa.Tools.Combat.CombatRig]::BakeCoda([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory))
    return
}
if($Carry){
    [DongHwa.Tools.Combat.CombatRig]::BakeCarry([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory),$Proof.IsPresent)
    return
}
if($Gilded){
    [DongHwa.Tools.Combat.CombatRig]::BakeBlades([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory))
    return
}
if($Awakened){
    [DongHwa.Tools.Combat.CombatRig]::BakeSeals([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory))
    return
}
if (-not $TraceDirectory) {
    $TraceDirectory=if([IO.Path]::GetFullPath($OutputDirectory) -eq [IO.Path]::GetFullPath("$ArtRoot/Flash")){"$ArtRoot/Characters/Resources"}else{$OutputDirectory}
}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($TraceDirectory))
[DongHwa.Tools.Combat.CombatRig]::Bake([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory),[IO.Path]::GetFullPath($TraceDirectory),$Style)
