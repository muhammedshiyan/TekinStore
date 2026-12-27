(() => {
  const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const token = () => $('#csrf input')?.value || '';
  const still = matchMedia('(prefers-reduced-motion: reduce)').matches;

  // Dialogs: menu, search, cart
  const open = async id => {
    const d = document.getElementById(id);
    if (!d || d.open) return;
    if (id === 'cart') await loadCart();
    d.showModal();
  };
  document.addEventListener('click', e => {
    const opener = e.target.closest('[data-open]');
    if (opener && !(opener.dataset.open === 'cart' && location.pathname === '/cart')) { e.preventDefault(); open(opener.dataset.open); return; }
    if (e.target.closest('[data-close]')) e.target.closest('dialog').close();
    else if (e.target.matches('dialog[open]')) e.target.close();
  });

  // Cart
  const paint = html => {
    $$('[data-cart-body]').forEach(b => { b.innerHTML = html; });
    const n = Number($('[data-count]')?.dataset.count || 0);
    $$('[data-cart-count]').forEach(c => { c.textContent = n; c.dataset.empty = n === 0; });
  };
  const loadCart = async () => {
    const r = await fetch('/cart', { headers: { 'X-Requested-With': 'fetch' } });
    if (r.ok) paint(await r.text());
  };
  document.addEventListener('submit', async e => {
    const f = e.target;
    if (f.matches('[data-once]')) { setTimeout(() => $$('button', f).forEach(b => { b.disabled = true; }), 0); return; }
    if (!f.matches('[data-cart-form]') || e.submitter?.name === 'buyNow') return;
    e.preventDefault();
    const btn = e.submitter;
    if (btn) btn.disabled = true;
    try {
      const r = await fetch(f.getAttribute('action'), { method: 'POST', body: new FormData(f), headers: { 'X-Requested-With': 'fetch', 'X-CSRF-TOKEN': token() } });
      if (!r.ok) throw new Error(r.status);
      paint(await r.text());
      if (f.getAttribute('action') === '/cart/add') $('#cart').open || $('#cart').showModal();
    } catch { f.submit(); }
    finally { if (btn) btn.disabled = false; }
  });

  // Back button after checkout: undo the disabled state
  addEventListener('pageshow', e => { if (e.persisted) $$('[data-once] button').forEach(b => { b.disabled = false; }); });

  // Search suggestions
  const q = $('#q'), box = $('[data-suggest]');
  if (q) {
    let timer, run = 0;
    q.addEventListener('input', () => {
      clearTimeout(timer);
      timer = setTimeout(async () => {
        const mine = ++run;
        const r = await fetch('/search/suggest?q=' + encodeURIComponent(q.value));
        if (r.ok && mine === run) box.innerHTML = await r.text();
      }, 180);
    });
  }

  // Shop filters
  $$('[data-autosubmit]').forEach(s => s.addEventListener('change', () => s.form.submit()));
  $$('[data-filters]').forEach(f => f.addEventListener('change', e => { if (e.target.type !== 'number') f.requestSubmit(); }));
  if (matchMedia('(max-width: 860px)').matches) $$('[data-filter-box]').forEach(d => { d.open = false; });

  // Hero
  const hero = $('[data-hero]');
  if (hero) {
    const slides = $$('[data-slide]', hero), nav = $('[data-hero-nav]', hero), pause = $('[data-pause]', hero);
    let at = 0, playing = !still, timer;
    const show = n => { at = (n + slides.length) % slides.length; slides.forEach((s, i) => { s.classList.toggle('is-on', i === at); s.inert = i !== at; }); };
    const beat = () => { clearInterval(timer); if (playing) timer = setInterval(() => { if (!hero.matches(':hover, :focus-within') && !document.hidden) show(at + 1); }, 6500); };
    const label = () => { pause.textContent = playing ? 'Pause' : 'Play'; };
    if (slides.length > 1) {
      nav.hidden = false;
      $('[data-prev]', hero).onclick = () => { show(at - 1); beat(); };
      $('[data-next]', hero).onclick = () => { show(at + 1); beat(); };
      pause.onclick = () => { playing = !playing; label(); beat(); };
      show(0); label(); beat();
    }
  }

  // Product page
  $$('[data-gallery]').forEach(g => {
    const shots = $$('[data-shot]', g), thumbs = $$('[data-thumb]', g);
    thumbs.forEach((t, i) => t.addEventListener('click', () => {
      shots.forEach((s, j) => { s.hidden = i !== j; });
      thumbs.forEach((x, j) => x.setAttribute('aria-pressed', i === j));
    }));
  });
  $$('[data-step]').forEach(b => b.addEventListener('click', () => {
    const i = $('#quantity');
    i.value = Math.min(Number(i.max), Math.max(1, (Number(i.value) || 1) + Number(b.dataset.step)));
  }));
  const add = $('#add'), sticky = $('[data-sticky]');
  if (add && sticky) new IntersectionObserver(([x]) => { sticky.hidden = x.isIntersecting || x.boundingClientRect.top > 0; }).observe(add);

  const copy = async text => { try { await navigator.clipboard.writeText(text); return true; } catch { return false; } };
  $$('[data-copy]').forEach(b => b.addEventListener('click', async () => {
    const l = $('[data-copy-label]', b);
    l.textContent = await copy(b.dataset.copy) ? 'Copied' : 'Use at checkout';
    setTimeout(() => { l.textContent = 'Copy code'; }, 2000);
  }));
  $$('[data-share]').forEach(b => b.addEventListener('click', async () => {
    if (navigator.share) { try { await navigator.share({ title: document.title, url: location.href }); } catch { /* closed */ } return; }
    b.dataset.tip = await copy(location.href) ? 'Link copied' : 'Copy the address above';
    setTimeout(() => { delete b.dataset.tip; }, 2000);
  }));
})();
