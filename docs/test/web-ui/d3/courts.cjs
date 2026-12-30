// Run only on a disposable database created by start-courts.ps1.
const { chromium } = require('playwright');
const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const baseURL = process.env.ASPNETCORE_URLS;
assert.equal(process.env.D3_ISOLATED, 'yes');
assert.match(baseURL, /^http:\/\/127\.0\.0\.1:\d+$/);
const expected = {
  '体育馆1号场': 3, '体育馆2号场': 1, '羽毛球馆': 4,
  '羽毛球馆 01 号场': 4, '羽毛球馆 02 号场': 4, '室内篮球全场': 12,
  '室外篮球半场': 8, '乒乓球室 03 号台': 4, '红土网球场': 4
};

(async () => {
  const browser = await chromium.launch({ channel: 'msedge' });
  try {
    const p = await browser.newPage({ baseURL });
    p.setDefaultTimeout(8000);
    const user = `demo${randomUUID().slice(0, 8)}`;
    const password = `Aa1!${randomUUID()}`;
    await p.goto('/Account/Register');
    await p.fill('#UserName', user);
    await p.fill('#Email', `${user}@campus.local`);
    await p.fill('#DisplayName', '场地复测');
    await p.fill('#Password', password);
    await p.fill('#ConfirmPassword', password);
    await p.click('main button[type=submit]');
    await p.waitForSelector('form[action*="Logout"]');
    await p.goto('/Venues');
    await p.locator('.dates a').nth(1).click();
    const list = p.url();
    const cards = p.locator('.venue');
    assert.equal(await cards.count(), 9);
    assert.equal(await p.innerText('#daily-limit'), '616');
    await p.selectOption('#party-size', '12');
    assert.equal(await p.innerText('#total'), '显示 1 / 9 个场地');
    assert.equal(await p.innerText('.venue:visible h2'), '室内篮球全场');
    for (const [name, capacity] of Object.entries(expected)) {
      await p.goto(list);
      const card = cards.filter({ has: p.getByRole('heading', { name, exact: true }) });
      assert.equal(await card.getAttribute('data-capacity'), String(capacity));
      await card.locator('.availability a').click();
      const detail = p.url();
      assert.equal(await p.locator('a.slot').count(), 14);
      await p.locator('a.slot').first().click();
      assert.equal(await p.innerText('.venue-info h2'), name);
      await p.click('#court-form [type=submit]');
      await p.waitForURL('**/Reservations/My');
      const booking = p.locator('.booking').filter({ has: p.locator('.PendingReview') });
      assert.ok((await booking.innerText()).includes(name));
      await booking.locator('summary').click();
      await booking.locator('.cancel button').click();
      assert.match(await p.innerText('.alert-success'), /免费取消/);
      await p.goto(detail);
      assert.equal(await p.locator('.slot').first().getAttribute('data-left'), String(capacity));
      console.log(`PASS ${name} capacity=${capacity}`);
    }
  } finally {
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
