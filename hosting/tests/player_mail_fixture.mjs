// Imported only by the disposable Unity UI test container. No network mail is sent.
import assert from 'node:assert/strict';
import {randomBytes} from 'node:crypto';
import {writeFile} from 'node:fs/promises';

assert.equal(process.env.ECHO_ORIGIN,'https://staging.echo.invalid');
assert.equal(process.env.ECHO_ISOLATED_TEST,'1');
Object.assign(process.env,{ECHO_EMAIL_PROVIDER:'gmail',ECHO_EMAIL_SECRET:randomBytes(32).toString('hex'),
  ECHO_GMAIL_CLIENT_ID:'ui-test.invalid',ECHO_GMAIL_CLIENT_SECRET:'fixture',ECHO_GMAIL_REFRESH_TOKEN:'fixture'});
globalThis.fetch=async (url,options)=>{
  if(url==='https://oauth2.googleapis.com/token'){
    assert.equal(options.body.get('client_id'),'ui-test.invalid');
    return Response.json({token_type:'Bearer',access_token:'fixture',expires_in:3600,
      scope:'https://www.googleapis.com/auth/gmail.send'});
  }
  assert.equal(url,'https://gmail.googleapis.com/gmail/v1/users/me/messages/send');
  assert.equal(options.headers.Authorization,'Bearer fixture');
  const mime=Buffer.from(JSON.parse(options.body).raw,'base64url').toString();
  const [,engine]=mime.match(/^To: (webkit|chrome)@echo\.invalid\r?$/m)||[];
  const [,code]=mime.match(/\bYour code is ([A-F0-9]{16})\./)||[];
  assert(engine&&code);
  await writeFile('/tmp/ui-mail-'+engine,code,{mode:0o600});
  return Response.json({id:'test-delivery'});
};
