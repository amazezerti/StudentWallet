/* ═══════════════════════════════════════════════════════
   AUCA Student Wallet — SPA Controller
═══════════════════════════════════════════════════════ */

const API = '';   // same origin

// ── State ───────────────────────────────────────────────
const S = {
  token:    localStorage.getItem('wallet_token')   || null,
  student:  JSON.parse(localStorage.getItem('wallet_student') || 'null'),
  page:     'dashboard',
  histPage: 1,
  histSize: 10,
  selSvcId: null,
  selSvcAmt: 0,
  selSvcName: '',
};

// ── Init ────────────────────────────────────────────────
document.addEventListener('DOMContentLoaded', () => {
  if (S.token && S.student) {
    showApp();
  } else {
    showLogin();
  }
  bindEvents();
  setCurrentDate();
  setGreeting();
});

function showLogin() {
  document.getElementById('login-page').style.display = 'flex';
  document.getElementById('app').style.display        = 'none';
}

function showApp() {
  document.getElementById('login-page').style.display = 'none';
  document.getElementById('app').style.display        = 'flex';
  populateSidebar();
  navigate(S.page);
}

// ── API Helper ──────────────────────────────────────────
async function api(path, method = 'GET', body = null) {
  const opts = {
    method,
    headers: { 'Content-Type': 'application/json' },
  };
  if (S.token) opts.headers['Authorization'] = `Bearer ${S.token}`;
  if (body)    opts.body = JSON.stringify(body);

  const res  = await fetch(API + path, opts);
  const json = await res.json();
  if (!res.ok) {
    if (json.errors && typeof json.errors === 'object') {
      const msgs = Object.values(json.errors).flat().join(' ');
      throw new Error(msgs);
    }
    throw new Error(json.message || json.title || 'Request failed');
  }
  return json;
}

// ── Navigation ──────────────────────────────────────────
const PAGE_TITLES = {
  dashboard:   'Dashboard',
  deposit:     'Deposit',
  'pay-service': 'Pay Services',
  transfer:    'Transfer',
  history:     'History',
  reports:     'Reports',
  profile:     'Profile',
};

function navigate(page) {
  S.page = page;

  // Hide all pages
  document.querySelectorAll('.page').forEach(p => p.classList.remove('active'));
  const el = document.getElementById(page + '-page');
  if (el) el.classList.add('active');

  // Update sidebar active link
  document.querySelectorAll('.nav-link').forEach(l => {
    l.classList.toggle('active', l.dataset.page === page);
  });

  // Update topbar title
  document.getElementById('topbar-title').textContent = PAGE_TITLES[page] || page;

  // Close sidebar on mobile
  closeSidebar();

  // Load page data
  switch (page) {
    case 'dashboard':   loadDashboard();   break;
    case 'history':     loadHistory();     break;
    case 'reports':     loadReports();     break;
    case 'profile':     loadProfile();     break;
    case 'pay-service': loadServices();    break;
  }
}

// ── Sidebar ─────────────────────────────────────────────
function populateSidebar() {
  if (!S.student) return;
  const name = S.student.fullName || S.student.FullName || 'Student';
  const num  = S.student.studentNumber || S.student.StudentNumber || '';
  document.getElementById('sb-user-name').textContent = name;
  document.getElementById('sb-user-num').textContent  = num;
  document.getElementById('sb-avatar').textContent    = name.charAt(0).toUpperCase();
}

function openSidebar() {
  document.getElementById('sidebar').classList.add('open');
  document.getElementById('sb-overlay').classList.add('open');
}
function closeSidebar() {
  document.getElementById('sidebar').classList.remove('open');
  document.getElementById('sb-overlay').classList.remove('open');
}

// ── Tab Switching (Login page) ───────────────────────────
function switchTab(tab) {
  document.querySelectorAll('.lc-tab').forEach(t => {
    t.classList.toggle('active', t.dataset.tab === tab);
  });
  document.querySelectorAll('.lc-panel').forEach(p => {
    p.classList.toggle('active', p.id === 'panel-' + tab);
  });
  // Clear messages when switching
  ['login-error','reg-error','reg-success','unlock-result','unlock-success'].forEach(id => {
    const el = document.getElementById(id);
    if (el) el.style.display = 'none';
  });
}

function toggleField(inputId, btn) {
  const inp = document.getElementById(inputId);
  const ico = btn.querySelector('i');
  if (inp.type === 'password') { inp.type = 'text';     ico.className = 'fas fa-eye-slash'; }
  else                         { inp.type = 'password'; ico.className = 'fas fa-eye';       }
}

