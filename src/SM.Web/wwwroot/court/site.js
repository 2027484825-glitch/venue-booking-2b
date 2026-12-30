(() => {
  const byId = id => document.getElementById(id);
  const params = new URLSearchParams(location.search);
  const keys = ['sport','size','q','open','saved'];
  function keepFilters() {
    document.querySelectorAll('.court-app :is(.dates a, .venue a, a.back, a.slot)').forEach(a => {
      const url = new URL(a.href);
      for (const key of keys) {
        if (params.has(key)) url.searchParams.set(key,params.get(key));
        else if (list) url.searchParams.delete(key);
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
          ? `最早 ${first.time} · 余 ${first.left} 人`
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
      byId('total').textContent = count === cards.length
        ? `共 ${count} 个场地` : `显示 ${count} / ${cards.length} 个场地`;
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

  if (byId('reset-party')) {
    const reset = byId('reset-party');
    const target = new URL(reset.href);
    for (const key of keys) if (key!=='size' && params.has(key)) target.searchParams.set(key,params.get(key));
    reset.href = target.href;
  }

  const scopes = document.querySelectorAll('[data-scope]');
  for (const tab of scopes) tab.onclick = () => {
    scopes.forEach(el => el.setAttribute('aria-pressed', el === tab));
    const bookings = [...document.querySelectorAll('.booking')];
    bookings.forEach(el => el.hidden = tab.dataset.scope !== 'all' && el.dataset.role !== tab.dataset.scope);
    byId('empty-scope').hidden = bookings.some(el => !el.hidden);
  };
  for (const post of document.querySelectorAll('.court-app form[method=post]')) {
    const button = post.querySelector('button[type=submit]');
    const label = button.innerHTML;
    post.addEventListener('submit', e => {
      if (e.defaultPrevented) return;
      if (post.ariaBusy === 'true') return e.preventDefault();
      post.ariaBusy = 'true';
      button.disabled = true;
      button.textContent = '正在提交…';
    });
    window.addEventListener('pageshow', e => {
      if (e.persisted) {
        post.removeAttribute('aria-busy');
        button.disabled = false;
        button.innerHTML = label;
      }
    });
  }

  function bindParticipantInput(input) {
    if (input.dataset.lookupBound === 'true') return;
    input.dataset.lookupBound = 'true';
    const preview = input.closest('.person, form')?.querySelector('[data-participant-preview]');
    const lookupUrl = input.dataset.lookupUrl;
    if (!preview || !lookupUrl) return;
    let request = 0;
    const show = (message, kind = '') => {
      preview.textContent = message;
      preview.className = `person-preview ${kind}`.trim();
      preview.hidden = !message;
    };
    const lookup = async () => {
      const value = input.value.trim();
      input.dataset.lookup = value ? 'pending' : '';
      show('');
      if (!value) return;
      const current = ++request;
      try {
        const url = new URL(lookupUrl, location.origin);
        url.searchParams.set('input', value);
        const response = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'application/json' } });
        if (current !== request) return;
        if (!response.ok) {
          const body = await response.json().catch(() => ({}));
          input.dataset.lookup = 'invalid';
          show(body.message || '未找到已注册成员，请检查用户名或邮箱。', 'is-invalid');
          if (byId('court-form')) validate(false);
          return;
        }
        const member = await response.json();
        input.dataset.lookup = 'valid';
        show(`已匹配：${member.displayName}（${member.userName}）`, 'is-valid');
        if (byId('court-form')) validate(false);
      } catch {
        if (current !== request) return;
        input.dataset.lookup = 'unknown';
        show('暂时无法查询成员信息，提交时仍会由服务器复核。', 'is-warning');
        if (byId('court-form')) validate(false);
      }
    };
    input.addEventListener('blur', lookup);
    input.addEventListener('input', () => {
      input.dataset.lookup = '';
      show('');
      if (byId('court-form')) validate(false);
    });
  }
  document.querySelectorAll('[data-participant-input]').forEach(bindParticipantInput);

  for (const picker of document.querySelectorAll('[data-date-picker]')) {
    const input = picker.querySelector('input[type=date]');
    if (input) input.addEventListener('change', () => picker.requestSubmit());
  }

  const form = byId('court-form');
  if (!form) return;
  const rows = byId('rows'), add = byId('add'), max = Number(form.dataset.max);
  const submit = form.querySelector('[type=submit]');
  function validate(changed = true) {
    if (changed) {
      byId('errors').hidden = true;
    }
    const taken = new Set();
    const controls = [...rows.querySelectorAll('input')];
    controls.forEach((control,i) => {
      const row = control.closest('.person');
      control.id = `member-${i}`;
      const label = row.querySelector('label');
      label.htmlFor = control.id;
      label.textContent = `参与成员 ${i+1}`;
      row.querySelector('button').setAttribute('aria-label', `移除参与成员 ${i+1}`);
      const error = row.querySelector('.row-error');
      error.id = `error-${i}`;
      control.setAttribute('aria-describedby', error.id);
      const value = control.value.trim().toLowerCase();
      const owner = (form.dataset.owner || '').toLowerCase();
      error.textContent = !value ? (control.dataset.touched ? '请输入已注册成员的用户名或邮箱' : '')
        : value === owner ? '发起人已在名单中'
        : taken.has(value) ? '这位参与成员已在名单中'
        : control.dataset.lookup === 'invalid' ? '请填写能匹配到注册账号的用户名或邮箱' : '';
      control.setCustomValidity(error.textContent);
      control.setAttribute('aria-invalid', Boolean(error.textContent));
      if (value && !error.textContent) taken.add(value);
    });
    const count = controls.length + 1;
    byId('count').textContent = `已填 ${taken.size+1} / ${max} 人`;
    byId('solo').hidden = controls.length !== 0;
    byId('party-total').textContent = `${taken.size+1} 人` + (taken.size<controls.length ? `（待补 ${controls.length-taken.size}）` : '');
    byId('capacity-tip').textContent = count > max ? '人数超出名额，请移除参与成员。' : count === max ? '已达到当前名额上限。' : `还可以添加 ${max-count} 位参与成员。`;
    add.disabled = count >= max;
    submit.disabled = count > max || form.dataset.closed === 'true';
  }
  add.onclick = () => {
    rows.append(byId('person').content.cloneNode(true));
    const input = rows.lastElementChild.querySelector('input');
    bindParticipantInput(input);
    validate(); input.focus();
  };
  rows.oninput = e => { e.target.dataset.touched = '1'; validate(); };
  rows.addEventListener('invalid',e=>{e.target.dataset.touched='1';validate(false);},true);
  rows.onclick = e => {
    const button = e.target.closest('button');
    if (button) { button.closest('.person').remove(); validate(); add.focus(); }
  };
  window.addEventListener('pageshow', () => validate(false));
  validate(false);
})();
