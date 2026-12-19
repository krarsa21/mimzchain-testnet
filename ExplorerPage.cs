namespace MimzChainWeb
{
    public static class ExplorerUi
    {
        public const string Html = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8" />
<meta name="viewport" content="width=device-width, initial-scale=1.0" />
<title>MimzScan - Super Blockchain Explorer</title>
<style>
  :root { --bg:#080d1a; --panel:#111a2e; --card:#17223b; --border:#25355c; --text:#e8effd; --muted:#8da0c7; --green:#10b981; --red:#ef4444; --amber:#f59e0b; --blue:#3b82f6; --cyan:#06b6d4; }
  * { box-sizing:border-box; font-family:'Segoe UI',system-ui,sans-serif; }
  body { margin:0; background:var(--bg); color:var(--text); }
  .nav { background:#0c1324; border-bottom:1px solid var(--border); padding:12px 18px; display:flex; flex-wrap:wrap; justify-content:space-between; align-items:center; gap:10px; }
  .brand { display:flex; align-items:center; gap:10px; font-weight:700; font-size:1.15rem; cursor:pointer; }
  .logo { width:30px; height:30px; border-radius:8px; background:linear-gradient(135deg,#06b6d4,#3b82f6); display:grid; place-items:center; font-weight:800; color:#fff; }
  .pill { font-size:0.72rem; padding:3px 9px; border-radius:999px; background:rgba(6,182,212,0.16); color:var(--cyan); border:1px solid rgba(6,182,212,0.4); }
  .container { max-width:1280px; margin:0 auto; padding:18px; }
  .hero { background:linear-gradient(135deg,#0f1a33,#0a1122); border:1px solid var(--border); border-radius:14px; padding:18px; margin-bottom:16px; }
  .search-row { display:flex; gap:8px; margin-top:10px; }
  input, select { background:#091020; border:1px solid var(--border); color:var(--text); border-radius:9px; padding:10px 12px; font-size:0.86rem; }
  .search-row input { flex:1; }
  button, a.btn { border:none; border-radius:8px; padding:9px 13px; font-weight:600; cursor:pointer; color:#fff; font-size:0.84rem; text-decoration:none; display:inline-block; }
  button:hover, a.btn:hover { opacity:0.92; }
  .btn-blue { background:var(--blue); } .btn-cyan { background:#0891b2; } .btn-green { background:var(--green); } .btn-red { background:var(--red); } .btn-amber { background:var(--amber); color:#111; } .btn-ghost { background:#1e2b4d; }
  .panel { background:var(--panel); border:1px solid var(--border); border-radius:12px; padding:15px; margin-bottom:16px; }
  .stats-grid { display:grid; grid-template-columns:repeat(auto-fit,minmax(220px,1fr)); gap:12px; margin-bottom:16px; }
  .stat-card { background:var(--panel); border:1px solid var(--border); border-radius:12px; padding:14px; }
  .stat-lbl { font-size:0.75rem; color:var(--muted); text-transform:uppercase; letter-spacing:0.4px; }
  .stat-val { font-size:1.25rem; font-weight:700; margin-top:5px; }
  .cols-2 { display:grid; grid-template-columns:1fr 1fr; gap:14px; }
  @media (max-width:900px) { .cols-2 { grid-template-columns:1fr; } }
  .list-item { display:flex; justify-content:space-between; align-items:center; gap:10px; padding:10px 0; border-bottom:1px solid var(--border); font-size:0.83rem; }
  .list-item:last-child { border-bottom:none; }
  .link { color:#60a5fa; cursor:pointer; text-decoration:none; font-family:monospace; }
  .link:hover { text-decoration:underline; }
  .mono { font-family:monospace; font-size:0.78rem; color:var(--muted); word-break:break-all; }
  .ok { color:var(--green); } .danger { color:var(--red); }
  .tag { font-size:0.72rem; padding:2px 8px; border-radius:6px; font-weight:700; display:inline-block; }
  .tag-in { background:rgba(16,185,129,0.18); color:#34d399; }
  .tag-out { background:rgba(245,158,11,0.2); color:#fbbf24; }
  .tag-act { background:#1c2847; color:#cbd5e1; border:1px solid var(--border); }
  .table-wrap { overflow-x:auto; }
  table { width:100%; border-collapse:collapse; font-size:0.82rem; min-width:680px; }
  th, td { text-align:left; padding:9px 7px; border-bottom:1px solid var(--border); }
  th { color:var(--muted); font-weight:600; }
  .grid-8 { display:grid; grid-template-columns:repeat(auto-fit,minmax(270px,1fr)); gap:12px; margin:14px 0; }
  .node-card { background:var(--card); border:1.5px solid var(--border); border-radius:12px; padding:13px; display:flex; flex-direction:column; gap:7px; }
  .node-card.healthy { border-color:rgba(16,185,129,0.45); }
  .node-card.broken { border-color:var(--red); box-shadow:0 0 18px rgba(239,68,68,0.4); }
  .holdings-drop { background:#0b1224; border:1px solid var(--border); border-radius:10px; padding:10px; margin-top:10px; display:none; }
  .log-box { background:#090f1d; border:1px solid var(--border); border-radius:8px; padding:10px; height:180px; overflow-y:auto; font-family:monospace; font-size:0.76rem; line-height:1.5; }
  .log-ok { color:#34d399; } .log-err { color:#f87171; } .log-info { color:#60a5fa; }
  footer { border-top:1px solid var(--border); padding:18px; text-align:center; color:var(--muted); font-size:0.8rem; margin-top:24px; }
</style>
</head>
<body>
<nav class="nav">
  <div class="brand" data-click="loadHome">
    <div class="logo">M</div>
    <span>MimzScan</span>
    <span class="pill">Super Blockchain Explorer</span>
  </div>
  <div style="display:flex;gap:8px;flex-wrap:wrap">
    <button class="btn-ghost" data-click="loadHome">Explorer Home</button>
    <a class="btn btn-cyan" href="/wallet">Open MIMZ Wallet &amp; Swap</a>
  </div>
</nav>

<div class="container">
  <div class="hero">
    <div style="font-size:1.05rem;font-weight:700">The Super Blockchain Explorer (GF(2^8) + BFT Self-Healing Network)</div>
    <div class="search-row">
      <input id="searchInput" placeholder="Search by Address (MIMZ...) / Txn Hash / Block # / DataRoot" data-keydown="doSearch" data-key="Enter" />
      <button class="btn-blue" data-click="doSearch">Search</button>
    </div>
  </div>

  <div id="mainView"></div>
</div>

<footer>
  Powered by <b>Super Blockchain (mimzChain)</b> | GF(2^8) Dual-Parity + BFT (5/8) + ECDSA P-256
</footer>

<script>
let activeAddrData = null, addrFilter = 'ALL', addrTab = 'txs', addrPage = 1, tokenView = null, currentQuery = '', navStack = [];
const PAGE_SIZE = 7;

function copyText(txt) { navigator.clipboard.writeText(txt); }

// Builds data-click / data-args attributes. The arguments are JSON-encoded and HTML-escaped, so no
// ledger value is ever parsed as JavaScript (esc() alone does NOT protect an inline onclick="...").
function A(action, ...args) { return `data-click="${action}" data-args="${esc(JSON.stringify(args))}"`; }
function csvCell(v) {
  let t = String(v ?? '');
  if (/^[=+\-@\t\r]/.test(t)) t = "'" + t;   // stop spreadsheet formula injection
  return '"' + t.replace(/"/g, '""') + '"';
}
function setAddrTab(tab) { addrTab = tab; addrPage = 1; drawAddressView(); }
function setAddrFilter() { addrFilter = this.value; addrPage = 1; drawAddressView(); }
function esc(s) { return String(s).replace(/[&<>"']/g, c => ({ '&':'&amp;', '<':'&lt;', '>':'&gt;', '"':'&quot;', "'":'&#39;' }[c])); }
// Addresses are only ever MIMZ + hex; anything else is never placed inside a JS string.
function safeAddr(a) { return /^MIMZ[0-9a-f]{36}$/.test(a) ? a : ''; }

function renderSparkline(pts) {
  if (!pts || pts.length < 2) pts = [1, 1, 2, 2, 3];
  const max = Math.max(...pts, 1), min = Math.min(...pts, 0);
  const w = 320, h = 68;
  const coords = pts.map((v, i) => {
    const x = (i / (pts.length - 1)) * w;
    const y = h - 8 - ((v - min) / (max - min || 1)) * (h - 16);
    return `${x.toFixed(1)},${y.toFixed(1)}`;
  }).join(' ');
  return `<svg viewBox="0 0 ${w} ${h}" style="width:100%;height:70px"><polyline fill="none" stroke="#06b6d4" stroke-width="2.5" points="${coords}"/></svg>`;
}

function goBack() {
  if (navStack.length > 0) {
    const prev = navStack.pop();
    if (!prev) loadHome(true);
    else { searchInput.value = prev; doSearch(true); }
  } else if (history.length > 1) {
    history.back();
  } else {
    loadHome(true);
  }
}

async function loadHome(fromPop = false) {
  if (!fromPop && currentQuery) { navStack.push(currentQuery); history.pushState({ q: '' }, ''); }
  currentQuery = '';
  const data = await (await fetch('/api/explorer/home')).json();
  mainView.innerHTML = `
    <div class="stats-grid">
      <div class="stat-card"><div class="stat-lbl">MIMZ Price (Live Pool)</div><div class="stat-val ok">$${Number(data.mimzPriceUsd).toFixed(4)}</div><div class="mono">USDT Pegged = $1.00</div></div>
      <div class="stat-card"><div class="stat-lbl">Market Cap / Supply</div><div class="stat-val">$${Number(data.marketCapUsd).toLocaleString()}</div><div class="mono">${Number(data.mimzSupply).toLocaleString()} MIMZ</div></div>
      <div class="stat-card"><div class="stat-lbl">Total Transactions</div><div class="stat-val">${Number(data.totalTxs)}</div><div class="mono">Across ${Number(data.totalBlocks)} SuperBlocks</div></div>
      <div class="stat-card"><div class="stat-lbl">Latest Block &amp; Protection</div><div class="stat-val"><span class="link" ${A('openBlock', data.latestBlockIndex)}>#${Number(data.latestBlockIndex)}</span> <span class="pill">${data.allLinksValid ? 'GF(2^8) OK' : 'CHECK'}</span></div><div class="mono">Total Heals: ${Number(data.totalHeals)} | Broken Now: ${Number(data.brokenSlotsCount)}</div></div>
    </div>

    <div class="panel">
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px">
        <b>MIMZ CHAIN TRANSACTION HISTORY (RECENT BLOCKS)</b>
        <span class="mono">O(1) ChainProof Enabled</span>
      </div>
      ${renderSparkline(data.activitySeries)}
    </div>

    <div class="cols-2">
      <div class="panel">
        <h3 style="margin:0 0 10px 0">Latest SuperBlocks</h3>
        ${data.latestBlocks.map(b => `
          <div class="list-item">
            <div>
              <div><span class="link" ${A('openBlock', b.index)}>Block #${Number(b.index)}</span> <span class="mono">${esc(b.ageText)}</span></div>
              <div class="mono">Miner/Source: ${esc(b.minerOrLabel)} | DataRoot: ${esc(b.dataRoot.slice(0,12))}...</div>
            </div>
            <div style="text-align:right">
              <span class="tag tag-act">8 slots</span>
              <div class="mono">${esc(b.rewardText)}</div>
            </div>
          </div>`).join('')}
      </div>

      <div class="panel">
        <h3 style="margin:0 0 10px 0">Latest Transactions</h3>
        ${data.latestTxs.map(t => `
          <div class="list-item">
            <div style="min-width:0">
              <div><span class="link" ${A('openTx', t.txId)}>TX# ${esc(t.txId)}</span> <span class="mono">${esc(t.ageText)}</span></div>
              <div class="mono">From <span class="link" ${A('openAddress', safeAddr(t.from))}>${esc(t.fromLabel)}</span> &rarr; To <span class="link" ${A('openAddress', safeAddr(t.to))}>${esc(t.toLabel)}</span></div>
            </div>
            <span class="tag tag-act">${Number(t.amount).toFixed(2)} ${esc(t.asset)}</span>
          </div>`).join('')}
      </div>
    </div>`;
}

async function doSearch(fromPop = false) {
  const q = searchInput.value.trim();
  if (!q) { loadHome(fromPop); return; }
  if (!fromPop && q !== currentQuery) {
    navStack.push(currentQuery);
    history.pushState({ q }, '');
  }
  currentQuery = q;
  const res = await fetch('/api/explorer/search?q=' + encodeURIComponent(q));
  searchInput.value = '';   // the searched address / hash / contract does not stay in the box after the call
  const data = await res.json();
  if (data.kind === 'address') renderAddress(data);
  else if (data.kind === 'block') renderBlock(data.block);
  else if (data.kind === 'tx') renderTx(data.tx);
  else if (data.kind === 'token') renderToken(data.token);
  else mainView.innerHTML = `<div class="panel danger">No matching Address, Txn Hash, Block #, or DataRoot found for "${esc(q)}".</div>`;
}

// Shared pager for 7-row lists (transactions, transfers, holders).
function pagerHtml(total, page, fn) {
  const pages = Math.max(1, Math.ceil(total / PAGE_SIZE));
  if (pages <= 1) return '';
  return `<div style="display:flex;gap:8px;align-items:center;justify-content:flex-end;flex-wrap:wrap;margin-top:12px">
    <button class="btn-ghost" ${page <= 1 ? 'disabled' : ''} ${A(fn, page - 1)}>&larr; Prev</button>
    <span class="mono">Page ${page} of ${pages} &middot; ${total} items</span>
    <button class="btn-ghost" ${page >= pages ? 'disabled' : ''} ${A(fn, page + 1)}>Next &rarr;</button>
  </div>`;
}
function pageSlice(arr, page) { return arr.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE); }

// Token logo, or the bundled MIMZ/USDT image, or a text badge when no logo exists.
function tokenIcon(t, size) {
  if (t.logo) return `<img src="${esc(t.logo)}" alt="${esc(t.symbol)}" width="${size}" height="${size}" style="border-radius:50%;object-fit:cover" />`;
  if (t.symbol === 'MIMZ') return `<img src="/assets/mimz.png" alt="MIMZ" width="${size}" height="${size}" style="border-radius:50%" />`;
  if (t.symbol === 'USDT') return `<img src="/assets/usdt.png" alt="USDT" width="${size}" height="${size}" style="border-radius:50%" />`;
  return `<div style="width:${size}px;height:${size}px;border-radius:50%;display:flex;align-items:center;justify-content:center;background:#1e293b;font-weight:700;font-size:0.7rem">${esc(t.symbol.slice(0, 3))}</div>`;
}

// Sub-token contract page (MCT...). Every field comes from ledger data; no compiler or ABI fields are invented.
function renderToken(t) {
  tokenView = { t, tab: 'overview', page: 1 };
  drawTokenView();
}
function setTokenTab(tab) { tokenView.tab = tab; tokenView.page = 1; drawTokenView(); }
function setTokenPage(p) { tokenView.page = p; drawTokenView(); }
function openTokenPage(contract) { if (!contract) return; searchInput.value = contract; doSearch(); }

function drawTokenView() {
  const t = tokenView.t;
  const price = Number(t.usdPrice || 0);
  const priceText = price === 0 ? '$0.0000' : (price < 0.01 ? '$' + price.toFixed(8) : '$' + price.toFixed(4));
  const created = t.createdAt ? new Date(t.createdAt).toLocaleString() : '-';
  const transfers = t.transfers || [];
  const holders = t.holderList || [];
  const transferCount = t.transferCount ?? transfers.length;
  const rules = t.rules || {};
  const tabs = [['overview', 'Overview'], ['transfers', 'Transfers'], ['holders', 'Holders'], ['info', 'Info'], ['contract', 'Contract']];
  const tabBar = `<div style="display:flex;gap:6px;flex-wrap:wrap;margin-bottom:12px">${tabs.map(([k, l]) =>
    `<button class="${tokenView.tab === k ? 'btn-blue' : 'btn-ghost'}" ${A('setTokenTab', k)}>${l}</button>`).join('')}</div>`;

  const transferTable = (list) => `<div class="table-wrap"><table><thead><tr><th>Transaction Hash</th><th>Action</th><th>Age</th><th>From</th><th>To</th><th>Amount</th></tr></thead><tbody>
    ${list.map(x => `<tr>
      <td><span class="link" ${A('openTx', x.txId)}>${esc(x.txId)}</span></td>
      <td><span class="tag tag-act">${esc(x.action)}</span></td>
      <td class="mono">${esc(x.ageText)}</td>
      <td><span class="link" ${A('openAddress', x.from)}>${esc(x.from)}</span></td>
      <td><span class="link" ${A('openAddress', x.to)}>${esc(x.to)}</span></td>
      <td><b>${Number(x.amount).toFixed(4)} ${esc(t.symbol)}</b></td>
    </tr>`).join('')}
    </tbody></table></div>`;

  const ruleLines = `
    <div class="mono" style="margin-top:6px">Mint: ${rules.issuerCanMint ? 'issuer only' : 'not allowed'}</div>
    <div class="mono">Burn: ${rules.issuerCanBurn ? 'issuer only' : 'not allowed'}</div>
    <div class="mono">Creation fee: ${rules.creationFeeUsdt ?? 10} USDT + ${rules.networkFeeMimz ?? ''} MIMZ network fee</div>`;

  let body = '';
  if (tokenView.tab === 'overview') {
    body = `
      <div class="cols-2">
        <div class="panel">
          <div class="stat-lbl">Total Supply</div><div class="stat-val">${Number(t.totalSupply).toLocaleString('en-US')} ${esc(t.symbol)}</div>
          <div class="stat-lbl" style="margin-top:10px">Price</div><div class="stat-val">${priceText}</div>
          <div class="stat-lbl" style="margin-top:10px">Holders</div><div class="stat-val">${Number(t.holders)}</div>
          <div class="stat-lbl" style="margin-top:10px">Transfers</div><div class="stat-val">${Number(transferCount)}</div>
        </div>
        <div class="panel">
          <div class="stat-lbl">Issuer</div><div style="margin:5px 0 12px;word-break:break-all"><span class="link" ${A('openAddress', t.issuer)}>${esc(t.issuer)}</span></div>
          <div class="stat-lbl">Contract</div><div class="mono" style="margin-top:5px;word-break:break-all">${esc(t.contract)} <button class="btn-ghost" style="padding:3px 8px;font-size:0.72rem" ${A('copyText', t.contract)}>Copy</button></div>
          <div class="stat-lbl" style="margin-top:12px">Rules</div>${ruleLines}
        </div>
      </div>
      <div class="panel">
        <h3 style="margin:0 0 10px 0">Latest Transfers</h3>
        ${transfers.length ? transferTable(transfers.slice(0, 5)) : '<div class="mono">No transfers yet.</div>'}
      </div>`;
  } else if (tokenView.tab === 'transfers') {
    const pages = Math.max(1, Math.ceil(transfers.length / PAGE_SIZE));
    if (tokenView.page > pages) tokenView.page = pages;
    body = `
      <div class="mono" style="margin-bottom:8px">${Number(transferCount)} transfers${transferCount > transfers.length ? ` (latest ${transfers.length} shown)` : ''}</div>
      ${transfers.length ? transferTable(pageSlice(transfers, tokenView.page)) : '<div class="mono">No transfers yet.</div>'}
      ${pagerHtml(transfers.length, tokenView.page, 'setTokenPage')}`;
  } else if (tokenView.tab === 'holders') {
    const pages = Math.max(1, Math.ceil(holders.length / PAGE_SIZE));
    if (tokenView.page > pages) tokenView.page = pages;
    const offset = (tokenView.page - 1) * PAGE_SIZE;
    body = `
      <div class="mono" style="margin-bottom:8px">${Number(t.holders)} holders${t.holders > holders.length ? ` (top ${holders.length} shown)` : ''}</div>
      <div class="table-wrap"><table><thead><tr><th>Rank</th><th>Address</th><th>Balance</th><th>Share of Supply</th></tr></thead><tbody>
        ${pageSlice(holders, tokenView.page).map((h, i) => `<tr>
          <td>${offset + i + 1}</td>
          <td><span class="link" ${A('openAddress', h.address)}>${esc(h.address)}</span>${h.label ? ` <span class="pill">${esc(h.label)}</span>` : ''}</td>
          <td><b>${Number(h.balance).toLocaleString('en-US', { maximumFractionDigits: 4 })}</b></td>
          <td>${Number(h.percent).toFixed(4)}%</td>
        </tr>`).join('')}
      </tbody></table></div>
      ${pagerHtml(holders.length, tokenView.page, 'setTokenPage')}`;
  } else if (tokenView.tab === 'info') {
    const infoRows = [
      ['Token name', t.name], ['Symbol', t.symbol], ['Contract', t.contract], ['Issuer', t.issuer],
      ['Created', created], ['Total supply', Number(t.totalSupply).toLocaleString('en-US')], ['Price', priceText],
      ['Holders', t.holders], ['Transfers', transferCount]
    ];
    body = `
      <div class="table-wrap"><table><tbody>
        ${infoRows.map(([k, v]) => `<tr><td style="width:220px"><b>${esc(k)}</b></td><td style="word-break:break-all">${esc(String(v))}</td></tr>`).join('')}
      </tbody></table></div>
      <h3 style="margin:16px 0 6px 0">Rules</h3>${ruleLines}`;
  } else {
    body = `
      <div class="stat-lbl">Contract address</div>
      <div class="mono" style="margin:6px 0 12px;word-break:break-all">${esc(t.contract)} <button class="btn-ghost" style="padding:3px 8px;font-size:0.72rem" ${A('copyText', t.contract)}>Copy</button></div>
      <div class="stat-lbl">Token type</div>
      <div style="margin:6px 0 12px">Sub-token recorded on the MimzChain ledger.</div>
      <div class="stat-lbl">Source code / ABI</div>
      <div style="margin:6px 0 12px">Not applicable. Sub-tokens are ledger records and have no deployed bytecode.</div>
      <div class="stat-lbl">Issuer</div>
      <div style="margin:6px 0 12px;word-break:break-all"><span class="link" ${A('openAddress', t.issuer)}>${esc(t.issuer)}</span></div>
      <div class="stat-lbl">Rules</div>${ruleLines}`;
  }

  mainView.innerHTML = `
    <div class="panel">
      <div style="display:flex;gap:14px;align-items:center;flex-wrap:wrap">
        ${tokenIcon(t, 56)}
        <div><h3 style="margin:0">${esc(t.name)}</h3><div class="mono">${esc(t.symbol)} &middot; ${priceText}</div></div>
        <button class="btn-ghost" style="margin-left:auto" data-click="goBack">&larr; Back</button>
      </div>
    </div>
    <div class="panel">${tabBar}${body}</div>`;
}

async function openAddress(addr) { searchInput.value = addr; await doSearch(); }
async function openBlock(idx) { searchInput.value = String(idx); await doSearch(); }
async function openTx(txId) { searchInput.value = txId; await doSearch(); }

function renderAddress(d) {
  activeAddrData = d;
  addrFilter = 'ALL';
  addrTab = 'txs';
  addrPage = 1;
  drawAddressView();
}

// Transactions for the active tab and direction filter (all pages).
function currentAddrList() {
  let list = activeAddrData.txs;
  if (addrTab === 'tokens') list = list.filter(t => t.asset !== 'MIMZ');
  if (addrFilter === 'IN') list = list.filter(t => t.direction === 'IN');
  if (addrFilter === 'OUT') list = list.filter(t => t.direction === 'OUT');
  return list;
}
function setAddrPage(p) { addrPage = p; drawAddressView(); }

function drawAddressView() {
  const d = activeAddrData;
  const qTok = (document.getElementById('tokSearch')?.value || '').toLowerCase();
  const filteredHoldings = d.holdings.filter(h => h.symbol.toLowerCase().includes(qTok) || h.name.toLowerCase().includes(qTok));

  const list = currentAddrList();
  const totalPages = Math.max(1, Math.ceil(list.length / PAGE_SIZE));
  if (addrPage > totalPages) addrPage = totalPages;

  mainView.innerHTML = `
    <div class="panel">
      <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px">
        <div>
          <span class="pill">${esc(d.label)}</span>
          <h3 style="margin:8px 0 4px 0">Address</h3>
          <div class="mono" style="color:#93c5fd;font-size:0.86rem">${esc(d.address)} <button class="btn-ghost" style="padding:3px 8px;font-size:0.72rem" ${A('copyText', d.address)}>Copy</button></div>
        </div>
        <button class="btn-ghost" data-click="goBack">&larr; Back</button>
      </div>
    </div>

    <div class="cols-2">
      <div class="panel">
        <h3 style="margin:0 0 10px 0">Overview</h3>
        <div class="stat-lbl">MIMZ Balance</div>
        <div class="stat-val">${Number(d.mimzBalance).toLocaleString()} MIMZ</div>
        <div class="stat-lbl" style="margin-top:10px">MIMZ Value</div>
        <div class="stat-val ok">$${Number(d.mimzValueUsd).toFixed(2)}</div>
        <div class="stat-lbl" style="margin-top:12px">Token Holdings</div>
        <button class="btn-ghost" style="width:100%;text-align:left;margin-top:5px" data-click="toggleHoldings">$${Number(d.totalTokenUsd).toFixed(2)} (${Number(d.tokenCount)} Tokens) &#9662;</button>
        <div class="holdings-drop" id="holdingsDrop">
          <input id="tokSearch" placeholder="Search for Token Name..." style="width:100%;margin-bottom:8px" data-input="filterHoldings" />
          <div id="holdingsList">${renderHoldingsRows(filteredHoldings)}</div>
        </div>
      </div>

      <div class="panel">
        <h3 style="margin:0 0 10px 0">More Info</h3>
        <div class="stat-lbl">Transactions Recorded</div>
        <div style="margin:6px 0 12px 0"><b>${Number(d.txCount)}</b> total transactions</div>
        <div class="stat-lbl">Transactions Sent</div>
        <div class="mono" style="margin:4px 0">Latest: ${esc(d.latestSentAge)}</div>
        <div class="mono" style="margin-bottom:12px">First : ${esc(d.firstSentAge)}</div>
        <div class="stat-lbl">Funded By</div>
        <div style="margin-top:5px"><span class="link" ${A('openAddress', d.fundedBy)}>${esc(d.fundedBy)}</span> <span class="mono">(${esc(d.fundedByAge)})</span></div>
      </div>
    </div>

    <div class="panel">
      <div style="display:flex;justify-content:space-between;flex-wrap:wrap;gap:8px;margin-bottom:12px">
        <div style="display:flex;gap:6px">
          <button class="${addrTab==='txs'?'btn-blue':'btn-ghost'}" ${A('setAddrTab','txs')}>Transactions</button>
          <button class="${addrTab==='tokens'?'btn-blue':'btn-ghost'}" ${A('setAddrTab','tokens')}>Token Transfers</button>
          <button class="${addrTab==='assets'?'btn-blue':'btn-ghost'}" ${A('setAddrTab','assets')}>Assets (${Number(d.tokenCount)})</button>
        </div>
        <div style="display:flex;gap:6px;flex-wrap:wrap">
          <select data-change="setAddrFilter" style="padding:6px 10px">
            <option value="ALL" ${addrFilter==='ALL'?'selected':''}>Filter: ALL</option>
            <option value="IN" ${addrFilter==='IN'?'selected':''}>IN Only</option>
            <option value="OUT" ${addrFilter==='OUT'?'selected':''}>OUT Only</option>
          </select>
          <button class="btn-cyan" data-click="downloadCsv">Download Page Data (CSV)</button>
        </div>
      </div>

      ${addrTab === 'assets' ? `
        <div class="table-wrap"><table><thead><tr><th>Token</th><th>Name</th><th>Balance</th><th>Price (USD)</th><th>Value (USD)</th></tr></thead><tbody>
          ${d.holdings.map(h => `<tr><td>${h.contract ? `<span class="link" ${A('openTokenPage', h.contract)}>` : ''}<b>${esc(h.symbol)}</b>${h.contract ? '</span>' : ''}</td><td>${esc(h.name)}</td><td>${Number(h.balance).toFixed(4)}</td><td>$${Number(h.usdPrice).toFixed(4)}</td><td class="ok">$${Number(h.usdValue).toFixed(2)}</td></tr>`).join('')}
        </tbody></table></div>
      ` : `
        <div class="table-wrap"><table><thead><tr><th>Transaction Hash</th><th>Action</th><th>Age</th><th>From</th><th></th><th>To</th><th>Amount</th><th>Txn Fee</th></tr></thead><tbody>
          ${pageSlice(list, addrPage).map(t => `<tr>
            <td><span class="link" ${A('openTx', t.txId)}>${esc(t.txId)}</span></td>
            <td><span class="tag tag-act">${esc(t.action)}</span></td>
            <td class="mono">${esc(t.ageText)}</td>
            <td><span class="link" ${A('openAddress', t.from)}>${esc(t.fromLabel)}</span></td>
            <td><span class="tag ${t.direction==='IN'?'tag-in':'tag-out'}">${esc(t.direction)}</span></td>
            <td><span class="link" ${A('openAddress', safeAddr(t.to))}>${esc(t.toLabel)}</span></td>
            <td><b>${Number(t.amount).toFixed(4)} ${esc(t.asset)}</b></td>
            <td class="mono">${esc(t.fee)}</td>
          </tr>`).join('')}
        </tbody></table></div>
        ${pagerHtml(list.length, addrPage, 'setAddrPage')}
      `}
    </div>`;
}

function renderHoldingsRows(items) {
  if (!items.length) return '<div class="mono">No tokens held.</div>';
  return items.map(h => {
    const clickable = h.contract ? ` style="cursor:pointer" ${A('openTokenPage', h.contract)}` : '';
    return `<div class="list-item"${clickable}><div style="display:flex;gap:10px;align-items:center">${tokenIcon(h, 30)}<div><b>${esc(h.name)} (${esc(h.symbol)})</b><div class="mono">${Number(h.balance).toFixed(4)} ${esc(h.symbol)}</div></div></div><div style="text-align:right"><b>$${Number(h.usdValue).toFixed(2)}</b><div class="mono">@ $${Number(h.usdPrice).toFixed(4)}</div></div></div>`;
  }).join('');
}
function toggleHoldings() {
  const el = document.getElementById('holdingsDrop');
  el.style.display = el.style.display === 'block' ? 'none' : 'block';
}
function filterHoldings() {
  const q = tokSearch.value.toLowerCase();
  const f = activeAddrData.holdings.filter(h => h.symbol.toLowerCase().includes(q) || h.name.toLowerCase().includes(q));
  holdingsList.innerHTML = renderHoldingsRows(f);
}
// Exports only the rows on the page currently shown (same tab and filter).
function downloadCsv() {
  const rows = ['TxId,Block,Action,Age,From,Direction,To,Amount,Asset'];
  pageSlice(currentAddrList(), addrPage).forEach(t => rows.push([t.txId, t.blockIndex, t.action, t.ageText, t.from, t.direction, t.to, t.amount, t.asset].map(csvCell).join(',')));
  const blob = new Blob([rows.join('\n')], { type:'text/csv' });
  const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = `${activeAddrData.address.slice(0,12)}_txs_page${addrPage}.csv`; a.click();
}

function renderBlock(blk) {
  mainView.innerHTML = `
    <div class="panel">
      <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px">
        <h3 style="margin:0">SuperBlock #${Number(blk.index)} <span class="pill">${esc(blk.ageText)}</span></h3>
        <button class="btn-ghost" data-click="goBack">&larr; Back</button>
      </div>
      <div class="mono" style="margin-top:10px"><b>Immutable DataRoot:</b> <span class="ok">${esc(blk.dataRoot)}</span></div>
      <div class="mono"><b>PrevDataRoot Link :</b> ${esc(blk.prevDataRoot)} (${blk.linkValid ? '<span class="ok">Valid</span>' : '<span class="danger">Invalid</span>'})</div>
      <div class="mono"><b>PoW Miner / Nonce :</b> ${esc(blk.miner)} | Nonce: ${esc(blk.nonce)}</div>
    </div>

    <div class="grid-8">
      ${blk.slots.map((s, idx) => `
        <div class="node-card ${s.isValid?'healthy':'broken'}">
          <div style="display:flex;justify-content:space-between;align-items:center">
            <b>Node #${Number(s.slotId)}</b>
            <span class="tag ${s.isValid?'tag-in':'tag-out'}">${s.isValid?'HEALTHY':'COMPROMISED'}</span>
          </div>
          <div style="background:#091020;padding:8px;border-radius:8px;font-size:0.8rem">${esc(s.summary)}</div>
          <div class="mono">Heals: ${Number(s.healCount)} | BFT Votes: ${Number(s.bftVotesCount)}/8 | ${s.sigVerified ? 'Signed (server-held key)' : 'System'}</div>
          <div class="mono">Hash: ${esc(s.hash.slice(0,20))}...</div>
          <div class="mono">ChainProof O(1): ${esc(s.chainProof.slice(0,20))}...</div>        </div>`).join('')}
    </div>`;
}

function renderTx(tx) {
  mainView.innerHTML = `
    <div class="panel">
      <div style="display:flex;justify-content:space-between;align-items:center">
        <h3 style="margin:0">Transaction Details</h3>
        <button class="btn-ghost" data-click="goBack">&larr; Back</button>
      </div>
      <div class="list-item"><span class="stat-lbl">Txn Hash</span><span class="mono">${esc(tx.txId)}</span></div>
      <div class="list-item"><span class="stat-lbl">Status</span><span class="tag tag-in">Success (GF(2^8) Protected)</span></div>
      <div class="list-item"><span class="stat-lbl">SuperBlock</span><span class="link" ${A('openBlock', tx.blockIndex)}>Block #${Number(tx.blockIndex)}</span></div>
      <div class="list-item"><span class="stat-lbl">Age</span><span>${esc(tx.ageText)}</span></div>
      <div class="list-item"><span class="stat-lbl">From</span><span class="link" ${A('openAddress', tx.from)}>${esc(tx.from)}</span></div>
      <div class="list-item"><span class="stat-lbl">To</span><span class="link" ${A('openAddress', tx.to)}>${esc(tx.to)}</span></div>
      <div class="list-item"><span class="stat-lbl">Value</span><b>${Number(tx.amount).toFixed(6)} ${esc(tx.asset)}</b></div>
      <div class="list-item"><span class="stat-lbl">Action / Note</span><span>${esc(tx.action)} — ${esc(tx.note)}</span></div>
      <div class="list-item"><span class="stat-lbl">ECDSA Signature</span><span class="mono">${esc(tx.signature || 'Not user-signed (system issued by ' + tx.from + ')')}</span></div>
    </div>`;
}


// Inline on*="" handlers are not used: elements name an action in data-click / data-change / data-input /
// data-keydown (JSON arguments in data-args) and one delegated listener per event runs it from this allowlist.
const ACTIONS = {
  loadHome, goBack, doSearch, openBlock, openTx, openAddress, openTokenPage, copyText, setTokenTab, setTokenPage,
  setAddrPage, setAddrTab, setAddrFilter, toggleHoldings, filterHoldings, downloadCsv
};
function runAction(el, attr) {
  const fn = ACTIONS[el.getAttribute(attr)];
  if (fn) fn.apply(el, JSON.parse(el.getAttribute('data-args') || '[]'));
}
['click', 'change', 'input'].forEach(ev => document.addEventListener(ev, e => {
  const el = e.target.closest('[data-' + ev + ']');
  if (el) runAction(el, 'data-' + ev);
}));
document.addEventListener('keydown', e => {
  const el = e.target.closest('[data-keydown]');
  if (el && e.key === el.getAttribute('data-key')) runAction(el, 'data-keydown');
});

history.replaceState({ q: '' }, '');
window.addEventListener('popstate', e => {
  const q = (e.state && e.state.q) ? e.state.q : '';
  if (!q) loadHome(true);
  else { searchInput.value = q; doSearch(true); }
});
loadHome(true);
// Opened from a wallet token row as /?contract=MCT... : show that token's page directly.
const contractParam = new URLSearchParams(location.search).get('contract');
if (contractParam) {
  searchInput.value = contractParam;
  history.replaceState(null, '', location.pathname);   // keep the contract out of the address bar and history
  doSearch();
}
</script>
</body>
</html>
""";
    }
}