// ── Bind Events ─────────────────────────────────────────
function bindEvents() {
  // Login-page tabs
  document.querySelectorAll('.lc-tab').forEach(tab => {
    tab.addEventListener('click', () => switchTab(tab.dataset.tab));
  });

  // Login
  document.getElementById('login-form').addEventListener('submit', handleLogin);
  document.getElementById('toggle-pin').addEventListener('click', () => {
    const inp = document.getElementById('inp-pin');
    const ico = document.querySelector('#toggle-pin i');
    if (inp.type === 'password') { inp.type = 'text';     ico.className = 'fas fa-eye-slash'; }
    else                         { inp.type = 'password'; ico.className = 'fas fa-eye';       }
  });

  // Register
  document.getElementById('register-form').addEventListener('submit', handleRegister);

  // Admin — unlock account
  document.getElementById('unlock-form').addEventListener('submit', handleUnlock);

  // Sidebar
  document.getElementById('menu-toggle').addEventListener('click', openSidebar);
  document.getElementById('sb-close').addEventListener('click', closeSidebar);
  document.getElementById('sb-overlay').addEventListener('click', closeSidebar);
  document.querySelectorAll('.nav-link').forEach(l => {
    l.addEventListener('click', e => { e.preventDefault(); navigate(l.dataset.page); });
  });

  // Logout
  document.getElementById('logout-btn').addEventListener('click', logout);

  // Deposit
  document.getElementById('deposit-form').addEventListener('submit', handleDeposit);
  document.querySelectorAll('.preset').forEach(btn => {
    btn.addEventListener('click', () => {
      document.querySelectorAll('.preset').forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      document.getElementById('dep-amount').value = btn.dataset.amount;
    });
  });

  // Pay Service
  document.getElementById('pay-service-form').addEventListener('submit', handlePayService);

  // Transfer
  document.getElementById('transfer-form').addEventListener('submit', handleTransfer);

  // Change PIN
  document.getElementById('change-pin-form').addEventListener('submit', handleChangePin);
}

// ── Auth ────────────────────────────────────────────────
async function handleLogin(e) {
  e.preventDefault();
  const btn   = document.getElementById('login-btn');
  const err   = document.getElementById('login-error');
  const snum  = document.getElementById('inp-student-number').value.trim();
  const pin   = document.getElementById('inp-pin').value.trim();

  if (!snum || !pin) {
    showLoginError('Please enter both Student Number and PIN.');
    return;
  }

  btn.innerHTML = '<span class="spinner" style="width:18px;height:18px;border-width:2px"></span>';
  btn.disabled = true;
  err.style.display = 'none';

  try {
    const res = await api('/api/Auth/login', 'POST', { studentNumber: snum, pin });
    const d   = res.data;

    S.token   = d.token;
    S.student = { fullName: d.fullName, studentNumber: d.studentNumber, walletNumber: d.walletNumber };
    localStorage.setItem('wallet_token',   S.token);
    localStorage.setItem('wallet_student', JSON.stringify(S.student));

    updateTopbarBalance(d.balance);
    showApp();
    toast('success', 'Welcome!', d.message);
  } catch (ex) {
    showLoginError(ex.message);
  } finally {
    btn.innerHTML = '<span>Login to Wallet</span><i class="fas fa-arrow-right"></i>';
    btn.disabled  = false;
  }
}

function showLoginError(msg) {
  const el = document.getElementById('login-error');
  el.innerHTML = `<i class="fas fa-exclamation-circle"></i> ${msg}`;
  el.style.display = 'flex';
}

function logout() {
  if (!confirm('Are you sure you want to log out of your wallet?')) return;
  S.token = S.student = null;
  localStorage.removeItem('wallet_token');
  localStorage.removeItem('wallet_student');
  showLogin();
  document.getElementById('login-form').reset();
}

