using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist {
    public sealed partial class RunnerView {
        const string ChoiceKey="echo.device.onboarded.1";
        string ageText="",entryHint="";
        int enteredAge=-1;
        Texture2D googleButton;
        [Serializable] sealed class Registration {
            public string fullName="",username="",dob="",email="",guestKey="";
            public bool open,google,complete,emailVerified;
        }
        Registration details=new Registration();
        bool profileLookup,canRegister,checkingProfile,askDelete,googlePaused;
        string GuestKey=>ReadAccess(AccountKey+"guest-profile");
        bool NeedChoice=>!Joined && PlayerPrefs.GetInt(ChoiceKey)==0;
        void RememberChoice(){
            PlayerPrefs.SetInt(ChoiceKey,1);PlayerPrefs.Save();
        }
        bool GoogleButton(float x,float y,float w,float h){
            if(!googleButton)googleButton=Decode(Resources.Load<TextAsset>(Application.platform==RuntimePlatform.IPhonePlayer?"GoogleButtonIos":"GoogleButton"));
            if(!googleButton)return false;
            GUI.DrawTexture(new Rect(x,y,w,h),googleButton,ScaleMode.ScaleToFit,true);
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
            Text(371,543,940,66,entryHint==""?"Your answer stays on this device.":entryHint,30,entryHint==""?Grey:Gold);
            if(Button(371,650,930,88,"CONTINUE",true)){
                if(!Regex.IsMatch(ageText,"^[0-9]{1,3}$") || !int.TryParse(ageText,out enteredAge) || enteredAge>120){
                    entryHint="Enter a whole number from 0 to 120.";return;
                }
                ageBand=enteredAge<13?AgeBand.Under13:enteredAge<18?AgeBand.Teen:AgeBand.Adult;
                PlayerPrefs.SetInt(AgeKey,(int)ageBand);PlayerPrefs.Save();ageText=entryHint="";
                if(CanPlay){InitEligiblePlayer();Show(Page.Welcome);}
            }
        }
        void Welcome(){
            Panel(254,173,1164,595,Slate,32);
            Mark(13,382,296,42,Gold);Text(450,243,840,100,"ECHO HEIST",42,Mint);
            Mid(286,352,1100,100,"Choose how to play",66,White);
            Mid(308,470,1056,68,"Play the solo campaign or connect your Google account.",34,Grey);
            if(Button(317,607,504,92,"PLAY AS A GUEST",true,37,3))OpenRegistration();
            if(GoogleButton(861,607,488,92))BeginGoogle();
        }
        void OpenRegistration(){
            details=new Registration();entryHint="";profileLookup=true;checkingProfile=true;canRegister=false;askDelete=false;
            Show(Page.Registration);
        }
        void FetchRegistration(){
            if(!profileLookup || busy || page!=Page.Registration)return;
            profileLookup=false;
            if(origin==""){RegistrationPaused();return;}
            Call("registration/status","GET",null,(s,r)=>{
                if(page!=Page.Registration)return;
                if(!JsonUtility.FromJson<Registration>(s).open){RegistrationPaused();return;}
                canRegister=true;
                var key=GuestKey;
                if(!Joined && key==""){checkingProfile=false;return;}
                Call("registration/lookup","POST",JsonUtility.ToJson(new Registration{guestKey=key}),(reply,v)=>{
                    if(page!=Page.Registration)return;
                    details=JsonUtility.FromJson<Registration>(reply);checkingProfile=false;
                    if(details.complete && Joined)CompleteEntry(false);
                },e=>RegistrationPaused());
            },e=>RegistrationPaused());
        }
        void RegistrationPaused(){
            canRegister=checkingProfile=false;entryHint="Online registration is unavailable. Your solo game is ready.";
        }
        void CompleteEntry(bool transferred=true){
            if(Joined){if(transferred)WriteAccess(AccountKey+"guest-profile","");PlayerPrefs.DeleteKey(AccountKey+"finish-profile");}
            RememberChoice();details=new Registration();entryHint="";enteredAge=-1;
            if(Joined){OpenClub(5);if(IsLocal)Sync();else CheckAccess();}else Show(Page.Home);
        }
        void Register(){
            string name=(details.fullName??"").Trim(),handle=(details.username??"").Trim();
            if(name.Length==0 || name.Length>80 || !Regex.IsMatch(name,@"\p{L}") || Regex.IsMatch(name,@"[\p{C}<>]")){entryHint="Enter your full name using up to 80 characters.";return;}
            if(!Regex.IsMatch(handle,"^[A-Za-z][A-Za-z0-9_]{2,19}$")){entryHint="Use 3–20 letters, numbers or underscores. Start with a letter.";return;}
            if(!DateTime.TryParseExact(details.dob,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var dob)){entryHint="Enter a real date in YYYY-MM-DD format.";return;}
            var today=DateTime.UtcNow.Date;
            int age=today.Year-dob.Year-(today.Month<dob.Month || today.Month==dob.Month && today.Day<dob.Day?1:0);
            if(age<13 || age>120){entryHint="Check your birth date. Registration is available from age 13.";return;}
            if(enteredAge>=0 && age!=enteredAge){entryHint="This date does not match the age you entered.";return;}
            if(Joined && !Regex.IsMatch(details.email??"",@"^[^\s@]+@[^\s@]+\.[^\s@]+$")){entryHint="Enter a valid email address.";return;}
            var k=GuestKey;
            if(k=="" && !Joined){
#if UNITY_WEBGL && !UNITY_EDITOR
                k=EchoDeviceSecret();
#else
                var bytes=new byte[32];using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(bytes);
                k=Hex(bytes);
#endif
                if(string.IsNullOrEmpty(k)){entryHint="Private storage is unavailable. You can still play offline.";return;}
                WriteAccess(AccountKey+"guest-profile",k);
            }
            details.guestKey=k;details.fullName=name;details.username=handle;entryHint="";
            Call("registration/complete","POST",JsonUtility.ToJson(details),(s,r)=>CompleteEntry(),status=>{
                entryHint=status==409?"That username is taken. Choose another.":status==422?"Check the name, username and date of birth.":status==429?"Too many attempts. Try again in a minute.":"Could not save your profile. Your game progress is safe.";
            });
        }
        void RegistrationScreen(){
            Panel(210,87,1252,768,Slate,30);
            Text(287,126,1110,76,Joined?"Complete your Google profile":"Your guest profile",59,White);
            if(Button(1152,142,238,63,"PRIVACY",false,27))OpenGamePage(config.publicGame.TrimEnd('/')+"/privacy");
            if(checkingProfile || !canRegister){
                Mid(290,324,1090,130,checkingProfile?"Checking registration…":entryHint,35,Grey);
            }else{
                InputField(287,232,544,"Full name",details.fullName,"Enter your name","fullName");
                InputField(859,232,525,"Username",details.username,"Choose a username","username");
                InputField(287,377,544,"Date of birth",details.dob,"YYYY-MM-DD","dob");
                if(Joined)InputField(859,377,525,details.emailVerified?"Email verified by Google":"Email address",details.email,"Enter your email","profileEmail",!details.emailVerified);
                Text(287,522,1105,66,entryHint==""?"Your name and birth date stay private.":entryHint,30,entryHint==""?Grey:Gold);
                if(Button(287,611,1103,83,details.complete?"SAVE PROFILE":"CREATE PROFILE",true,36) && !busy)Register();
            }
            if(Button(287,729,520,74,"PLAY OFFLINE",false,32) && (!busy || checkingProfile)){
                RememberChoice();enteredAge=-1;details=new Registration();Show(Page.Home);
            }
            if(!Joined && GuestKey!="" && Button(837,729,552,74,askDelete?"CONFIRM DELETION":"DELETE GUEST PROFILE",false,29) && !busy){
                if(!askDelete){askDelete=true;return;}
                Call("registration/guest","DELETE",JsonUtility.ToJson(new Registration{guestKey=GuestKey}),(s,r)=>{
                    WriteAccess(AccountKey+"guest-profile","");OpenRegistration();
                },e=>entryHint="Could not delete the profile. Please reconnect and retry.");
            }else if(GuestKey=="" && !canRegister && !checkingProfile && Button(837,729,552,74,"CHECK AGAIN",false,30))OpenRegistration();
        }
        void FormAnswer(string action,string value){
            if(string.IsNullOrEmpty(value))return;
            if(page==Page.Age && action=="age"){ageText=value.Trim();entryHint="";return;}
            if(page!=Page.Registration)return;
            switch(action){
                case "fullName":details.fullName=value.Trim();break;
                case "username":details.username=value.Trim();break;
                case "dob":details.dob=value.Trim();break;
                case "profileEmail":details.email=value.Trim();break;
            }
            entryHint="";
        }
    }
}
