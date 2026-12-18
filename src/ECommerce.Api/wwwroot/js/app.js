/* ===== Storefront app (vanilla JS, renders from API JSON only) ===== */

// ---------- helpers ----------
const money = (v) => new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' }).format(v);
const esc = (s) => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const STATUS_LABELS = { preparing: 'Hazırlanıyor', shipped: 'Kargoda', delivered: 'Teslim Edildi', cancelled: 'İptal Edildi', return_requested: 'İade Talebi' };
const STATUS_COLORS = { preparing: 'bg-blue-100 text-blue-700', shipped: 'bg-amber-100 text-amber-700', delivered: 'bg-emerald-100 text-emerald-700', cancelled: 'bg-red-100 text-red-700', return_requested: 'bg-purple-100 text-purple-700' };
const statusLabel = (s) => STATUS_LABELS[s] || s;
const statusColor = (s) => STATUS_COLORS[s] || 'bg-slate-100 text-slate-600';

function toast(message, type = 'success') {
  const colors = { success: 'bg-emerald-600', error: 'bg-red-600', info: 'bg-slate-800' };
  const el = document.createElement('div');
  el.className = `${colors[type]} text-white text-sm font-medium px-4 py-3 rounded-xl shadow-lg fade-in max-w-xs`;
  el.textContent = message;
  document.getElementById('toasts').appendChild(el);
  setTimeout(() => { el.style.opacity = '0'; el.style.transition = 'opacity .3s'; setTimeout(() => el.remove(), 300); }, 3200);
}

function coverUrl(product) {
  const images = Array.isArray(product?.images) ? product.images : [];
  const cover = images.find(i => i?.isCover);
  return cover?.url || images[0]?.url || 'https://via.placeholder.com/400x400/f1f5f9/94a3b8?text=%C3%9Cr%C3%BCn';
}

function resizeImageFile(file, maxEdge = 1000, quality = 0.8) {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onerror = () => reject(new Error('Görsel okunamadı.'));
    reader.onload = () => { const img = new Image(); img.onerror = () => reject(new Error('Görsel açılamadı.')); img.onload = () => {
      const scale = Math.min(1, maxEdge / Math.max(img.width, img.height));
      const canvas = document.createElement('canvas'); canvas.width = Math.round(img.width * scale); canvas.height = Math.round(img.height * scale);
      canvas.getContext('2d').drawImage(img, 0, 0, canvas.width, canvas.height);
      const data = canvas.toDataURL('image/jpeg', quality);
      if (data.length * 0.75 > 1.5 * 1024 * 1024) return reject(new Error('Görsel çok büyük.'));
      resolve(data);
    }; img.src = reader.result; }; reader.readAsDataURL(file);
  });
}

// ---------- cart state (localStorage per guest/user) ----------
let cart = JSON.parse(localStorage.getItem('cart') || '[]').map(({ imageUrl, ...item }) => item);
let appliedCoupon = JSON.parse(localStorage.getItem('appliedCoupon') || 'null');

function saveCart() {
  localStorage.setItem('cart', JSON.stringify(cart));
  localStorage.setItem('appliedCoupon', JSON.stringify(appliedCoupon));
  updateCartBadge();
}

function cartCount() { return cart.reduce((s, i) => s + i.quantity, 0); }
function cartSubtotal() { return cart.reduce((s, i) => s + i.price * i.quantity, 0); }

function updateCartBadge() {
  const badge = document.getElementById('cart-badge');
  const n = cartCount();
  badge.textContent = n;
  badge.classList.toggle('hidden', n === 0);
}

function addToCart(product, qty = 1) {
  if (product.stock < 1) { toast('Bu ürün stokta yok.', 'error'); return; }
  const existing = cart.find(i => i.productId === product.id);
  const newQty = Math.min((existing?.quantity || 0) + qty, product.stock);
  if (existing) existing.quantity = newQty;
  else cart.push({ productId: product.id, name: product.name, price: product.price, quantity: newQty, stock: product.stock });
  saveCart();
  if (appliedCoupon?.code) refreshAppliedCoupon().then(renderCart);
  toast(`"${product.name}" sepete eklendi.`);
  renderCart();
}

function removeFromCart(productId) {
  cart = cart.filter(i => i.productId !== productId);
  if (cart.length === 0) appliedCoupon = null;
  saveCart();
  if (appliedCoupon?.code) refreshAppliedCoupon().then(renderCart);
  renderCart();
}

function setCartQty(productId, qty) {
  const item = cart.find(i => i.productId === productId);
  if (!item) return;
  item.quantity = Math.max(1, Math.min(qty, item.stock));
  saveCart();
  if (appliedCoupon?.code) refreshAppliedCoupon().then(renderCart);
  renderCart();
}

// ---------- auth modal ----------
let authMode = 'login';
let pendingAction = null;

function openAuth(mode = 'login', action = null) {
  authMode = mode;
  pendingAction = action;
  renderAuthForm();
  const modal = document.getElementById('auth-modal');
  modal.classList.remove('hidden');
  modal.classList.add('flex');
}

function closeAuth() {
  const modal = document.getElementById('auth-modal');
  modal.classList.add('hidden');
  modal.classList.remove('flex');
  document.getElementById('auth-error').classList.add('hidden');
  pendingAction = null;
}

function authError(msg) {
  const el = document.getElementById('auth-error');
  el.textContent = msg;
  el.classList.remove('hidden');
}

function renderAuthForm() {
  const title = document.getElementById('auth-title');
  const form = document.getElementById('auth-form');
  const switcher = document.getElementById('auth-switch');
  document.getElementById('auth-error').classList.add('hidden');

  if (authMode === 'login') {
    title.textContent = 'Giriş Yap';
    form.innerHTML = `
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">E-posta</label>
        <input name="email" type="email" required class="w-full h-11 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="ornek@mail.com" />
      </div>
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">Şifre</label>
        <input name="password" type="password" required class="w-full h-11 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="••••••••" />
      </div>
      <button type="submit" class="w-full h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Giriş Yap</button>`;
    switcher.innerHTML = `Hesabınız yok mu? <button type="button" onclick="openAuth('register', pendingAction)" class="text-brand-600 font-semibold hover:underline">Kayıt Ol</button>`;
  } else {
    title.textContent = 'Kayıt Ol';
    form.innerHTML = `
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">Ad Soyad</label>
        <input name="fullName" type="text" required class="w-full h-11 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="Adınız Soyadınız" />
      </div>
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">E-posta</label>
        <input name="email" type="email" required class="w-full h-11 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="ornek@mail.com" />
      </div>
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">Şifre</label>
        <input name="password" type="password" required minlength="6" class="w-full h-11 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="En az 6 karakter" />
      </div>
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">Teslimat Adresi <span class="text-slate-400 font-normal">(isteğe bağlı)</span></label>
        <textarea name="address" rows="2" class="w-full px-3 py-2 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="Mahalle, sokak, no, ilçe / il"></textarea>
      </div>
      <div>
        <label class="block text-sm font-medium text-slate-700 mb-1">Telefon <span class="text-slate-400 font-normal">(isteğe bağlı)</span></label>
        <input name="phone" type="tel" class="w-full h-11 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm" placeholder="05xx xxx xx xx" />
      </div>
      <button type="submit" class="w-full h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Hesap Oluştur</button>`;
    switcher.innerHTML = `Zaten hesabınız var mı? <button type="button" onclick="openAuth('login', pendingAction)" class="text-brand-600 font-semibold hover:underline">Giriş Yap</button>`;
  }

  form.onsubmit = async (e) => {
    e.preventDefault();
    const fd = new FormData(form);
    const btn = form.querySelector('button[type=submit]');
    btn.disabled = true;
    btn.textContent = 'Lütfen bekleyin...';
    try {
      if (authMode === 'login') {
        await API.login({ email: fd.get('email'), password: fd.get('password') });
        toast(`Hoş geldiniz, ${API.getUser().fullName.split(' ')[0]}!`);
      } else {
        await API.register({
          email: fd.get('email'), password: fd.get('password'),
          fullName: fd.get('fullName'), address: fd.get('address') || null, phone: fd.get('phone') || null
        });
        toast('Hesabınız oluşturuldu. Hoş geldiniz!');
      }
      closeAuth();
      renderAuthArea();
      if (pendingAction) { const act = pendingAction; pendingAction = null; act(); }
    } catch (err) {
      authError(err.message);
    } finally {
      btn.disabled = false;
      btn.textContent = authMode === 'login' ? 'Giriş Yap' : 'Hesap Oluştur';
    }
  };
}

function requireAuth(action) {
  if (API.getUser()) { action(); return; }
  openAuth('login', action);
}

function logout() {
  API.logout();
  renderAuthArea();
  navigate('home');
  toast('Çıkış yapıldı.', 'info');
}

function toggleMobileMenu() {
  const menu = document.getElementById('mobile-menu');
  const toggle = document.getElementById('mobile-menu-toggle');
  if (!menu) return;
  menu.classList.toggle('hidden');
  toggle?.setAttribute('aria-expanded', String(!menu.classList.contains('hidden')));
}

function closeMobileMenu() {
  const menu = document.getElementById('mobile-menu');
  const toggle = document.getElementById('mobile-menu-toggle');
  menu?.classList.add('hidden');
  toggle?.setAttribute('aria-expanded', 'false');
}

function renderMobileMenu(user) {
  const menu = document.getElementById('mobile-menu');
  if (!menu) return;
  const item = (label, action, extra = '') => `<button onclick="closeMobileMenu();${action}" class="w-full text-left px-3 py-3 rounded-lg text-sm font-medium text-slate-700 hover:bg-slate-100 ${extra}">${label}</button>`;
  const divider = '<div class="my-1 border-t border-slate-100"></div>';
  if (user?.role === 'courier') {
    menu.innerHTML = item('Kurye Paneli', "navigate('courier')") + divider + item('Çıkış Yap', 'logout()', 'text-red-600');
  } else if (user && API.isAdmin()) {
    menu.innerHTML = item('Vitrin', 'resetToShowcase()') + item('Admin Paneli', "navigate('admin')", 'text-amber-700') + divider + item('Çıkış Yap', 'logout()', 'text-red-600');
  } else if (user) {
    menu.innerHTML = item('Vitrin', 'resetToShowcase()') + item('Sepet', 'openCart()') + item('Siparişlerim', "navigate('orders')") + item('Profil', "navigate('profile')") + divider + item('Çıkış Yap', 'logout()', 'text-red-600');
  } else {
    menu.innerHTML = item('Vitrin', 'resetToShowcase()') + item('Sepet', 'openCart()') + divider + item('Müşteri Girişi', "openAuth('login')") + item('Kurye Girişi', "navigate('courier')", 'text-emerald-700') + item('Admin Girişi', "openAuth('login')", 'text-amber-700');
  }
}

function renderAuthArea() {
  const area = document.getElementById('auth-area');
  const user = API.getUser();
  document.getElementById('btn-admin').classList.toggle('hidden', !(user && API.isAdmin()));
  const courierMode = user?.role === 'courier';
  const courierButton = document.getElementById('btn-courier');
  if (courierButton) {
    courierButton.classList.toggle('hidden', !courierMode && !!user);
    courierButton.textContent = courierMode ? 'Teslimatlarım' : 'Kurye Girişi';
    courierButton.onclick = () => courierMode ? navigate('courier') : navigate('courier');
  }
  if (courierMode) closeMobileMenu();
  const ordersButton = document.getElementById('btn-orders'); if (ordersButton) ordersButton.style.display = (courierMode || (user && API.isAdmin())) ? 'none' : '';
  const cartButton = document.querySelector('#desktop-header-actions button[onclick="openCart()"]'); if (cartButton) cartButton.style.display = (courierMode || (user && API.isAdmin())) ? 'none' : '';
  const homeButton = document.querySelector('header button[onclick="resetToShowcase()"]'); if (homeButton) homeButton.style.display = courierMode ? 'none' : '';
  const desktopSearch = document.getElementById('desktop-search-wrap'); if (desktopSearch) desktopSearch.style.display = courierMode ? 'none' : '';
  const mobileSearch = document.getElementById('mobile-search-wrap'); if (mobileSearch) mobileSearch.style.display = courierMode ? 'none' : '';
  renderMobileMenu(user);
  if (user && user.role === 'courier') {
    area.innerHTML = `<button onclick="navigate('courier')" class="px-3 py-2 text-sm font-semibold text-emerald-700">Teslimatlarım</button>`;
  } else if (user) {
    area.innerHTML = `
      <div class="relative">
        <button onclick="toggleProfileMenu()" id="profile-btn" class="flex items-center gap-2 px-2 py-1.5 rounded-lg hover:bg-slate-100 transition">
          <div class="w-8 h-8 rounded-full bg-brand-600 text-white grid place-items-center text-sm font-bold">${esc(user.fullName.charAt(0).toUpperCase())}</div>
          <span class="hidden lg:block text-sm font-medium max-w-[120px] truncate">${esc(user.fullName)}</span>
        </button>
        <div id="profile-menu" class="hidden absolute right-0 mt-2 w-56 bg-white rounded-xl shadow-xl border border-slate-200 py-2 z-50">
          <button onclick="navigate('profile')" class="w-full text-left px-4 py-2.5 text-sm hover:bg-slate-50 flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg>
            Profil Ayarları
          </button>
          <button onclick="navigate('orders')" class="w-full text-left px-4 py-2.5 text-sm hover:bg-slate-50 flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="M21 8v13H3V8M1 3h22v5H1zM10 12h4"/></svg>
            Siparişlerim
          </button>
          <div class="border-t border-slate-100 my-1"></div>
          <button onclick="logout()" class="w-full text-left px-4 py-2.5 text-sm text-red-600 hover:bg-red-50 flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4M16 17l5-5-5-5M21 12H9"/></svg>
            Çıkış Yap
          </button>
        </div>
      </div>`;
  } else {
    area.innerHTML = `<button onclick="openAuth('login')" class="h-9 px-4 rounded-xl bg-brand-600 hover:bg-brand-700 text-white text-sm font-semibold transition">Giriş Yap</button>`;
  }
}

