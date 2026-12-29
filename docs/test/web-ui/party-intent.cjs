// Run against the local Courts.Preview host. --before captures the unmodified ab2b71c behavior.
const {chromium} = require('playwright');
const assert = require('node:assert/strict');
const path = require('node:path');
const root = `http://127.0.0.1:${Number(process.env.PreviewPort || 5298)}/courts`;
const before = process.argv.includes('--before');

(async () => {
  const browser = await chromium.launch({channel:'msedge'});
  try {
    const page = await browser.newPage({viewport:{width:1366,height:860}});
    page.setDefaultTimeout(4500);
    await page.goto(root);
    const day = new URL(await page.locator('.dates a').nth(1).evaluate(a=>a.href)).searchParams.get('day');
    const book = (hour,size) => `${root}/1/book?day=${day}&hour=${hour}&size=${size}`;
    // A stale link preserves the size at selection; the preview supplies the later availability.
    await page.goto(book(19,4));
    const at = selector => page.locator(selector);
    const snap = name => page.screenshot({path:path.join(__dirname,`intent-${name}.png`),fullPage:true});
    if (before) {
      assert.equal(await at('#rows select').count(),0);
      await at('button[type=submit]').click();
      await at('#form-note:visible').waitFor();
      assert.match(await at('#form-note').innerText(),/通过，共 1 人/);
      await snap('before');
      console.log('Reproduced: size=4, left=1, solo precheck accepted');
      return;
    }
    assert.equal(await at('#court-form').count(),0,'A four-person request must not become a solo form');
    assert.match(await at('[role=alert]').innerText(),/4 人.*1 个名额/);
    assert(await at('a.slot[href]').evaluateAll(links=>links.length>0 && links.every(a=>Number(a.dataset.left)>=4 && new URL(a.href).searchParams.get('size')==='4')));
    await snap('after');
    await at('a.slot[href]').first().click();
    assert.equal(await at('#rows select').count(),3);
    await page.goto(book(19,4));
    await at('#reset-party').click();
    await page.waitForURL(u=>u.pathname==='/courts/1' && !u.searchParams.has('size'));
    await page.goto(book(19,1));
    assert.equal(await at('#court-form').count(),1);
    await page.goto(book(18,4));
    assert.match(await at('[role=alert]').innerText(),/已满/);
    for(const size of ['0','oops','99999999999']) {
      await page.goto(book(8,size));
      assert.equal(await at('#court-form').count(),0);
    }
    const noJS = await browser.newPage({javaScriptEnabled:false});
    await noJS.goto(book(8,4));
    assert.equal(await noJS.locator('#rows select').count(),3);
    await noJS.goto(book(19,4));
    assert.equal(await noJS.locator('#court-form').count(),0);
    await noJS.locator('a.slot[href]').first().click();
    assert.equal(await noJS.locator('#rows select').count(),3);
    console.log('PASS: shortage, reselect, clear filter, solo, full, invalid input, no-JS');
  } finally { await browser.close(); }
})().catch(error=>{console.error(error);process.exitCode=1});
