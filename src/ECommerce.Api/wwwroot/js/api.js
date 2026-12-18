/* ===== API client — pure JSON, no UI logic ===== */
const API = (() => {
  const BASE = '/api';
  let accessToken = localStorage.getItem('token') || null;
  let refreshToken = localStorage.getItem('refreshToken') || null;
  let user = JSON.parse(localStorage.getItem('user') || 'null');
  let onAuthChanged = null;

  function setSession(auth) {
    accessToken = auth.accessToken;
    refreshToken = auth.refreshToken;
    user = auth.user;
    localStorage.setItem('token', accessToken);
    localStorage.setItem('refreshToken', refreshToken);
    localStorage.setItem('user', JSON.stringify(user));
    if (onAuthChanged) onAuthChanged(user);
  }

  function clearSession() {
    accessToken = refreshToken = null;
    user = null;
    localStorage.removeItem('token');
    localStorage.removeItem('refreshToken');
    localStorage.removeItem('user');
    if (onAuthChanged) onAuthChanged(null);
  }

  function authHeaders() {
    return accessToken ? { Authorization: `Bearer ${accessToken}` } : {};
  }

  async function request(path, options = {}, retried = false) {
    const headers = { 'Content-Type': 'application/json', ...authHeaders(), ...(options.headers || {}) };
    let res;
    try {
      res = await fetch(BASE + path, { ...options, headers });
    } catch {
      throw new Error('Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.');
    }
    if (res.status === 401 && !retried && refreshToken && !path.startsWith('/auth/')) {
      const refreshed = await tryRefresh();
      if (refreshed) return request(path, options, true);
      clearSession();
      throw new Error('Oturum süresi doldu, lütfen tekrar giriş yapın.');
    }
    let body = null;
    const text = await res.text();
    if (text) { try { body = JSON.parse(text); } catch { /* ignore */ } }
    if (!res.ok) {
      const err = new Error(body?.message || `İstek başarısız (${res.status})`);
      err.status = res.status;
      throw err;
    }
    return body;
  }

  let refreshInFlight = null;

  // Refresh token tek kullanimliktir: ayni anda birden fazla istek 401 alirsa tek yenileme yapilir.
  function tryRefresh() {
    if (!refreshInFlight) {
      refreshInFlight = doRefresh().finally(() => { refreshInFlight = null; });
    }
    return refreshInFlight;
  }

  async function doRefresh() {
    // Baska sekme yenilediyse en guncel refresh token'i kullan
    refreshToken = localStorage.getItem('refreshToken') || refreshToken;
    if (!refreshToken) return false;
    try {
      const res = await fetch(BASE + '/auth/refresh', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken })
      });
      if (!res.ok) return false;
      setSession(await res.json());
      return true;
    } catch { return false; }
  }

  return {
    get: (p) => request(p),
    post: (p, data) => request(p, { method: 'POST', body: JSON.stringify(data || {}) }),
    put: (p, data) => request(p, { method: 'PUT', body: JSON.stringify(data) }),
    patch: (p, data) => request(p, { method: 'PATCH', body: JSON.stringify(data) }),
    del: (p) => request(p, { method: 'DELETE' }),

    async register(data) { const auth = await this.post('/auth/register', data); setSession(auth); return auth; },
    async login(data) { const auth = await this.post('/auth/login', data); setSession(auth); return auth; },
    async courierLogin(data) { const auth = await this.post('/auth/courier-login', data); setSession(auth); return auth; },
    logout() {
      const token = refreshToken;
      clearSession();
      if (token) {
        // Sunucudaki refresh token'i de sil (cevabi beklemeden)
        fetch(BASE + '/auth/logout', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ refreshToken: token })
        }).catch(() => {});
      }
    },
    getUser: () => user,
    updateUser(data) { user = { ...user, ...data }; localStorage.setItem('user', JSON.stringify(user)); if (onAuthChanged) onAuthChanged(user); },
    isAdmin: () => user?.role === 'admin',
    isCourier: () => user?.role === 'courier',
    isCustomer: () => user?.role === 'customer',
    hasRole: (...roles) => !!user && roles.includes(user.role),
    onAuthChanged(fn) { onAuthChanged = fn; }
  };
})();
