using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace Weijing.Room307
{
    // Unity coordinates, metres, tightly packed little endian. Shared by the editor and the player fallback.
    public sealed class RoomGeometry
    {
        public sealed class Finish
        {
            public string name;
            public float[] data;
            public int color, normal, orm;
        }
        public sealed class Part
        {
            public string name;
            public float[] attributes;
            public int[] finishes;
            public int[][] indices;
        }

        public readonly Finish[] surfaces;
        public readonly Part[] parts;
        public readonly Dictionary<string,int> bindings = new Dictionary<string,int>(StringComparer.Ordinal);
        static int Count(BinaryReader r,int max) {
            int value=r.ReadInt32();
            if(value<0||value>max)throw new InvalidDataException("Invalid Room307 record length");
            return value;
        }
        static string Str(BinaryReader r){return Encoding.UTF8.GetString(r.ReadBytes(Count(r,512)));}
        static float[] Floats(BinaryReader r,int n)
        {
            var a=new float[n];
            Buffer.BlockCopy(r.ReadBytes(4*n),0,a,0,n*4);
            return a;
        }
        public RoomGeometry(byte[] data)
        {
            using(var r=new BinaryReader(new MemoryStream(data,false)))
            {
                if(Encoding.ASCII.GetString(r.ReadBytes(8))!="ROOM307B" || !BitConverter.IsLittleEndian)
                    throw new InvalidDataException("Unexpected Room307 source");
                surfaces=new Finish[Count(r,1024)];
                parts=new Part[Count(r,4096)];
                for(int i=0;i<surfaces.Length;i++)
                    surfaces[i]=new Finish { name=Str(r),data=Floats(r,10),color=r.ReadInt32(),normal=r.ReadInt32(),orm=r.ReadInt32() };
                for(int i=0;i<parts.Length;i++)
                {
                    var p=parts[i]=new Part {name=Str(r)};
                    int v=Count(r,2000000), sub=Count(r,256);
                    p.attributes=Floats(r,v*8);
                    p.indices=new int[sub][];
                    p.finishes=new int[sub];
                    for(int s=0;s<sub;s++)
                    {
                        p.finishes[s]=Count(r,surfaces.Length-1);
                        int n=Count(r,6000000);
                        if(n%3!=0)throw new InvalidDataException(p.name);
                        int[] ix=p.indices[s]=new int[n];
                        Buffer.BlockCopy(r.ReadBytes(4*n),0,ix,0,4*n);
                        foreach(int j in ix)if(j<0||j>=v)throw new InvalidDataException("Index overflow at "+p.name);
                    }
                }
                int instances=Count(r,100000);
                for(int i=0;i<instances;i++)bindings.Add(Str(r),Count(r,parts.Length-1));
                if(r.ReadUInt32()!=0x07033070||r.BaseStream.Position!=r.BaseStream.Length)
                    throw new InvalidDataException("Truncated Room307 map");
            }
        }
    }
}