// ── Dashboard ────────────────────────────────────────────
async function loadDashboard() {
  setGreeting();
  try {
    // Load profile + balance
    const [profileRes, reportRes] = await Promise.all([
      api('/api/Wallet/profile'),
      api('/api/Report/my-report'),
    ]);
    const p = profileRes.data;
    const r = reportRes.data;

    // Balance
    document.getElementById('dash-balance').textContent   = fmt(p.balance);
    document.getElementById('dash-wallet-num').textContent = `Wallet: ${p.walletNumber}`;
    updateTopbarBalance(p.balance);

    // Stats
    document.getElementById('stat-deposited').textContent = fmt(r.totalDeposited);
    document.getElementById('stat-spent').textContent     = fmt(r.totalSpent);
    document.getElementById('stat-sent').textContent      = fmt(r.totalTransferredOut);
    document.getElementById('stat-received').textContent  = fmt(r.totalTransferredIn);

    document.getElementById('dash-sub').textContent =
      `${r.transactionCount} transaction${r.transactionCount !== 1 ? 's' : ''} total`;

    // Recent transactions
    renderTxnList('recent-txns', r.recentTransactions, true);

  } catch (ex) {
    toast('error', 'Load failed', ex.message);
  }
}

// ── Deposit ──────────────────────────────────────────────
async function handleDeposit(e) {
  e.preventDefault();
  const amount = parseFloat(document.getElementById('dep-amount').value);
  const desc   = document.getElementById('dep-desc').value.trim();
  const result = document.getElementById('dep-result');

  if (!amount || amount < 100) {
    showResult(result, 'error', 'Minimum deposit is RWF 100.');
    return;
  }

  showLoading(true);
  try {
    const res = await api('/api/Transaction/deposit', 'POST', { amount, description: desc || undefined });
    const d   = res.data;
    updateTopbarBalance(d.balanceAfter);
    document.getElementById('dep-amount').value = '';
    document.getElementById('dep-desc').value   = '';
    document.querySelectorAll('.preset').forEach(b => b.classList.remove('active'));
    showResult(result, 'success',
      `<i class="fas fa-check-circle"></i> ${d.message}`);
    toast('success', 'Deposit Successful', d.message);
  } catch (ex) {
    showResult(result, 'error', `<i class="fas fa-times-circle"></i> ${ex.message}`);
    toast('error', 'Deposit Failed', ex.message);
  } finally {
    showLoading(false);
  }
}

// ── Pay Service ──────────────────────────────────────────
async function loadServices() {
  const grid = document.getElementById('svc-grid');
  grid.innerHTML = '<div class="loading-state"><span class="spinner"></span><p>Loading services…</p></div>';
  document.getElementById('svc-form-wrap').style.display = 'none';
  document.getElementById('svc-grid').style.display = 'grid';

  try {
    const res  = await api('/api/Transaction/services');
    const svcs = res.data;

    const colors = [
      'linear-gradient(135deg,#f97316,#f59e0b)',
      'linear-gradient(135deg,#2563eb,#0891b2)',
      'linear-gradient(135deg,#10b981,#0d9488)',
      'linear-gradient(135deg,#7c3aed,#a855f7)',
      'linear-gradient(135deg,#ef4444,#ec4899)',
      'linear-gradient(135deg,#06b6d4,#3b82f6)',
    ];
    const icons = {
      Cafeteria: 'fas fa-utensils',
      Printing:  'fas fa-print',
      Transport: 'fas fa-bus',
      Library:   'fas fa-book',
      Gym:       'fas fa-dumbbell',
    };

    grid.innerHTML = svcs.map((s, i) => `
      <div class="svc-card" onclick="selectService(${s.serviceId}, ${s.defaultAmount}, '${escHtml(s.serviceName)}', '${escHtml(s.description || '')}')">
        <div class="svc-icon-wrap" style="background:${colors[i % colors.length]}">
          <i class="${icons[s.serviceName] || 'fas fa-star'}"></i>
        </div>
        <div class="svc-name">${escHtml(s.serviceName)}</div>
        <div class="svc-price">Default: ${fmt(s.defaultAmount)}</div>
        <div class="svc-desc">${escHtml(s.description || '')}</div>
      </div>
    `).join('');
  } catch (ex) {
    grid.innerHTML = `<div class="empty-state"><i class="fas fa-exclamation-triangle"></i><p>${ex.message}</p></div>`;
  }
}

