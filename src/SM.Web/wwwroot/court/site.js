(() => {
  const byId = id => document.getElementById(id);
  const params = new URLSearchParams(location.search);
  const keys = ['sport','size','q','open','saved'];
  function keepFilters() {
    document.querySelectorAll('.court-app :is(.dates a, .venue a, a.back, a.slot)').forEach(a => {
      const url = new URL(a.href);
      for (const key of keys) {
        if (params.has(key)) url.searchParams.set(key,params.get(key));
        else url.searchParams.delete(key);
      }
      a.href = url.href;
    });
  }
  const list = byId('court-list');
  if (list) {
    const cards = [...list.querySelectorAll('.venue')];
    const sports = [...list.querySelectorAll('.sports button')];
    const search = list.querySelector('input[type=search]');
    const fav = byId('favorites'), only = byId('only-open');
    const saved = new Set();
    try {
      for (const id of JSON.parse(localStorage.getItem('court.favorites') || '[]')) saved.add(id);
    } catch { /* 受限浏览器中保留本页收藏。 */ }
    const party = byId('party-size');
    const schedules = new Map(cards.map(c => [c,JSON.parse(c.dataset.slots)]));
    const initialSize = params.get('size');
    party.value = [...party.options].some(o=>o.value===initialSize) ? initialSize : '1';
    only.checked = params.has('open');
    let onlyPreference = only.checked;
    search.value = (params.get('q') || '').slice(0,60);
    fav.setAttribute('aria-pressed',params.has('saved'));
    let kind = sports.find(b=>b.dataset.kind===params.get('sport'))?.dataset.kind || '全部';
    function filter() {
      const size = Number(party.value);
      only.disabled = size>1;
      only.checked = size>1 || onlyPreference;
      only.parentElement.title = size>1 ? '已自动筛选名额足够的时段' : '';
      let count = 0;
      for (const card of cards) {
        const data = card.dataset, marked = saved.has(data.id);
        const slots = schedules.get(card).filter(slot=>slot.left>=size);
        const first = slots[0];
        card.classList.toggle('unavailable',!first);
        card.querySelector('.next-time').textContent = first
          ? `最早 ${String(first.hour).padStart(2,'0')}:00 · 余 ${first.left} 人`
          : size>1 ? `暂无 ${size} 人场次` : '当天暂无可约时段';
        card.querySelector('.slot-count').textContent = first ? `共 ${slots.length} 个时段可约` : '可查看其他日期';
        card.querySelector('.availability a span').textContent = first ? '选择时段' : '查看详情';
        const btn = card.querySelector('.save');
        btn.setAttribute('aria-pressed', marked);
        btn.title = marked ? '取消收藏' : '收藏场地';
        card.hidden = (kind !== '全部' && kind !== data.kind) || !data.search.includes(search.value.trim()) ||
          ((only.checked || size>1) && !first) || (fav.ariaPressed === 'true' && !marked);
        if (!card.hidden) count++;
      }
      byId('total').textContent = `共 ${count} 个场地`;
      byId('no-results').hidden = count !== 0;
      const limit = Math.max(0,...cards.filter(c=>kind==='全部' || c.dataset.kind===kind).map(c=>Number(c.dataset.capacity)));
      byId('size-reason').textContent = size>limit && limit>0
        ? `${kind}单个场地每小时最多 ${limit} 人。${size} 人同行可分场或分时预约。`
        : size>1 ? `没有能同时容纳 ${size} 人的场次，请换一天或调整筛选条件。` : '';
      const filters = {sport:kind!=='全部' && kind, size:size>1 && size, q:search.value.trim(), open:onlyPreference && 1, saved:fav.ariaPressed==='true' && 1};
      for (const [key,value] of Object.entries(filters)) {
        if (value) params.set(key,value); else params.delete(key);
      }
      keepFilters();
    }
    function changeKind(value) {
      kind = value;
      sports.forEach(b => b.setAttribute('aria-pressed', b.dataset.kind === value));
      filter();
    }
    sports.forEach(b => b.onclick = () => changeKind(b.dataset.kind));
    search.oninput = party.onchange = filter;
    only.onchange = () => { onlyPreference = only.checked; filter(); };
    fav.onclick = () => { fav.setAttribute('aria-pressed', fav.ariaPressed !== 'true'); filter(); };
    for (const card of cards) card.querySelector('.save').onclick = () => {
      const id = card.dataset.id;
      if (saved.has(id)) saved.delete(id); else saved.add(id);
      try { localStorage.setItem('court.favorites', JSON.stringify([...saved])); }
      catch { byId('favorite-notice').textContent = '浏览器禁止存储，收藏仅在本页有效。'; }
      filter();
    };
    byId('clear-filter').onclick = () => {
      search.value = ''; party.value = '1'; onlyPreference = false; fav.ariaPressed = 'false'; changeKind('全部');
      search.focus();
    };
    window.addEventListener('pageshow', filter);
    changeKind(kind);
  } else {
    keepFilters();
  }

  const size = Number(params.get('size'));
  if (byId('slot-total') && Number.isInteger(size) && size>1) {
    let available = 0;
    for (const slot of document.querySelectorAll('a.slot')) {
      if (Number(slot.dataset.left) >= size) { available++; continue; }
      slot.removeAttribute('href');
      slot.setAttribute('aria-disabled','true');
      slot.querySelector('span').textContent += ' · 不足';
    }
    byId('slot-total').textContent = `${size} 人同行 · ${available} 个时段可约`;
    byId('reset-party').hidden = false;
    byId('reset-party').onclick = () => {
      const url = new URL(location.href);
      url.searchParams.delete('size');
      location.replace(url);
    };
  }

  const form = byId('court-form');
  if (!form) return;
  const rows = byId('rows'), add = byId('add'), max = Number(form.dataset.max);
  const submit = form.querySelector('[type=submit]');
  function validate(changed = true) {
    if (changed) {
      byId('errors').hidden = true;
      byId('checked')?.remove();
      byId('form-note').hidden = true;
    }
    const taken = new Set();
    const controls = [...rows.querySelectorAll('select')];
    controls.forEach((control,i) => {
      const row = control.closest('.person');
      control.id = `member-${i}`;
      const label = row.querySelector('label');
      label.htmlFor = control.id;
      label.textContent = `队友 ${i+1}`;
      row.querySelector('button').setAttribute('aria-label', `移除队友 ${i+1}`);
      const error = row.querySelector('.row-error');
      error.id = `error-${i}`;
      control.setAttribute('aria-describedby', error.id);
      error.textContent = !control.value ? (control.dataset.touched ? '请选择一位队友' : '') : taken.has(control.value) ? '这位队友已在名单中' : '';
      control.setCustomValidity(error.textContent);
      control.setAttribute('aria-invalid', Boolean(error.textContent));
      if (control.value) taken.add(control.value);
    });
    const count = controls.length + 1;
    byId('count').textContent = `已选 ${taken.size+1} / ${max} 人`;
    byId('solo').hidden = controls.length !== 0;
    byId('party-total').textContent = `${taken.size+1} 人` + (taken.size<controls.length ? `（待补 ${controls.length-taken.size}）` : '');
    byId('capacity-tip').textContent = count > max ? '人数超出名额，请移除队友。' : count === max ? '已达到当前名额上限。' : `还可以添加 ${max-count} 位队友。`;
    add.disabled = count >= max;
    submit.disabled = count > max;
  }
  add.onclick = () => {
    rows.append(byId('person').content.cloneNode(true));
    validate(); rows.lastElementChild.querySelector('select').focus();
  };
  rows.onchange = e => { e.target.dataset.touched = '1'; validate(); };
  rows.addEventListener('invalid',e=>{e.target.dataset.touched='1';validate(false);},true);
  rows.onclick = e => {
    const button = e.target.closest('button');
    if (button) { button.closest('.person').remove(); validate(); add.focus(); }
  };
  form.onsubmit = async e => {
    e.preventDefault();
    if (form.ariaBusy === 'true') return;
    form.setAttribute('aria-busy','true');
    const body = new FormData(form);
    const saved = submit.innerHTML;
    form.querySelectorAll('button, select').forEach(el => el.disabled = true);
    submit.textContent = '正在核对…';
    try {
      const res = await fetch(form.action, {method:'POST', body, signal:AbortSignal.timeout(12000)});
      if (!res.ok) throw Error();
      const parsed = new DOMParser().parseFromString(await res.text(), 'text/html');
      const status = parsed.querySelector('#checked, .validation-summary-errors, .detail > section > .warning');
      if (!status) throw Error();
      validate();
      const note = byId('form-note');
      note.textContent = status.textContent.trim();
      note.classList.toggle('valid-note',status.id === 'checked');
      note.hidden = false;
    } catch {
      validate();
      const note = byId('form-note');
      note.classList.remove('valid-note');
      note.textContent = '未能核对申请。名单已保留，请检查网络后重试。';
      note.hidden = false;
    } finally {
      form.removeAttribute('aria-busy');
      form.querySelectorAll('button, select').forEach(el => el.disabled = false);
      submit.innerHTML = saved;
      validate(false);
    }
  };
  if (!rows.children.length && !byId('checked') && !form.querySelector('.validation-summary-errors') && Number.isInteger(size) && size<=max) {
    for (let i=1;i<size;i++) rows.append(byId('person').content.cloneNode(true));
  }
  validate(false);
})();
