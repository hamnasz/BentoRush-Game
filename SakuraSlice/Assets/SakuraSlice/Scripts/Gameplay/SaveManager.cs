using System;
using System.IO;
using UnityEngine;

namespace SakuraSlice
{
    public sealed class SaveManager
    {
        public readonly string PathName;
        public string Status { get; private set; }

        public SaveManager(string customPath=null)
        {
            PathName=string.IsNullOrEmpty(customPath)?Path.Combine(Application.persistentDataPath,
                Application.isEditor?"sakura-editor.json":"sakura-progress.json"):customPath;
        }

        public ProgressData Load()
        {
            ProgressData data;
            bool recovered;
            if(SaveFile.TryRead(PathName,Decode,out data,out recovered))
            {
                Status=recovered?"Restored backup save":"Welcome back";
                return data;
            }
            Status=File.Exists(PathName)?"Save unreadable. Starting a new shop.":"Welcome to Sakura Slice!";
            return new ProgressData();
        }

        private static ProgressData Decode(string json)
        {
            if(string.IsNullOrEmpty(json)||!json.Contains("\"version\""))throw new FormatException("Missing save version");
            ProgressData data=JsonUtility.FromJson<ProgressData>(json);
            if(data!=null)data.Validate();
            return data;
        }

        public bool Save(ProgressData data)
        {
            try
            {
                SaveFile.Write(PathName,JsonUtility.ToJson(data,true));
                Status="Progress saved";
                return true;
            }
            catch(Exception error)
            {
                Status="Save failed: "+error.Message;
                Debug.LogWarning("Sakura Slice save failed: "+error.Message);
                return false;
            }
        }
    }
}
