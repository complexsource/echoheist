using System;
using UnityEngine;

namespace EchoHeist {
    public sealed partial class RunnerView {
        [Serializable] sealed class FieldTitle {public string sku,title;public int price;public bool owned,equipped;}
        [Serializable] sealed class CoinReceipt {public string source;public int amount;}
        [Serializable] sealed class Wallet {public int balance;public FieldTitle[] items;public CoinReceipt[] receipts;}
        [Serializable] sealed class Redemption {public string sku,action;public int price;}
        Wallet wallet;
        int walletIndex;
        bool walletWaiting;
        string walletNotice="",activeCallsign="";
        void LoadWallet(bool update=false,FieldTitle item=null){
            if(!Joined || busy || walletWaiting){walletNotice="Please wait for account sync.";return;}
            string account=PlayerPrefs.GetString(AccountKey+"player-id");
            walletWaiting=true;walletNotice="Checking your coin balance...";
            string body=item==null?null:JsonUtility.ToJson(new Redemption{sku=item.sku,action=item.owned?"equip":"redeem",price=item.price});
            Call("wallet",update?"POST":"GET",body,(s,r)=>{
                walletWaiting=false;
                if(account!=PlayerPrefs.GetString(AccountKey+"player-id"))return;
                wallet=JsonUtility.FromJson<Wallet>(s);activeCallsign="";
                foreach(var title in wallet.items)if(title.equipped)activeCallsign=title.title;
                PlayerPrefs.SetString(AccountKey+"callsign."+account,activeCallsign);
                walletNotice=update?"Callsign equipped.":"";
            },status=>{walletWaiting=false;walletNotice=status==409?"The balance or price changed. Refresh your wallet.":"Could not load your wallet. Reconnect and retry.";});
        }
        void WalletScreen(){
            if(Header("EVENT COINS","Earn coins from verified vault clears and event rewards.",Page.Inbox,1064))return;
            if(Button(1064,51,267,84,"REFRESH",false,30) && !walletWaiting)LoadWallet();
            if(wallet==null){Mid(260,373,1150,130,walletNotice,38,Grey);return;}
            Panel(195,227,1280,530,Slate,28);
            Text(255,272,630,92,wallet.balance+" EVENT COINS",56,Gold);
            if(wallet.items.Length>0){
                walletIndex=Mathf.Clamp(walletIndex,0,wallet.items.Length-1);
                var t=wallet.items[walletIndex];Text(262,393,1100,85,t.title,55,White);
                Text(262,478,1100,56,"Profile callsign    /    "+(t.owned?"Owned":t.price+" event coins"),31,Grey);
                if(!t.equipped && Button(260,580,668,90,t.owned?"EQUIP":wallet.balance>=t.price?"REDEEM & EQUIP":"MORE COINS NEEDED",true,35) && !walletWaiting && (t.owned||wallet.balance>=t.price))LoadWallet(true,t);
                if(t.equipped)Text(260,580,668,90,"EQUIPPED",34,Mint);
                if(walletIndex>0 && Button(950,578,203,90,"PREV",false,29))walletIndex--;
                if(walletIndex+1<wallet.items.Length && Button(1165,578,203,90,"NEXT",false,29))walletIndex++;
            }
            Mid(211,775,1250,84,walletNotice.Length>0?walletNotice:wallet.receipts.Length==0?"No coin activity yet.":"Last receipt    /    "+wallet.receipts[0].source+"    "+wallet.receipts[0].amount,29,Mint);
        }
    }
}