function toggleProfileMenu() {
  document.getElementById('profile-menu').classList.toggle('hidden');
}
document.addEventListener('click', (e) => {
  const menu = document.getElementById('profile-menu');
  if (menu && !menu.classList.contains('hidden') && !e.target.closest('#profile-btn')) menu.classList.add('hidden');
});

// ---------- cart sidebar ----------
function openCart() { renderCart(); document.getElementById('cart-overlay').classList.remove('hidden'); document.getElementById('cart-sidebar').classList.remove('translate-x-full'); }
function closeCart() { document.getElementById('cart-overlay').classList.add('hidden'); document.getElementById('cart-sidebar').classList.add('translate-x-full'); }

async function applyCoupon() {
  const code = document.getElementById('coupon-input')?.value?.trim();
  if (!code) { toast('Kupon kodu girin.', 'error'); return; }
  try {
    const result = await API.post('/coupons/validate', { code, cartTotal: cartSubtotal(), items: cart.map(i => ({ productId: i.productId, quantity: i.quantity })) });
    if (result.valid) {
      appliedCoupon = result;
      toast(result.message);
    } else {
      appliedCoupon = null;
      toast(result.message, 'error');
    }
    saveCart();
    renderCart();
  } catch (err) { toast(err.message, 'error'); }
}

async function refreshAppliedCoupon() {
  if (!appliedCoupon?.code || cart.length === 0) return;
  try {
    const result = await API.post('/coupons/validate', {
      code: appliedCoupon.code,
      cartTotal: cartSubtotal(),
      items: cart.map(i => ({ productId: i.productId, quantity: i.quantity }))
    });
    appliedCoupon = result.valid ? result : null;
    saveCart();
  } catch { appliedCoupon = null; saveCart(); }
}

function renderCart() {
  const itemsEl = document.getElementById('cart-items');
  const footerEl = document.getElementById('cart-footer');

  if (cart.length === 0) {
    itemsEl.innerHTML = `
      <div class="text-center py-16 text-slate-400">
        <svg class="w-16 h-16 mx-auto mb-3" fill="none" stroke="currentColor" stroke-width="1.5" viewBox="0 0 24 24"><circle cx="9" cy="21" r="1"/><circle cx="20" cy="21" r="1"/><path d="M1 1h4l2.68 13.39a2 2 0 0 0 2 1.61h9.72a2 2 0 0 0 2-1.61L23 6H6"/></svg>
        <p class="font-medium text-slate-500">Sepetiniz boş</p>
        <p class="text-sm mt-1">Vitrinden ürün eklemeye başlayın.</p>
      </div>`;
    footerEl.innerHTML = `<button onclick="closeCart();navigate('home')" class="w-full h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Alışverişe Başla</button>`;
    return;
  }

  itemsEl.innerHTML = cart.map(i => `
    <div class="flex gap-3 items-center bg-slate-50 rounded-xl p-3">
      <img id="cart-image-${i.productId}" src="https://via.placeholder.com/100x100/f1f5f9/94a3b8?text=%C3%9Cr%C3%BCn" alt="${esc(i.name)}" class="w-16 h-16 rounded-lg object-cover bg-white" />
      <div class="flex-1 min-w-0">
        <p class="text-sm font-semibold text-slate-800 truncate">${esc(i.name)}</p>
        <p class="text-xs text-slate-500 mt-0.5">${money(i.price)} × ${i.quantity}</p>
        <div class="flex items-center gap-2 mt-2">
          <button onclick="setCartQty('${i.productId}', ${i.quantity - 1})" class="w-7 h-7 rounded-lg bg-white border border-slate-300 text-slate-600 font-bold hover:bg-slate-100">−</button>
          <span class="text-sm font-semibold w-6 text-center">${i.quantity}</span>
          <button onclick="setCartQty('${i.productId}', ${i.quantity + 1})" class="w-7 h-7 rounded-lg bg-white border border-slate-300 text-slate-600 font-bold hover:bg-slate-100 ${i.quantity >= i.stock ? 'opacity-40 pointer-events-none' : ''}">+</button>
          <button onclick="removeFromCart('${i.productId}')" class="ml-auto text-red-500 hover:text-red-700 p-1" title="Kaldır">
            <svg class="w-4 h-4" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="M3 6h18M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2m3 0v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6"/></svg>
          </button>
        </div>
      </div>
      <div class="text-sm font-bold text-slate-900 whitespace-nowrap">${money(i.price * i.quantity)}</div>
    </div>`).join('');

  // Sepet görselleri localStorage'a yazılmaz; gerektiğinde ürün kimliğinden yüklenir.
  cart.forEach(item => API.get(`/products/${item.productId}`).then(product => {
    const image = document.getElementById(`cart-image-${item.productId}`);
    const url = coverUrl(product);
    if (image && url) image.src = url;
  }).catch(() => {}));

  const subtotal = cartSubtotal();
  const discount = appliedCoupon?.valid ? appliedCoupon.discount : 0;
  const total = subtotal - discount;

  footerEl.innerHTML = `
    ${appliedCoupon?.valid
      ? `<div class="flex items-center justify-between bg-emerald-50 border border-emerald-200 rounded-xl px-3 py-2.5">
          <span class="text-sm text-emerald-700 font-medium"><svg class="w-4 h-4 inline mr-1" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="M20.59 13.41 13.42 20.58a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z"/><circle cx="7" cy="7" r="1"/></svg>${esc(appliedCoupon.code)} uygulandı (−${money(discount)})</span>
          <button onclick="appliedCoupon=null;saveCart();renderCart()" class="text-emerald-700 hover:text-emerald-900 text-xs font-semibold">Kaldır</button>
        </div>`
      : `<div class="flex gap-2">
          <input id="coupon-input" placeholder="İndirim kuponu kodu" class="flex-1 h-10 px-3 rounded-xl border border-slate-300 outline-none focus:ring-2 focus:ring-brand-500 text-sm uppercase" />
          <button onclick="applyCoupon()" class="h-10 px-4 rounded-xl bg-slate-800 hover:bg-slate-900 text-white text-sm font-semibold transition">Uygula</button>
        </div>`}
    <div class="flex justify-between text-sm text-slate-600"><span>Ara Toplam</span><span class="font-semibold">${money(subtotal)}</span></div>
    ${discount > 0 ? `<div class="flex justify-between text-sm text-emerald-600"><span>İndirim</span><span class="font-semibold">−${money(discount)}</span></div>` : ''}
    <div class="flex justify-between text-base font-bold text-slate-900"><span>Toplam</span><span>${money(total)}</span></div>
    <button onclick="goCheckout()" class="w-full h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Ödemeye Geç</button>`;
}

async function goCheckout() {
  closeCart();
  if (!API.getUser()) { openAuth('login', goCheckout); return; }
  if (appliedCoupon?.code) await refreshAppliedCoupon();
  navigate('checkout');
}

// ---------- navigation / routing ----------
let currentView = 'home';
let currentPage = 1;
let currentFilters = { categoryId: null, minPrice: null, maxPrice: null, inStock: false, sort: 'default', search: '' };

function resetToShowcase() {
  currentFilters = { categoryId: null, minPrice: null, maxPrice: null, inStock: false, sort: 'default', search: '' };
  currentPage = 1;
  ['search-input', 'search-input-mobile'].forEach(id => { const el = document.getElementById(id); if (el) el.value = ''; });
  document.getElementById('mobile-filter-panel')?.classList.add('hidden');
  document.getElementById('mobile-menu')?.classList.add('hidden');
  navigate('home'); window.scrollTo({ top: 0, behavior: 'smooth' });
}

function navigate(view, params = {}, productId = null) {
  if (productId) window.__productId = productId;
  currentView = view;
  Object.assign(currentFilters, params.filters || {});
  currentPage = params.page || 1;
  window.scrollTo({ top: 0 });
  render();
}

async function render() {
  const app = document.getElementById('app');
  if (API.getUser()?.role === 'courier' && currentView !== 'courier') currentView = 'courier';
  try {
    if (currentView === 'home') await renderHome(app);
    else if (currentView === 'product') await renderProductDetail(app);
    else if (currentView === 'checkout') await renderCheckout(app);
    else if (currentView === 'orders') await renderOrders(app);
    else if (currentView === 'profile') await renderProfile(app);
    else if (currentView === 'admin') await renderAdmin(app);
    else if (currentView === 'courier') await renderCourier(app);
  } catch (err) {
    app.innerHTML = `<div class="text-center py-24 fade-in">
      <p class="text-5xl mb-4">😕</p>
      <p class="font-semibold text-slate-700 mb-1">Bir sorun oluştu</p>
      <p class="text-sm text-slate-500 mb-4">${esc(err.message)}</p>
      <button onclick="navigate('home')" class="h-10 px-5 rounded-xl bg-brand-600 text-white text-sm font-semibold">Ana Sayfaya Dön</button>
    </div>`;
  }
}

// ---------- HOME ----------
async function renderHome(app) {
  app.innerHTML = `<div class="space-y-4 fade-in"><div class="h-48 rounded-2xl skeleton"></div>
    <div class="grid grid-cols-2 md:grid-cols-4 gap-4">${'<div class="h-72 rounded-2xl skeleton"></div>'.repeat(8)}</div></div>`;

  const [banners, categories, catList] = await Promise.all([
    API.get('/banners/active'),
    API.get('/products?featured=true&pageSize=8'),
    API.get('/categories')
  ]);

  const bannerHtml = banners.length > 0 ? `
    <section class="relative rounded-2xl overflow-hidden mb-8 ${banners.length > 1 ? '' : ''}">
      <div id="banner-track" class="flex transition-transform duration-500" style="transform: translateX(0)">
        ${banners.map(b => `
          <div class="min-w-full relative h-56 md:h-72">
            <img src="${esc(b.imageUrl)}" alt="${esc(b.title)}" class="absolute inset-0 w-full h-full object-cover" />
            <div class="absolute inset-0 bg-gradient-to-r from-slate-900/70 to-slate-900/20"></div>
            <div class="relative h-full flex flex-col justify-center px-8 md:px-14 max-w-2xl">
              <h2 class="text-2xl md:text-4xl font-extrabold text-white leading-tight">${esc(b.title)}</h2>
              ${b.subtitle ? `<p class="mt-2 text-white/85 text-sm md:text-base">${esc(b.subtitle)}</p>` : ''}
              ${b.linkUrl ? `<a href="${esc(b.linkUrl)}" class="mt-4 w-fit h-10 px-5 rounded-xl bg-white text-slate-900 font-semibold text-sm grid place-items-center hover:bg-brand-50 transition">Keşfet</a>` : ''}
            </div>
          </div>`).join('')}
      </div>
      ${banners.length > 1 ? `
        <button onclick="moveBanner(-1)" class="absolute left-3 top-1/2 -translate-y-1/2 w-10 h-10 rounded-full bg-white/80 hover:bg-white grid place-items-center shadow">
          <svg class="w-5 h-5" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="m15 18-6-6 6-6"/></svg></button>
        <button onclick="moveBanner(1)" class="absolute right-3 top-1/2 -translate-y-1/2 w-10 h-10 rounded-full bg-white/80 hover:bg-white grid place-items-center shadow">
          <svg class="w-5 h-5" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="m9 18 6-6-6-6"/></svg></button>` : ''}
    </section>` : '';

  app.innerHTML = `
    <div class="fade-in">
      ${bannerHtml}
      <div class="grid lg:grid-cols-[250px_minmax(0,1fr)] gap-6 min-w-0">
        <!-- Filters sidebar -->
        <aside class="min-w-0">
          <button onclick="document.getElementById('mobile-filter-panel').classList.toggle('hidden')" class="lg:hidden w-full mb-3 h-11 rounded-xl border border-slate-300 bg-white font-semibold text-sm">Filtrele <span id="active-filter-count" class="ml-1 text-brand-600"></span></button>
          <div id="mobile-filter-panel" class="hidden lg:block bg-white rounded-2xl border border-slate-200 p-5 lg:sticky lg:top-24">
            <h3 class="font-bold text-slate-900 mb-3">Kategoriler</h3>
            <div id="cat-filters" class="flex lg:flex-col flex-wrap gap-2 mb-5">
              <button onclick="setCategory(null)" data-cat="" class="cat-btn text-left px-3 py-2 rounded-xl text-sm font-medium transition bg-brand-50 text-brand-700">Tüm Ürünler</button>
              ${catList.map(c => `<button onclick="setCategory('${c.id}')" data-cat="${c.id}" class="cat-btn text-left px-3 py-2 rounded-xl text-sm font-medium transition hover:bg-slate-100 text-slate-600">${esc(c.name)} <span class="text-xs text-slate-400">(${c.productCount})</span></button>`).join('')}
            </div>
            <h3 class="font-bold text-slate-900 mb-3">Fiyat Aralığı (TL)</h3>
            <div class="flex items-center gap-2 mb-4">
              <input id="min-price" type="number" min="0" placeholder="En az" class="w-full h-9 px-2 rounded-lg border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" value="${currentFilters.minPrice ?? ''}" />
              <span class="text-slate-400">—</span>
              <input id="max-price" type="number" min="0" placeholder="En çok" class="w-full h-9 px-2 rounded-lg border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" value="${currentFilters.maxPrice ?? ''}" />
            </div>
            <label class="flex items-center gap-2 text-sm text-slate-700 mb-4 cursor-pointer">
              <input id="in-stock" type="checkbox" class="w-4 h-4 rounded accent-brand-600" ${currentFilters.inStock ? 'checked' : ''} />
              Sadece stoktakiler
            </label>
            <h3 class="font-bold text-slate-900 mb-2">Sıralama</h3>
            <select id="sort-select" class="w-full h-10 px-2 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500">
              <option value="default" ${currentFilters.sort === 'default' ? 'selected' : ''}>Öne çıkanlar</option>
              <option value="price-asc" ${currentFilters.sort === 'price-asc' ? 'selected' : ''}>Fiyat: Artan</option>
              <option value="price-desc" ${currentFilters.sort === 'price-desc' ? 'selected' : ''}>Fiyat: Azalan</option>
              <option value="newest" ${currentFilters.sort === 'newest' ? 'selected' : ''}>En Yeniler</option>
            </select>
            <div class="flex gap-2 mt-4"><button onclick="applyFilters()" class="flex-1 h-10 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Uygula</button><button onclick="clearFilters()" class="h-10 px-3 rounded-xl border text-sm">Temizle</button></div>
          </div>
        </aside>

        <!-- Products -->
        <section class="flex-1 min-w-0">
          <div class="flex items-center justify-between mb-4">
            <h2 id="products-title" class="text-xl font-bold text-slate-900">Ürünler</h2>
            <span id="products-count" class="text-sm text-slate-500"></span>
          </div>
          <div id="product-grid" class="grid grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4 min-w-0"></div>
          <div id="pagination" class="flex justify-center gap-2 mt-8"></div>
        </section>
      </div>
    </div>`;

  if (currentFilters.categoryId) highlightCategory(currentFilters.categoryId);
  const filterCount = [currentFilters.categoryId, currentFilters.minPrice, currentFilters.maxPrice, currentFilters.inStock, currentFilters.sort !== 'default', currentFilters.search].filter(Boolean).length;
  const badge = document.getElementById('active-filter-count'); if (badge) badge.textContent = filterCount ? `(${filterCount})` : '';
  await loadProducts();
}

