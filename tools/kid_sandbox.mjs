// Read the product's Test Mode rules. This command cannot open a verification or grant access.
const testEndpoint='https://game-api.test.k-id.com/api/v1/age-gate/get-requirements';
const markets=['IN','US-CA','GB','CA-ON','AU'];

export async function sandboxRequirements(apiKey,request=fetch){
  if(typeof apiKey!=='string'||!/^\S+$/.test(apiKey))
    throw Error('Set ECHO_KID_TEST_API_KEY privately to the product’s Test Mode key.');
  const result=[];
  for(const jurisdiction of markets){
    const url=new URL(testEndpoint);
    url.searchParams.set('jurisdiction',jurisdiction);
    let response;
    try{
      response=await request(url,{headers:{Authorization:'Bearer '+apiKey,Accept:'application/json'},
        redirect:'error',signal:AbortSignal.timeout(8000)});
    }catch{throw Error('k-ID Test Mode was unreachable for '+jurisdiction+'.');}
    if(!response.ok)throw Error('k-ID Test Mode returned HTTP '+response.status+' for '+jurisdiction+'.');
    const rule=await response.json().catch(()=>null);
    if(typeof rule?.shouldDisplay!=='boolean')throw Error('Incomplete rule response for '+jurisdiction+'.');
    const row={jurisdiction,displayGate:rule.shouldDisplay};
    for(const name of ['minimumAge','digitalConsentAge','civilAge']){
      if(rule[name]!=null && (!Number.isSafeInteger(rule[name])||rule[name]<0||rule[name]>120))
        throw Error('Invalid '+name+' for '+jurisdiction+'.');
      row[name]=rule[name]??null;
    }
    result.push(row);
  }
  return result;
}

if(import.meta.main){
  try{console.table(await sandboxRequirements(process.env.ECHO_KID_TEST_API_KEY));}
  catch(error){console.error(error.message);process.exitCode=1;}
}
