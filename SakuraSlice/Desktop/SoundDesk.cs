using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;

namespace SakuraSlice
{
    /// <summary>Local 32 kHz stereo mix of the project's original music and effects.</summary>
    internal sealed class SoundDesk:IDisposable
    {
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format
        {
            public ushort Type,Channels;
            public uint Rate,Average;
            public ushort Alignment,Bits,Extension;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct WaveBuffer
        {
            public IntPtr Data;
            public uint Bytes,Recorded;
            public IntPtr Token;
            public uint Flags,Loops;
            public IntPtr Next,Reserved;
        }
        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h,uint device,ref Format format,IntPtr callback,IntPtr user,uint flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h,IntPtr block,uint size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h,IntPtr block,uint size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h,IntPtr block,uint size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

        class Clip
        {
            public readonly short[] Values;
            public readonly int Frames;
            public Clip(string key)
            {
                using(BinaryReader r=new BinaryReader(Media.Open(key+".wav")))
                {
                    r.BaseStream.Position=20;
                    if(r.ReadUInt16()!=1)throw new InvalidDataException("Expected PCM");
                    ushort channels=r.ReadUInt16();
                    if(r.ReadInt32()!=32000)throw new InvalidDataException("Expected 32000 Hz");
                    r.BaseStream.Position=34;
                    if(r.ReadUInt16()!=16)throw new InvalidDataException("Expected 16 bit samples");
                    r.BaseStream.Position=40;
                    int n=r.ReadInt32();
                    byte[] src=r.ReadBytes(n);
                    Frames=n/(channels*2);
                    Values=new short[Frames*2];
                    if(channels==2)Buffer.BlockCopy(src,0,Values,0,n);
                    else for(int i=0;i<Frames;i++)
                        Values[i*2]=Values[i*2+1]=(short)(src[2*i]|(src[2*i+1]<<8));
                }
            }
        }
        class Voice { public Clip Audio;public int Position;public float Gain; }
        const int Samples=768,Blocks=4;
        readonly Dictionary<string,Clip> clips=new Dictionary<string,Clip>();
        readonly object gate=new object();
        readonly List<Voice> active=new List<Voice>(14);
        readonly IntPtr[] blocks=new IntPtr[Blocks],headers=new IntPtr[Blocks];
        readonly uint size=(uint)Marshal.SizeOf(typeof(WaveBuffer));
        readonly short[] mix=new short[Samples*2];
        readonly Cafe cafe;
        readonly Clip music;
        private volatile bool stop;
        private Thread thread;
        private IntPtr device;
        private int pointer;
        public bool Playing {get{return device!=IntPtr.Zero&&thread!=null&&thread.IsAlive;}}
        public int QueuedBuffers;
        public string Status="Sound disabled";
        public SoundDesk(Cafe owner)
        {
            cafe=owner;
            try
            {
                Format format=new Format{Type=1,Channels=2,Rate=32000,Average=128000,Alignment=4,Bits=16};
                int error=waveOutOpen(out device,uint.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0);
                if(error!=0){Status="Windows audio unavailable ("+error+")";device=IntPtr.Zero;return;}
                music=new Clip("music");
                for(int i=0;i<Blocks;i++)
                {
                    blocks[i]=Marshal.AllocHGlobal(Samples*4);
                    headers[i]=Marshal.AllocHGlobal((int)size);
                    var h=new WaveBuffer{Data=blocks[i],Bytes=Samples*4};
                    Marshal.StructureToPtr(h,headers[i],false);
                    if(waveOutPrepareHeader(device,headers[i],size)!=0)throw new IOException("Windows audio buffer unavailable.");
                }
                cafe.Sound=Sound;
                thread=new Thread(Mix){IsBackground=true,Name="Sakura music and effects"};
                thread.Start();Status="Audio ready";
            }
            catch(Exception ex){Status=ex.Message;Dispose();}
        }
        public void Sound(string key)
        {
            if(device==IntPtr.Zero||cafe.Effects<.001f)return;
            Clip voice;
            if(!clips.TryGetValue(key,out voice))
            {
                voice=new Clip(key);clips.Add(key,voice);
            }
            float gain=key.StartsWith("step",StringComparison.Ordinal)?.17f:key=="oven"?.27f:key=="door"?.44f:.8f;
            lock(gate)
            {
                if(active.Count<14)active.Add(new Voice{Audio=voice,Gain=gain});
            }
        }
        void Mix()
        {
            int index=0;
            int flags=(int)Marshal.OffsetOf(typeof(WaveBuffer),"Flags");
            while(!stop)
            {
                if((Marshal.ReadInt32(headers[index],flags)&16)!=0){Thread.Sleep(5);continue;}
                float volume=cafe.Music*cafe.Music*.78f,fx=cafe.Effects*cafe.Effects;
                for(int i=0;i<mix.Length;i++)
                {
                    mix[i]=(short)(music.Values[pointer]*volume);
                    if(++pointer==music.Values.Length)pointer=0;
                }
                lock(gate)
                {
                    for(int a=active.Count-1;a>=0;a--)
                    {
                        Voice v=active[a];
                        int n=Math.Min(mix.Length,v.Audio.Values.Length-v.Position);
                        float gain=fx*v.Gain;
                        for(int i=0;i<n;i++)
                            mix[i]=(short)Math.Max(-32767,Math.Min(32767,mix[i]+v.Audio.Values[v.Position++]*gain));
                        if(v.Position==v.Audio.Values.Length)active.RemoveAt(a);
                    }
                }
                Marshal.Copy(mix,0,blocks[index],mix.Length);
                if(waveOutWrite(device,headers[index],size)!=0)break;
                QueuedBuffers++;
                index=(index+1)%Blocks;
            }
        }
        public void Dispose()
        {
            cafe.Sound=null;
            if(device==IntPtr.Zero)return;
            stop=true;if(thread!=null)thread.Join();
            waveOutReset(device);
            for(int i=0;i<Blocks;i++)if(headers[i]!=IntPtr.Zero)
            {
                waveOutUnprepareHeader(device,headers[i],size);
                Marshal.FreeHGlobal(headers[i]);Marshal.FreeHGlobal(blocks[i]);
            }
            waveOutClose(device);device=IntPtr.Zero;
        }
    }
}