function selectService(id, defaultAmt, name, desc) {
  S.selSvcId  = id;
  S.selSvcAmt = defaultAmt;
  S.selSvcName = name;

  const colors = {
    Cafeteria: 'linear-gradient(135deg,#f97316,#f59e0b)',
    Printing:  'linear-gradient(135deg,#2563eb,#0891b2)',
    Transport: 'linear-gradient(135deg,#10b981,#0d9488)',
    Library:   'linear-gradient(135deg,#7c3aed,#a855f7)',
    Gym:       'linear-gradient(135deg,#ef4444,#ec4899)',
  };
  const icons = { Cafeteria:'fas fa-utensils', Printing:'fas fa-print', Transport:'fas fa-bus', Library:'fas fa-book', Gym:'fas fa-dumbbell' };

  document.getElementById('svc-selected-head').innerHTML = `
    <div class="svc-icon-wrap" style="background:${colors[name]||'var(--grad-main)'}">
      <i class="${icons[name]||'fas fa-star'}"></i>
    </div>
    <div>
      <div class="svc-name">${escHtml(name)}</div>
      <div class="svc-price">${escHtml(desc)}</div>
    </div>
  `;

  document.getElementById('svc-amount').placeholder = `Default: ${fmtNum(defaultAmt)}`;
  document.getElementById('svc-default-hint').textContent = `Default: ${fmt(defaultAmt)}`;
  document.getElementById('svc-result').style.display = 'none';
  document.getElementById('svc-amount').value = '';
  document.getElementById('svc-desc').value   = '';
  document.getElementById('svc-grid').style.display = 'none';
  document.getElementById('svc-form-wrap').style.display = 'block';

  // Highlight selected card
  document.querySelectorAll('.svc-card').forEach(c => c.classList.remove('selected'));
}

function cancelService() {
  document.getElementById('svc-form-wrap').style.display = 'none';
  document.getElementById('svc-grid').style.display      = 'grid';
  S.selSvcId = null;
}

async function handlePayService(e) {
  e.preventDefault();
  if (!S.selSvcId) return;
  const customAmt = parseFloat(document.getElementById('svc-amount').value) || null;
  const desc      = document.getElementById('svc-desc').value.trim();
  const result    = document.getElementById('svc-result');

  showLoading(true);
  try {
    const res = await api('/api/Transaction/pay-service', 'POST', {
      serviceId: S.selSvcId,
      customAmount: customAmt || undefined,
      description: desc || undefined,
    });
    const d = res.data;
    updateTopbarBalance(d.balanceAfter);
    showResult(result, 'success', `<i class="fas fa-check-circle"></i> ${d.message}`);
    toast('success', 'Payment Successful', d.message);
    document.getElementById('svc-amount').value = '';
    document.getElementById('svc-desc').value   = '';
  } catch (ex) {
    showResult(result, 'error', `<i class="fas fa-times-circle"></i> ${ex.message}`);
    toast('error', 'Payment Failed', ex.message);
  } finally {
    showLoading(false);
  }
}

// ── Transfer ─────────────────────────────────────────────
async function handleTransfer(e) {
  e.preventDefault();
  const receiver = document.getElementById('tr-receiver').value.trim();
  const amount   = parseFloat(document.getElementById('tr-amount').value);
  const desc     = document.getElementById('tr-desc').value.trim();
  const result   = document.getElementById('tr-result');

  if (!receiver) { showResult(result, 'error', 'Recipient is required.'); return; }
  if (!amount || amount < 100) { showResult(result, 'error', 'Minimum transfer is RWF 100.'); return; }

  showLoading(true);
  try {
    const res = await api('/api/Transaction/transfer', 'POST', {
      receiverIdentifier: receiver,
      amount,
      description: desc || undefined,
    });
    const d = res.data;
    updateTopbarBalance(d.balanceAfter);
    document.getElementById('tr-receiver').value = '';
    document.getElementById('tr-amount').value   = '';
    document.getElementById('tr-desc').value     = '';
    showResult(result, 'success', `<i class="fas fa-check-circle"></i> ${d.message}`);
    toast('success', 'Transfer Successful', `Sent ${fmt(d.amount)} to ${d.receiverName}`);
  } catch (ex) {
    showResult(result, 'error', `<i class="fas fa-times-circle"></i> ${ex.message}`);
    toast('error', 'Transfer Failed', ex.message);
  } finally {
    showLoading(false);
  }
}

// ── History ──────────────────────────────────────────────
async function loadHistory() {
  S.histSize = parseInt(document.getElementById('hist-size').value) || 10;
  const list = document.getElementById('hist-list');
  list.innerHTML = '<div class="loading-state"><span class="spinner"></span><p>Loading…</p></div>';

  try {
    const res = await api(`/api/Transaction/history?page=${S.histPage}&pageSize=${S.histSize}`);
    const txns = res.data;
    renderTxnList('hist-list', txns, false);

    document.getElementById('pg-info').textContent = `Page ${S.histPage}`;
    document.getElementById('pg-prev').disabled = S.histPage <= 1;
    document.getElementById('pg-next').disabled = txns.length < S.histSize;

    if (txns.length === 0 && S.histPage > 1) {
      S.histPage--;
      loadHistory();
    }
  } catch (ex) {
    list.innerHTML = `<div class="empty-state"><i class="fas fa-exclamation-triangle"></i><p>${ex.message}</p></div>`;
  }
}