function highlightCategory(catId) {
  document.querySelectorAll('.cat-btn').forEach(b => {
    const active = b.dataset.cat === catId;
    b.classList.toggle('bg-brand-50', active);
    b.classList.toggle('text-brand-700', active);
    b.classList.toggle('text-slate-600', !active);
  });
}

function updateActiveFilterCount() {
  const count = [currentFilters.categoryId, currentFilters.minPrice, currentFilters.maxPrice, currentFilters.inStock, currentFilters.sort !== 'default', currentFilters.search].filter(Boolean).length;
  const badge = document.getElementById('active-filter-count'); if (badge) badge.textContent = count ? `(${count})` : '';
}

function clearFilters() { currentFilters = { categoryId: null, minPrice: null, maxPrice: null, inStock: false, sort: 'default', search: '' }; currentPage = 1; ['search-input', 'search-input-mobile'].forEach(id => { const el = document.getElementById(id); if (el) el.value = ''; }); renderHome(document.getElementById('app')); }

function setCategory(catId) {
  currentFilters.categoryId = catId;
  currentPage = 1;
  highlightCategory(catId || '');
  updateActiveFilterCount();
  loadProducts();
}

function applyFilters() {
  currentFilters.minPrice = document.getElementById('min-price').value || null;
  currentFilters.maxPrice = document.getElementById('max-price').value || null;
  currentFilters.inStock = document.getElementById('in-stock').checked;
  currentFilters.sort = document.getElementById('sort-select').value;
  currentPage = 1;
  updateActiveFilterCount();
  document.getElementById('mobile-filter-panel')?.classList.add('hidden');
  loadProducts();
}

function productCard(p) {
  const rating = p.averageRating > 0 ? `
    <div class="flex items-center gap-1 text-xs text-amber-500">
      <svg class="w-3.5 h-3.5 fill-current" viewBox="0 0 24 24"><path d="m12 2 3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01z"/></svg>
      ${p.averageRating} <span class="text-slate-400">(${p.reviewCount})</span>
    </div>` : '';
  return `
    <article class="card-hover min-w-0 bg-white rounded-2xl border border-slate-200 overflow-hidden cursor-pointer" onclick="navigate('product', {page: 1}, '${p.id}')">
      <div class="relative aspect-square bg-slate-100">
        <img src="${esc(coverUrl(p))}" alt="${esc(p.name)}" loading="lazy" class="w-full h-full object-cover" onerror="this.src='https://via.placeholder.com/400x400/f1f5f9/94a3b8?text=%C3%9Cr%C3%BCn'" />
        ${p.isFeatured ? '<span class="absolute top-2 left-2 px-2 py-1 rounded-lg bg-amber-100 text-amber-700 text-[11px] font-bold">Öne Çıkan</span>' : ''}
        ${p.stock === 0 ? '<div class="absolute inset-0 bg-slate-900/45 grid place-items-center"><span class="px-3 py-1.5 rounded-lg bg-white/90 text-slate-800 text-sm font-bold">Stokta Yok</span></div>'
          : p.stock < 5 ? `<span class="absolute bottom-2 left-2 px-2 py-1 rounded-lg bg-red-100 text-red-700 text-[11px] font-bold">Son ${p.stock} ürün!</span>` : ''}
      </div>
      <div class="p-3.5">
        <p class="text-[11px] font-medium text-brand-600 uppercase tracking-wide">${esc(p.categoryName)}</p>
        <h3 class="mt-1 text-sm font-semibold text-slate-800 line-clamp-2 break-words leading-snug min-h-[2.5rem]">${esc(p.name)}</h3>
        <div class="mt-1.5">${rating}</div>
        <div class="mt-2 flex flex-wrap items-center justify-between gap-2 min-w-0">
          <span class="text-lg font-extrabold text-slate-900 truncate">${money(p.price)}</span>
          <button onclick="event.stopPropagation();addToCartById('${p.id}')" ${p.stock === 0 ? 'disabled' : ''}
            class="w-9 h-9 shrink-0 rounded-xl bg-brand-600 hover:bg-brand-700 disabled:bg-slate-300 text-white grid place-items-center transition">
            <svg class="w-4.5 h-4.5 w-[18px] h-[18px]" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"/></svg>
          </button>
        </div>
      </div>
    </article>`;
}

async function loadProducts() {
  const grid = document.getElementById('product-grid');
  if (!grid) return;
  grid.innerHTML = Array(8).fill('<div class="h-72 rounded-2xl skeleton"></div>').join('');

  const q = new URLSearchParams({ page: currentPage, pageSize: 12 });
  if (currentFilters.categoryId) q.set('categoryId', currentFilters.categoryId);
  if (currentFilters.minPrice) q.set('minPrice', currentFilters.minPrice);
  if (currentFilters.maxPrice) q.set('maxPrice', currentFilters.maxPrice);
  if (currentFilters.inStock) q.set('inStockOnly', 'true');
  if (currentFilters.sort && currentFilters.sort !== 'default') q.set('sort', currentFilters.sort);
  if (currentFilters.search) q.set('search', currentFilters.search);

  const result = await API.get('/products?' + q.toString());
  document.getElementById('products-count').textContent = `${result.totalCount} ürün`;

  if (result.items.length === 0) {
    grid.innerHTML = `<div class="col-span-full text-center py-16 text-slate-400">
      <p class="text-lg font-medium text-slate-500">Ürün bulunamadı</p>
      <p class="text-sm mt-1">Filtreleri değiştirerek tekrar deneyin.</p></div>`;
  } else {
    grid.innerHTML = result.items.map(productCard).join('');
  }

  const pages = Math.max(1, Math.ceil(result.totalCount / 12));
  const pag = document.getElementById('pagination');
  if (pages > 1) {
    let html = '';
    for (let i = 1; i <= pages; i++) {
      html += `<button onclick="goPage(${i})" class="w-10 h-10 rounded-xl text-sm font-semibold transition ${i === currentPage ? 'bg-brand-600 text-white' : 'bg-white border border-slate-300 text-slate-600 hover:bg-slate-100'}">${i}</button>`;
    }
    pag.innerHTML = html;
  } else pag.innerHTML = '';
}

function goPage(p) { currentPage = p; loadProducts(); window.scrollTo({ top: 0, behavior: 'smooth' }); }

async function addToCartById(id) {
  try {
    const p = await API.get(`/products/${id}`);
    addToCart(p, 1);
  } catch (err) { toast(err.message, 'error'); }
}

// ---------- banner carousel ----------
let bannerIndex = 0;
function moveBanner(dir) {
  const track = document.getElementById('banner-track');
  if (!track) return;
  const count = track.children.length;
  bannerIndex = (bannerIndex + dir + count) % count;
  track.style.transform = `translateX(-${bannerIndex * 100}%)`;
}

// ---------- PRODUCT DETAIL ----------
let detailProduct = null;
let selectedImage = 0;

