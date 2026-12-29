// Run with Node.js, Playwright and Edge installed, while the local preview is running.
const {chromium}=require('playwright');
const assert=require('node:assert/strict');
const path=require('node:path');
const url=`http://127.0.0.1:${Number(process.env.PreviewPort || 5298)}/courts`;
(async()=>{
  const browser=await chromium.launch({channel:'msedge'});
  try {
    const page=await browser.newPage({viewport:{width:1366,height:860}});
    page.setDefaultTimeout(4800);
    const errors=[];
    page.on('pageerror',e=>errors.push(e.message));
    const snap=async name=>{
      await page.mouse.move(0,0);
      await page.screenshot({path:path.join(__dirname,name+'.png'),fullPage:true,animations:'disabled'});
    };
    const at=selector=>page.locator(selector);
    const resize=async width=>{
      await page.setViewportSize({width,height:860});
      assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'overflow '+width+' '+page.url());
      assert(await page.evaluate(()=>[...document.querySelectorAll('.title-line h1, .venue:not([hidden]) .next-time, .dates strong')].every(el=>el.offsetHeight<=parseFloat(getComputedStyle(el).lineHeight)+1)),'unexpected wrap '+width);
    };
    const sizes=async()=>{for(const width of [320,375,390,710,768,820,1024,1366])await resize(width)};
    await page.goto(url);
    await at('.dates a').nth(1).click();
    assert.equal(await at('article').count(),6);
    assert.equal(await at('#daily-limit').innerText(),'504');
    const remaining=await at('article').evaluateAll(cards=>cards.reduce((sum,c)=>sum+JSON.parse(c.dataset.slots).reduce((n,s)=>n+s.left,0),0));
    assert.equal(Number(await at('#daily-left').innerText()),remaining);
    assert(await page.evaluate(()=>[...document.images].every(i=>i.complete && i.naturalWidth>0)));
    await sizes();await snap('courts');await resize(390);await snap('mobile');await resize(1366);
    await at('#party-size').selectOption('4');
    assert(await at('#only-open').isChecked() && await at('#only-open').isDisabled());
    await at('.sports button').nth(1).click();await at('input[type=search]').fill('体育中心');
    await at('.dates a').nth(2).click();
    assert.equal(await at('article:visible').count(),2);
    assert.equal(await at('#party-size').inputValue(),'4');
    assert.equal(await at('input[type=search]').inputValue(),'体育中心');
    const matches=await at('.slot-count:visible').first().innerText();
    await at('.venue:visible .availability a').first().click();
    assert.equal(await at('a.slot[href]').count(),parseInt(matches.match(/\d+/)[0]));
    await at('.dates a').nth(1).click();
    assert.equal(await at('.dates a').nth(1).getAttribute('aria-current'),'date');
    assert(await at('a.slot[href]').evaluateAll(links=>links.length>0 && links.every(a=>Number(a.dataset.left)>=4)));
    assert(await at('.slot[data-left][aria-disabled=true]').count()>0);
    await sizes();await snap('party');await resize(390);await snap('party-mobile');await resize(1366);
    await at('a.slot[href]').first().click();
    assert.equal(await at('#rows select').count(),3);
    assert.match(await at('#party-total').innerText(),/待补 3/);
    assert.equal(await at('.row-error:visible').count(),0);
    for(let i=0;i<3;i++)await at('#rows select').nth(i).selectOption(`S0${i+1}`);
    assert.equal(await at('#party-total').innerText(),'4 人');
    await at('button[type=submit]').click();await page.waitForSelector('#form-note:visible');
    assert.match(await at('#form-note').innerText(),/通过，共 4 人/);
    await at('a.back').click();await at('#reset-party').click();await page.waitForURL(u=>!u.searchParams.has('size'));
    assert.equal(await at('.slot[data-left][aria-disabled=true]').count(),0);
    await at('a.back').click();assert.equal(await at('article:visible').count(),2);
    assert.equal(await at('#party-size').inputValue(),'1');
    assert(!(await at('#only-open').isChecked()) && await at('#only-open').isEnabled());
    await at('#party-size').selectOption('6');assert(await at('#no-results').isVisible());
    assert.match(await at('#size-reason').innerText(),/最多 4 人/);
    await at('#clear-filter').click();assert.equal(await at('article:visible').count(),6);
    console.log('PASS: party size, date navigation, persisted filters, available times, prefilled teammates, 4-person check');
    await at('.sports button').nth(1).click();assert.equal(await at('article:visible').count(),2);
    await at('input[type=search]').fill('zzz');assert(await at('#no-results').isVisible());
    await at('#clear-filter').click();await at('#only-open').check();assert.equal(await at('article:visible').count(),6);
    await at('.save').first().click();await page.reload();await at('#favorites').click();assert.equal(await at('article:visible').count(),1);
    console.log('PASS: date, images, search, reset, sport, capacity filter, saved favorites');
    await at('.venue:visible .availability a').click();await sizes();await snap('slots');
    assert.equal(await at('.slot').count(),14);assert(await at('.slot[aria-disabled=true]').count()>0);
    await at('a.slot').first().click();await sizes();assert.equal(await at('form').getAttribute('data-max'),'4');
    const check=async()=>{await at('button[type=submit]').click();await page.waitForSelector('#form-note:visible')};
    await check();assert.match(await at('#form-note').innerText(),/核对通过/);
    await at('#add').click();assert(!(await at('form').evaluate(f=>f.checkValidity())));
    await at('select').first().selectOption('S01');await at('#add').click();await at('select').last().selectOption('S01');
    assert.match(await at('.row-error').last().innerText(),/名单中/);await snap('duplicate');
    await at('select').last().selectOption('S02');await at('#add').click();assert(await at('#add').isDisabled());
    await at('.person button').nth(1).click();assert.equal(await at('select').count(),2);await at('select').last().selectOption('S03');
    await page.context().setOffline(true);await check();assert.match(await at('#form-note').innerText(),/重试/);
    await page.context().setOffline(false);await check();assert.match(await at('#form-note').innerText(),/通过，共 3 人/);
    await sizes();await snap('form');await resize(390);await snap('form-mobile');await resize(1366);
    console.log('PASS: 14 slots, full, solo, empty, duplicate, limit, remove, offline retry, 3-person check');
    const address=page.url();
    const token=await at('[name=__RequestVerificationToken]').inputValue();
    for (const [ids,reason] of [[['S01','S01'],'一次'],[['S00'],'发起人'],[['S99'],'有效'],[['S01','S02','S03','S04'],'超过']]){
      const body=new URLSearchParams({__RequestVerificationToken:token});
      ids.forEach(id=>body.append('people',id));
      const result=await page.request.post(address,{data:body.toString(),headers:{'Content-Type':'application/x-www-form-urlencoded'}});
      assert.equal(result.status(),200);
      const error=await page.evaluate(html=>new DOMParser().parseFromString(html,'text/html').querySelector('#errors').textContent,await result.text());
      assert(error.includes(reason),error);
    }
    assert.equal((await page.request.post(address)).status(),400);
    console.log('PASS: server rejection of duplicate, owner, unknown user, overcapacity and missing antiforgery token');
    for (const [id,capacity] of [[2,12],[6,8]]) {
      await page.goto(url);
      await at('.dates a').nth(1).click();
      await at('#party-size').selectOption(String(capacity));
      assert.equal(await at('article:visible').count(),capacity===12?1:2);
      await at(`article[data-id="${id}"] .availability a`).click();
      await sizes();
      if(id===2) await snap('basketball');
      await at('a.slot[href]').first().click();
      assert.equal(await at('#rows select').count(),capacity-1);
      const ids=Array.from({length:capacity},(_,i)=>`S${String(i+1).padStart(2,'0')}`);
      for(const [i,value] of ids.slice(0,-1).entries())await at('#rows select').nth(i).selectOption(value);
      await check();assert((await at('#form-note').innerText()).includes(`通过，共 ${capacity} 人`));
      const post=async (hour,people)=>{
        const body=new URLSearchParams({__RequestVerificationToken:await at('[name=__RequestVerificationToken]').inputValue()});
        people.forEach(p=>body.append('people',p));
        const target=new URL(page.url());target.searchParams.set('hour',hour);
        const response=await page.request.post(target.href,{data:body.toString(),headers:{'Content-Type':'application/x-www-form-urlencoded'}});
        assert.equal(response.status(),200);
        return page.evaluate(html=>new DOMParser().parseFromString(html,'text/html').body.textContent,await response.text());
      };
      assert.match(await post(8,ids),/人数超过/);
      assert.match(await post(18,[]),/时段已满/);
      assert.match(await post(19,[]),/核对通过，共 1 人/);
      assert.match(await post(19,['S01']),/超过本时段剩余的 1 个名额/);
    }
    console.log('PASS: 504 daily, 12/8 exact, over by one, full, partially booked and adjacent hours');
    for(const section of ['mine','swaps']){await page.goto(url+'/'+section);assert(await at('.empty').isVisible());await sizes()}
    assert.deepEqual(errors,[]);console.log('PASS: empty records, swaps, 8 viewport widths, no JavaScript exceptions');
  }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