function changePage(dir) {
  S.histPage = Math.max(1, S.histPage + dir);
  loadHistory();
}

// ── Reports ──────────────────────────────────────────────
async function loadReports() {
  const from = document.getElementById('rpt-from').value;
  const to   = document.getElementById('rpt-to').value;

  try {
    const [dailyRes, dvpRes] = await Promise.all([
      api('/api/Report/daily-summary'),
      api(`/api/Report/deposits-vs-payments${buildQuery({ from, to })}`),
    ]);

    renderDailySummary(dailyRes.data);
    renderDvp(dvpRes.data);
  } catch (ex) {
    toast('error', 'Report Error', ex.message);
  }
}

function renderDailySummary(d) {
  document.getElementById('daily-summary').innerHTML = `
    <div class="ds-item"><div class="ds-val">${d.totalTransactions}</div><div class="ds-lbl">Transactions</div></div>
    <div class="ds-item"><div class="ds-val" style="color:var(--green-light)">${fmt(d.totalDeposits)}</div><div class="ds-lbl">Deposited</div></div>
    <div class="ds-item"><div class="ds-val" style="color:var(--red-light)">${fmt(d.totalPayments)}</div><div class="ds-lbl">Payments</div></div>
    <div class="ds-item"><div class="ds-val" style="color:var(--amber-light)">${fmt(d.totalTransfersOut)}</div><div class="ds-lbl">Transfers Out</div></div>
    <div class="ds-item"><div class="ds-val" style="color:var(--blue-light)">${fmt(d.totalTransfersIn)}</div><div class="ds-lbl">Transfers In</div></div>
    <div class="ds-item"><div class="ds-val" style="color:${d.netFlow>=0?'var(--green-light)':'var(--red-light)'}">${fmt(Math.abs(d.netFlow))}</div><div class="ds-lbl">Net Flow ${d.netFlow>=0?'▲':'▼'}</div></div>
  `;
}

function renderDvp(d) {
  const max = Math.max(d.totalDeposits, d.totalPayments, d.totalTransfersOut, 1);
  const pct = v => Math.max(3, Math.round((v / max) * 100));

  document.getElementById('dvp-wrap').innerHTML = `
    <div class="dvp-bar-wrap">
      <div class="dvp-row">
        <div class="dvp-row-head"><span class="dvp-row-label"><i class="fas fa-arrow-down" style="color:var(--green)"></i> Deposits (${d.depositCount})</span><span class="dvp-row-val">${fmt(d.totalDeposits)}</span></div>
        <div class="dvp-track"><div class="dvp-fill dep" style="width:${pct(d.totalDeposits)}%"></div></div>
      </div>
      <div class="dvp-row">
        <div class="dvp-row-head"><span class="dvp-row-label"><i class="fas fa-shopping-bag" style="color:var(--red)"></i> Payments (${d.paymentCount})</span><span class="dvp-row-val">${fmt(d.totalPayments)}</span></div>
        <div class="dvp-track"><div class="dvp-fill pay" style="width:${pct(d.totalPayments)}%"></div></div>
      </div>
      <div class="dvp-row">
        <div class="dvp-row-head"><span class="dvp-row-label"><i class="fas fa-paper-plane" style="color:var(--violet-light)"></i> Transfers (${d.transferCount})</span><span class="dvp-row-val">${fmt(d.totalTransfersOut)}</span></div>
        <div class="dvp-track"><div class="dvp-fill trns" style="width:${pct(d.totalTransfersOut)}%"></div></div>
      </div>
      <div style="margin-top:16px;padding-top:14px;border-top:1px solid var(--border-light);display:flex;justify-content:space-between;align-items:center">
        <span style="font-size:13px;color:var(--t2)">Net Balance</span>
        <span style="font-size:16px;font-weight:800;color:${d.difference>=0?'var(--green-light)':'var(--red-light)'}">${d.difference>=0?'+':''}${fmt(d.difference)}</span>
      </div>
    </div>
  `;

  const bk = d.serviceBreakdown || [];
  if (bk.length === 0) {
    document.getElementById('svc-breakdown').innerHTML =
      '<div class="empty-state" style="padding:28px"><i class="fas fa-tags"></i><p>No service payments yet</p></div>';
    return;
  }
  document.getElementById('svc-breakdown').innerHTML =
    `<div class="svc-breakdown-list">` +
    bk.map((s, i) => `
      <div class="svc-bk-item">
        <div class="svc-bk-rank">${i + 1}</div>
        <div class="svc-bk-info">
          <div class="svc-bk-name">${escHtml(s.serviceName)}</div>
          <div class="svc-bk-cnt">${s.count} payment${s.count !== 1 ? 's' : ''}</div>
        </div>
        <div class="svc-bk-amt">${fmt(s.totalAmount)}</div>
      </div>
    `).join('') +
    `</div>`;
}