async function renderProductDetail(app) {
  const id = window.__productId;
  app.innerHTML = `<div class="fade-in"><div class="h-96 rounded-2xl skeleton mb-6"></div></div>`;
  let p; try { p = await API.get(`/products/${id}`); } catch { p = null; }
  if (!p || !p.id) { detailProduct = null; app.innerHTML = `<div class="text-center py-24"><h2 class="text-xl font-bold mb-3">Ürün bulunamadı</h2><button onclick="resetToShowcase()" class="px-5 py-2 rounded-xl bg-brand-600 text-white">Vitrine Dön</button></div>`; return; }
  const images = Array.isArray(p?.images) ? p.images : [];
  p.images = images;
  detailProduct = p;
  selectedImage = 0;

  const ratingStars = (rating) => Array(5).fill('').map((_, i) =>
    `<svg class="w-4 h-4 ${i < Math.round(rating) ? 'text-amber-400 fill-current' : 'text-slate-300 fill-current'}" viewBox="0 0 24 24"><path d="m12 2 3.09 6.26L22 9.27l-5 4.87 1.18 6.88L12 17.77l-6.18 3.25L7 14.14 2 9.27l6.91-1.01z"/></svg>`).join('');

  app.innerHTML = `
    <div class="fade-in">
      <button onclick="resetToShowcase()" class="flex items-center gap-1.5 text-sm text-slate-500 hover:text-brand-600 mb-4 transition">
        <svg class="w-4 h-4" fill="none" stroke="currentColor" stroke-width="2" viewBox="0 0 24 24"><path d="m15 18-6-6 6-6"/></svg> Vitrine Dön
      </button>
      <div class="grid md:grid-cols-2 gap-8">
        <div>
          <div class="aspect-square rounded-2xl overflow-hidden bg-slate-100 border border-slate-200">
            <img id="detail-main-img" src="${esc(images[selectedImage]?.url || 'https://via.placeholder.com/600x600/f1f5f9/94a3b8?text=%C3%9Cr%C3%BCn')}" alt="${esc(p.name)}" class="w-full h-full object-cover" onerror="this.src='https://via.placeholder.com/600x600/f1f5f9/94a3b8?text=%C3%9Cr%C3%BCn'" />
          </div>
          ${p.images.length > 1 ? `<div class="flex gap-2 mt-3 overflow-x-auto pb-1">
            ${p.images.map((img, i) => `<img onclick="selectImage(${i})" data-idx="${i}" class="img-thumb w-20 h-20 rounded-xl object-cover cursor-pointer border-2 transition ${i === 0 ? 'border-brand-600' : 'border-transparent opacity-70 hover:opacity-100'}" src="${esc(img?.url || 'https://via.placeholder.com/100x100')}" />`).join('')}
          </div>` : ''}
        </div>
        <div>
          <p class="text-sm font-semibold text-brand-600 uppercase tracking-wide">${esc(p.categoryName)}</p>
          <h1 class="mt-1 text-2xl md:text-3xl font-extrabold text-slate-900">${esc(p.name)}</h1>
          <div class="flex items-center gap-2 mt-3">
            <div class="flex">${ratingStars(p.averageRating)}</div>
            <span class="text-sm text-slate-500">${p.averageRating > 0 ? `${p.averageRating} (${p.reviewCount} yorum)` : 'İlk yorumu siz yazın'}</span>
          </div>
          <p class="mt-4 text-3xl font-extrabold text-slate-900">${money(p.price)}</p>
          <div class="mt-3">
            ${p.stock > 0
              ? (p.stock < 5 ? `<span class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full bg-red-50 text-red-700 text-sm font-semibold">⚠ Son ${p.stock} ürün — acele edin!</span>`
                : `<span class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full bg-emerald-50 text-emerald-700 text-sm font-semibold">✓ Stokta (${p.stock})</span>`)
              : `<span class="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full bg-slate-100 text-slate-600 text-sm font-semibold">Stokta yok</span>`}
          </div>
          <p class="mt-5 text-slate-600 leading-relaxed whitespace-pre-line">${esc(p.description) || '<span class="text-slate-400">Açıklama eklenmemiş.</span>'}</p>
          <div class="mt-6 flex gap-3">
            <button onclick="addToCart(detailProduct)" ${p.stock === 0 ? 'disabled' : ''}
              class="flex-1 h-12 rounded-xl bg-brand-600 hover:bg-brand-700 disabled:bg-slate-300 text-white font-semibold transition">
              Sepete Ekle
            </button>
            <button onclick="buyNow()" ${p.stock === 0 ? 'disabled' : ''}
              class="flex-1 h-12 rounded-xl bg-slate-900 hover:bg-slate-800 disabled:bg-slate-300 text-white font-semibold transition">
              Hemen Al
            </button>
          </div>
        </div>
      </div>

      <!-- Reviews -->
      <section class="mt-12 bg-white rounded-2xl border border-slate-200 p-6">
        <h2 class="text-lg font-bold text-slate-900 mb-4">Değerlendirmeler (${p.reviewCount})</h2>
        <div id="review-form-area"></div>
        <div id="review-list" class="space-y-4">
          ${(p.reviews || []).length === 0 ? '<p class="text-sm text-slate-500">Henüz yorum yok. Bu ürünü satın alıp teslim aldıysanız ilk yorumu yazabilirsiniz.</p>'
            : (p.reviews || []).map(r => `
              <div class="border border-slate-100 rounded-xl p-4" id="review-${r.id}">
                <div class="flex items-center justify-between">
                  <div class="flex items-center gap-2">
                    <div class="w-8 h-8 rounded-full bg-brand-100 text-brand-700 grid place-items-center text-sm font-bold">${esc(r.userName.charAt(0).toUpperCase())}</div>
                    <span class="font-semibold text-sm text-slate-800">${esc(r.userName)}</span>
                    <span class="px-2 py-0.5 rounded-md bg-emerald-50 text-emerald-700 text-[11px] font-semibold">✓ Doğrulanmış Alışveriş</span>
                  </div>
                  <div class="flex">${ratingStars(r.rating)}</div>
                </div>
                <p class="mt-2 text-sm text-slate-600 leading-relaxed">${esc(r.comment)} ${r.updatedAt ? '<span class="text-xs text-slate-400">(düzenlendi)</span>' : ''}</p>
                ${API.getUser()?.id === r.userId ? `<div class="flex gap-3 mt-3"><button onclick="editReview('${r.id}')" class="text-xs text-brand-700">Düzenle</button><button onclick="deleteReview('${r.id}')" class="text-xs text-red-600">Sil</button></div>` : ''}
              </div>`).join('')}
        </div>
      </section>
    </div>`;

  renderReviewFormArea();
}

function selectImage(i) {
  selectedImage = i;
  const img = document.getElementById('detail-main-img');
  if (img) { const url = detailProduct?.images?.[i]?.url; if (url) img.src = url; }
  document.querySelectorAll('.img-thumb').forEach(t => {
    const active = Number(t.dataset.idx) === i;
    t.classList.toggle('border-brand-600', active);
    t.classList.toggle('border-transparent', !active);
    t.classList.toggle('opacity-70', !active);
  });
}

function renderReviewFormArea() {
  const area = document.getElementById('review-form-area');
  const user = API.getUser();
  if (!user) {
    area.innerHTML = `<div class="mb-5 p-4 rounded-xl bg-brand-50 text-sm text-brand-800">
      Yorum yapabilmek için bu ürünü satın alıp teslim almanız gerekir.
      <button onclick="openAuth('login')" class="font-bold underline ml-1">Giriş yapın</button>.</div>`;
    return;
  }
  if ((detailProduct?.reviews || []).some(r => r.userId === user.id)) {
    area.innerHTML = `<p class="mb-5 text-sm text-slate-500">Bu ürün için zaten yorum yaptınız. Yorumunuzu yukarıdan düzenleyebilir veya silebilirsiniz.</p>`;
    return;
  }
  area.innerHTML = `
    <form id="review-form" class="mb-6 p-4 rounded-xl bg-slate-50 border border-slate-200">
      <p class="font-semibold text-sm text-slate-800 mb-2">Bu ürünü değerlendirin</p>
      <div class="flex items-center gap-1 mb-3" id="star-picker">
        ${[1, 2, 3, 4, 5].map(i => `<button type="button" onclick="setRating(${i})" class="star-btn text-2xl text-slate-300 hover:text-amber-400 transition" data-v="${i}">★</button>`).join('')}
      </div>
      <textarea id="review-comment" rows="2" required placeholder="Deneyiminizi paylaşın..." class="w-full px-3 py-2 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500"></textarea>
      <button type="submit" class="mt-2 h-10 px-5 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Yorumu Gönder</button>
    </form>`;
  let rating = 0;
  window.setRating = (v) => {
    rating = v;
    document.querySelectorAll('.star-btn').forEach((b, i) => {
      b.classList.toggle('text-amber-400', i < v);
      b.classList.toggle('text-slate-300', i >= v);
    });
  };
  document.getElementById('review-form').onsubmit = async (e) => {
    e.preventDefault();
    if (rating === 0) { toast('Lütfen yıldız verin.', 'error'); return; }
    try {
      await API.post(`/reviews/products/${detailProduct.id}`, { rating, comment: document.getElementById('review-comment').value });
      toast('Yorumunuz yayına alındı.');
      await renderProductDetail(document.getElementById('app'));
    } catch (err) { toast(err.message, 'error'); }
  };
}

async function editReview(id) {
  const r=detailProduct?.reviews?.find(x=>x.id===id); if(!r)return;
  const row=document.getElementById(`review-${id}`);
  row.innerHTML=`<form id="review-edit-${id}" class="space-y-2"><div class="flex gap-2" id="edit-stars-${id}">${[1,2,3,4,5].map(n=>`<button type="button" data-rating="${n}" class="text-2xl ${n<=r.rating?'text-amber-400':'text-slate-300'}" onclick="this.parentElement.dataset.rating='${n}';this.parentElement.querySelectorAll('button').forEach((b,i)=>b.classList.toggle('text-amber-400',i<${n}))">★</button>`).join('')}</div><textarea id="edit-comment-${id}" required class="w-full border rounded-xl p-3">${esc(r.comment)}</textarea><button class="px-4 py-2 bg-brand-600 text-white rounded-lg">Kaydet</button><button type="button" onclick="renderProductDetail(document.getElementById('app'))" class="px-4 py-2 bg-slate-100 rounded-lg">Vazgeç</button></form>`;
  document.getElementById(`review-edit-${id}`).onsubmit=async e=>{e.preventDefault();const rating=Number(document.getElementById(`edit-stars-${id}`).dataset.rating||r.rating);try{await API.put(`/reviews/${id}`,{rating,comment:document.getElementById(`edit-comment-${id}`).value});toast('Yorum güncellendi.');await renderProductDetail(document.getElementById('app'));}catch(err){toast(err.message,'error');}};
}
async function deleteReview(id){if(!confirm('Bu yorumu silmek istediğinize emin misiniz?'))return;try{await API.del(`/reviews/${id}`);toast('Yorum silindi.');await renderProductDetail(document.getElementById('app'));}catch(err){toast(err.message,'error');}}

function buyNow() {
  addToCart(detailProduct, 1);
  requireAuth(goCheckout);
}

// ---------- CHECKOUT ----------
async function renderCheckout(app) {
  if (cart.length === 0) { navigate('home'); return; }
  const user = API.getUser();
  let paymentMode = 'test'; try { paymentMode = (await API.get('/payment/mode')).mode || 'test'; } catch { }

  app.innerHTML = `
    <div class="fade-in max-w-2xl mx-auto">
      <h1 class="text-2xl font-extrabold text-slate-900 mb-6">Ödeme</h1>
      <div class="bg-white rounded-2xl border border-slate-200 p-6 mb-4">
        <h2 class="font-bold text-slate-900 mb-3">Teslimat Bilgileri</h2>
        <label class="block text-sm mb-1">Alıcı adı soyadı</label><input id="ship-name" value="${esc(user?.fullName || '')}" placeholder="Ad soyad" class="w-full mb-3 px-3 py-2.5 rounded-xl border border-slate-300 text-sm" />
        <label class="block text-sm mb-1">Telefon</label><input id="ship-phone" value="${esc(user?.phone || '')}" placeholder="05XXXXXXXXX" class="w-full mb-3 px-3 py-2.5 rounded-xl border border-slate-300 text-sm" />
        <label class="block text-sm mb-1">Teslimat adresi</label>
        <textarea id="ship-address" rows="3" placeholder="Teslimat adresi..."
          class="w-full px-3 py-2.5 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500">${esc(user?.address || '')}</textarea>
        <p class="text-xs text-slate-500 mt-1.5">Adres profilinizden otomatik dolduruldu; dilerseniz bu sipariş için değiştirebilirsiniz.</p>
      </div>
      <div class="bg-white rounded-2xl border border-slate-200 p-6 mb-4">
        <h2 class="font-bold text-slate-900 mb-3">Sipariş Özeti</h2>
        <div class="space-y-2.5">
          ${cart.map(i => `<div class="flex justify-between text-sm"><span class="text-slate-600">${esc(i.name)} <span class="text-slate-400">× ${i.quantity}</span></span><span class="font-semibold">${money(i.price * i.quantity)}</span></div>`).join('')}
          <div class="border-t border-slate-100 pt-2.5 flex justify-between text-sm"><span class="text-slate-600">Ara Toplam</span><span class="font-semibold">${money(cartSubtotal())}</span></div>
          ${appliedCoupon?.valid ? `<div class="flex justify-between text-sm text-emerald-600"><span>Kupon (${esc(appliedCoupon.code)})</span><span class="font-semibold">−${money(appliedCoupon.discount)}</span></div>` : ''}
          <div class="flex justify-between text-base font-extrabold text-slate-900 pt-1"><span>Toplam</span><span>${money(cartSubtotal() - (appliedCoupon?.valid ? appliedCoupon.discount : 0))}</span></div>
        </div>
        <p class="mt-3 text-xs text-slate-400">🔒 Güvenli ödeme adımı. ${paymentMode === 'test' ? '<span class="ml-1 rounded bg-amber-100 text-amber-800 px-2 py-0.5">Test modu</span>' : ''}</p>
      </div>
      <button id="place-order-btn" onclick="placeOrder()" class="w-full h-12 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-bold transition">Siparişi Onayla</button>
    </div>`;
}

async function placeOrder() {
  const address = document.getElementById('ship-address').value.trim();
  const shippingName = document.getElementById('ship-name').value.trim();
  const shippingPhone = document.getElementById('ship-phone').value.trim();
  if (!address || !shippingName || !shippingPhone) { toast('Alıcı adı, telefon ve teslimat adresi zorunludur.', 'error'); return; }
  const btn = document.getElementById('place-order-btn');
  btn.disabled = true;
  btn.textContent = 'Sipariş oluşturuluyor...';
  try {
    const order = await API.post('/orders/checkout', {
      items: cart.map(i => ({ productId: i.productId, quantity: i.quantity })),
      couponCode: appliedCoupon?.valid ? appliedCoupon.code : null,
      shippingAddress: address, shippingName, shippingPhone
    });
    cart = [];
    appliedCoupon = null;
    saveCart();
    toast(order.paymentProvider === 'test' ? 'Ödeme Testi Başarılı' : 'Ödeme başarılı');
    navigate('orders');
  } catch (err) {
    toast(err.message, 'error');
    btn.disabled = false;
    btn.textContent = 'Siparişi Onayla';
    // refresh cart stock info in case of stock conflict
    try { const items = await API.post('/orders/validate-cart', { items: cart.map(i => ({ productId: i.productId, quantity: i.quantity })) }); } catch { /* optional */ }
  }
}

// ---------- ORDERS ----------
async function renderOrders(app) {
  if (!API.getUser()) { openAuth('login', () => navigate('orders')); return; }
  app.innerHTML = `<div class="fade-in"><div class="h-10 w-64 rounded-xl skeleton mb-6"></div>${'<div class="h-40 rounded-2xl skeleton mb-4"></div>'.repeat(3)}</div>`;
  const orders = await API.get('/orders/my');

  app.innerHTML = `
    <div class="fade-in max-w-3xl mx-auto">
      <h1 class="text-2xl font-extrabold text-slate-900 mb-6">Siparişlerim</h1>
      ${orders.length === 0 ? `
        <div class="text-center py-20 bg-white rounded-2xl border border-slate-200">
          <p class="text-4xl mb-3">📦</p>
          <p class="font-semibold text-slate-700">Henüz siparişiniz yok</p>
          <p class="text-sm text-slate-500 mt-1 mb-4">Vitrindeki ürünleri keşfedin.</p>
          <button onclick="navigate('home')" class="h-10 px-5 rounded-xl bg-brand-600 text-white text-sm font-semibold">Alışverişe Başla</button>
        </div>`
        : orders.map(orderCard).join('')}
    </div>`;
}

function orderCard(o) {
  return `
    <div class="bg-white rounded-2xl border border-slate-200 p-5 mb-4">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <div>
          <p class="font-bold text-slate-900">Sipariş #${o.id.slice(0, 8).toUpperCase()}</p>
          <p class="text-xs text-slate-500 mt-0.5">${new Date(o.createdAt).toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit' })}</p>
        </div>
        <span class="px-3 py-1.5 rounded-full text-xs font-bold ${statusColor(o.status)}">${statusLabel(o.status)}</span>
      </div>
      <div class="mt-3 space-y-1.5">
        ${o.items.map(i => `<div class="flex items-center gap-3 py-1.5">
          <img src="${esc(i.imageUrl || '')}" onerror="this.style.display='none'" class="w-10 h-10 rounded-lg object-cover bg-slate-100" />
          <span class="flex-1 text-sm text-slate-700 truncate">${esc(i.productName)} × ${i.quantity}</span>
          <span class="text-sm font-semibold">${money(i.lineTotal)}</span>
        </div>`).join('')}
      </div>
      <div class="mt-3 text-xs text-slate-500"><b>Teslimat:</b> ${esc(o.shippingName || o.customerName)} · ${esc(o.shippingPhone || 'Telefon girilmemiş')}<br><b>Adres:</b> ${esc(o.shippingAddress)}</div>
      ${o.trackingNumber && o.status === 'shipped' ? `
        <div class="mt-3 p-3 rounded-xl bg-amber-50 border border-amber-200 text-sm">
          <span class="font-semibold text-amber-800">Kargo: ${esc(o.trackingCompany)}</span> — Takip No: <span class="font-mono font-bold">${esc(o.trackingNumber)}</span>
        </div>` : ''}
      <div class="mt-3 pt-3 border-t border-slate-100 flex items-center justify-between">
        <span class="text-sm text-slate-600">Toplam${o.discount > 0 ? ` <span class="text-emerald-600">(−${money(o.discount)} indirim)</span>` : ''}</span>
        <span class="text-lg font-extrabold text-slate-900">${money(o.total)}</span>
      </div>
      <div class="mt-3 flex gap-2">
        <button onclick="viewOrder('${o.id}')" class="h-9 px-4 rounded-xl border border-slate-300 text-sm font-semibold text-slate-700 hover:bg-slate-50 transition">Detay</button>
        ${o.status === 'preparing' ? `<button onclick="cancelOrder('${o.id}')" class="h-9 px-4 rounded-xl bg-red-50 text-red-700 border border-red-200 text-sm font-semibold hover:bg-red-100 transition">İptal Et</button>` : ''}
        ${o.status === 'shipped' ? `<button onclick="requestReturn('${o.id}')" class="h-9 px-4 rounded-xl bg-purple-50 text-purple-700 border border-purple-200 text-sm font-semibold hover:bg-purple-100 transition">İade Talebi</button>` : ''}
      </div>
    </div>`;
}

async function viewOrder(id) {
  try {
    const o = await API.get(`/orders/${id}`);
    const modalHtml = `
      <div id="order-modal" class="fixed inset-0 z-[60] modal-bg flex items-center justify-center p-4" onclick="if(event.target===this)this.remove()">
        <div class="bg-white rounded-2xl shadow-2xl w-full max-w-lg max-h-[85vh] overflow-y-auto fade-in p-6">
          <div class="flex items-center justify-between mb-4">
            <h2 class="font-bold text-lg text-slate-900">Sipariş #${o.id.slice(0, 8).toUpperCase()}</h2>
            <span class="px-3 py-1.5 rounded-full text-xs font-bold ${statusColor(o.status)}">${statusLabel(o.status)}</span>
          </div>
          <div class="text-sm space-y-1 text-slate-600 mb-4">
            <p><span class="font-medium">Tarih:</span> ${new Date(o.createdAt).toLocaleString('tr-TR')}</p>
            <p><span class="font-medium">Alıcı:</span> ${esc(o.shippingName || o.customerName)}</p>
            <p><span class="font-medium">Telefon:</span> ${esc(o.shippingPhone || 'Telefon girilmemiş')}</p>
            <p><span class="font-medium">Adres:</span> ${esc(o.shippingAddress)}</p>
            ${o.trackingNumber ? `<p><span class="font-medium">Kargo:</span> ${esc(o.trackingCompany)} — <span class="font-mono font-bold">${esc(o.trackingNumber)}</span></p>` : ''}
            ${o.couponCode ? `<p><span class="font-medium">Kupon:</span> ${esc(o.couponCode)} (−${money(o.discount)})</p>` : ''}
          </div>
          <div class="border-t border-slate-100 pt-3 space-y-1.5">
            ${o.items.map(i => `<div class="flex justify-between text-sm"><span>${esc(i.productName)} × ${i.quantity}</span><span class="font-semibold">${money(i.lineTotal)}</span></div>`).join('')}
            <div class="flex justify-between font-extrabold text-base pt-2"><span>Toplam</span><span>${money(o.total)}</span></div>
          </div>
          <button onclick="document.getElementById('order-modal').remove()" class="mt-5 w-full h-11 rounded-xl bg-slate-800 text-white font-semibold text-sm">Kapat</button>
        </div>
      </div>`;
    const el = document.createElement('div');
    el.innerHTML = modalHtml;
    document.body.appendChild(el.firstElementChild);
  } catch (err) { toast(err.message, 'error'); }
}

async function cancelOrder(id) {
  if (!confirm('Bu siparişi iptal etmek istediğinize emin misiniz?')) return;
  try {
    const res = await API.post(`/orders/${id}/cancel`);
    toast(res.message || 'Sipariş iptal edildi.');
    render(document.getElementById('app'));
  } catch (err) { toast(err.message, 'error'); }
}

async function requestReturn(id) {
  if (!confirm('Bu sipariş için iade talebi açmak istediğinize emin misiniz?')) return;
  try {
    const res = await API.post(`/orders/${id}/return-request`);
    toast(res.message || 'İade talebiniz alındı.');
    render(document.getElementById('app'));
  } catch (err) { toast(err.message, 'error'); }
}

// ---------- PROFILE ----------
async function renderProfile(app) {
  if (!API.getUser()) { openAuth('login', () => navigate('profile')); return; }
  const user = await API.get('/profile');

  app.innerHTML = `
    <div class="fade-in max-w-2xl mx-auto">
      <h1 class="text-2xl font-extrabold text-slate-900 mb-6">Profil Ayarları</h1>
      <div class="bg-white rounded-2xl border border-slate-200 p-6 mb-4">
        <h2 class="font-bold text-slate-900 mb-4">Bilgilerim</h2>
        <form id="profile-form" class="space-y-4">
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Ad Soyad</label>
            <input name="fullName" required value="${esc(user.fullName)}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          </div>
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">E-posta <span class="text-slate-400 font-normal">(değiştirilemez)</span></label>
            <input value="${esc(user.email)}" disabled class="w-full h-11 px-3 rounded-xl border border-slate-200 bg-slate-50 text-sm text-slate-500" />
          </div>
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Telefon</label>
            <input name="phone" value="${esc(user.phone || '')}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          </div>
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Teslimat Adresi</label>
            <textarea name="address" rows="3" class="w-full px-3 py-2 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500">${esc(user.address || '')}</textarea>
          </div>
          <button type="submit" class="h-11 px-6 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">Kaydet</button>
        </form>
      </div>
      <div class="bg-white rounded-2xl border border-slate-200 p-6">
        <h2 class="font-bold text-slate-900 mb-4">Şifre Değiştir</h2>
        <form id="password-form" class="space-y-4">
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Mevcut Şifre</label>
            <input name="currentPassword" type="password" required class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          </div>
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Yeni Şifre <span class="text-slate-400 font-normal">(en az 6 karakter)</span></label>
            <input name="newPassword" type="password" required minlength="6" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          </div>
          <button type="submit" class="h-11 px-6 rounded-xl bg-slate-800 hover:bg-slate-900 text-white font-semibold text-sm transition">Şifreyi Güncelle</button>
        </form>
      </div>
    </div>`;

  document.getElementById('profile-form').onsubmit = async (e) => {
    e.preventDefault();
    const fd = new FormData(e.target);
    try {
      await API.put('/profile', { fullName: fd.get('fullName'), phone: fd.get('phone') || null, address: fd.get('address') || null });
      const u = API.getUser();
      u.fullName = fd.get('fullName');
      localStorage.setItem('user', JSON.stringify(u));
      renderAuthArea();
      toast('Profiliniz güncellendi.');
    } catch (err) { toast(err.message, 'error'); }
  };

  document.getElementById('password-form').onsubmit = async (e) => {
    e.preventDefault();
    const fd = new FormData(e.target);
    try {
      const res = await API.post('/profile/change-password', { currentPassword: fd.get('currentPassword'), newPassword: fd.get('newPassword') });
      toast(res.message || 'Şifreniz güncellendi.');
      e.target.reset();
    } catch (err) { toast(err.message, 'error'); }
  };
}

// ---------- ADMIN ----------
let adminTab = 'products';

async function renderAdmin(app) {
  if (!API.getUser() || !API.isAdmin()) {
    app.innerHTML = `<div class="fade-in max-w-md mx-auto text-center py-20">
      <p class="text-4xl mb-3">🔒</p>
      <p class="font-semibold text-slate-700 mb-1">Bu alan sadece yöneticilere açıktır</p>
      <p class="text-sm text-slate-500">Lütfen yönetici hesabınızla giriş yapın.</p>
    </div>`;
    return;
  }
  app.innerHTML = `<div class="fade-in"><div class="h-12 w-72 rounded-xl skeleton mb-6"></div>${'<div class="h-64 rounded-2xl skeleton mb-4"></div>'}</div>`;

  const tabs = [
    ['products', 'Ürünler'], ['orders', 'Siparişler'], ['couriers', 'Kuryeler'], ['coupons', 'Kuponlar'], ['banners', 'Bannerlar'], ['categories', 'Kategoriler']
  ];
  app.innerHTML = `
    <div class="fade-in">
      <div class="flex flex-wrap items-center justify-between gap-3 mb-6">
        <h1 class="text-2xl font-extrabold text-slate-900">Yönetim Paneli</h1>
        <div id="admin-tabs" class="flex flex-wrap gap-1 bg-slate-100 rounded-xl p-1">
          ${tabs.map(([id, label]) => `<button onclick="setAdminTab('${id}')" data-tab="${id}" class="admin-tab px-4 py-2 rounded-lg text-sm font-semibold transition ${id === adminTab ? 'bg-white shadow text-brand-700' : 'text-slate-600 hover:text-slate-900'}">${label}</button>`).join('')}
        </div>
      </div>
      <div id="admin-stats" class="grid grid-cols-2 md:grid-cols-4 gap-3 mb-6"></div>
      <div id="admin-content"></div>
    </div>`;

  await loadAdminStats();
  await loadAdminTab();
}

function setAdminTab(tab) {
  adminTab = tab;
  document.querySelectorAll('.admin-tab').forEach(b => {
    const active = b.dataset.tab === tab;
    b.classList.toggle('bg-white', active);
    b.classList.toggle('shadow', active);
    b.classList.toggle('text-brand-700', active);
    b.classList.toggle('text-slate-600', !active);
  });
  loadAdminTab();
}

async function loadAdminStats() {
  const s = await API.get('/admin/stats');
  const stat = (label, value, color) => `
    <div class="bg-white rounded-2xl border border-slate-200 p-4">
      <p class="text-xs font-medium text-slate-500">${label}</p>
      <p class="text-2xl font-extrabold ${color} mt-1">${value}</p>
    </div>`;
  document.getElementById('admin-stats').innerHTML =
    stat('Aktif Ürün', s.productCount, 'text-slate-900') +
    stat('Sipariş', s.orderCount, 'text-slate-900') +
    stat('Bekleyen Sipariş', s.pendingOrderCount, s.pendingOrderCount > 0 ? 'text-blue-600' : 'text-slate-900') +
    stat('Toplam Ciro', money(s.totalRevenue), 'text-emerald-600');
  if (s.lowStockCount > 0) {
    document.getElementById('admin-stats').insertAdjacentHTML('beforeend',
      `<div class="col-span-2 md:col-span-4 bg-amber-50 border border-amber-200 rounded-2xl p-4">
        <p class="text-sm font-bold text-amber-800">⚠ Kritik stok uyarısı (${s.lowStockCount} ürün) — stoğu 5'in altında:</p>
        <p class="text-sm text-amber-700 mt-1">${s.lowStockProducts.map(p => `${esc(p.name)} (${p.stock})`).join(' · ')}</p>
      </div>`);
  }
}

async function loadAdminTab() {
  const el = document.getElementById('admin-content');
  el.innerHTML = '<div class="h-64 rounded-2xl skeleton"></div>';
  if (adminTab === 'products') await adminProducts(el);
  else if (adminTab === 'orders') await adminOrders(el);
  else if (adminTab === 'couriers') await adminCouriers(el);
  else if (adminTab === 'coupons') await adminCoupons(el);
  else if (adminTab === 'banners') await adminBanners(el);
  else if (adminTab === 'categories') await adminCategories(el);
}

// ----- admin: products -----
async function adminProducts(el) {
  const [result, cats] = await Promise.all([API.get('/products?page=1&pageSize=100'), API.get('/categories')]);
  window.__adminCats = cats;
  el.innerHTML = `
    <div class="flex justify-end mb-4">
      <button onclick="openProductForm()" class="h-10 px-5 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">+ Yeni Ürün</button>
    </div>
    <div class="bg-white rounded-2xl border border-slate-200 overflow-x-auto">
      <table class="w-full text-sm">
        <thead><tr class="border-b border-slate-200 text-left text-xs uppercase text-slate-500">
          <th class="px-4 py-3">Ürün</th><th class="px-4 py-3">Kategori</th>
          <th class="px-4 py-3">Fiyat (TL)</th><th class="px-4 py-3">Stok</th><th class="px-4 py-3">Vitrin</th><th class="px-4 py-3"></th>
        </tr></thead>
        <tbody>${result.items.map(p => `
          <tr class="border-b border-slate-100 hover:bg-slate-50">
            <td class="px-4 py-3">
              <div class="flex items-center gap-3">
                <img src="${esc(coverUrl(p))}" class="w-10 h-10 rounded-lg object-cover bg-slate-100" />
                <span class="font-semibold text-slate-800">${esc(p.name)}</span>
                ${p.isActive ? '' : '<span class="px-1.5 py-0.5 rounded bg-slate-200 text-slate-600 text-[10px] font-bold">PASİF</span>'}
              </div>
            </td>
            <td class="px-4 py-3 text-slate-600">${esc(p.categoryName)}</td>
            <td class="px-4 py-3"><input type="number" step="0.01" min="0" value="${p.price}" onchange="quickUpdate('${p.id}')" id="price-${p.id}" class="w-24 h-9 px-2 rounded-lg border border-slate-300 text-sm" /></td>
            <td class="px-4 py-3"><input type="number" min="0" value="${p.stock}" onchange="quickUpdate('${p.id}')" id="stock-${p.id}" class="w-20 h-9 px-2 rounded-lg border border-slate-300 text-sm ${p.stock < 5 ? 'border-red-300 bg-red-50 text-red-700 font-bold' : ''}" /></td>
            <td class="px-4 py-3">${p.isFeatured ? '<span class="text-amber-500">★</span>' : ''}</td>
            <td class="px-4 py-3">
              <div class="flex gap-1.5 justify-end">
                <button onclick="openProductForm('${p.id}')" class="h-8 px-3 rounded-lg border border-slate-300 text-xs font-semibold hover:bg-slate-50">Düzenle</button>
                <button onclick="deleteProduct('${p.id}')" class="h-8 px-3 rounded-lg bg-red-50 text-red-600 border border-red-200 text-xs font-semibold hover:bg-red-100">Sil</button>
              </div>
            </td>
          </tr>`).join('')}</tbody>
      </table>
    </div>`;
}

async function quickUpdate(id) {
  const price = parseFloat(document.getElementById(`price-${id}`).value);
  const stock = parseInt(document.getElementById(`stock-${id}`).value);
  try {
    await API.patch(`/products/${id}/quick-update`, { price, stock });
    toast('Fiyat ve stok güncellendi.');
    if (stock < 5) document.getElementById(`stock-${id}`).classList.add('border-red-300', 'bg-red-50', 'text-red-700', 'font-bold');
  } catch (err) { toast(err.message, 'error'); }
}

function openProductForm(id = null) {
  const p = id ? null : null; // fetch below
  const cats = window.__adminCats || [];
  const doOpen = (product) => {
    const modal = document.createElement('div');
    modal.id = 'product-modal';
    modal.className = 'fixed inset-0 z-[60] modal-bg flex items-center justify-center p-4 overflow-y-auto';
    modal.innerHTML = `
      <div class="bg-white rounded-2xl shadow-2xl w-full max-w-2xl fade-in my-8 p-6">
        <div class="flex items-center justify-between mb-4">
          <h2 class="font-bold text-lg text-slate-900">${product ? 'Ürünü Düzenle' : 'Yeni Ürün'}</h2>
          <button onclick="document.getElementById('product-modal').remove()" class="p-2 rounded-lg hover:bg-slate-100 text-slate-500">✕</button>
        </div>
        <form id="product-form" class="space-y-4">
          <div class="grid md:grid-cols-2 gap-4">
            <div class="md:col-span-2">
              <label class="block text-sm font-medium text-slate-700 mb-1">Ürün Adı *</label>
              <input name="name" required value="${esc(product?.name || '')}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
            </div>
            <div class="md:col-span-2">
              <label class="block text-sm font-medium text-slate-700 mb-1">Açıklama</label>
              <textarea name="description" rows="3" class="w-full px-3 py-2 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500">${esc(product?.description || '')}</textarea>
            </div>
            <div>
              <label class="block text-sm font-medium text-slate-700 mb-1">Fiyat (TL) *</label>
              <input name="price" type="number" step="0.01" min="0" required value="${product?.price ?? ''}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
            </div>
            <div>
              <label class="block text-sm font-medium text-slate-700 mb-1">Stok *</label>
              <input name="stock" type="number" min="0" required value="${product?.stock ?? ''}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
            </div>
            <div>
              <label class="block text-sm font-medium text-slate-700 mb-1">Kategori *</label>
              <select name="categoryId" required class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500">
                ${cats.map(c => `<option value="${c.id}" ${product?.categoryId === c.id ? 'selected' : ''}>${esc(c.name)}</option>`).join('')}
              </select>
            </div>
            <div class="flex items-end gap-4 pb-1">
              <label class="flex items-center gap-2 text-sm cursor-pointer"><input name="isFeatured" type="checkbox" class="w-4 h-4 accent-brand-600" ${product?.isFeatured ? 'checked' : ''} /> Vitrinde öne çıkar</label>
              <label class="flex items-center gap-2 text-sm cursor-pointer"><input name="isActive" type="checkbox" class="w-4 h-4 accent-brand-600" ${product ? (product.isActive ? 'checked' : '') : 'checked'} /> Satışta</label>
            </div>
          </div>
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Ürün Fotoğrafları</label>
            <div id="img-rows" class="space-y-2"></div>
            <button type="button" onclick="addImageRow()" class="mt-2 h-9 px-4 rounded-lg border border-dashed border-slate-400 text-slate-600 text-sm font-medium hover:bg-slate-50">+ Fotoğraf Ekle</button>
            <p class="text-xs text-slate-500 mt-1">Kapak olarak seçilen fotoğraf vitrinde gösterilir.</p>
          </div>
          <div id="product-form-error" class="hidden text-sm text-red-700 bg-red-50 border border-red-200 rounded-lg px-3 py-2"></div>
          <div class="flex gap-2 pt-2">
            <button type="submit" class="flex-1 h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">${product ? 'Değişiklikleri Kaydet' : 'Ürünü Ekle'}</button>
            <button type="button" onclick="document.getElementById('product-modal').remove()" class="h-11 px-6 rounded-xl border border-slate-300 font-semibold text-sm">Vazgeç</button>
          </div>
        </form>
      </div>`;
    document.body.appendChild(modal);

    const rows = Array.isArray(product?.images) ? product.images : [];
    rows.forEach(img => addImageRow(img.url, img.isCover));
    if (rows.length === 0) addImageRow('', true);

    modal.querySelector('#product-form').onsubmit = async (e) => {
      e.preventDefault();
      const fd = new FormData(e.target);
      const images = [];
      for (const [idx, row] of [...modal.querySelectorAll('.img-row')].entries()) {
        let url = row.querySelector('.img-url').value.trim();
        const file = row.querySelector('.img-file').files[0];
        if (file) { try { url = await resizeImageFile(file); } catch (err) { toast(err.message, 'error'); return; } }
        if (url) images.push({ url, isCover: row.querySelector('.img-cover').checked, sortOrder: idx });
      }
      if (images.length === 0) {
        const err = modal.querySelector('#product-form-error');
        err.textContent = 'En az bir fotoğraf seçin.';
        err.classList.remove('hidden');
        return;
      }
      const payload = {
        name: fd.get('name'), description: fd.get('description'),
        price: parseFloat(fd.get('price')), stock: parseInt(fd.get('stock')),
        categoryId: fd.get('categoryId'), isFeatured: fd.get('isFeatured') === 'on',
        images
      };
      try {
        if (product) {
          payload.isActive = fd.get('isActive') === 'on';
          await API.put(`/products/${product.id}`, payload);
          toast('Ürün güncellendi.');
        } else {
          await API.post('/products', payload);
          toast('Ürün eklendi.');
        }
        modal.remove();
        loadAdminTab();
      } catch (err) {
        const errEl = modal.querySelector('#product-form-error');
        errEl.textContent = err.message;
        errEl.classList.remove('hidden');
      }
    };
  };

  if (id) API.get(`/products/${id}`).then(doOpen);
  else doOpen(null);
}

function addImageRow(url = '', isCover = false) {
  const rows = document.getElementById('img-rows');
  const div = document.createElement('div');
  div.className = 'img-row flex items-center gap-2 flex-wrap';
  div.innerHTML = `
    <div class="flex-1 min-w-0"><input type="file" accept="image/*" multiple class="img-file w-full text-sm" />
    <input type="hidden" class="img-url" value="${esc(url)}" />
    <img class="img-preview ${url ? '' : 'hidden'} mt-2 w-20 h-20 object-cover rounded-lg" src="${esc(url)}" /></div>
    <label class="flex items-center gap-1.5 text-xs font-medium text-slate-600 whitespace-nowrap cursor-pointer"><input type="radio" name="cover-select" class="img-cover accent-brand-600" ${isCover ? 'checked' : ''} /> Kapak</label>
    <button type="button" onclick="this.closest('.img-row').remove()" class="w-9 h-9 rounded-lg bg-red-50 text-red-500 hover:bg-red-100 text-sm font-bold">✕</button>`;
  rows.appendChild(div);
  div.querySelector('.img-file').addEventListener('change', async e => {
    const files = [...e.target.files]; if (!files.length) return;
    for (const [index, file] of files.entries()) {
      try {
        const data = await resizeImageFile(file);
        const target = index === 0 ? div : (addImageRow(), rows.lastElementChild);
        target.querySelector('.img-url').value = data;
        const preview = target.querySelector('.img-preview'); preview.src = data; preview.classList.remove('hidden');
      } catch (err) { toast(err.message, 'error'); }
    }
  });
}

async function deleteProduct(id) {
  if (!confirm('Bu ürünü silmek istediğinize emin misiniz?')) return;
  try {
    await API.del(`/products/${id}`);
    toast('Ürün silindi.');
    loadAdminTab();
  } catch (err) { toast(err.message, 'error'); }
}

// ----- admin: orders -----
async function adminOrders(el) {
  const orders = await API.get('/orders/admin/all');
  const statusFilters = [['', 'Tümü'], ['preparing', 'Hazırlanıyor'], ['shipped', 'Kargoda'], ['delivered', 'Teslim'], ['cancelled', 'İptal'], ['return_requested', 'İade']];
  window.__adminOrders = orders;

  el.innerHTML = `
    <div class="flex flex-wrap gap-2 mb-4">
      ${statusFilters.map(([v, l]) => `<button onclick="filterAdminOrders('${v}')" data-st="${v}" class="ordf px-4 py-2 rounded-xl text-sm font-semibold transition ${v === '' ? 'bg-slate-900 text-white' : 'bg-white border border-slate-300 text-slate-600 hover:bg-slate-50'}">${l}</button>`).join('')}
    </div>
    <div id="admin-orders-list"></div>`;
  renderAdminOrders(orders);
}

function filterAdminOrders(status) {
  document.querySelectorAll('.ordf').forEach(b => {
    const active = b.dataset.st === status;
    b.className = `ordf px-4 py-2 rounded-xl text-sm font-semibold transition ${active ? 'bg-slate-900 text-white' : 'bg-white border border-slate-300 text-slate-600 hover:bg-slate-50'}`;
  });
  renderAdminOrders(status ? window.__adminOrders.filter(o => o.status === status) : window.__adminOrders);
}

function renderAdminOrders(orders) {
  const el = document.getElementById('admin-orders-list');
  if (orders.length === 0) { el.innerHTML = '<p class="text-sm text-slate-500 text-center py-10">Bu filtrede sipariş yok.</p>'; return; }
  el.innerHTML = orders.map(o => `
    <div class="bg-white rounded-2xl border border-slate-200 p-5 mb-3">
      <div class="flex flex-wrap items-center justify-between gap-2">
        <div>
          <p class="font-bold text-slate-900">#${o.id.slice(0, 8).toUpperCase()} <span class="text-sm font-medium text-slate-500">— ${esc(o.customerName)}</span></p>
          <p class="text-xs text-slate-500">${esc(o.customerEmail)} · ${new Date(o.createdAt).toLocaleDateString('tr-TR')} · ${money(o.total)}${o.discount > 0 ? ` (−${money(o.discount)})` : ''}</p>
        </div>
        <div class="flex items-center gap-2">
          <span class="px-3 py-1.5 rounded-full text-xs font-bold ${statusColor(o.status)}">${statusLabel(o.status)}</span>
          ${['cancelled', 'return_requested'].includes(o.status) ? '' : `
            <select onchange="updateOrderStatus('${o.id}', this.value)" class="h-9 px-2 rounded-lg border border-slate-300 text-sm bg-white">
              <option value="">Durum güncelle...</option>
              ${o.status !== 'delivered' ? `<option value="preparing">Hazırlanıyor</option>` : ''}
              
              <option value="delivered">Teslim Edildi</option>
              ${o.status === 'return_requested' ? '' : '<option value="cancelled">İptal Edildi</option>'}
            </select>`}
          <button onclick="viewAdminOrder('${o.id}')" class="h-9 px-3 rounded-lg border border-slate-300 text-xs">Detay</button>
          ${['cancelled', 'delivered'].includes(o.status) ? `<button onclick="deleteOrderHistory('${o.id}')" class="h-9 px-3 rounded-lg bg-red-50 text-red-700 border border-red-200 text-xs">Sil</button>` : ''}
          ${['preparing','shipped'].includes(o.status) ? `<button onclick="openShipModal('${o.id}')" class="h-9 px-3 rounded-lg bg-brand-600 text-white text-xs">${o.status === 'shipped' ? 'Kargo Bilgisini Düzenle' : 'Kargoya Ver'}</button>` : ''}
        </div>
      </div>
      <div class="mt-2 text-sm text-slate-600">${o.items.map(i => `${esc(i.productName)} × ${i.quantity}`).join(' · ')}</div>
      <div class="mt-3 grid sm:grid-cols-2 gap-2 text-xs text-slate-500"><p><b>Teslimat:</b> ${esc(o.shippingName || o.customerName)} · ${esc(o.shippingPhone || 'Telefon girilmemiş')}</p><p><b>Adres:</b> ${esc(o.shippingAddress)}</p><p><b>Kurye:</b> ${esc(o.courierName || 'Atanmadı')}</p><p><b>Kargo:</b> ${esc(o.trackingCompany || '-')} · ${esc(o.trackingNumber || '-')}</p>${o.deliveryNote ? `<p class="sm:col-span-2"><b>Teslimat notu:</b> ${esc(o.deliveryNote)}</p>` : ''}</div>
      ${o.status === 'return_requested' ? '<p class="mt-2 text-sm text-purple-700 font-medium">Bu sipariş için iade talebi var. Teslim edildi olarak işaretleyebilir veya iptal edip stoğa geri ekleyebilirsiniz (İptal seçeneği stoğu geri ekler).</p>' : ''}
    </div>`).join('');
}

async function deleteOrderHistory(id) {
  const order = window.__adminOrders?.find(o => o.id === id);
  if (!order || !['cancelled', 'delivered'].includes(order.status)) {
    toast('Yalnızca teslim edilmiş veya iptal edilmiş siparişler silinebilir.', 'error');
    return;
  }
  if (!confirm(`#${id.slice(0, 8).toUpperCase()} numaralı ${statusLabel(order.status).toLocaleLowerCase('tr-TR')} siparişi kalıcı olarak silmek istediğinize emin misiniz? Bu işlem geri alınamaz.`)) return;
  try {
    await API.del(`/orders/admin/${id}`);
    toast('Sipariş silindi.');
    await loadAdminTab();
  } catch (err) {
    toast(err.message, 'error');
  }
}

