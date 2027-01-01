(() => {
  const box = document.getElementById('site-stats');
  const key = 'FixLAN:analytics:v1';
  const allowed = () => location.origin === 'https://wikilasagna.github.io' &&
    /^\/FixLAN\/(?:(index|it|fr|de|pt|es|ja|ko|zh-Hans)\.html)?$/.test(location.pathname) &&
    navigator.globalPrivacyControl !== true && navigator.doNotTrack !== '1';

  function sync() {
    let enabled = false;
    try { enabled = allowed() && sessionStorage.getItem(key) === 'yes'; } catch {}
    box.checked = enabled;
    box.closest('aside').hidden = !allowed();
    if (document.getElementById('fixlan-beacon')) {
      if (!enabled) location.reload();
      return;
    }
    if (!enabled) return;
    const script = document.createElement('script');
    script.id = 'fixlan-beacon';
    script.src = 'https://static.cloudflareinsights.com/beacon.min.js';
    script.referrerPolicy = 'no-referrer';
    script.dataset.cfBeacon = JSON.stringify({token: '40147b8071784f43a29f13cee4774400', spa: false});
    document.head.appendChild(script);
  }
  box.addEventListener('change', () => {
    try {
      if (box.checked && allowed()) sessionStorage.setItem(key, 'yes');
      else sessionStorage.removeItem(key);
    } catch { box.checked = false; }
    sync();
  });
  window.addEventListener('pageshow', sync);
  sync();
})();