// ── Profile ──────────────────────────────────────────────
async function loadProfile() {
  try {
    const res = await api('/api/Wallet/profile');
    const p   = res.data;

    document.getElementById('profile-big-av').textContent = p.fullName.charAt(0).toUpperCase();
    document.getElementById('profile-name').textContent   = p.fullName;
    document.getElementById('profile-snum').textContent   = p.studentNumber;
    document.getElementById('profile-dept').textContent   = p.department + ' · ' + p.year;

    document.getElementById('profile-details').innerHTML = `
      <div class="profile-row"><span class="profile-row-key">Full Name</span><span class="profile-row-val">${escHtml(p.fullName)}</span></div>
      <div class="profile-row"><span class="profile-row-key">Student No.</span><span class="profile-row-val">${escHtml(p.studentNumber)}</span></div>
      <div class="profile-row"><span class="profile-row-key">Wallet No.</span><span class="profile-row-val" style="font-family:monospace;font-size:13px">${escHtml(p.walletNumber)}</span></div>
      <div class="profile-row"><span class="profile-row-key">Department</span><span class="profile-row-val">${escHtml(p.department)}</span></div>
      <div class="profile-row"><span class="profile-row-key">Year</span><span class="profile-row-val">${escHtml(p.year)}</span></div>
      <div class="profile-row"><span class="profile-row-key">Current Balance</span><span class="profile-row-val" style="color:var(--green-light)">${fmt(p.balance)}</span></div>
      <div class="profile-row"><span class="profile-row-key">Member Since</span><span class="profile-row-val">${fmtDate(p.accountCreatedAt)}</span></div>
    `;
  } catch (ex) {
    toast('error', 'Profile Error', ex.message);
  }
}

async function handleChangePin(e) {
  e.preventDefault();
  const cur  = document.getElementById('cur-pin').value;
  const nw   = document.getElementById('new-pin').value;
  const conf = document.getElementById('conf-pin').value;
  const result = document.getElementById('pin-result');

  if (!cur || !nw || !conf) { showResult(result, 'error', 'All PIN fields are required.'); return; }
  if (nw !== conf)           { showResult(result, 'error', 'New PINs do not match.'); return; }
  if (!/^\d{4,6}$/.test(nw)){ showResult(result, 'error', 'PIN must be 4–6 digits only.'); return; }

  showLoading(true);
  try {
    const res = await api('/api/Auth/change-pin', 'PUT', { currentPin: cur, newPin: nw, confirmNewPin: conf });
    showResult(result, 'success', `<i class="fas fa-check-circle"></i> ${res.message}`);
    toast('success', 'PIN Updated', 'Your PIN has been changed successfully.');
    document.getElementById('change-pin-form').reset();
  } catch (ex) {
    showResult(result, 'error', `<i class="fas fa-times-circle"></i> ${ex.message}`);
    toast('error', 'PIN Change Failed', ex.message);
  } finally {
    showLoading(false);
  }
}