async function updateOrderStatus(id, status) {
  if (!status) return;
  try { await API.patch(`/orders/admin/${id}/status`, { status, trackingCompany: null, trackingNumber: null }); toast('Sipariş durumu güncellendi.'); loadAdminTab(); }
  catch (err) { toast(err.message, 'error'); loadAdminTab(); }
}

async function viewAdminOrder(id) {
  try { const o=await API.get(`/orders/${id}`); const modal=document.createElement('div'); modal.className='fixed inset-0 z-[80] modal-bg flex items-center justify-center p-4';
    modal.innerHTML=`<div class="bg-white rounded-2xl p-6 w-full max-w-xl max-h-[85vh] overflow-y-auto"><div class="flex justify-between mb-4"><h3 class="font-bold text-lg">Sipariş #${o.id.slice(0,8).toUpperCase()}</h3><button onclick="this.closest('.fixed').remove()">✕</button></div><div class="text-sm space-y-2"><p><b>Alıcı:</b> ${esc(o.shippingName||o.customerName)}</p><p><b>Telefon:</b> ${esc(o.shippingPhone||'Telefon girilmemiş')}</p><p><b>Adres:</b> ${esc(o.shippingAddress)}</p><p><b>Kurye:</b> ${esc(o.courierName||'Atanmadı')}</p><p><b>Kargo firması:</b> ${esc(o.trackingCompany||'-')}</p><p><b>Takip numarası:</b> ${esc(o.trackingNumber||'-')}</p><p><b>Teslimat notu:</b> ${esc(o.deliveryNote||'-')}</p><p><b>Durum:</b> ${statusLabel(o.status)}</p><p><b>Kargoya verildi:</b> ${o.shippedAt?new Date(o.shippedAt).toLocaleString('tr-TR'):'-'}</p><p><b>Teslim edildi:</b> ${o.deliveredAt?new Date(o.deliveredAt).toLocaleString('tr-TR'):'-'}</p><p><b>Müşteri:</b> ${esc(o.customerName)} · ${esc(o.customerEmail)}</p><hr/><p><b>Ürünler:</b></p>${o.items.map(i=>`<p>${esc(i.productName)} × ${i.quantity} — ${money(i.lineTotal)}</p>`).join('')}<p class="font-bold">Toplam: ${money(o.total)}</p></div><button onclick="this.closest('.fixed').remove()" class="mt-5 w-full p-2 bg-slate-900 text-white rounded-lg">Kapat</button></div>`; document.body.appendChild(modal);
  } catch(err) { toast(err.message,'error'); }
}

