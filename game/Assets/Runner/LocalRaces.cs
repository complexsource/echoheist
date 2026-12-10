using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int EchoLocal(int op,string content);
        bool Local=>EchoLocal(0,"")==1;
        void ReportRace(string data){
            if(Local && data.Length>0)
                EchoLocal(1,game.Level+"|"+game.Mode+"|"+(game.Daily?"daily":game.Weekly?"relay":"campaign")+"|"+game.Day+"|"+game.Leg+"|"+data);
        }
        void OpenLocal(){EchoLocal(2,JsonUtility.ToJson(profile));}
        [Preserve] public void RestoreLocal(string json){
            if(!Local || page!=Page.Records || json.Length>18000)return;
            try{
                var copy=new HeistProfile();
                JsonUtility.FromJsonOverwrite(json,copy);
                if(!copy.Valid)return;
                copy.InitTouch();copy.NewSeason();profile=copy;SavePrefs();Show(Page.Home);
            }catch(ArgumentException){}
        }
        [Preserve] public void RaceLocal(string data){
            if(!Local || page!=Page.Records)return;
            var parts=data.Split('|');
            if(parts.Length!=3 || !int.TryParse(parts[0],out int level) || !int.TryParse(parts[1],out int mode) ||
                level<1 || level>profile.Unlocked || mode<0 || mode>2 || HeistRules.Decode(parts[2],race)==0)return;
            guestTape=parts[2];profile.Mode=mode;Select(level);
        }
#else
        bool Local=>false;
        void ReportRace(string data){}
        void OpenLocal(){}
#endif
    }
}