// ── Render Transactions ──────────────────────────────────
function renderTxnList(containerId, txns, compact) {
  const el = document.getElementById(containerId);
  if (!txns || txns.length === 0) {
    el.innerHTML = '<div class="empty-state"><i class="fas fa-receipt"></i><p>No transactions found</p></div>';
    return;
  }

  el.innerHTML = txns.map(t => {
    const isIncoming = t.type === 'Deposit' || t.type === 'TransferReceived';
    const iconClass  = txnIconClass(t.type);
    const icon       = txnIcon(t.type);
    const label      = txnLabel(t);
    const amtClass   = isIncoming ? 'pos' : 'neg';
    const amtPrefix  = isIncoming ? '+' : '−';

    return `
      <div class="txn-item">
        <div class="txn-icon ${iconClass}"><i class="${icon}"></i></div>
        <div class="txn-info">
          <div class="txn-desc">${escHtml(t.description || label)}</div>
          <div class="txn-meta">${txnTypeBadge(t.type)} · ${fmtDate(t.createdAt)}</div>
          ${compact ? '' : `<div class="txn-ref">${t.referenceNumber}</div>`}
        </div>
        <div class="txn-amount-wrap">
          <div class="txn-amount ${amtClass}">${amtPrefix}${fmt(t.amount)}</div>
          <div class="txn-bal">Bal: ${fmt(t.balanceAfter)}</div>
        </div>
      </div>
    `;
  }).join('');
}

function txnIconClass(type) {
  if (type === 'Deposit')          return 'dep';
  if (type === 'Payment')          return 'pay';
  if (type === 'Transfer')         return 'trfout';
  if (type === 'TransferReceived') return 'trfin';
  return 'dep';
}
function txnIcon(type) {
  if (type === 'Deposit')          return 'fas fa-arrow-down';
  if (type === 'Payment')          return 'fas fa-shopping-bag';
  if (type === 'Transfer')         return 'fas fa-paper-plane';
  if (type === 'TransferReceived') return 'fas fa-inbox';
  return 'fas fa-circle';
}
function txnLabel(t) {
  if (t.type === 'Payment' && t.serviceName) return t.serviceName;
  if (t.type === 'Transfer')         return `To ${t.counterpartName || t.counterpartWalletNumber || '—'}`;
  if (t.type === 'TransferReceived') return `From ${t.counterpartName || t.counterpartWalletNumber || '—'}`;
  return t.type;
}
function txnTypeBadge(type) {
  const map = {
    Deposit:          '<span style="color:var(--green);font-size:11px;font-weight:700">DEPOSIT</span>',
    Payment:          '<span style="color:var(--red-light);font-size:11px;font-weight:700">PAYMENT</span>',
    Transfer:         '<span style="color:var(--orange);font-size:11px;font-weight:700">SENT</span>',
    TransferReceived: '<span style="color:var(--blue-light);font-size:11px;font-weight:700">RECEIVED</span>',
  };
  return map[type] || type;
}

// ── UI Helpers ───────────────────────────────────────────
function showResult(el, type, html) {
  el.className = `result-box ${type}`;
  el.innerHTML = html;
  el.style.display = 'flex';
  setTimeout(() => { el.style.display = 'none'; }, 7000);
}

function updateTopbarBalance(amount) {
  document.getElementById('topbar-balance').textContent = fmt(amount);
}

function showLoading(show) {
  document.getElementById('loading-overlay').style.display = show ? 'flex' : 'none';
}

function toast(type, title, msg) {
  const icons = { success: 'fas fa-check', error: 'fas fa-times', info: 'fas fa-info' };
  const wrap  = document.getElementById('toast-wrap');
  const el    = document.createElement('div');
  el.className = `toast ${type}`;
  el.innerHTML = `
    <div class="toast-ic"><i class="${icons[type] || icons.info}"></i></div>
    <div class="toast-body"><div class="toast-title">${escHtml(title)}</div><div class="toast-msg">${escHtml(msg)}</div></div>
    <button class="toast-close" onclick="dismissToast(this.parentElement)"><i class="fas fa-times"></i></button>
  `;
  wrap.appendChild(el);
  setTimeout(() => dismissToast(el), 5000);
}

function dismissToast(el) {
  if (!el || el._removing) return;
  el._removing = true;
  el.classList.add('removing');
  setTimeout(() => el.remove(), 300);
}

function setCurrentDate() {
  const now = new Date();
  const el  = document.getElementById('current-date');
  if (el) el.textContent = now.toLocaleDateString('en-US', { weekday:'short', month:'short', day:'numeric', year:'numeric' });
}

function setGreeting() {
  const h    = new Date().getHours();
  const part = h < 12 ? 'Morning' : h < 17 ? 'Afternoon' : 'Evening';
  const name = S.student ? (S.student.fullName || S.student.FullName || '').split(' ')[0] : '';
  const el   = document.getElementById('greeting');
  if (el) el.textContent = `Good ${part}${name ? ', ' + name : ''}! 👋`;
}

