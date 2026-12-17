// Run against the actual published WASM, from the repository root.
import {readFile} from 'node:fs/promises';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import assert from 'node:assert/strict';
const root=resolve(process.argv[2]||'Builds/Hosting17/wasm/wwwroot');
const {default:rules}=await import(pathToFileURL(resolve(root,'main.mjs')));
import {chapters,revision} from '../catalogue.mjs';
const scores=[4649,4501,5990,5452,5797,6196,7537,7405,7468,9159,
    ...JSON.parse(await readFile('tests/Runner.Tests/district-scores.json','utf8'))];
const guides=(await readFile('game/Assets/Runner/Resources/HeistRoutes.txt','utf8')).trim().split(/\r?\n/);
assert.equal(rules.Version(),revision);
assert.equal(new Set(Array.from({length:50},(_,i)=>rules.Daily(i))).size,50);
for(let leg=0;leg<3;leg++)assert.equal(new Set(Array.from({length:50},(_,i)=>rules.Weekly(i,leg))).size,50);
assert.equal(scores.length,50);
assert.equal(guides.length,50);
const edits=(await readFile('hosting/verifier/FieldEdits.txt','utf8')).trim().split(/\r?\n/);
assert.equal(edits.length,10);
for (let i=1;i<=10;i++){
    const x=JSON.parse(rules.Geometry(i,'{"edits":[]}')).crystals[0].x;
    const raw=JSON.stringify({edits:[{kind:"crystal",index:0,x}]});
    assert.ok(rules.FieldReplay(i,raw,'',true),'editor guide '+i);
    assert.ok(rules.FieldReplay(i,raw,edits[i-1],false),'editor replay '+i);
    assert.ok(!rules.FieldReplay(i,raw,guides[i-1],false),'wrong campaign replay '+i);
}
for(const [n,tool] of [[11,8],[21,9],[31,2],[41,4]]){
    const spec={format:2,plan:'a',edits:[],pulses:0,patrols:0,acts:[n*100+1],risks:[0],tools:[tool]};
    const json=JSON.stringify(spec);
    assert.ok(rules.Geometry(n,json),'directed passage '+n);
    const run=rules.FieldReplay(n,json,'',false);
    assert.ok(run,'no verified custom passage '+n);
    assert.equal(rules.FieldReplay(n,json,run.split('|')[4],false),run);
    for(const patch of [{acts:[n===11?2101:1101]},{risks:[6]},{acts:[n*100+99]},{tools:[0]},{risks:[]},{plan:'ab'}])
        assert.equal(rules.Geometry(n,JSON.stringify({...spec,...patch})),'','invalid passage '+JSON.stringify(patch));
}
for(const [i,tape] of guides.entries()){
    const n=i+1;
    assert.equal(chapters[i].id,n);
    if(n>10){
        const base=JSON.parse(rules.Geometry(n,'{"edits":[]}'));
        const plan=base.rooms.map(c=>String.fromCharCode((c.reverse?97:65)+c.form)).join('');
        const bits=key=>base.rooms.reduce((s,c,i)=>s+(c[key]?1<<i:0),0);
        const raw=JSON.stringify({format:2,edits:[],plan,pulses:bits('pulse'),patrols:bits('beast')});
        const map=JSON.parse(rules.Geometry(n,raw));
        assert.equal(map.rooms.length,plan.length);
        assert.equal(map.rooms[0].reverse,!base.rooms[0].reverse);
        assert.equal(map.crystals.length,3*plan.length);
        const proof=rules.FieldReplay(n,raw,'',true);
        assert.ok(proof,'no district proof for '+n);
        const verified=rules.FieldReplay(n,raw,'',false).split('|');
        assert.equal(JSON.parse(proof).points,+verified[0]);
        assert.equal(rules.FieldReplay(n,raw,verified[4],false),verified.join('|'));
        assert.equal(rules.FieldReplay(n,raw,tape,false),'');
        assert.equal(rules.Geometry(n,JSON.stringify({format:2,edits:[],plan:'Q',pulses:0,patrols:0})),'');
    }
    const receipt=rules.Verify(n,1,'campaign',0,tape).split('|');
    assert.equal(+receipt[0],scores[i],'score '+n);
    assert.equal(receipt[2],'1','clean '+n);
    assert.equal(receipt[4],tape,'canonical input '+n);
    const review=JSON.parse(rules.Review(n,1,tape));
    assert.equal(review.rooms,chapters[i].rooms.length);
    assert.equal(review.points,scores[i]);
    assert.equal(review.ms,+receipt[1]);
    const packed=Buffer.from(tape,'base64'),frames=[];
    for(let j=0;j<packed.length;j+=4){
        for(let f=0;f<packed[j];f++)frames.push(packed[j+1],packed[j+2],packed[j+3],0);
    }
    const stream=Buffer.from(frames);
    const race=rules.Arena(n,stream.toString('base64')).split('|');
    assert.equal(+race[0],scores[i],'race '+n);
    assert.equal(race[2],'1');
    assert.equal(rules.Arena(n,stream.subarray(0,-4).toString('base64')).split('|')[2],'0');
    assert.equal(rules.Verify(n,1,'campaign',0,packed.subarray(0,-4).toString('base64')),'');
    assert.equal(rules.Arena(n,Buffer.concat([stream,Buffer.alloc(4)]).toString('base64')),'');
}
for(const n of [0,51]){
    assert.equal(rules.Review(n,1,guides[0]),'');
    assert.equal(rules.Arena(n,''),'');
    assert.equal(rules.Verify(n,1,'campaign',0,guides[0]),'');
}
console.log('PASS 40 custom district routes, 50 WASM scores, clean finishes, review traces, Arena finishes, partial and invalid replays');
