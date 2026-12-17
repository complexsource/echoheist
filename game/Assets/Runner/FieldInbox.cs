using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace EchoHeist {
    public sealed partial class RunnerView {
        [Serializable] sealed class Dispatch {
            public string id,title,body,kind;
            public int revision,level;
            public long start,end;
            public int rules;public VaultLayout layout;
            public int suit,armor,visor,trail,projection,emote;
        }
        [Serializable] sealed class Dispatches {
            public Dispatch[] items;
        }
        Dispatch[] dispatches=Array.Empty<Dispatch>();
        int dispatchIndex;
        bool fetchingDispatches;
        string dispatchMessage="",dispatchLocale,dispatchPlatform;
        float nextDispatchRefresh;
        string DispatchCache=>AccountKey+"dispatches."+MeasurementBuild+"."+dispatchLocale+"."+dispatchPlatform;
        static long UtcSeconds()=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        static bool VisibleDispatch(Dispatch item,long now)=>item!=null && item.start<=now && item.end>now && item.revision>0;
        void InitDispatches(){
            var selection=PlayerPrefs.GetInt("echo.menu.language",0);
            deviceLanguage=selection==1?SystemLanguage.English:selection==2?SystemLanguage.Spanish:selection==3?SystemLanguage.French:Application.systemLanguage;
            var culture=selection==1?"en":CultureInfo.CurrentUICulture.Name;
            if(deviceLanguage==SystemLanguage.French && !culture.StartsWith("fr"))culture="fr";
            if(deviceLanguage==SystemLanguage.Spanish && !culture.StartsWith("es"))culture="es";
            dispatchLocale=string.IsNullOrEmpty(culture)?"en":culture;
            if(!System.Text.RegularExpressions.Regex.IsMatch(dispatchLocale,"^[a-z]{2,3}(-[A-Z]{2})?$"))dispatchLocale=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            dispatchPlatform=Application.platform==RuntimePlatform.WebGLPlayer?"web":Application.platform==RuntimePlatform.IPhonePlayer?"ios":
                Application.platform==RuntimePlatform.Android?"android":"desktop";
            try{dispatches=JsonUtility.FromJson<Dispatches>(PlayerPrefs.GetString(DispatchCache,"{}"))?.items??Array.Empty<Dispatch>();}
            catch(ArgumentException){dispatches=Array.Empty<Dispatch>();}
        }
        void RefreshDispatches(){
            if(fetchingDispatches || Time.unscaledTime<nextDispatchRefresh || string.IsNullOrEmpty(origin))return;
            fetchingDispatches=true;StartCoroutine(ReadDispatches());
        }
        IEnumerator ReadDispatches(){
            string cache=DispatchCache;
            string url=origin+"/api/content?platform="+dispatchPlatform+"&locale="+UnityWebRequest.EscapeURL(dispatchLocale)+"&build="+MeasurementBuild;
            using(var req=UnityWebRequest.Get(url)){
                req.SetRequestHeader("X-Echo-Rules",HeistRules.Version.ToString());
                req.timeout=9;req.redirectLimit=0;
                yield return req.SendWebRequest();
                if(cache!=DispatchCache){fetchingDispatches=false;nextDispatchRefresh=0;yield break;}
                bool success=false;
                if(req.result==UnityWebRequest.Result.Success){
                    try{
                        var value=JsonUtility.FromJson<Dispatches>(req.downloadHandler.text);
                        if(value?.items!=null){dispatches=value.items;PlayerPrefs.SetString(DispatchCache,JsonUtility.ToJson(value));success=true;}
                    }catch(ArgumentException){}
                }
                dispatchMessage=success?"":"Offline. Showing saved messages.";
                nextDispatchRefresh=Time.unscaledTime+(success?120:15);
            }
            fetchingDispatches=false;
        }
        string ReadDispatchKey(Dispatch d)=>AccountKey+"dispatch-read."+PlayerPrefs.GetString(AccountKey+"player-id","local")+"."+d.id;
        Dispatch VaultDispatch(int level){
            long at=UtcSeconds();
            foreach(var d in dispatches)if(VisibleDispatch(d,at) && d.kind=="hint" && d.level==level)return d;
            return null;
        }
        const string OutfitKey="echo.field.outfit.1";
        string SelectedOutfit=>PlayerPrefs.GetString(OutfitKey,"");
        void DressCourier(){
            if(page==Page.Collection || page==Page.Club)return;
            var id=SelectedOutfit;if(id=="")return;
            foreach(var d in dispatches){
                if(d.kind!="outfit" || d.id!=id || !VisibleDispatch(d,UtcSeconds()))continue;
                art.Suit=Mathf.Clamp(d.suit,0,11);art.Armor=Mathf.Clamp(d.armor,0,10);art.Visor=Mathf.Clamp(d.visor,0,4);
                art.Trail=Mathf.Clamp(d.trail,0,4);art.Projection=Mathf.Clamp(d.projection,0,4);art.Emote=Mathf.Clamp(d.emote,0,3);
                return;
            }
        }
        void InboxScreen(){
            bool eventsVisible=Joined && CanEnterEvents && CanShare;
            if(Header("FIELD INBOX",dispatchMessage.Length>0?dispatchMessage:"Heist briefings, vault tips and featured practice.",Page.Home,eventsVisible?584:Joined?814:1088))return;
            if(eventsVisible && Button(584,51,206,84,"EVENTS",false,28)){Show(Page.Tournaments);cups=null;ReadCups("");return;}
            if(Joined && Button(814,51,250,84,"EVENT COINS",false,30)){Show(Page.WalletShop);walletIndex=0;LoadWallet();return;}
            if(Button(1088,51,243,84,fetchingDispatches?"UPDATING":"REFRESH",false,30) && !fetchingDispatches)RefreshDispatches();
            long at=UtcSeconds();int count=0;Dispatch chosen=null;
            foreach(var d in dispatches){
                if(!VisibleDispatch(d,at))continue;
                if(count++==dispatchIndex)chosen=d;
            }
            if(count==0){
                Panel(211,283,1250,419,Slate,28);
                Mid(273,368,1126,122,fetchingDispatches?"Checking for briefings":"Your inbox is up to date",52,White);
                Mid(273,508,1126,90,"New field briefings will appear here.",33,Grey);return;
            }
            if(chosen==null){dispatchIndex=0;return;}
            Panel(169,245,1334,502,Slate,28);
            string receipt=ReadDispatchKey(chosen);
            Text(238,289,1140,60,chosen.kind.ToUpperInvariant()+"    /    "+(dispatchIndex+1)+" OF "+count,29,Mint);
            Text(238,360,1150,98,chosen.title,54,White);
            var wrap=body.wordWrap;body.wordWrap=true;
            Text(238,472,1150,150,chosen.body,32,White,false,true);body.wordWrap=wrap;
            if(chosen.kind=="outfit" && Button(241,635,637,78,SelectedOutfit==chosen.id?"RESTORE LOCKER LOOK":"EQUIP FEATURED LOOK",true,30)){
                PlayerPrefs.SetString(OutfitKey,SelectedOutfit==chosen.id?"":chosen.id);
                PlayerPrefs.SetInt(receipt,chosen.revision);PlayerPrefs.Save();Look();PlayCue(Prize,.65f,RewardPulse);
            }
            if(chosen.kind=="practice" && Button(241,635,637,78,chosen.layout!=null && chosen.layout.format!=0?"PLAY CUSTOM COURSE":"PRACTICE VAULT "+chosen.level,true,30)){
                PlayerPrefs.SetInt(receipt,chosen.revision);
                if(chosen.layout!=null && chosen.rules!=HeistRules.Version){dispatchMessage="Update the game to play this route.";return;}
                StartRun(chosen.level,training:true,fieldLayout:chosen.layout);return;
            }
            if(PlayerPrefs.GetInt(receipt)<chosen.revision){
                if(Button(975,634,431,78,"MARK AS READ",false,27)){PlayerPrefs.SetInt(receipt,chosen.revision);PlayerPrefs.Save();}
            }else Mid(975,634,431,78,"READ",27,Grey);
            if(dispatchIndex>0 && Button(169,784,343,80,"PREVIOUS",false,30))dispatchIndex--;
            if(dispatchIndex+1<count && Button(1160,784,343,80,"NEXT",false,30))dispatchIndex++;
        }
    }
}
