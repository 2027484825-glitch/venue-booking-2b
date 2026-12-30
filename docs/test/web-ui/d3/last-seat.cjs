// Local integration test. Use only a disposable LocalDB database with fresh seed data.
const {request}=require('playwright');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const {randomUUID}=require('node:crypto');
const baseURL=process.env.ASPNETCORE_URLS;
assert.match(baseURL,/^http:\/\/127\.0\.0\.1:\d+$/);
assert.equal(process.env.D3_ISOLATED,'yes','Must confirm a disposable local instance');
const token=html=>html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)[1];
const sessions=[];
async function prepare(i){
  const ctx=await request.newContext({baseURL,maxRedirects:0});
  sessions.push(ctx);
  const html=await (await ctx.get('/Account/Register')).text();
  const UserName='test'+randomUUID().slice(0,12), Password='Local!8'+randomUUID();
  const result=await ctx.post('/Account/Register',{maxRedirects:0,form:{UserName,Password,
    Email:UserName+'@campus.local',ConfirmPassword:Password,DisplayName:`D3-${i}`,
    __RequestVerificationToken:token(html)}});
  assert.equal(result.status(),302);
  const form=await (await ctx.get('/Reservations/Create?slotId='+process.env.SLOT_ID)).text();
  assert(form.includes('id="court-form"') && form.includes('data-max="1"'));
  return ()=>ctx.post('/Reservations/Create',{maxRedirects:0,form:{VenueSlotId:process.env.SLOT_ID,
    __RequestVerificationToken:token(form)}});
}
(async()=>{
  try {
    const jobs=[];
    for(let batch=0;batch<10;batch++)jobs.push(...await Promise.all(Array.from({length:5},(_,j)=>prepare(5*batch+j))));
    const start=Date.now();
    const responses=await Promise.all(jobs.map(create=>create()));
    const tally={started:new Date(start).toISOString(),slot:Number(process.env.SLOT_ID),clients:jobs.length,elapsedMs:Date.now()-start,
      submitted:0,conflict:0,full:0,other:0,rawMatches:0};
    for(const response of responses){
      const raw=await response.text();
      if(/名额或名单|仅余 0 人|时段已满/.test(raw))tally.rawMatches++;
      const text=raw.replace(/&#x([a-f0-9]+);/gi,(_,hex)=>String.fromCodePoint(parseInt(hex,16)));
      if(response.status()===302 && response.headers().location==='/Reservations/My')tally.submitted++;
      else if(response.status()===200 && text.includes('名额或名单刚被其他操作修改'))tally.conflict++;
      else if(response.status()===200 && /仅余 0 人|时段已满/.test(text))tally.full++;
      else tally.other++;
    }
    console.log(tally);
    fs.writeFileSync(path.join(__dirname,'race.json'),JSON.stringify(tally,null,2)+'\n');
    assert.equal(tally.submitted,1);
    assert.equal(tally.conflict+tally.full,49);
  }finally{await Promise.all(sessions.map(c=>c.dispose()))}
})().catch(e=>{console.error(e.message);process.exitCode=1});