async function openShipModal(id) {
  const existing=window.__adminOrders?.find(o=>o.id===id);
  let couriers=[]; try { couriers=await API.get('/couriers/admin/all'); } catch(err) { return toast(err.message,'error'); }
  const modal=document.createElement('div'); modal.className='fixed inset-0 z-[80] modal-bg flex items-center justify-center p-4';
  modal.innerHTML=`<div class="bg-white rounded-2xl p-6 w-full max-w-lg"><h3 class="text-lg font-bold mb-4">Kargo bilgileri</h3><form class="space-y-3"><label class="block text-sm">Kurye (isteğe bağlı)<select name="courierId" class="w-full mt-1 border rounded-lg p-2"><option value="">Kurye seçilmedi</option>${couriers.filter(c=>c.isActive).map(c=>`<option value="${c.id}" ${existing?.courierName===c.fullName?'selected':''}>${esc(c.fullName)}</option>`).join('')}</select></label><label class="block text-sm">Kargo firması<input name="trackingCompany" value="${esc(existing?.trackingCompany||'')}" class="w-full mt-1 border rounded-lg p-2" /></label><label class="block text-sm">Takip numarası<input name="trackingNumber" value="${esc(existing?.trackingNumber||'')}" class="w-full mt-1 border rounded-lg p-2" /></label><label class="block text-sm">Teslimat notu<textarea name="deliveryNote" maxlength="1000" class="w-full mt-1 border rounded-lg p-2">${esc(existing?.deliveryNote||'')}</textarea></label><div class="flex justify-end gap-2"><button type="button" onclick="this.closest('.fixed').remove()" class="px-4 py-2 bg-slate-100 rounded-lg">Vazgeç</button><button class="px-4 py-2 bg-brand-600 text-white rounded-lg">Kaydet</button></div></form></div>`;
  document.body.appendChild(modal); modal.querySelector('form').onsubmit=async e=>{e.preventDefault();const f=new FormData(e.currentTarget);try{await API.patch(`/orders/admin/${id}/ship`,{courierId:f.get('courierId')||null,trackingCompany:f.get('trackingCompany'),trackingNumber:f.get('trackingNumber'),deliveryNote:f.get('deliveryNote')});modal.remove();toast('Kargo bilgileri kaydedildi.');loadAdminTab();}catch(err){toast(err.message,'error');}};
}

