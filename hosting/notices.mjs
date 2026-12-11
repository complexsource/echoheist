import {Router} from 'express';
import {screen} from './eligibility.mjs';

export function notices(origin){
  const r=Router();
  const support='<a href="mailto:echoheist@cxsource.tech">echoheist@cxsource.tech</a>';
  const rights='<a href="'+origin.origin+'/delete-account/">Manage or delete your account</a>';
  const links='<p><a href="/privacy">Privacy</a> · <a href="/terms">Terms</a> · <a href="/community">Community</a> · <a href="/support">Help and appeals</a></p>';
  const page=(path,title,body)=>r.get(path,(req,res)=>screen(res,title,body+links));
  page('/privacy','Your privacy',
    '<p>Echo Heist is designed for players aged 13 and over. You can play without registering. The campaign, controls, credits and checkpoints stay on your device in guest mode. Clearing browser data can erase them. Our host processes connection details to deliver and protect the site.</p>'+
    '<h2>Optional online play</h2><p>Where available, online play requires verified adult eligibility. A separate verification service checks eligibility. The game uses a country, an age threshold, a verification time and a pseudonymous reference to enforce the decision. Do not email us an ID or birth date. Online access expires after 30 days or earlier if withdrawn or the policy changes. Incomplete checks expire in ten minutes.</p>'+
    '<p>Online accounts store a player ID, chosen name, avatar, linked sign-in identifiers, game progress, scores and replay inputs. We use them to restore progress, verify scores and prevent abuse. Friends and ranking visibility are separate opt-ins. A public ranking can show your chosen name, avatar, time and score. Use a nickname. Ads and purchases are disabled.</p>'+
    '<h2>Your choices</h2><p>Use Crew to change sharing or sign out other devices. Turning off friend sharing removes invitations and friendships. '+rights+'. Deletion removes account-linked game data from active storage. Safety records may remain without the account link. Backups are separate from active storage.</p>'+
    '<p>Our hosting plan uses Singapore and backups in India. For access, corrections, a deletion request, questions about backups, or a parent or guardian concern, contact '+support+'. Notice 1.</p>');
  page('/terms','Playing Echo Heist',
    '<p>Play for personal entertainment. The game is intended for ages 13 and up. Remain in guest mode if you do not meet the online age requirement. Do not share verification or login codes, impersonate someone, automate competitive runs or interfere with other players.</p>'+
    '<p>Credits, rewards and cosmetics are in-game items without cash value. Offline progress belongs to this device. Online availability depends on your region and the current safety rules. Service interruptions and changes to competitive rules can affect rankings.</p>'+
    '<p>We may hide abusive names or invalid scores and restrict access to protect players. You can request a review through support. These terms do not limit mandatory consumer rights. '+rights+'.</p>');
  page('/community','Play fairly',
    '<p>Keep names appropriate. No harassment, threats, sexual content, discrimination, scams or sharing personal details. Never ask another player for a code, payment, address or photo.</p>'+
    '<p>In Crew, select a player to report or block them. Blocking removes contact and pending challenges. Removing a block will not add that friend back. Staff can review reports and hide abusive entries. If someone is in immediate danger, contact local emergency services.</p>');
  page('/support','Help and appeals',
    '<p>Email '+support+' with your player ID if available, what happened and approximately when. For an appeal include the decision or report reference. Staff can review the original decision. We may need to verify account control before making changes.</p>'+
    '<p>Parents and guardians can request a privacy review or notify us of an underage account here. Do not send a birth certificate, login key, recovery code or QR image. '+rights+'.</p>');
  return r;
}
