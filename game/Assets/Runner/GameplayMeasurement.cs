using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace EchoHeist {
    public sealed partial class RunnerView {
        [Serializable] sealed class PlayEvent {
            public string id,run,kind,platform,activity;
            public int build,level,mode,zone,frames,elapsedMs,lateFrames,target;
            public long at;
        }
        [Serializable] sealed class EventBatch {
            public int consent=1;
            public string stream;
            public List<PlayEvent> events=new List<PlayEvent>();
        }
        [Serializable] sealed class Erasure { public string stream; }
        const int MeasurementBuild=35;
        EventBatch sampled=new EventBatch();
        string samplePlatform,sampleRun,pendingErasure;
        bool measuring,sendingSamples,sampleLink;
        int sampleHits,sampleRow;
        float nextUpload,frameSeconds;
        int sampleFrames,lateFrames,frameTarget;
        string SampleKey=>AccountKey+"measurement.";
        bool AdultSampling=>ageBand==AgeBand.Adult;
        bool reportingFault;
        int clientFaults;
        void RecordClientFault(string message,string trace,LogType type){
            if(type!=LogType.Exception || !measuring || reportingFault || clientFaults>=4)return;
            // Never upload exception text, stack traces or device identifiers.
            reportingFault=true;
            try{clientFaults++;RecordMeasurement("exception",!string.IsNullOrEmpty(sampleRun) && game!=null);}
            finally{reportingFault=false;}
        }
        void ObserveSession(){
            if(!measuring)return;
            if(PlayerPrefs.GetInt(SampleKey+"running",0)==1)RecordMeasurement("interrupted");
            MarkForeground(true);
        }
        void MarkForeground(bool foreground){
            if(!measuring)return;
            PlayerPrefs.SetInt(SampleKey+"running",foreground?1:0);PlayerPrefs.Save();
        }
        void LoadMeasurement(){
            if(!AdultSampling)return;
            Application.logMessageReceived+=RecordClientFault;
            samplePlatform=Application.platform==RuntimePlatform.WebGLPlayer?"web":Application.platform==RuntimePlatform.IPhonePlayer?"ios":Application.platform==RuntimePlatform.Android?"android":"desktop";
            var key=ReadAccess(SampleKey+"stream");
            pendingErasure=ReadAccess(SampleKey+"erase");
            measuring=!string.IsNullOrEmpty(key);
            if(!measuring)return;
            try{sampled=JsonUtility.FromJson<EventBatch>(PlayerPrefs.GetString(SampleKey+"queue","{}"))??new EventBatch();}
            catch(ArgumentException){sampled=new EventBatch();}
            sampled.stream=key;
            if(sampled.events==null)sampled.events=new List<PlayEvent>();
            sampleRun=PlayerPrefs.GetString(SampleKey+"run","");ObserveSession();
        }
        void SaveMeasurement(){
            if(!measuring)return;
            // Keep the private stream key out of the queued event data.
            var value=new EventBatch{events=sampled.events};
            PlayerPrefs.SetString(SampleKey+"queue",JsonUtility.ToJson(value));
        }
        void StopMeasurement(){
            if(!measuring)return;
            MarkForeground(false);pendingErasure=sampled.stream;
            WriteAccess(SampleKey+"erase",pendingErasure);
            WriteAccess(SampleKey+"stream","");
            sampled=new EventBatch();sampleRun=null;measuring=false;
            PlayerPrefs.DeleteKey(SampleKey+"run");PlayerPrefs.DeleteKey(SampleKey+"queue");PlayerPrefs.Save();
            nextUpload=0;
        }
        Page dataReturn;
        void GameplayDataSettings(){
            if(Header("GAMEPLAY DATA","Choose what you share with the Echo Heist team.",dataReturn))return;
            Panel(198,239,1276,557,Slate,28);
            Text(278,302,1090,94,"Help us improve the vaults",56,White);
            Text(278,411,1090,127,"Share runs, frame timing, errors and interrupted sessions for 90 days. Signed-in events link to your player ID.",32,Grey);
            Text(278,536,1090,64,"Turning this off removes activity shared by this device.",29,Mint);
            MeasurementControl(278,632,1090,94);
        }
        void MeasurementControl(float x,float y,float w,float h){
            if(!AdultSampling)return;
            bool erasing=!string.IsNullOrEmpty(pendingErasure);
            string label=erasing?"REMOVING SHARED ACTIVITY":measuring?"SHARE GAMEPLAY STATS   /   ON":"SHARE GAMEPLAY STATS   /   OFF";
            if(!Button(x,y,w,h,label,measuring,24) || erasing)return;
            if(measuring){StopMeasurement();return;}
            var stream=Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
            WriteAccess(SampleKey+"stream",stream);sampled=new EventBatch{stream=stream};measuring=true;MarkForeground(true);
            if(dataReturn==Page.Welcome)RecordMeasurement("welcome");
        }
        void RecordMeasurement(string kind,bool play=false,int frames=0,int ms=0,int late=0,int target=0,int passage=-1){
            if(!measuring || play && string.IsNullOrEmpty(sampleRun))return;
            if(sampled.events.Count>=160)sampled.events.RemoveAt(0);
            var id=Guid.NewGuid().ToString("N");
            sampled.events.Add(new PlayEvent{id=id,run=play?sampleRun:id,kind=kind,platform=samplePlatform,
                activity=!play?"campaign":practice?"practice":game.Weekly?"relay":game.Daily?"daily":"campaign",
                frames=frames,elapsedMs=ms,lateFrames=late,target=target,
                build=MeasurementBuild,level=play?game.Level:0,mode=play?game.Mode:0,
                zone=passage>=0?65+passage:play && game.Inside?65+game.PassageIndex:play?Mathf.Clamp(game.Ground>=0?game.Ground:game.checkpoint,-1,64):-1,at=DateTimeOffset.UtcNow.ToUnixTimeSeconds()});
            SaveMeasurement();
        }
        int sampledPassage=-1,sampledTools,sampledRelics,sampledHigh,sampledRooms;
        void StartMeasurement(bool resume){
            sampledPassage=-1;sampledTools=game.PowerMask;sampledRelics=game.TrialSecrets;
            sampledHigh=game.HighMask;sampledRooms=game.RoomsSolved;
            if(!measuring)return;
            sampleLink=game.Linked;sampleRow=game.SavedRow;sampleHits=game.Hits;
            sampleFrames=lateFrames=0;frameSeconds=0;frameTarget=profile.Saver?30:60;
            string previous=resume?PlayerPrefs.GetString(SampleKey+"run",""):"";
            sampleRun=previous.Length==32?previous:Guid.NewGuid().ToString("N");
            if(Campaign)PlayerPrefs.SetString(SampleKey+"run",sampleRun);
            if(previous.Length!=32)RecordMeasurement("run_start",true);
        }
        void SampleMovement(){
            if(!measuring || string.IsNullOrEmpty(sampleRun))return;
            int target=profile.Saver?30:60;
            if(target!=frameTarget){sampleFrames=lateFrames=0;frameSeconds=0;frameTarget=target;}
            float delta=Time.unscaledDeltaTime;
            if(delta>0 && delta<2 && !lostFocus && !appPaused){
                sampleFrames++;frameSeconds+=delta;if(delta>1.5f/target)lateFrames++;
                if(frameSeconds>=20)FlushFrameSample();
            }
            if(game.Evolved){
                if(game.Inside && sampledPassage!=game.PassageIndex){
                    sampledPassage=game.PassageIndex;RecordMeasurement("room_enter",true);
                }
                if(game.RoomsSolved!=sampledRooms){
                    sampledRooms=game.RoomsSolved;
                    RecordMeasurement("room_exit",true,passage:sampledRooms-1);
                }
                if(game.TrialSecrets>sampledRelics){sampledRelics=game.TrialSecrets;RecordMeasurement("relic",true);}
                if(game.HighMask!=sampledHigh){sampledHigh=game.HighMask;RecordMeasurement("balcony",true);}
                if(game.PowerMask!=sampledTools){sampledTools=game.PowerMask;RecordMeasurement("first_power",true);}
            }
            if(game.Linked && !sampleLink)RecordMeasurement("echo_link",true);
            if(game.SavedRow!=sampleRow)RecordMeasurement("checkpoint",true);
            if(game.Hits!=sampleHits)RecordMeasurement("hit",true);
            sampleLink=game.Linked;sampleRow=game.SavedRow;sampleHits=game.Hits;
        }
        void FlushFrameSample(){
            if(sampleFrames>0 && frameSeconds>=1)RecordMeasurement("performance",true,sampleFrames,Mathf.RoundToInt(frameSeconds*1000),lateFrames,frameTarget);
            sampleFrames=lateFrames=0;frameSeconds=0;
        }
        void EndMeasurement(string outcome){
            if(string.IsNullOrEmpty(sampleRun))return;
            FlushFrameSample();RecordMeasurement(outcome,true);sampleRun=null;
            if(Campaign && outcome!="leave")PlayerPrefs.DeleteKey(SampleKey+"run");
        }
        void MeasurementTick(){
            if(!AdultSampling || string.IsNullOrEmpty(origin) || sendingSamples || Time.unscaledTime<nextUpload)return;
            bool erase=!string.IsNullOrEmpty(pendingErasure);
            if(!erase && (!measuring || sampled.events.Count==0))return;
            if(Application.internetReachability==NetworkReachability.NotReachable){nextUpload=Time.unscaledTime+30;return;}
            sendingSamples=true;StartCoroutine(SendMeasurement(erase));
        }
        IEnumerator SendMeasurement(bool erase){
            var source=sampled;var secret=erase?pendingErasure:source.stream;
            long cutoff=DateTimeOffset.UtcNow.ToUnixTimeSeconds()-29*86400;
            source.events.RemoveAll(e=>e==null || e.at<cutoff);
            var batch=source.events.GetRange(0,Math.Min(40,source.events.Count));
            if(!erase && batch.Count==0){SaveMeasurement();sendingSamples=false;yield break;}
            var body=erase?JsonUtility.ToJson(new Erasure{stream=secret}):JsonUtility.ToJson(new EventBatch{stream=secret,events=batch});
            using(var req=new UnityWebRequest(origin+"/api/measurement",erase?"DELETE":"POST")){
                req.timeout=10;req.redirectLimit=0;req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler=new DownloadHandlerBuffer();req.SetRequestHeader("Content-Type","application/json");
                if(!erase && Joined)req.SetRequestHeader("Authorization","Bearer "+token);
                yield return req.SendWebRequest();
                if(erase && req.responseCode==204 && secret==pendingErasure){pendingErasure="";WriteAccess(SampleKey+"erase","");}
                if(!erase && source==sampled && req.responseCode==204){
                    foreach(var item in batch)source.events.Remove(item);
                    SaveMeasurement();
                }
                nextUpload=Time.unscaledTime+(req.responseCode==204?8:60);
            }
            sendingSamples=false;
        }
    }
}