async function adminCouriers(el) {
 const rows=await API.get('/couriers/admin/all'); window.__couriers=rows;
 el.innerHTML=`<div class="flex justify-end mb-4"><button onclick="openCourierForm()" class="px-4 py-2 rounded-xl bg-brand-600 text-white">+ Kurye Ekle</button></div><div class="bg-white border rounded-2xl divide-y">${rows.map(c=>`<div class="p-4 flex justify-between"><div><b>${esc(c.fullName)}</b><p class="text-sm text-slate-500">${esc(c.email)} · ${c.isActive?'Aktif':'Pasif'}</p></div><div><button onclick="openCourierForm('${c.id}')" class="text-brand-700 mr-3">Düzenle</button><button onclick="deleteCourier('${c.id}')" class="text-red-600">Sil</button></div></div>`).join('')||'<p class="p-5">Kurye bulunmuyor.</p>'}</div>`;
}
async function openCourierForm(id=null){const c=window.__couriers?.find(x=>x.id===id);const m=document.createElement('div');m.className='fixed inset-0 z-[80] modal-bg flex items-center justify-center p-4';m.innerHTML=`<div class="bg-white rounded-2xl p-6 w-full max-w-md"><h3 class="font-bold mb-4">${c?'Kurye Düzenle':'Kurye Ekle'}</h3><form class="space-y-3"><input name="fullName" required placeholder="Ad soyad" value="${esc(c?.fullName||'')}" class="w-full border rounded-lg p-2"><input name="email" required placeholder="E-posta / kullanıcı adı" value="${esc(c?.email||'')}" class="w-full border rounded-lg p-2"><input name="password" type="password" minlength="6" ${c?'':'required'} placeholder="${c?'Yeni şifre (boş bırakılabilir)':'Şifre'}" class="w-full border rounded-lg p-2"><label><input type="checkbox" name="isActive" ${c?.isActive===false?'':'checked'}> Aktif</label><div class="flex justify-end gap-2"><button type="button" onclick="this.closest('.fixed').remove()">Vazgeç</button><button class="px-4 py-2 bg-brand-600 text-white rounded-lg">Kaydet</button></div></form></div>`;document.body.appendChild(m);m.querySelector('form').onsubmit=async e=>{e.preventDefault();const f=new FormData(e.currentTarget);const d={fullName:f.get('fullName'),email:f.get('email'),password:f.get('password')||null,isActive:f.get('isActive')==='on'};try{if(c)await API.put(`/couriers/${id}`,d);else await API.post('/couriers',d);m.remove();toast('Kurye kaydedildi.');loadAdminTab();}catch(err){toast(err.message,'error');}};}
async function deleteCourier(id){if(!confirm('Kuryeyi silmek istediğinize emin misiniz?'))return;try{await API.del(`/couriers/${id}`);toast('Kurye silindi.');loadAdminTab();}catch(err){toast(err.message,'error');}}

