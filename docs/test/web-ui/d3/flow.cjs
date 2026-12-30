// Only use a fresh, isolated local database with the project's test accounts.
const {chromium}=require('playwright');
const assert=require('node:assert/strict');
const path=require('node:path');
const fs=require('node:fs');
const baseURL=process.env.ASPNETCORE_URLS;
assert.match(baseURL,/^http:\/\/127\.0\.0\.1:\d+$/);
assert(process.env.Seed__UserPassword);
const report=[],errors=[];
function pass(text){console.log(text); report.push(text)}
const snap=async(p,name)=>{
  await p.mouse.move(0,0);
  await p.screenshot({path:path.join(__dirname,name+'.png'),fullPage:true,animations:'disabled'});
};
async function size(p,width){
  await p.setViewportSize({width,height:860});
  assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),`overflow ${width} ${p.url()}`);
}
async function login(browser,n){
  const p=await browser.newPage({baseURL,viewport:{width:1366,height:860}});
  p.setDefaultTimeout(5600);
  p.on('pageerror',e=>errors.push(e.message));
  p.on('response',r=>{if(r.status()>=500)errors.push(`${r.status()} ${r.url()}`)});
  await p.goto('/Account/Login');
  await p.fill('#UserName',n?`user${n}@campus.local`:'admin@campus.local');
  await p.fill('#Password',n?process.env.Seed__UserPassword:process.env.Seed__AdminPassword);
  await p.click('main button[type=submit]');
  await p.waitForSelector('form[action*="Logout"]');
  return p;
}
async function post(p,action,fields={}){
  const token=await p.locator('input[name=__RequestVerificationToken]').first().inputValue();
  const response=await p.request.post('/Reservations/'+action,{form:{__RequestVerificationToken:token,...fields}});
  assert.equal(response.status(),200,action);
  const body=await response.text();
  return p.evaluate(html=>new DOMParser().parseFromString(html,'text/html').body.textContent,body);
}
async function submit(p){
  await Promise.all([p.waitForURL('**/Reservations/My'),p.click('#court-form [type=submit]')]);
  await p.waitForSelector('.booking');
}
(async()=>{
  const browser=await chromium.launch({channel:'msedge'});
  try {
    const a=await login(browser,1),b=await login(browser,2);
    await a.goto('/Venues');
    await a.locator('.dates a').nth(1).click();
    const list=a.url();
    assert.equal(await a.locator('.venue').count(),3);
    await snap(a,'venues');
    for(const width of [320,390,768,1024,1366])await size(a,width);
    await a.fill('[type=search]','无此场地');
    assert(await a.isVisible('#no-results'));
    await a.click('#clear-filter');
    await a.selectOption('#party-size','4');
    assert.equal(await a.locator('.venue:visible').count(),1);
    await a.locator('.venue:visible .availability a').click();
    await a.waitForSelector('.slot');
    const detail=a.url();
    const fullLink=await a.locator('a.slot').first().getAttribute('href');
    const guest=await browser.newPage({baseURL,javaScriptEnabled:false});
    await guest.goto(fullLink);
    assert.match(guest.url(),/Account\/Login.*ReturnUrl=/i);
    await guest.fill('#UserName','user4@campus.local');
    await guest.fill('#Password',process.env.Seed__UserPassword);
    await guest.click('main button[type=submit]');
    await guest.waitForSelector('#court-form');
    assert.equal(await guest.locator('#rows input').count(),3);
    const slotId=new URL(fullLink,baseURL).searchParams.get('slotId');
    assert.match(await post(guest,'Create',{VenueSlotId:slotId,People:'user4@campus.local'}),/发起人已默认/);
    assert.match(await post(guest,'Create',{VenueSlotId:slotId,ParticipantsInput:'user2@campus.local,USER2@campus.local'}),/重复添加/);
    assert.equal((await guest.request.get('/Admin/Dashboard')).status(),403);
    await guest.close();
    pass('Identity: no JS return to 4-person form; self and duplicate rejected on POST; user -> Admin 403');
    await size(a,390); await snap(a,'slots-mobile'); await size(a,1366);
    await a.locator('a.slot').first().click();
    const rows=a.locator('#rows input');
    assert.equal(await rows.count(),3);
    await rows.first().fill('user2@campus.local');
    await rows.nth(1).fill(' USER2@campus.local ');
    assert.match(await a.innerText('#rows'),/重复|已在名单/);
    await a.locator('.person button').last().click();
    await rows.nth(1).fill('not-registered');
    await a.click('#court-form [type=submit]');
    await a.waitForSelector('.validation-summary-errors');
    assert.match(await a.innerText('#errors'),/未找到用户/);
    assert.equal(await rows.first().inputValue(),'user2@campus.local');
    await size(a,320); await size(a,390); await snap(a,'error-mobile'); await size(a,1366);
    await rows.nth(1).fill('user3@campus.local');
    await snap(a,'form');
    await submit(a);
    const id=await a.locator('.booking').first().getAttribute('data-id');
    assert.match(await a.innerText('.booking'),/待审核/);
    await a.click('summary'); await snap(a,'cancel');
    await size(a,320); await size(a,390); await snap(a,'mine-mobile'); await size(a,1366);
    pass(`M3/M4: search + size=4 + duplicate + unknown + retry -> #${id}, 3 seats`);
    await b.goto(fullLink);
    assert.match(await b.innerText('.alert-danger'),/需要 4 人.*仅余 1 人/);
    assert.equal(await b.locator('#court-form').count(),0);
    await snap(b,'stale');
    await b.goto('/Reservations/My');
    assert.match(await b.innerText('.booking'),/我参与的/);
    assert.equal(await b.locator('summary').count(),0);
    assert.match(await post(b,'Cancel/'+id),/仅预约发起人/);
    await a.goto('/Reservations/Details/'+id);
    await a.fill('#userInput','user4@campus.local');
    await a.click('form[action*="AddParticipant"] button');
    await a.waitForSelector('.alert-success');
    assert.equal(await a.locator('tbody tr').count(),4);
    await b.goto(detail);
    assert.match(await b.locator('.slot').first().innerText(),/已满/);
    await a.locator('form[action*="RemoveParticipant"] button').last().click();
    await a.waitForSelector('.alert-success');
    assert.equal(await a.locator('tbody tr').count(),3);
    await a.click('summary'); await a.click('.cancel button');
    await a.waitForSelector('.alert-success');
    assert.match(await a.innerText('.alert-success'),/免费取消/);
    assert.match(await post(a,'Cancel/'+id),/不能取消/);
    await a.goto(detail);
    assert.equal(await a.locator('.slot').first().getAttribute('data-left'),'4');
    pass('R1/R2/R3: left 4->1->0->1->4; stale 4 rejected; participant cancel denied; owner free cancel; repeated cancel denied');
    await a.goto(list);
    await a.click('.venue[data-capacity="1"] .availability a');
    const link=await a.locator('a.slot').first().getAttribute('href');
    const VenueSlotId=new URL(link,baseURL).searchParams.get('slotId');
    await Promise.all([a.goto(link),b.goto(link)]);
    const responses=await Promise.all([a,b].map(p=>post(p,'Create',{VenueSlotId})));
    assert.equal(responses.filter(t=>t.includes('预约已提交')).length,1);
    assert.equal(responses.filter(t=>/名额或名单|仅余 0 人|时段已满/.test(t)).length,1);
    await Promise.all([a,b].map(p=>p.goto('/Reservations/My')));
    assert.equal((await a.locator('.PendingReview').count())+(await b.locator('.PendingReview').count()),1);
    pass(`R1: slot=${VenueSlotId} concurrent clients=2; success=1 rejected=1 pending=1`);
    const admin=await login(browser,0);
    await admin.goto('/Admin/Dashboard');
    assert(await admin.isVisible('main h1'));
    assert.equal(await a.locator('[href*="Admin/Dashboard"]').count(),0);
    assert.deepEqual(errors,[]);
    pass('Admin dashboard + user navigation; no 5xx / JS exceptions; PASS');
    fs.writeFileSync(path.join(__dirname,'run.txt'),[new Date().toISOString(),...report].join('\n')+'\n');
  }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
