import test from 'node:test';
import assert from 'node:assert/strict';
import {sandboxRequirements} from '../tools/kid_sandbox.mjs';

test('reads only sample market rules from k-ID Test Mode',async()=>{
  const regions=[];
  const rows=await sandboxRequirements('fixture',async (url,options)=>{
    assert.equal(url.origin,'https://game-api.test.k-id.com');
    assert.equal(url.pathname,'/api/v1/age-gate/get-requirements');
    assert.deepEqual([...url.searchParams.keys()],['jurisdiction']);
    assert.equal(options.redirect,'error');
    assert.equal(options.headers.Authorization,'Bearer fixture');
    assert.equal(options.method??'GET','GET');
    regions.push(url.searchParams.get('jurisdiction'));
    return Response.json({shouldDisplay:false,civilAge:18,extra:'discard'});
  });
  assert.deepEqual(regions,['IN','US-CA','GB','CA-ON','AU']);
  assert.deepEqual(rows[0],{jurisdiction:'IN',displayGate:false,minimumAge:null,digitalConsentAge:null,civilAge:18});
});
test('missing credentials, refusals and incomplete rules give bounded diagnostics',async()=>{
  await assert.rejects(sandboxRequirements('',()=>assert.fail()),/Test Mode key/);
  await assert.rejects(sandboxRequirements('fixture',()=>Response.json({private:'private response'},{status:401})),
    {message:'k-ID Test Mode returned HTTP 401 for IN.'});
  await assert.rejects(sandboxRequirements('fixture',()=>Response.json({})),/Incomplete rule/);
  await assert.rejects(sandboxRequirements('fixture',()=>Response.json({shouldDisplay:true,civilAge:-1})),/Invalid civilAge/);
});