// ── Formatting ───────────────────────────────────────────
function fmt(n)    { return `RWF ${Number(n||0).toLocaleString('en-US', {minimumFractionDigits:2,maximumFractionDigits:2})}`; }
function fmtNum(n) { return Number(n||0).toLocaleString('en-US', {minimumFractionDigits:0}); }
function fmtDate(s) {
  if (!s) return '—';
  const d = new Date(s);
  return d.toLocaleString('en-US', { month:'short', day:'numeric', year:'numeric', hour:'2-digit', minute:'2-digit' });
}

function escHtml(s) {
  return String(s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
}

function buildQuery(params) {
  const qs = Object.entries(params).filter(([,v]) => v).map(([k,v]) => `${k}=${encodeURIComponent(v)}`).join('&');
  return qs ? '?' + qs : '';
}

// ── Registration ─────────────────────────────────────────
async function handleRegister(e) {
  e.preventDefault();
  const btn     = document.getElementById('reg-btn');
  const errEl   = document.getElementById('reg-error');
  const succEl  = document.getElementById('reg-success');

  const snum  = document.getElementById('reg-snum').value.trim();
  const name  = document.getElementById('reg-name').value.trim();
  const dept  = document.getElementById('reg-dept').value;
  const year  = document.getElementById('reg-year').value;
  const pin   = document.getElementById('reg-pin').value;
  const pin2  = document.getElementById('reg-pin2').value;

  errEl.style.display  = 'none';
  succEl.style.display = 'none';

  // Client-side validation
  if (!snum || !name || !dept || !year || !pin || !pin2) {
    showAlert(errEl, 'All fields are required.');
    return;
  }
  if (snum.length < 5) {
    showAlert(errEl, 'Student number must be at least 5 characters.');
    return;
  }
  if (name.length < 3) {
    showAlert(errEl, 'Full name must be at least 3 characters.');
    return;
  }
  if (!/^\d{4,6}$/.test(pin)) {
    showAlert(errEl, 'PIN must be 4–6 digits only (numbers).');
    return;
  }
  if (pin !== pin2) {
    showAlert(errEl, 'PINs do not match. Please re-enter.');
    return;
  }

  btn.innerHTML = '<span class="spinner" style="width:18px;height:18px;border-width:2px"></span>';
  btn.disabled  = true;

  try {
    const res = await api('/api/Auth/register', 'POST', {
      studentNumber: snum,
      fullName:      name,
      department:    dept,
      year:          year,
      pin:           pin,
      confirmPin:    pin2,
    });

    succEl.innerHTML = `<i class="fas fa-check-circle"></i> ${res.message} — You can now <a href="#" onclick="switchTab('login');return false" style="color:var(--green-light);font-weight:700">log in</a>.`;
    succEl.style.display = 'flex';
    document.getElementById('register-form').reset();
    toast('success', 'Account Created!', res.message);
  } catch (ex) {
    showAlert(errEl, ex.message);
  } finally {
    btn.innerHTML = '<span>Create My Wallet</span><i class="fas fa-arrow-right"></i>';
    btn.disabled  = false;
  }
}

// ── Admin: Unlock Account ────────────────────────────────
async function handleUnlock(e) {
  e.preventDefault();
  const btn     = document.getElementById('unlock-btn');
  const errEl   = document.getElementById('unlock-result');
  const succEl  = document.getElementById('unlock-success');
  const snum    = document.getElementById('unlock-snum').value.trim();

  errEl.style.display  = 'none';
  succEl.style.display = 'none';

  if (!snum) { showAlert(errEl, 'Please enter the student number.'); return; }

  btn.innerHTML = '<span class="spinner" style="width:18px;height:18px;border-width:2px"></span>';
  btn.disabled  = true;

  try {
    const res = await api('/api/Auth/unlock-account', 'POST', { studentNumber: snum });
    succEl.innerHTML = `<i class="fas fa-check-circle"></i> ${res.message}`;
    succEl.style.display = 'flex';
    document.getElementById('unlock-snum').value = '';
    toast('success', 'Account Unlocked', res.message);
  } catch (ex) {
    showAlert(errEl, ex.message);
  } finally {
    btn.innerHTML = '<span>Unlock Account</span><i class="fas fa-unlock"></i>';
    btn.disabled  = false;
  }
}

function showAlert(el, msg) {
  el.innerHTML = `<i class="fas fa-exclamation-circle"></i> ${escHtml(msg)}`;
  el.style.display = 'flex';
}
