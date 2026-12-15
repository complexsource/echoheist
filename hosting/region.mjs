// IP Geolocation by DB-IP https://db-ip.com/db/download/ip-to-country-lite
// Unmodified December 2026 country database, CC BY 4.0. No external lookup.
import {readFileSync} from 'node:fs';
import {gunzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import {isIP} from 'node:net';
import {Reader} from 'mmdb-lib';

const packed=readFileSync(new URL('./release/country.mmdb.gz',import.meta.url));
if(createHash('sha256').update(packed).digest('hex')!=='377db6bea7629904eace4bfc84291d1bf9008bc05c71a1b24af2ffa37b10c521')
  throw Error('Incorrect country dataset. Review the release hash and region checks.');
const db=new Reader(gunzipSync(packed));
const resolved=Symbol('country');
// req.ip uses the same trusted ingress hop count as rate limiting. Never accept
// a user-entered market or an arbitrary geo header. Location is only a filter,
// not proof of residence, age, consent or permission to compete.
export function countryFor(req){
  if(Object.hasOwn(req,resolved))return req[resolved];
  const ip=req.ip?.replace(/^::ffff:(?=\d+\.)/i,'');
  let code;
  if(isIP(ip))try{code=db.get(ip)?.country?.iso_code;}catch{/* malformed or unmapped */}
  return req[resolved]=/^[A-Z]{2}$/.test(code||'') && code!=='ZZ'?code:null;
}
// Product safeguards for private profiles. Separate from the stricter reviewed
// competition policy. Unknown markets default to local-only play for teens.
const privateFloors=new Map([['IN',18],['CA',14],['GB',13],['US',13],['AU',13]]);
export const profileMinimum=country=>privateFloors.get(country)??18;
export const minimumFor=req=>profileMinimum(countryFor(req));
