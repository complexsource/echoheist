using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#elif UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#endif

namespace EchoHeist {
    public sealed partial class RunnerView {
        const string AlertKey="echo.daily.reminder";
        bool reminders;
        string entryAction;
#if !UNITY_WEBGL || UNITY_EDITOR
        TouchScreenKeyboard keyboard;
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoAsk(string action,string label,string initial);
        [DllImport("__Internal")] static extern string EchoReadEntry();
        [DllImport("__Internal")] static extern void EchoShare(string text);
        [DllImport("__Internal")] static extern string EchoAccess(string key,string value,int write);
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoShare(string text);
        [DllImport("__Internal")] static extern string EchoAccess(string key,string value,int write);
        [DllImport("__Internal")] static extern void EchoGameCenter(string identifiers);
#endif
        static string Access(string key,string value,int write){
#if (UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
            return EchoAccess(key,value,write)??"";
#elif UNITY_ANDROID && !UNITY_EDITOR
            using(var activity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var host=activity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var vault=new AndroidJavaClass("com.complexsource.echoheist.CrewDevice"))
                return vault.CallStatic<string>("access",host,key,value,write);
#else
            if(write!=0)PlayerPrefs.SetString(key,value);
            return PlayerPrefs.GetString(key,"");
#endif
        }
        string ReadAccess(string key)=>Access(key,"",0);
        void WriteAccess(string key,string value){Access(key,value,1);}
        void InitDevice(){
            reminders=PlayerPrefs.GetInt(AlertKey)==1;ReportMedals();
#if ECHO_ONESIGNAL && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if(reminders && !string.IsNullOrEmpty(config.pushAppId))InitPush();
#endif
        }
#if ECHO_ONESIGNAL && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        bool pushReady,asking;
        void InitPush(){
            if(pushReady)return;
            OneSignalSDK.OneSignal.Initialize(config.pushAppId);pushReady=true;
        }
        async void SetPush(bool enabled){
            if(asking)return;
            asking=true;
            try{
                InitPush();
                if(enabled){
                    if(!await OneSignalSDK.OneSignal.Notifications.RequestPermissionAsync(true)){
                        banner="Allow notifications in system settings.";return;
                    }
                    OneSignalSDK.OneSignal.User.PushSubscription.OptIn();
                }else OneSignalSDK.OneSignal.User.PushSubscription.OptOut();
                reminders=enabled;PlayerPrefs.SetInt(AlertKey,enabled?1:0);PlayerPrefs.Save();
                banner=enabled?"Event notifications enabled":"Event notifications off";
            }catch(Exception){banner="Notifications unavailable. Please try later.";}
            finally{asking=false;}
        }
#endif
        void Ask(string action,string caption,string initial=""){
            if(busy)return;
#if UNITY_WEBGL && !UNITY_EDITOR
            if(entryAction!=null)return;
            entryAction=action;
            WebGLInput.captureAllKeyboardInput=false;
            EchoAsk(action,caption,initial);
#else
            entryAction=action;
            bool mailField=action=="email" || action=="profileEmail";
            var kind=action=="age"?TouchScreenKeyboardType.NumberPad:mailField?TouchScreenKeyboardType.EmailAddress:action=="fullName"?TouchScreenKeyboardType.Default:TouchScreenKeyboardType.ASCIICapable;
            keyboard=TouchScreenKeyboard.Open(initial,kind,false,false,
                page!=Page.Age && page!=Page.Registration && action!="name" && action!="friend" && !mailField,false,caption,mailField?254:action=="fullName"?80:40);
#endif
        }
        void CheckEntry(){
#if UNITY_WEBGL && !UNITY_EDITOR
            if(entryAction==null)return;
            string answer=EchoReadEntry();
            if(answer==null)return;
            WebGLInput.captureAllKeyboardInput=true;
            string action=entryAction;entryAction=null;
            if(page==Page.Google && action=="google")FinishGoogle(answer);
            else if(page==Page.Club)Entered(action,answer);else FormAnswer(action,answer);
#else
            if(keyboard==null || keyboard.status==TouchScreenKeyboard.Status.Visible)return;
            if(keyboard.status==TouchScreenKeyboard.Status.Done){
                if(page==Page.Google && entryAction=="google")FinishGoogle(keyboard.text);
                else if(page==Page.Club)Entered(entryAction,keyboard.text);else FormAnswer(entryAction,keyboard.text);
            }
            keyboard=null;entryAction=null;
#endif
        }
        void ShareGame(bool invite){
            string value=invite&&Ready?"Join my Echo Heist crew with ID "+me.id:
                "Echo Heist  /  "+profile.Total+" stars  /  "+HeistProfile.Bits(profile.Medals)+" badges";
            value+="  "+config.publicGame;
#if (UNITY_WEBGL || UNITY_IOS) && !UNITY_EDITOR
            EchoShare(value);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using(var activity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var host=activity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var intent=new AndroidJavaObject("android.content.Intent","android.intent.action.SEND"))
            using(var type=intent.Call<AndroidJavaObject>("setType","text/plain"))
            using(var extra=intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.TEXT",value))
            using(var chooser=new AndroidJavaClass("android.content.Intent"))
            using(var share=chooser.CallStatic<AndroidJavaObject>("createChooser",intent,"Echo Heist"))
                host.Call("startActivity",share);
#else
            GUIUtility.systemCopyBuffer=value;banner="Copied to clipboard";
#endif
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void OpenGamePage(string url);
#else
        static void OpenGamePage(string url)=>Application.OpenURL(url);
#endif
        void RateGame(){
            string url=Application.platform==RuntimePlatform.IPhonePlayer?config.storeIOS:config.storeAndroid;
            if(!string.IsNullOrEmpty(url)&&url.StartsWith("https://"))OpenGamePage(url);
            else banner="Ratings open when the game is listed in stores.";
        }
        void ReportMedals(){
            if(!OnlineAllowed || profile.Medals==0)return;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
#if UNITY_IOS
            var ids=config.gameCenter;
#else
            var ids=config.playGames;
#endif
            if(ids==null||ids.Length!=24)return;
            var unlocked=new System.Collections.Generic.List<string>();
            for(int i=0;i<24;i++)if((profile.Medals&(1<<i))!=0&&!string.IsNullOrEmpty(ids[i]))unlocked.Add(ids[i]);
            if(unlocked.Count==0)return;
#if UNITY_IOS
            EchoGameCenter(string.Join(",",unlocked));
#else
            using(var activity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var host=activity.GetStatic<AndroidJavaObject>("currentActivity"))
            using(var plugin=new AndroidJavaClass("com.complexsource.echoheist.CrewDevice"))
                plugin.CallStatic("achievements",host,string.Join(",",unlocked));
#endif
#endif
        }
        void ToggleAlerts(){
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
#if ECHO_ONESIGNAL
            if(!string.IsNullOrEmpty(config.pushAppId)){SetPush(!reminders);return;}
#endif
            StartCoroutine(SetAlert(!reminders));
#else
            banner="Daily reminders are available in the phone app.";
#endif
        }
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        IEnumerator SetAlert(bool enable){
            const string message="Your Daily Heist is ready. Pick a route and collect your drop.";
#if UNITY_ANDROID
            if(enable){
                var request=new PermissionRequest();
                while(request.Status==PermissionStatus.RequestPending)yield return null;
                if(request.Status!=PermissionStatus.Allowed){banner="Allow notifications in system settings.";yield break;}
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel{
                    Id="heist_daily",Name="Daily Heist",Importance=Importance.Default,Description="One optional reminder each evening"});
                var next=DateTime.Today.AddHours(18);if(next<=DateTime.Now)next=next.AddDays(1);
                var n=new AndroidNotification{Title="Echo Heist",Text=message,FireTime=next,RepeatInterval=TimeSpan.FromDays(1)};
                AndroidNotificationCenter.SendNotificationWithExplicitID(n,"heist_daily",1601);
            }else AndroidNotificationCenter.CancelNotification(1601);
#else
            if(enable){
                using(var p=new AuthorizationRequest(AuthorizationOption.Alert|AuthorizationOption.Sound,false)){
                    while(!p.IsFinished)yield return null;
                    if(!p.Granted){banner="Allow notifications in system settings.";yield break;}
                }
                iOSNotificationCenter.ScheduleNotification(new iOSNotification{
                    Identifier="heist_daily",Title="Echo Heist",Body=message,ShowInForeground=false,
                    Trigger=new iOSNotificationCalendarTrigger{Hour=18,Minute=0,Second=0,Repeats=true}});
            }else iOSNotificationCenter.RemoveScheduledNotification("heist_daily");
#endif
            reminders=enable;PlayerPrefs.SetInt(AlertKey,enable?1:0);PlayerPrefs.Save();
            banner=enable?"Daily reminder set for 6 PM":"Daily reminder off";
        }
#endif
    }
}
