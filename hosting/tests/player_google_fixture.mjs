// Loaded only in the disposable player UI test. No real Google account or network call.
import assert from 'node:assert/strict';
import {generateKeyPairSync} from 'node:crypto';
import {SignJWT} from 'jose';
assert.equal(process.env.ECHO_ORIGIN,'https://staging.echo.invalid');
assert.equal(process.env.ECHO_ISOLATED_TEST,'1');
Object.assign(process.env,{GOOGLE_CLIENT_ID:'player-ui.invalid',GOOGLE_CLIENT_SECRET:'isolated-ui-fixture',
  ECHO_GOOGLE_PRIVATE_SAVES:'1',ECHO_PROFILE_REGISTRATION:'reviewed',ECHO_PROFILE_KEY:'AB'.repeat(32)});
const pair=generateKeyPairSync('rsa',{modulusLength:2048});
globalThis.fetch=async(resource,options)=>{
  const url=String(resource);
  if(url==='https://www.googleapis.com/oauth2/v3/certs')
    return Response.json({keys:[{...pair.publicKey.export({format:'jwk'}),alg:'RS256',kid:'test'}]});
  assert.equal(url,'https://oauth2.googleapis.com/token');
  assert.equal(options.body.get('client_id'),process.env.GOOGLE_CLIENT_ID);
  const [engine,nonce]=options.body.get('code').split('.');
  assert.match(engine,/^(chrome|webkit)(-direct)?$/);assert.match(nonce,/^[A-F0-9]{64}$/);
  const id_token=await new SignJWT({nonce,name:'Test Courier',email:engine+'@example.invalid',email_verified:true}).setProtectedHeader({alg:'RS256',kid:'test'})
    .setIssuer('https://accounts.google.com').setAudience('player-ui.invalid').setSubject('test-'+engine)
    .setIssuedAt().setExpirationTime('2m').sign(pair.privateKey);
  return Response.json({id_token});
};
