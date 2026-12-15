using System;

using System.Text.RegularExpressions;
using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist {
    public sealed partial class RunnerView {
        const string ChoiceKey="echo.device.onboarded.1";
        string ageText="",entryHint="";
        int enteredAge=-1;
        // The strictest configurable threshold is 21. Older ages need no extra precision.
        const int LastAgeThreshold=21;
        const string ThresholdKey="echo.device.age-threshold.1";
        [Serializable] sealed class GuestRegistration {
            public string username,guestKey;
            public int age;
        }
        Texture2D googleButton;
        [Serializable] sealed class Registration {
            public string fullName="",username="",email="",guestKey="";
            public int age;
            public bool available;
            public bool open,google,complete,emailVerified;
            public int minimumAge;
        }
        Registration details=new Registration();
        bool profileLookup,canRegister,checkingProfile,googlePaused,googleEntry,nameFromGoogle,checkingHandle,saveAfterCheck;
        string handleToCheck="",handleFeedback="";
        void LoadEligibility(){
            const string oldKey="echo.device.declared-age.1";
            ageBand=(AgeBand)PlayerPrefs.GetInt(AgeKey);
            if(!Enum.IsDefined(typeof(AgeBand),ageBand))ageBand=AgeBand.Unknown;
            if(CanPlay){
                int saved=PlayerPrefs.GetInt(ThresholdKey,PlayerPrefs.GetInt(oldKey,-1));
                // Older clients sometimes kept only the age group. Never upgrade it.
                bool adult=ageBand==AgeBand.Adult;
                enteredAge=adult?(saved>=18 && saved<=120?Min(saved,LastAgeThreshold):18)
                    :(saved>=13 && saved<18?saved:13);
            }
            if(PlayerPrefs.HasKey(oldKey)){
                if(CanPlay)PlayerPrefs.SetInt(ThresholdKey,enteredAge);
                PlayerPrefs.DeleteKey(oldKey);PlayerPrefs.Save();
            }
        }
        bool RegisteredGuest=>PlayerPrefs.GetInt(AccountKey+"registered-guest")==1;
        bool GooglePlayer=>Joined && !RegisteredGuest;
        bool FinishingProfile=>GooglePlayer && PlayerPrefs.GetInt(AccountKey+"finish-profile")==1;
        void EnterFlow(bool google){
            googleEntry=google;
            if(enteredAge<13){ageText=entryHint="";Show(Page.Age);return;}
            RecordMeasurement(google?"choose_google":"choose_guest");
            if(google)BeginGoogle();else OpenRegistration();
        }
        string GuestKey=>ReadAccess(AccountKey+"guest-profile");
        bool NeedChoice=>!Joined && PlayerPrefs.GetInt(ChoiceKey)==0;
        void RememberChoice(){
            PlayerPrefs.SetInt(ChoiceKey,1);PlayerPrefs.Save();
        }
        bool GoogleButton(float x,float y,float w,float h){
            if(!googleButton)googleButton=Decode(Resources.Load<TextAsset>(Application.platform==RuntimePlatform.IPhonePlayer?"GoogleButtonIos":"GoogleButton"));
            if(!googleButton)return false;
            // Keep Google's approved lettering and multicolour G at their original aspect.
            // A separately sized frame gives all layouts the same visible and interactive bounds.
            Box(x,y,w,h,RGB(0x8e918f),16);
            Box(x+2,y+2,w-4,h-4,RGB(0x131314),14);
            float fit=Min((h-6)/googleButton.height,(w-8)/googleButton.width);
            float innerW=googleButton.width*fit*.94f,innerH=googleButton.height*fit*.84f;
            GUI.DrawTextureWithTexCoords(new Rect(x+(w-innerW)/2,y+(h-innerH)/2,innerW,innerH),
                googleButton,new Rect(.03f,.08f,.94f,.84f));
            return Hit(x,y,w,h);
        }
        void InputField(float x,float y,float w,string label,string value,string placeholder,string action,bool editable=true){
            Text(x,y,w,39,label,28,Mint);
            Panel(x,y+42,w,72,Ink,15);
            Text(x+22,y+42,w-48,72,string.IsNullOrEmpty(value)?placeholder:value,33,string.IsNullOrEmpty(value)?Grey:White);
            if(editable && Hit(x,y,w,116) && !busy)Ask(action,label,value);
        }
        void AgeScreen(){
            Panel(268,136,1136,662,Slate,30);
            Mark(17,379,229,38,Mint);Text(447,177,812,96,"PLAYER ACCESS",36,Mint);
            if(ageBand==AgeBand.Under13){
                Mid(312,336,1048,95,"THIS HEIST IS FOR AGES 13+",58,White);
                Mid(312,460,1048,76,"You cannot start a game on this profile.",33,Grey);return;
            }
            Text(365,282,942,100,"How old are you?",68,White);
            InputField(371,417,930,"Age in years",ageText,"Enter your age","age");
            Text(371,543,940,66,entryHint==""?"We remember your age group to check which features you can use.":entryHint,30,entryHint==""?Grey:Gold);
            if(Button(371,650,930,88,"CONTINUE",true)){
                if(!Regex.IsMatch(ageText,"^[0-9]{1,3}$") || !int.TryParse(ageText,out enteredAge) || enteredAge>120){
                    entryHint="Enter a whole number from 0 to 120.";return;
                }
                ageBand=enteredAge<13?AgeBand.Under13:enteredAge<18?AgeBand.Teen:AgeBand.Adult;
                bool first=PlayerPrefs.GetInt(AgeKey)==0;
                enteredAge=CanPlay?Min(enteredAge,LastAgeThreshold):-1;
                if(CanPlay)PlayerPrefs.SetInt(ThresholdKey,enteredAge);
                PlayerPrefs.SetInt(AgeKey,(int)ageBand);PlayerPrefs.Save();ageText=entryHint="";
                if(CanPlay){if(first){InitEligiblePlayer();Show(Page.Welcome);}else EnterFlow(googleEntry);}
            }
        }
        void Welcome(){
            Panel(254,135,1164,686,Slate,32);
            Mark(13,382,296,42,Gold);Text(450,243,840,100,"ECHO HEIST",42,Mint);
            Mid(286,352,1100,100,"Choose how to play",66,White);
            Mid(308,470,1056,68,"Keep your solo progress with a guest profile or sign in with Google.",34,Grey);
            if(Button(343,586,470,94,"PLAY AS A GUEST",true,37,3))EnterFlow(false);
            if(GoogleButton(859,586,470,94))EnterFlow(true);
            if(AdultSampling){
                Box(343,708,986,2,Line);
                Text(343,720,575,72,"Optional gameplay statistics",31,Grey,false,true);
                if(Button(921,721,408,69,"DATA SETTINGS",false,29,7)){dataReturn=Page.Welcome;Show(Page.DataSettings);}
            }
        }
        void OpenRegistration(){
            details=new Registration();entryHint=handleFeedback=handleToCheck="";profileLookup=true;
            checkingProfile=true;canRegister=nameFromGoogle=checkingHandle=saveAfterCheck=false;
            Show(Page.Registration);
        }
        void FetchRegistration(){
            if(busy || page!=Page.Registration)return;
            if(!profileLookup){
                if(saveAfterCheck && canRegister){saveAfterCheck=false;Register();return;}
                if(canRegister && handleToCheck!=""){
                    string handle=handleToCheck;handleToCheck="";checkingHandle=true;
                    Call("registration/available","POST",JsonUtility.ToJson(new Registration{username=handle,guestKey=GuestKey}),(s,r)=>{
                        checkingHandle=false;
                        if(page==Page.Registration && details.username==handle)handleFeedback=JsonUtility.FromJson<Registration>(s).available?"Username available.":"That username is taken.";
                    },status=>{checkingHandle=false;if(details.username==handle)handleFeedback="Availability will be checked when you save.";});
                }
                return;
            }
            profileLookup=false;
            if(origin==""){RegistrationPaused(0);return;}
            Call("registration/status","GET",null,(s,r)=>{
                if(page!=Page.Registration)return;
                var policy=JsonUtility.FromJson<Registration>(s);
                if(!policy.open){RegistrationPaused(503);return;}
                if(!GooglePlayer && enteredAge<policy.minimumAge){RegistrationPaused(403);return;}
                if(!GooglePlayer && GuestKey==""){canRegister=true;checkingProfile=false;return;}
                Call("registration/lookup","POST",JsonUtility.ToJson(new Registration{guestKey=GuestKey}),(reply,v)=>{
                    if(page!=Page.Registration)return;
                    var record=JsonUtility.FromJson<Registration>(reply);
                    if(record.complete && GooglePlayer){CompleteEntry();return;}
                    details=record;nameFromGoogle=GooglePlayer && !string.IsNullOrWhiteSpace(record.fullName);
                    canRegister=true;checkingProfile=false;
                },RegistrationPaused);
            },RegistrationPaused);
        }
        void RegistrationPaused(long status){
            checkingProfile=canRegister=false;
            entryHint=status==403?"Profiles are unavailable for your age or region. Solo progress stays on this device.":status==503?"New profiles are paused for this release.":"Could not reach registration. Reconnect and try again.";
        }
        void CompleteEntry(){
            RecordMeasurement("registered");
            if(GooglePlayer){WriteAccess(AccountKey+"guest-profile","");PlayerPrefs.DeleteKey(AccountKey+"finish-profile");}
            RememberChoice();details=new Registration();entryHint=handleFeedback=handleToCheck="";
            Show(Page.Home);if(Joined){if(IsLocal)Sync();else CheckAccess();}
        }
        void Register(){
            if(enteredAge<13){EnterFlow(GooglePlayer);return;}
            string name=(details.fullName??"").Trim(),handle=(details.username??"").Trim();
            if(GooglePlayer && (name.Length==0 || name.Length>80 || !Regex.IsMatch(name,@"\p{L}") || Regex.IsMatch(name,@"[\p{C}<>]"))){entryHint="Enter your full name using up to 80 characters.";return;}
            if(!Regex.IsMatch(handle,"^[A-Za-z][A-Za-z0-9_]{2,19}$")){entryHint="Use 3–20 letters, numbers or underscores. Start with a letter.";return;}
            var k=GuestKey;
            if(k=="" && !GooglePlayer){
#if UNITY_WEBGL && !UNITY_EDITOR
                k=EchoDeviceSecret();
#else
                var bytes=new byte[32];using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(bytes);
                k=Hex(bytes);
#endif
                if(string.IsNullOrEmpty(k)){entryHint="Allow private storage on this device to save your guest profile.";return;}
                WriteAccess(AccountKey+"guest-profile",k);
                if(GuestKey!=k){entryHint="Allow storage on this device to keep your guest profile.";return;}
            }
            details.guestKey=k;details.fullName=name;details.username=handle;details.age=enteredAge;entryHint="Saving your player profile…";
            bool guest=!GooglePlayer;
            string payload=guest?JsonUtility.ToJson(new GuestRegistration{username=handle,guestKey=k,age=enteredAge}):JsonUtility.ToJson(details);
            Call(guest?"registration/guest":"registration/complete","POST",payload,(s,r)=>{
                if(guest)GrantGuest(s);
                CompleteEntry();
            },status=>{
                if(status==403){RegistrationPaused(status);return;}
                entryHint=status==409?"That username is taken. Choose another.":status==422?(guest?"Check your username and try again.":"Check your name and username."):status==429?"Too many attempts. Try again in a minute.":status==503?"New profiles are currently paused.":"Could not save your profile. Reconnect and try again.";
            });
        }
        void GrantGuest(string s){
            PlayerPrefs.SetInt(AccountKey+"registered-guest",1);
            privateGoogle=true;PlayerPrefs.SetInt(AccountKey+"google-private",1);
            admission=new Admission{active=true,accountAccess=true};Grant(s,JsonUtility.FromJson<Reply>(s).created,false);
        }
        void RegistrationScreen(){
            Panel(225,103,1222,730,Slate,30);
            Text(299,147,842,68,GooglePlayer?"Complete your player profile":"Create your guest profile",56,White);
            if(Button(1164,146,207,68,"PRIVACY",false,26))OpenGamePage(config.publicGame.TrimEnd('/')+"/privacy");
            Text(299,237,1070,63,GooglePlayer?"Choose the name other players will see.":"Choose a nickname for your heists. Leave out your real name.",32,Grey);
            if(canRegister || checkingProfile && !GooglePlayer){
                if(GooglePlayer){
                    if(!nameFromGoogle)InputField(299,325,520,"Full name",details.fullName,"Enter your full name","fullName",canRegister);
                    else{Text(299,325,515,45,"Google account",28,Mint);Text(299,375,515,65,details.fullName,35,White);}
                }
                InputField(GooglePlayer?851:299,325,GooglePlayer?520:1072,"Game username",details.username,"Choose a username","username",canRegister);
                Text(299,478,1072,78,checkingProfile?"Connecting to registration…":entryHint!=""?entryHint:handleFeedback!=""?handleFeedback:"Use 3–20 letters, numbers or underscores for your username.",30,entryHint!=""?Gold:Grey);
                if(Button(299,594,1072,84,saveAfterCheck || busy && entryHint!=""?"SAVING…":"SAVE AND CONTINUE",canRegister,36) && canRegister){
                    if(checkingHandle)saveAfterCheck=true;else if(!busy)Register();
                }
            }else{
                Mid(296,362,1080,126,checkingProfile?"Opening your profile…":entryHint,35,Grey);
                if(!checkingProfile && Button(299,594,510,84,"RECHECK CONNECTION",false,31))OpenRegistration();
                if(!checkingProfile && Button(847,594,524,84,"CONTINUE SOLO",true,31)){
                    if(FinishingProfile){
                        Call("google/session","DELETE",null,(s,r)=>{},status=>{});
                        PlayerPrefs.DeleteKey(AccountKey+"finish-profile");Leave();admission=null;banner="Playing solo on this device.";
                    }
                    RememberChoice();Show(Page.Home);
                }
            }
            if(!busy && !FinishingProfile && Button(299,718,218,65,"BACK",false,28))Show(NeedChoice?Page.Welcome:Page.Home);
        }
        void FormAnswer(string action,string value){
            if(string.IsNullOrEmpty(value))return;
            if(page==Page.Age && action=="age"){ageText=value.Trim();entryHint="";return;}
            if(page==Page.Tournaments && action=="cup-appeal"){
                if(value.Trim().Length<8 || value.Trim().Length>140){cupMessage="Enter a reason between 8 and 140 characters.";return;}
                CupCommand("appeal",value.Trim());return;
            }
            if(page!=Page.Registration)return;
            switch(action){
                case "fullName":if(GooglePlayer)details.fullName=value.Trim();break;
                case "username":
                    details.username=value.Trim();handleFeedback="";
                    handleToCheck=Regex.IsMatch(details.username,"^[A-Za-z][A-Za-z0-9_]{2,19}$")?details.username:"";
                    if(handleToCheck=="")handleFeedback="Start with a letter and use 3–20 characters.";
                    break;
            }
            entryHint="";
        }
    }
}
