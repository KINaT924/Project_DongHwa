# Read alpha only. Keep the original artwork untouched. Each record has four
# ushort values in top-left image space: left, top, width and height.
param([string[]] $Names = @('Gaunt','Silken','Ironjaw','Cervine','Hornwarden','Peltbow'))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies 'System.Console','System.Collections','System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition @"
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using static System.Math;

public static class BrambleAtlas
{
    static int[] Divide(int[] ink,int count)
    {
        var ends=new int[count+1];
        ends[count]=ink.Length;
        for(int i=1;i<count;i++)
        {
            int mid=i*ink.Length/count, span=ink.Length/count*24/100;
            double best=double.MaxValue;
            for(int x=mid-span;x<=mid+span;x++)
            {
                double score=Abs(x-mid)*.01;
                for(int k=-4;k<=4;k++) score+=ink[x+k]*(5-Abs(k));
                if(score<best){best=score;ends[i]=x;}
            }
        }
        return ends;
    }

    public static void Measure(string source,string dst)
    {
        using var bmp=new Bitmap(source);
        int w=bmp.Width,h=bmp.Height;
        var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        int stride=data.Stride;
        var a=new byte[h*stride];
        Marshal.Copy(data.Scan0,a,0,a.Length);
        bmp.UnlockBits(data);
        bool Solid(int x,int y)=>a[y*stride+x*4+3]>110;
        int[] rows=new int[h]; 
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(Solid(x,y))rows[y]++;
        var r=Divide(rows,4);
        using var bytes=new MemoryStream();
        using var bw=new BinaryWriter(bytes);
        for(int j=0;j<4;j++)
        {
            var cols=new int[w];
            for(int y=r[j];y<r[j+1];y++)for(int x=0;x<w;x++)if(Solid(x,y))cols[x]++;
            var c=Divide(cols,4);
            for(int i=0;i<4;i++)
            {
                int x0=w,y0=h,x1=0,y1=0;
                int cut=0;
                for(int y=r[j];y<r[j+1];y++)
                for(int x=c[i];x<c[i+1];x++)
                {
                    if(!Solid(x,y))continue;
                    if(x==c[i]||x==c[i+1]-1||y==r[j]||y==r[j+1]-1)cut++;
                    x0=Min(x,x0);y0=Min(y,y0);x1=Max(x,x1);y1=Max(y,y1);
                }
                if(x1-x0<60||y1-y0<35)throw new Exception(source+" pose "+(j*4+i));
                if(cut>1)Console.WriteLine("Check pose "+(j*4+i)+" edge="+cut);
                x0=Max(c[i],x0-2);x1=Min(c[i+1],x1+3);
                y0=Max(r[j],y0-2);y1=Min(r[j+1],y1+3);
                foreach(int n in new[]{x0,y0,x1-x0,y1-y0})bw.Write((ushort)n);
                Console.Write((x1-x0)+"x"+(y1-y0)+" ");
            }
            Console.WriteLine();
        }
        bw.Flush();
        File.WriteAllBytes(dst,bytes.ToArray());
    }
}
"@
foreach($name in $Names){
    $file=[IO.Path]::GetFullPath("$PSScriptRoot/../Assets/_Project/Art/Enemies/Resources/Bramble$name")
    Write-Output $name
    [BrambleAtlas]::Measure("$file.png","$file.bytes")
    if(!(Test-Path -LiteralPath "$file.bytes.meta")){
        [IO.File]::WriteAllText("$file.bytes.meta","fileFormatVersion: 2`nguid: "+[guid]::NewGuid().ToString('N')+"`nTextScriptImporter:`n  externalObjects: {}`n")
    }
}
