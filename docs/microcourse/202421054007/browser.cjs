const {chromium}=require('playwright');
const assert=require('node:assert/strict');
const path=require('node:path');
(async()=>{
  const browser=await chromium.launch({channel:'msedge'});
  try {
    const p=await browser.newPage({viewport:{width:1366,height:860}});
    p.setDefaultTimeout(5000);
    const errors=[];
    p.on('pageerror',e=>errors.push(e.message));
    const snap=async name=>{
      await p.mouse.move(0,0);
      await p.screenshot({path:path.join(__dirname,'evidence',name+'.png'),fullPage:true,animations:'disabled'});
    };
    async function widths(){
      for(const width of [320,390,768,1024,1366]){
        await p.setViewportSize({width,height:860});
        assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'overflow '+width+' '+await p.innerText('h1'));
      }
    }
    await p.goto('http://127.0.0.1:'+(process.env.B1_PORT||5281));
    await p.locator('.stations button').nth(2).click();
    await widths(); await snap('journey');
    await p.click('[data-part=lab]');
    await p.waitForSelector('#auth:enabled');
    await snap('guest'); await p.click('#auth');
    await p.waitForSelector('#auth:enabled');
    await p.click('#series');
    await p.waitForFunction(()=>document.querySelector('#seriesResult').textContent.includes('A 200 → B 401 → A 200'));
    await widths();await snap('series');
    await p.click('#admin');await p.waitForSelector('#auth:enabled');
    assert.match(await p.innerText('#explain'),/403/); await snap('new-admin');
    await p.click('#session');await p.waitForSelector('#auth:enabled');
    assert.match(await p.innerText('#lesson'),/200/);await snap('public');
    await p.click('#matrix summary');await widths();
    await p.setViewportSize({width:390,height:844});await snap('mobile');
    await p.click('[data-part=review]');await widths();await snap('ai-case');
    await p.click('#caseTwo');await widths();await snap('ai-return');
    assert.match(await p.innerText('#evidencePanels'),/204.*Location/);
    assert.deepEqual(errors,[]);
    console.log('PASS: journey, A/B/A, admin, public, AI cases, 320/390/768/1024/1366');
  }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