async function renderCourier(app){const user=API.getUser();if(!user||user.role!=='courier'){app.innerHTML=`<div class="max-w-md mx-auto bg-white border rounded-2xl p-6"><h1 class="text-xl font-bold mb-4">Kurye Girişi</h1><form id="courier-login" class="space-y-3"><input name="email" required placeholder="E-posta / kullanıcı adı" class="w-full border rounded-xl p-3"><input name="password" type="password" required placeholder="Şifre" class="w-full border rounded-xl p-3"><button class="w-full p-3 rounded-xl bg-brand-600 text-white">Giriş Yap</button></form></div>`;document.getElementById('courier-login').onsubmit=async e=>{e.preventDefault();const f=new FormData(e.currentTarget);try{const a=await API.post('/auth/courier-login',{email:f.get('email'),password:f.get('password')});localStorage.setItem('token',a.accessToken);localStorage.setItem('refreshToken',a.refreshToken);localStorage.setItem('user',JSON.stringify(a.user));location.reload();}catch(err){toast(err.message,'error');}};return;}let orders=[];try{orders=await API.get('/courier/orders');}catch(err){app.innerHTML=esc(err.message);return;}app.innerHTML=`<div><div class="flex justify-between mb-5"><h1 class="text-2xl font-bold">Teslimatlarım</h1><button onclick="logout()" class="px-3 py-2 bg-slate-100 rounded-lg">Çıkış</button></div>${orders.map(o=>`<div class="bg-white border rounded-2xl p-5 mb-3"><b>#${esc(o.orderNumber)} · ${esc(o.recipientName)}</b><p class="text-sm mt-2">${esc(o.phone)}</p><p class="text-sm mt-1">${esc(o.shippingAddress)}</p>${o.trackingCompany||o.trackingNumber?`<p class="text-xs text-slate-500 mt-2">Kargo: ${esc(o.trackingCompany||'-')} · Takip: ${esc(o.trackingNumber||'-')}</p>`:''}${o.deliveryNote?`<p class="text-sm mt-2">Not: ${esc(o.deliveryNote)}</p>`:''}<button onclick="deliverCourierOrder('${o.id}')" class="mt-4 px-4 py-2 bg-emerald-600 text-white rounded-lg">Teslim Edildi</button></div>`).join('')||'<p>Atanmış teslimat yok.</p>'}</div>`;}
async function deliverCourierOrder(id){if(!confirm('Siparişin teslim edildiğini onaylıyor musunuz?'))return;try{await API.patch(`/courier/orders/${id}/deliver`,{});toast('Sipariş teslim edildi.');renderCourier(document.getElementById('app'));}catch(err){toast(err.message,'error');}}


// ----- admin: coupons -----
async function adminCoupons(el) {
  const coupons = await API.get('/coupons/admin/all');
  el.innerHTML = `
    <div class="flex justify-end mb-4">
      <button onclick="openCouponForm()" class="h-10 px-5 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">+ Yeni Kupon</button>
    </div>
    <div class="grid md:grid-cols-2 lg:grid-cols-3 gap-4">
      ${coupons.length === 0 ? '<p class="text-sm text-slate-500 col-span-full text-center py-10">Henüz kupon yok.</p>' : coupons.map(c => `
        <div class="bg-white rounded-2xl border border-slate-200 p-5 ${c.isActive ? '' : 'opacity-60'}">
          <div class="flex items-center justify-between">
            <span class="font-mono font-extrabold text-lg text-brand-700">${esc(c.code)}</span>
            <span class="px-2 py-1 rounded-lg text-[11px] font-bold ${c.isActive ? 'bg-emerald-100 text-emerald-700' : 'bg-slate-200 text-slate-600'}">${c.isActive ? 'Aktif' : 'Pasif'}</span>
          </div>
          <p class="mt-2 text-sm text-slate-700 font-semibold">${c.discountType === 'Percentage' ? `%${c.value} indirim` : `${money(c.value)} indirim`}</p>
          <p class="text-xs text-slate-500 mt-1">Kategori: ${esc(c.categoryName || 'Tüm sepet')}</p>
          <p class="text-xs text-slate-500 mt-1">Min. sepet: ${money(c.minCartTotal)}</p>
          <p class="text-xs text-slate-500">${c.expiresAt ? `Son gün: ${new Date(c.expiresAt).toLocaleDateString('tr-TR')}` : 'Süresiz'}</p>
          <div class="flex gap-2 mt-4">
            <button onclick="openCouponForm('${c.id}')" class="flex-1 h-9 rounded-lg border border-slate-300 text-xs font-semibold hover:bg-slate-50">Düzenle</button>
            <button onclick="toggleCoupon('${c.id}')" class="flex-1 h-9 rounded-lg border border-slate-300 text-xs font-semibold hover:bg-slate-50">${c.isActive ? 'Pasifleştir' : 'Aktifleştir'}</button>
            <button onclick="deleteCoupon('${c.id}')" class="h-9 px-3 rounded-lg bg-red-50 text-red-600 border border-red-200 text-xs font-semibold hover:bg-red-100">Sil</button>
          </div>
        </div>`).join('')}
    </div>`;
  window.__adminCoupons = coupons;
}

async function openCouponForm(id = null) {
  const c = id ? (window.__adminCoupons || []).find(x => x.id === id) : null;
  const categories = await API.get("/categories");
  const modal = document.createElement('div');
  modal.id = 'coupon-modal';
  modal.className = 'fixed inset-0 z-[60] modal-bg flex items-center justify-center p-4';
  modal.innerHTML = `
    <div class="bg-white rounded-2xl shadow-2xl w-full max-w-md fade-in p-6">
      <div class="flex items-center justify-between mb-4">
        <h2 class="font-bold text-lg text-slate-900">${c ? 'Kuponu Düzenle' : 'Yeni Kupon'}</h2>
        <button onclick="document.getElementById('coupon-modal').remove()" class="p-2 rounded-lg hover:bg-slate-100 text-slate-500">✕</button>
      </div>
      <form id="coupon-form" class="space-y-4">
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Kod *</label>
          <input name="code" required value="${esc(c?.code || '')}" placeholder="YAZ2026" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm uppercase font-mono outline-none focus:ring-2 focus:ring-brand-500" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Tür *</label>
            <select name="discountType" class="w-full h-11 px-2 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500">
              <option value="Percentage" ${c?.discountType === 'Percentage' ? 'selected' : ''}>Yüzde (%)</option>
              <option value="Fixed" ${c?.discountType === 'Fixed' ? 'selected' : ''}>Sabit (TL)</option>
            </select>
          </div>
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Değer *</label>
            <input name="value" type="number" step="0.01" min="0.01" required value="${c?.value ?? ''}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          </div>
        </div>
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Kategori (opsiyonel)</label>
          <select name="categoryId" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm"><option value="">Tüm sepet</option>${categories.map(x => `<option value="${x.id}" ${c?.categoryId === x.id ? 'selected' : ''}>${esc(x.name)}</option>`).join('')}</select>
        </div>
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Minimum Sepet / Kategori Tutarı (TL)</label>
          <input name="minCartTotal" type="number" step="0.01" min="0" value="${c?.minCartTotal ?? 0}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
        </div>
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Son Kullanma Tarihi <span class="text-slate-400 font-normal">(isteğe bağlı)</span></label>
          <input name="expiresAt" type="date" value="${c?.expiresAt ? c.expiresAt.slice(0, 10) : ''}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
        </div>
        <label class="flex items-center gap-2 text-sm cursor-pointer"><input name="isActive" type="checkbox" class="w-4 h-4 accent-brand-600" ${c ? (c.isActive ? 'checked' : '') : 'checked'} /> Aktif</label>
        <div id="coupon-form-error" class="hidden text-sm text-red-700 bg-red-50 border border-red-200 rounded-lg px-3 py-2"></div>
        <button type="submit" class="w-full h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">${c ? 'Kaydet' : 'Kupon Oluştur'}</button>
      </form>
    </div>`;
  document.body.appendChild(modal);
  modal.querySelector('#coupon-form').onsubmit = async (e) => {
    e.preventDefault();
    const fd = new FormData(e.target);
    const payload = {
      code: fd.get('code'), discountType: fd.get('discountType'),
      value: parseFloat(fd.get('value')), minCartTotal: parseFloat(fd.get('minCartTotal') || 0),
      expiresAt: fd.get('expiresAt') || null, isActive: fd.get('isActive') === 'on', categoryId: fd.get('categoryId') || null
    };
    try {
      if (c) { await API.put(`/coupons/admin/${c.id}`, payload); toast('Kupon güncellendi.'); }
      else { await API.post('/coupons/admin', payload); toast('Kupon oluşturuldu.'); }
      modal.remove();
      loadAdminTab();
    } catch (err) {
      const errEl = modal.querySelector('#coupon-form-error');
      errEl.textContent = err.message; errEl.classList.remove('hidden');
    }
  };
}

async function toggleCoupon(id) {
  const c = (window.__adminCoupons || []).find(x => x.id === id);
  if (!c) return;
  try {
    await API.put(`/coupons/admin/${id}`, {
      code: c.code, discountType: c.discountType, value: c.value,
      minCartTotal: c.minCartTotal, expiresAt: c.expiresAt, isActive: !c.isActive
    });
    toast(c.isActive ? 'Kupon pasifleştirildi.' : 'Kupon aktifleştirildi.');
    loadAdminTab();
  } catch (err) { toast(err.message, 'error'); }
}

async function deleteCoupon(id) {
  if (!confirm('Bu kuponu silmek istediğinize emin misiniz?')) return;
  try {
    await API.del(`/coupons/admin/${id}`);
    toast('Kupon silindi.');
    loadAdminTab();
  } catch (err) { toast(err.message, 'error'); }
}

// ----- admin: banners -----
async function adminBanners(el) {
  const banners = await API.get('/banners/admin/all');
  window.__adminBanners = banners;
  el.innerHTML = `
    <div class="flex justify-end mb-4">
      <button onclick="openBannerForm()" class="h-10 px-5 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">+ Yeni Banner</button>
    </div>
    <div class="grid md:grid-cols-2 gap-4">
      ${banners.length === 0 ? '<p class="text-sm text-slate-500 col-span-full text-center py-10">Henüz banner yok.</p>' : banners.map(b => `
        <div class="bg-white rounded-2xl border border-slate-200 overflow-hidden ${b.isActive ? '' : 'opacity-60'}">
          <div class="relative h-36">
            <img src="${esc(b.imageUrl)}" class="w-full h-full object-cover" />
            <span class="absolute top-2 right-2 px-2 py-1 rounded-lg text-[11px] font-bold ${b.isActive ? 'bg-emerald-100 text-emerald-700' : 'bg-slate-200 text-slate-600'}">${b.isActive ? 'Aktif' : 'Pasif'}</span>
          </div>
          <div class="p-4">
            <p class="font-bold text-slate-900">${esc(b.title)}</p>
            ${b.subtitle ? `<p class="text-sm text-slate-500 mt-0.5">${esc(b.subtitle)}</p>` : ''}
            <div class="flex gap-2 mt-3">
              <button onclick="openBannerForm('${b.id}')" class="flex-1 h-9 rounded-lg border border-slate-300 text-xs font-semibold hover:bg-slate-50">Düzenle</button>
              <button onclick="toggleBanner('${b.id}')" class="flex-1 h-9 rounded-lg border border-slate-300 text-xs font-semibold hover:bg-slate-50">${b.isActive ? 'Pasifleştir' : 'Aktifleştir'}</button>
              <button onclick="deleteBanner('${b.id}')" class="h-9 px-3 rounded-lg bg-red-50 text-red-600 border border-red-200 text-xs font-semibold hover:bg-red-100">Sil</button>
            </div>
          </div>
        </div>`).join('')}
    </div>`;
}

function openBannerForm(id = null) {
  const b = id ? (window.__adminBanners || []).find(x => x.id === id) : null;
  const modal = document.createElement('div');
  modal.id = 'banner-modal';
  modal.className = 'fixed inset-0 z-[60] modal-bg flex items-center justify-center p-4';
  modal.innerHTML = `
    <div class="bg-white rounded-2xl shadow-2xl w-full max-w-md fade-in p-6">
      <div class="flex items-center justify-between mb-4">
        <h2 class="font-bold text-lg text-slate-900">${b ? 'Bannerı Düzenle' : 'Yeni Banner'}</h2>
        <button onclick="document.getElementById('banner-modal').remove()" class="p-2 rounded-lg hover:bg-slate-100 text-slate-500">✕</button>
      </div>
      <form id="banner-form" class="space-y-4">
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Başlık *</label>
          <input name="title" required value="${esc(b?.title || '')}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
        </div>
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Alt Başlık</label>
          <input name="subtitle" value="${esc(b?.subtitle || '')}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
        </div>
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Görsel *</label>
          <input name="imageFile" type="file" accept="image/*" class="w-full text-sm" />
          <input name="imageUrl" type="hidden" value="${esc(b?.imageUrl || '')}" />
          <img id="banner-preview" src="${esc(b?.imageUrl || '')}" class="${b?.imageUrl ? '' : 'hidden'} mt-2 w-full h-28 object-cover rounded-lg" />
        </div>
        <div>
          <label class="block text-sm font-medium text-slate-700 mb-1">Bağlantı (isteğe bağlı)</label>
          <input name="linkUrl" value="${esc(b?.linkUrl || '')}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
        </div>
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label class="block text-sm font-medium text-slate-700 mb-1">Sıra</label>
            <input name="sortOrder" type="number" value="${b?.sortOrder ?? 0}" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          </div>
          <label class="flex items-end pb-3 gap-2 text-sm cursor-pointer"><input name="isActive" type="checkbox" class="w-4 h-4 accent-brand-600" ${b ? (b.isActive ? 'checked' : '') : 'checked'} /> Aktif</label>
        </div>
        <div id="banner-form-error" class="hidden text-sm text-red-700 bg-red-50 border border-red-200 rounded-lg px-3 py-2"></div>
        <button type="submit" class="w-full h-11 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm transition">${b ? 'Kaydet' : 'Banner Ekle'}</button>
      </form>
    </div>`;
  document.body.appendChild(modal);
  modal.querySelector('[name=imageFile]').addEventListener('change', async e => { const file = e.target.files[0]; if (!file) return; try { const data = await resizeImageFile(file); const preview = modal.querySelector('#banner-preview'); preview.src = data; preview.classList.remove('hidden'); } catch (err) { e.target.value = ''; toast(err.message, 'error'); } });
  modal.querySelector('#banner-form').onsubmit = async (e) => {
    e.preventDefault();
    const fd = new FormData(e.target);
    const imageFile = modal.querySelector('[name=imageFile]').files[0];
    let imageUrl = fd.get('imageUrl');
    if (imageFile) { try { imageUrl = await resizeImageFile(imageFile); } catch (err) { toast(err.message, 'error'); return; } }
    if (!imageUrl) { toast('Lütfen bir görsel seçin.', 'error'); return; }
    const payload = {
      title: fd.get('title'), subtitle: fd.get('subtitle') || null,
      imageUrl, linkUrl: fd.get('linkUrl') || null,
      sortOrder: parseInt(fd.get('sortOrder') || 0), isActive: fd.get('isActive') === 'on'
    };
    try {
      if (b) { await API.put(`/banners/admin/${b.id}`, payload); toast('Banner güncellendi.'); }
      else { await API.post('/banners/admin', payload); toast('Banner eklendi.'); }
      modal.remove();
      loadAdminTab();
    } catch (err) {
      const errEl = modal.querySelector('#banner-form-error');
      errEl.textContent = err.message; errEl.classList.remove('hidden');
    }
  };
}

async function toggleBanner(id) {
  const b = (window.__adminBanners || []).find(x => x.id === id);
  if (!b) return;
  try {
    await API.put(`/banners/admin/${id}`, {
      title: b.title, subtitle: b.subtitle, imageUrl: b.imageUrl,
      linkUrl: b.linkUrl, sortOrder: b.sortOrder, isActive: !b.isActive
    });
    toast(b.isActive ? 'Banner pasifleştirildi.' : 'Banner aktifleştirildi.');
    loadAdminTab();
  } catch (err) { toast(err.message, 'error'); }
}

async function deleteBanner(id) {
  if (!confirm('Bu bannerı silmek istediğinize emin misiniz?')) return;
  try {
    await API.del(`/banners/admin/${id}`);
    toast('Banner silindi.');
    loadAdminTab();
  } catch (err) { toast(err.message, 'error'); }
}

// ----- admin: categories -----
async function adminCategories(el) {
  const cats = await API.get('/categories');
  el.innerHTML = `
    <div class="grid md:grid-cols-2 gap-6">
      <div class="bg-white rounded-2xl border border-slate-200 p-5">
        <h3 class="font-bold text-slate-900 mb-4">Kategoriler</h3>
        <div class="space-y-2">
          ${cats.map(c => `<div class="flex items-center justify-between bg-slate-50 rounded-xl px-4 py-3">
            <div class="flex items-center gap-3 min-w-0">${c.imageUrl ? `<img src="${esc(c.imageUrl)}" class="w-10 h-10 rounded-lg object-cover" />` : ''}<span class="font-semibold text-slate-800">${esc(c.name)} <span class="text-xs text-slate-400 font-normal">(${c.productCount} ürün)</span></span></div>
            <button onclick="deleteCategory('${c.id}')" class="text-red-500 hover:text-red-700 text-sm font-semibold">Sil</button>
          </div>`).join('') || '<p class="text-sm text-slate-500">Kategori yok.</p>'}
        </div>
      </div>
      <div class="bg-white rounded-2xl border border-slate-200 p-5">
        <h3 class="font-bold text-slate-900 mb-4">Yeni Kategori</h3>
        <form id="cat-form" class="space-y-3">
          <input name="name" required placeholder="Kategori adı" class="w-full h-11 px-3 rounded-xl border border-slate-300 text-sm outline-none focus:ring-2 focus:ring-brand-500" />
          <label class="block text-sm text-slate-600">Kategori görseli (isteğe bağlı)<input name="imageFile" type="file" accept="image/*" class="block w-full mt-1 text-sm" /></label>
          <img id="cat-preview" class="hidden w-20 h-20 object-cover rounded-lg" />
          <button type="submit" class="w-full h-11 px-5 rounded-xl bg-brand-600 hover:bg-brand-700 text-white font-semibold text-sm">Ekle</button>
        </form>
      </div>
    </div>`;
  el.querySelector('[name=imageFile]').addEventListener('change', async e => { const file = e.target.files[0]; if (!file) return; try { const data = await resizeImageFile(file); const preview = el.querySelector('#cat-preview'); preview.src = data; preview.classList.remove('hidden'); } catch (err) { e.target.value = ''; toast(err.message, 'error'); } });
  el.querySelector('#cat-form').onsubmit = async (e) => {
    e.preventDefault();
    try {
      const fd = new FormData(e.target); const file = fd.get('imageFile');
      const imageUrl = file && file.size ? await resizeImageFile(file) : null;
      await API.post('/categories', { name: fd.get('name'), imageUrl });
      toast('Kategori eklendi.');
      loadAdminTab();
    } catch (err) { toast(err.message, 'error'); }
  };
}

async function deleteCategory(id) {
  if (!confirm('Bu kategoriyi silmek istediğinize emin misiniz?')) return;
  try {
    await API.del(`/categories/${id}`);
    toast('Kategori silindi.');
    loadAdminTab();
  } catch (err) { toast(err.message, 'error'); }
}

// ---------- bootstrap ----------
const searchInputs = ['search-input', 'search-input-mobile'];
let searchTimer = null;
searchInputs.forEach(id => {
  document.addEventListener('DOMContentLoaded', () => {
    const input = document.getElementById(id);
    if (!input) return;
    input.addEventListener('input', () => {
      clearTimeout(searchTimer);
      searchTimer = setTimeout(() => {
        currentFilters.search = input.value;
        currentPage = 1;
        updateActiveFilterCount();
        if (currentView !== 'home') { navigate('home'); }
        else loadProducts();
        searchInputs.forEach(other => { const o = document.getElementById(other); if (o && other !== id) o.value = input.value; });
      }, 350);
    });
  });
});

window.addEventListener('DOMContentLoaded', () => {
  API.onAuthChanged(() => renderAuthArea());
  renderAuthArea();
  updateCartBadge();
  render();
});
