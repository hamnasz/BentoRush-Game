using System.Collections.Generic;
using UnityEngine;

namespace SakuraSlice
{
    public sealed class AudioManager : MonoBehaviour
    {
        private readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        private AudioSource music;
        private AudioSource[] voices;
        private int nextVoice;
        private float lastStep, lastOven, lastDoor;
        public float MusicVolume { get; private set; }
        public float SoundVolume { get; private set; }
        public bool MusicPlaying { get { return music!=null&&music.isPlaying; } }
        public int PlayedEffects { get; private set; }

        public void Initialize(float musicVolume,float soundVolume)
        {
            music=gameObject.AddComponent<AudioSource>();
            music.loop=true;music.playOnAwake=false;music.spatialBlend=0;
            music.clip=Clip("music");
            voices=new AudioSource[8];
            for(int i=0;i<voices.Length;i++)
            {
                GameObject voice=new GameObject("SFX voice "+i);
                voice.transform.SetParent(transform,false);
                voices[i]=voice.AddComponent<AudioSource>();
                voices[i].playOnAwake=false;voices[i].spatialBlend=0;
            }
            SetMusic(musicVolume);SetSound(soundVolume);
            if(music.clip!=null)music.Play();
        }

        private AudioClip Clip(string key)
        {
            AudioClip clip;
            if(!clips.TryGetValue(key,out clip))
            {
                clip=Resources.Load<AudioClip>("SakuraSlice/Audio/"+key);
                clips[key]=clip;
            }
            return clip;
        }

        public void SetMusic(float value)
        {
            MusicVolume=Mathf.Clamp01(value);
            if(music!=null)music.volume=MusicVolume*MusicVolume*.78f;
        }
        public void SetSound(float value){SoundVolume=Mathf.Clamp01(value);}

        public void Play(string key,float gain=1f)
        {
            if(voices==null||SoundVolume<=.001f)return;
            AudioClip clip=Clip(key);
            if(clip==null)return;
            AudioSource voice=voices[nextVoice++%voices.Length];
            voice.pitch=Random.Range(.96f,1.04f);
            voice.PlayOneShot(clip,SoundVolume*SoundVolume*Mathf.Clamp01(gain));
            PlayedEffects++;
        }

        public void Step()
        {
            if(Time.time-lastStep<.21f)return;
            lastStep=Time.time;Play("step"+Random.Range(0,3),.45f);
        }
        public void Pickup(){Play("pickup"+Random.Range(0,3),.82f);}
        public void Oven()
        {
            if(Time.time-lastOven<1.6f)return;
            lastOven=Time.time;Play("oven",.36f);
        }
        public void Door()
        {
            if(Time.time-lastDoor<1.3f)return;
            lastDoor=Time.time;Play("door",.65f);
        }
    }
}
