namespace MimzChainWeb
{
    public static class WalletUi
    {
        public const string Html = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8" />
<meta name="viewport" content="width=device-width, initial-scale=1.0" />
<title>Mimzcoin Wallet - Super Blockchain</title>
<style>
  :root { --bg:#080d1a; --panel:#111a2e; --card:#17223b; --border:#25355c; --text:#e8effd; --muted:#8da0c7; --green:#10b981; --blue:#3b82f6; --cyan:#06b6d4; --amber:#f59e0b; --red:#ef4444; --purple:#8b5cf6; }
  * { box-sizing:border-box; font-family:'Segoe UI',system-ui,sans-serif; }
  body { margin:0; background:var(--bg); color:var(--text); padding:14px 14px 74px 14px; }
  .wrap { max-width:500px; margin:0 auto; display:flex; flex-direction:column; gap:12px; }
  .panel { background:var(--panel); border:1px solid var(--border); border-radius:14px; padding:16px; }
  .hero { background:linear-gradient(135deg,#0f2a5c,#091938); border:1px solid #2b4c87; }
  .top { display:flex; justify-content:space-between; align-items:center; gap:8px; }
  .brand { display:flex; align-items:center; gap:8px; font-weight:700; font-size:1.1rem; }
  .logo { width:32px; height:32px; border-radius:50%; background:linear-gradient(135deg,#06b6d4,#3b82f6); display:grid; place-items:center; font-weight:800; color:#fff; }
  .pill { font-size:0.72rem; padding:3px 9px; border-radius:999px; background:rgba(6,182,212,0.16); color:var(--cyan); border:1px solid rgba(6,182,212,0.4); }
  .pill-ok { background:rgba(16,185,129,0.16); color:var(--green); border-color:rgba(16,185,129,0.4); }
  .pill-bad { background:rgba(239,68,68,0.16); color:#fca5a5; border-color:rgba(239,68,68,0.4); }
  button, a.btn { border:none; border-radius:9px; padding:9px 12px; font-weight:600; cursor:pointer; color:#fff; font-size:0.84rem; text-decoration:none; display:inline-block; text-align:center; }
  button:hover { opacity:0.92; }
  button, a, select, input { touch-action:manipulation; }
  .btn-blue { background:var(--blue); } .btn-cyan { background:#0891b2; } .btn-green { background:var(--green); } .btn-amber { background:var(--amber); color:#111; } .btn-ghost { background:#1e2b4d; color:var(--text); } .btn-purple { background:var(--purple); } .btn-red { background:var(--red); }
  input, select, textarea { width:100%; background:#091020; border:1px solid var(--border); color:var(--text); border-radius:9px; padding:10px; font-size:0.86rem; margin-top:6px; }
  .row { display:flex; gap:8px; flex-wrap:wrap; align-items:center; }
  .sub-bar { display:flex; gap:6px; flex-wrap:wrap; }
  .sub-btn { background:#10192e; border:1px solid var(--border); color:var(--muted); padding:6px 12px; border-radius:999px; font-size:0.78rem; }
  .sub-btn.active { background:var(--cyan); color:#04101a; border-color:var(--cyan); font-weight:700; }
  .actions-4 { display:grid; grid-template-columns:repeat(4,1fr); gap:8px; }
  .detail-bar { display:flex; justify-content:space-between; align-items:center; gap:8px; padding:4px 2px; }
  .detail-bar b { font-size:1.02rem; }
  .act-btn { background:#131f3a; border:1px solid var(--border); border-radius:12px; padding:10px 4px; display:flex; flex-direction:column; align-items:center; gap:4px; font-size:0.78rem; color:var(--text); }
  .addr { font-family:monospace; font-size:0.75rem; color:#93c5fd; word-break:break-all; background:#081022; padding:8px 10px; border-radius:8px; margin-top:8px; display:flex; justify-content:space-between; align-items:center; gap:8px; }
  .seed-box { font-family:monospace; font-size:0.84rem; color:#fde68a; background:#141207; border:1px solid #785a12; padding:12px; border-radius:10px; line-height:1.7; margin:10px 0; }
  .tok-row { display:flex; justify-content:space-between; align-items:center; padding:10px 0; border-bottom:1px solid var(--border); }
  .tok-row:last-child { border-bottom:none; }
  .tok-ico { width:34px; height:34px; border-radius:50%; background:#1b2c52; border:1px solid var(--cyan); display:grid; place-items:center; font-weight:700; font-size:0.75rem; color:var(--cyan); }
  .swap-box { background:#0a1122; border:1px solid var(--border); border-radius:12px; padding:12px; margin-top:8px; }
  .mini-btn { padding:3px 7px; font-size:0.72rem; border-radius:6px; background:#1f2e54; }
  .tabs-2 { display:inline-flex; background:#091020; border:1px solid var(--border); border-radius:999px; padding:3px; margin-bottom:8px; }
  .tab-pill { padding:5px 14px; border-radius:999px; font-size:0.8rem; cursor:pointer; color:var(--muted); font-weight:600; }
  .tab-pill.active { background:var(--cyan); color:#04101a; }
  .mono { font-family:monospace; font-size:0.74rem; color:var(--muted); overflow-wrap:anywhere; }
  .ok { color:var(--green); } .err { color:var(--red); }
  .status { font-size:0.82rem; min-height:20px; margin-top:8px; }
  .bottom-nav { position:fixed; bottom:0; left:0; right:0; background:#0c1324; border-top:1px solid var(--border); display:flex; justify-content:space-around; padding:8px 4px; z-index:20; }
  .bnav-btn { background:none; border:none; color:var(--muted); font-size:0.72rem; display:flex; flex-direction:column; align-items:center; gap:2px; padding:4px 8px; }
  .bnav-btn.active { color:var(--cyan); font-weight:700; }
  input, textarea { direction:ltr; text-align:left; }
  .mini-btn, button { white-space:nowrap; }
</style>
  <meta name="theme-color" content="#0b1220" />
  <meta name="mobile-web-app-capable" content="yes" />
  <meta name="apple-mobile-web-app-capable" content="yes" />
  <meta name="apple-mobile-web-app-title" content="MimzWallet" />
  <link rel="manifest" href="/manifest.json" />
  <link rel="apple-touch-icon" href="/icon-192.png" />
  <link rel="icon" type="image/png" href="/icon-192.png" />
  <script src="/qrcode.min.js"></script>
</head>
<body>
<div class="wrap">
  <div class="top">
    <div class="brand"><img src="/assets/mimz.png" alt="MIMZ" width="32" height="32" style="border-radius:50%" /><span>Mimzcoin</span></div>
    <div class="row">
      <button class="btn-ghost" style="padding:5px 10px;font-size:0.76rem" id="langBtn" data-click="toggleLang">&#1593;&#1585;&#1576;&#1610;</button>
      <span class="pill pill-ok" id="netPill">Online</span>
      <button class="btn-ghost" style="padding:5px 10px;font-size:0.76rem;display:none" id="lockBtn" data-click="lockWallet">Lock</button>
      <a class="btn btn-ghost" style="padding:5px 10px;font-size:0.76rem" href="/" target="_blank" rel="noopener">Explorer</a>
    </div>
  </div>

    <div id="testnetBanner" style="margin:0 0 12px 0;padding:8px 12px;border-radius:10px;border:1px solid rgba(245,158,11,0.45);background:rgba(245,158,11,0.12);color:#fbbf24;font-size:0.78rem;line-height:1.4;text-align:center">
    <strong>TESTNET ONLY</strong> &middot; Do not use real seed phrases or real funds &mdash; &#1588;&#1576;&#1603;&#1577; &#1578;&#1580;&#1585;&#1610;&#1576;&#1610;&#1577; &#1601;&#1602;&#1591; &#1576;&#1583;&#1608;&#1606; &#1571;&#1605;&#1608;&#1575;&#1604; &#1571;&#1608; &#1603;&#1604;&#1605;&#1575;&#1578; &#1581;&#1602;&#1610;&#1602;&#1610;&#1577;
  </div>

  <!-- 1. WELCOME VIEW -->
  <div id="viewWelcome" class="panel" style="display:none;text-align:center;padding:26px 18px">
    <div class="logo" style="width:52px;height:52px;font-size:1.4rem;margin:0 auto 12px auto">M</div>
    <h2 style="margin:0 0 8px 0" data-i18n="welcomeTitle">Welcome to Mimzcoin</h2>
    <p class="mono" style="font-size:0.84rem;line-height:1.5;margin-bottom:20px" data-i18n="welcomeSub">Your wallet is protected by a password, and you can always restore it with the recovery words.</p>
    <button class="btn-cyan" style="width:100%;padding:12px;margin-bottom:10px" data-click="startCreate" data-i18n="btnCreate">Create a new wallet</button>
    <button class="btn-ghost" style="width:100%;padding:12px" data-click="showView" data-args="[&quot;viewRestore&quot;]" data-i18n="btnHaveWords">I have recovery words</button>
  </div>

  <!-- 2. CREATE SEED VIEW -->
  <div id="viewCreate" class="panel" style="display:none">
    <h3 style="margin:0 0 6px 0" data-i18n="saveSeedTitle">Save your 12 recovery words</h3>
    <div class="mono" data-i18n="saveSeedWarn">Write these 12 words down safely. After entering the wallet, they will stay hidden.</div>
    <div class="seed-box" id="newSeedText"></div>
    <button class="btn-ghost" style="width:100%;margin-bottom:10px" data-click="copyNewSeed" data-i18n="copyWords">Copy 12 Words</button>
    <input id="createPass1" type="password" placeholder="New password (min 12 chars)" />
    <input id="createPass2" type="password" placeholder="Confirm password" />
    <div class="status" id="createErr"></div>
    <button class="btn-cyan" style="width:100%;margin-top:8px;padding:11px" data-click="finishCreate" data-i18n="enterWallet">Enter Wallet</button>
    <button class="btn-ghost" style="width:100%;margin-top:8px" data-click="showView" data-args="[&quot;viewWelcome&quot;]" data-i18n="back">Back</button>
  </div>

  <!-- 3. RESTORE WALLET VIEW -->
  <div id="viewRestore" class="panel" style="display:none">
    <h3 style="margin:0 0 6px 0" data-i18n="restoreTitle">Restore wallet</h3>
    <div class="mono" data-i18n="restoreSub">Enter the 12 recovery words in order, then choose a new password for this device.</div>
    <textarea id="restoreWords" rows="3" placeholder="word1 word2 word3 ..."></textarea>
    <input id="restorePass1" type="password" placeholder="New password (min 12 chars)" />
    <input id="restorePass2" type="password" placeholder="Confirm password" />
    <div class="status" id="restoreErr"></div>
    <button class="btn-cyan" style="width:100%;margin-top:8px;padding:11px" data-click="finishRestore" data-i18n="restoreBtn">Restore</button>
    <button class="btn-ghost" style="width:100%;margin-top:8px" data-click="showView" data-args="[&quot;viewWelcome&quot;]" data-i18n="back">Back</button>
  </div>

  <!-- 4. LOCK / UNLOCK VIEW -->
  <div id="viewUnlock" class="panel" style="display:none;text-align:center">
    <h3 style="margin:0 0 8px 0" data-i18n="unlockTitle">Unlock Mimzcoin Wallet</h3>
    <input id="unlockPass" type="password" placeholder="Enter wallet password" data-keydown="doUnlock" data-key="Enter" />
    <div class="status" id="unlockErr"></div>
    <button class="btn-cyan" style="width:100%;margin-top:8px;padding:11px" data-click="doUnlock" data-i18n="unlockBtn">Unlock</button>
    <button class="btn-ghost" style="width:100%;margin-top:10px" data-click="resetLocalVault" data-i18n="switchWords">Use different recovery words</button>
  </div>

  <!-- 5. MAIN WALLET APP -->
  <div id="viewApp" style="display:none;flex-direction:column;gap:12px">
    <div class="detail-bar" id="detailBar" style="display:none">
      <button class="btn-ghost" style="padding:6px 12px;font-size:0.82rem" data-i18n="back" data-click="openSection" data-args="[&quot;home&quot;]">Back</button>
      <b id="detailTitle"></b>
      <span style="width:60px"></span>
    </div>

    <div class="sub-bar" id="subBar"></div>

    <div class="panel hero" id="heroPanel">
      <div class="row" style="justify-content:space-between">
        <span class="mono" id="accLabel">Wallet 1 (Master)</span>
        <span class="pill" id="masterBadge" style="display:none">MASTER FOUNDER</span>
      </div>
      <div style="font-size:1.9rem;font-weight:800;margin:4px 0" id="usdTotal">$0.00</div>
      <div style="font-size:0.95rem;color:#93c5fd"><b id="mimzBal">0.0000</b> MIMZ</div>
      <div class="addr">
        <span id="activeAddr">--</span>
        <button class="mini-btn" data-click="copyActiveAddr">Copy</button>
      </div>
      <div id="heroMasterMint" class="row" style="display:none;margin-top:10px">
        <input id="heroUsdtAmt" type="number" value="10000" min="1" style="flex:1;margin:0;padding:8px" />
        <button class="btn-green" data-click="mintUsdtQuick">+ Mint USDT ($1)</button>
      </div>
    </div>

    <div class="actions-4" id="actionsBar">
      <button class="act-btn" data-click="openSection" data-args="[&quot;send&quot;]"><span>&#8599;</span><span data-i18n="send">Send</span></button>
      <button class="act-btn" data-click="openSection" data-args="[&quot;recv&quot;]"><span>&#8601;</span><span data-i18n="receive">Receive</span></button>
      <button class="act-btn" data-click="openSection" data-args="[&quot;swap&quot;]"><span>&#8646;</span><span data-i18n="swap">Swap</span></button>
      <button class="act-btn" data-click="openSection" data-args="[&quot;miner&quot;]"><span>&#127873;</span><span>Grant</span></button>
    </div>

    <!-- HOME -->
    <div id="secHome" style="display:flex;flex-direction:column;gap:12px">
      <div class="panel">
        <h3 style="margin:0 0 8px 0;font-size:0.98rem" data-i18n="tokens">Tokens</h3>
        <div id="tokensList"></div>
      </div>
      <div class="panel">
        <h3 style="margin:0 0 8px 0;font-size:0.98rem" data-i18n="activity">Activity</h3>
        <div id="activityList"></div>
      </div>
      <div class="panel">
        <h3 style="margin:0 0 8px 0;font-size:0.98rem" data-i18n="latestBlocks">Latest SuperBlocks</h3>
        <div id="latestBlocksList"></div>
      </div>
    </div>

    <!-- SEND -->
    <div id="secSend" class="panel" style="display:none">
      <h3 style="margin:0 0 8px 0" data-i18n="send">Send</h3>
      <select id="sendAsset"></select>
      <input id="sendTo" placeholder="Recipient Address (MIMZ...)" />
      <input id="sendAmt" type="number" step="any" min="0" placeholder="Amount" />
      <button class="btn-blue" style="width:100%;margin-top:10px" data-click="doSend">Sign (ECDSA) &amp; Send</button>
    </div>

    <!-- RECEIVE -->
    <div id="secRecv" class="panel" style="display:none;text-align:center">
      <h3 style="margin:0 0 8px 0" data-i18n="receive">Receive</h3>
      <div id="identicon" style="margin:8px auto;background:#ffffff;padding:22px;border-radius:12px;width:fit-content;line-height:0"></div>
      <div class="addr" style="justify-content:center"><span id="recvAddr">--</span></div>
      <button class="btn-cyan" style="width:100%;margin-top:8px" data-click="copyActiveAddr">Copy Receive Address</button>
    </div>

    <!-- SWAP -->
    <div id="secSwap" class="panel" style="display:none">
      <div class="row" style="justify-content:space-between">
        <div class="tabs-2">
          <div class="tab-pill active" id="pillMarket" data-click="setSwapMode" data-args="[&quot;market&quot;]">Market</div>
          <div class="tab-pill" id="pillLimit" data-click="setSwapMode" data-args="[&quot;limit&quot;]">Limit</div>
        </div>
        <span class="pill">Fee 0.25%</span>
        <select id="slippage" style="width:auto;margin:0;padding:4px 6px" title="Slippage tolerance"><option value="0.5">0.5%</option><option value="1">1%</option><option value="2">2%</option></select>
      </div>

      <div class="swap-box">
        <div class="row" style="justify-content:space-between">
          <span class="mono">From (Bal: <b id="swapFromBal">0</b>)</span>
          <div class="row"><button class="mini-btn" data-click="setSwapPct" data-args="[1]">Max</button><button class="mini-btn" data-click="setSwapPct" data-args="[0.5]">50%</button></div>
        </div>
        <div class="row" style="margin-top:6px">
          <select id="swapFrom" style="width:36%;margin:0" data-change="updateQuote"></select>
          <input id="swapAmt" type="number" step="any" min="0" value="10" style="width:60%;margin:0" data-input="updateQuote" />
        </div>
        <div class="mono" style="text-align:right;margin-top:4px" id="swapFromUsd">~$0.00</div>
      </div>

      <div style="text-align:center;margin:6px 0"><button class="btn-ghost" data-click="flipSwap">&darr;&uarr;</button></div>

      <div class="swap-box">
        <div class="row" style="justify-content:space-between">
          <span class="mono">To (Bal: <b id="swapToBal">0</b>)</span>
        </div>
        <div class="row" style="margin-top:6px">
          <select id="swapTo" style="width:36%;margin:0" data-change="updateQuote"></select>
          <input id="swapOutPreview" readonly value="0" style="width:60%;margin:0;color:var(--cyan);font-weight:700" />
        </div>
        <div class="mono" style="text-align:right;margin-top:4px" id="swapToUsd">~$0.00</div>
      </div>

      <div id="limitControls" class="swap-box" style="display:none">
        <div class="row" style="justify-content:space-between">
          <span class="mono">Target Rate (<span id="limPairLbl"></span>)</span>
          <div class="row">
            <button class="mini-btn" data-click="adjLimit" data-args="[-0.01]">-1%</button>
            <button class="mini-btn" data-click="adjLimit" data-args="[-0.05]">-5%</button>
            <button class="mini-btn" data-click="adjLimit" data-args="[-0.1]">-10%</button>
          </div>
        </div>
        <input id="limitRateInput" type="number" step="any" min="0" placeholder="Target rate..." />
        <div class="mono" style="margin-top:6px">Order expires after (hours, 1-720)</div>
        <input id="limitExpiryHours" type="number" step="1" min="1" max="720" value="168" placeholder="Expires in hours" />
        <div class="mono" style="margin-top:4px">Market Rate: <b id="limMarketRef">--</b></div>
      </div>

      <div class="mono" style="margin:8px 0" id="quoteDetails">Select tokens &amp; amount...</div>
      <button class="btn-cyan" style="width:100%;padding:11px" id="swapSubmitBtn" data-click="submitSwap">Swap</button>

      <div class="swap-box" style="margin-top:12px;padding:10px;background:#0b111d;border:1px solid rgba(148,163,184,.2)" id="chartBox">
        <div class="row" style="justify-content:space-between;align-items:center">
          <div>
            <b id="chartPairTitle" style="font-size:14px">Price Chart</b>
            <span id="chartLastPrice" class="mono" style="margin-left:6px;font-size:13px;font-weight:700"></span>
          </div>
          <span id="chartChange" class="ok" style="font-weight:700">0.00%</span>
        </div>
        <div class="row" style="justify-content:space-between;align-items:center;margin-top:6px;gap:4px;flex-wrap:wrap">
          <div id="chartMaLegend" class="mono" style="font-size:10px;display:flex;gap:8px;flex-wrap:wrap"></div>
          <div style="display:flex;gap:4px">
            <button type="button" class="pill" id="ctBtn30" data-click="setChartRange" data-args="[30]" style="cursor:pointer;font-size:10px;padding:2px 7px">30</button>
            <button type="button" class="pill" id="ctBtn100" data-click="setChartRange" data-args="[100]" style="cursor:pointer;font-size:10px;padding:2px 7px">100</button>
            <button type="button" class="pill" id="ctBtn300" data-click="setChartRange" data-args="[300]" style="cursor:pointer;font-size:10px;padding:2px 7px">300</button>
            <button type="button" class="pill" id="ctBtn1000" data-click="setChartRange" data-args="[1000]" style="cursor:pointer;font-size:10px;padding:2px 7px">All</button>
          </div>
        </div>
        <div id="chartSvg" style="margin-top:6px"></div>
      </div>

      <div id="openOrdersBox" style="margin-top:10px"></div>
    </div>

    <!-- PUBLIC GRANT (mining has been retired) -->
    <div id="secMiner" class="panel" style="display:none">
      <h3 style="margin:0 0 8px 0">Public Grant: 0.5 MIMZ per wallet</h3>
      <div class="mono">Each wallet can claim 0.5 MIMZ once. The grant covers the first 50,000 wallets only.</div>
      <div class="mono" id="grantSubNote" style="display:none;color:var(--red,#ef4444);margin-top:6px">The grant is for the primary wallet only (Wallet 1). Sub-wallets cannot claim it. Switch to Wallet 1 to claim.</div>
      <div class="swap-box" style="margin:10px 0">
        <div>Claimed: <b id="grantStatus">loading...</b></div>
      </div>
      <button class="btn-green" style="width:100%;padding:11px" id="grantBtn" data-click="claimGrant">Claim 0.5 MIMZ</button>
    </div>

    <!-- LIQUIDITY & MASTER USDT MINT -->
    <div id="secLiq" class="panel" style="display:none">
      <h3 style="margin:0 0 8px 0" data-i18n="liqTitle">Real Wallet Liquidity Pools</h3>
      <div id="masterUsdtBox" class="swap-box" style="display:none;border-color:var(--green);margin-bottom:10px">
        <b class="ok">Master Founder Authority: Mint USDT ($1.00)</b>
        <div class="row" style="margin-top:6px">
          <input id="mintUsdtAmt" type="number" value="10000" min="1" style="flex:1;margin:0" />
          <button class="btn-green" data-click="mintUsdt">Mint USDT</button>
        </div>
      </div>
      <div id="masterMimzBox" class="swap-box" style="display:none;border-color:var(--green);margin-bottom:10px">
        <b class="ok">Master Founder Authority: Issue MIMZ (total supply cap 100,000,000,000 MIMZ)</b>
        <div class="row" style="margin-top:6px">
          <input id="issueMimzAmt" type="number" value="1000" min="0.00000001" step="any" style="flex:1;margin:0" />
          <button class="btn-green" data-click="issueMimz">Issue MIMZ</button>
        </div>
      </div>

      <div class="swap-box">
        <b>Add Liquidity (From Your Wallet)</b>
        <div class="row" style="justify-content:space-between;margin-top:8px">
          <span class="mono">Deposit (MIMZ or USDT)</span>
        </div>
        <div class="row" style="margin-top:6px">
          <select id="liqA" style="width:36%;margin:0" data-change="calcLiqB"></select>
          <input id="liqAmtA" type="number" step="any" placeholder="Amount" style="width:60%;margin:0" data-input="calcLiqB" />
        </div>
      </div>

      <div style="text-align:center;margin:6px 0"><span class="mono">+</span></div>

      <div class="swap-box">
        <div class="row" style="justify-content:space-between">
          <span class="mono">Paired token (any except USDT)</span>
        </div>
        <div class="row" style="margin-top:6px">
          <select id="liqB" style="width:36%;margin:0" data-change="calcLiqB"></select>
          <input id="liqAmtB" type="number" step="any" placeholder="Amount" style="width:60%;margin:0" />
        </div>
      </div>

      <div class="mono" id="liqHint" style="margin-top:8px">First provider sets initial pool price!</div>
      <button class="btn-blue" style="width:100%;margin-top:8px" data-click="doAddLiq">Add Liquidity</button>

      <div style="margin-top:12px" id="poolsLiqList"></div>
    </div>


    <!-- BRIDGE -->
    <div id="secBridge" class="panel" style="display:none">
      <h3 style="margin:0 0 6px 0">Bridge (BNB Testnet &harr; MimzChain)</h3>
      <div class="mono" id="brMeta" style="margin-bottom:10px;opacity:.85">Loading bridge settings...</div>
      <div class="tabs-2">
        <div class="tab-pill active" id="brTabIn" data-click="setBridgeTab" data-args="[&quot;in&quot;]">Deposit (BNB USDT &rarr; USDT)</div>
        <div class="tab-pill" id="brTabOut" data-click="setBridgeTab" data-args="[&quot;out&quot;]">Withdraw (USDT &rarr; BNB)</div>
      </div>

      <div id="brInBox">
        <div class="mono" style="margin:8px 0">Get your personal BNB Testnet (Chain ID 97) deposit address. Only send the configured test USDT token to this address.</div>
        <button class="btn-cyan" style="width:100%;margin-top:6px" data-click="getBridgeDepositAddress">Get My Deposit Address</button>
        <div id="brAddrCard" style="display:none;margin-top:10px;padding:10px;border:1px solid rgba(56,189,248,.35);border-radius:10px;background:rgba(15,23,42,.55)">
          <div class="mono" style="font-size:11px;opacity:.75">Your BNB Testnet Deposit Address</div>
          <div id="brDepositAddr" class="mono" style="word-break:break-all;font-size:13px;font-weight:700;margin:4px 0 8px 0"></div>
          <button class="btn-ghost" style="width:100%" data-click="copyBridgeDepositAddr">Copy Deposit Address</button>
          <div id="brAddrNote" class="mono" style="font-size:11px;opacity:.8;margin-top:6px"></div>
        </div>
      </div>

      <div id="brOutBox" style="display:none;margin-top:8px">
        <div class="mono" style="margin-bottom:6px">Withdrawals burn <b>USDT</b> (up to your net deposited bridge balance) and enter <b>pending_review</b>.<div id="brAllow" class="mono" style="margin-top:4px;color:#34d399"></div></div>
        <input id="brAmt" type="number" step="any" min="0" placeholder="Amount (USDT)" />
        <input id="brEvmAddr" placeholder="Recipient 0x... address on BNB Testnet" />
        <button class="btn-amber" style="width:100%;margin-top:10px" data-click="doBridgeWithdraw">Burn &amp; Request Withdrawal</button>
      </div>

      <div style="margin-top:12px;padding:10px;border:1px solid rgba(16,185,129,.4);border-radius:10px;background:rgba(6,78,59,.22)">
        <div style="font-weight:700;font-size:13px;margin-bottom:4px">Instant Convert: 1 MUSDT = 1 USDT</div>
        <div class="mono" style="font-size:11px;opacity:.85;margin-bottom:6px">Direct 1:1 conversion with no liquidity pool and zero slippage.</div>
        <input id="brConvAmt" type="number" step="any" min="0" placeholder="Amount (MUSDT → USDT)" />
        <button class="btn-cyan" style="width:100%;margin-top:8px" data-click="doConvertMusdtToUsdt">Convert 1:1 to USDT</button>
      </div>
      <button class="btn-ghost" style="width:100%;margin-top:10px" data-click="openSection" data-args="[&quot;swap&quot;]">Open Swap (USDT / MIMZ)</button>
      <div class="status" id="brStatus"></div>
      <div id="brHistory" style="margin-top:12px"></div>
    </div>

    <!-- CREATE TOKEN -->
    <div id="secTokens" class="panel" style="display:none">
      <h3 style="margin:0 0 8px 0" data-i18n="createTok">Create Custom Sub-Token</h3>
      <div class="mono">Creation Fee: 10 USDT + 0.0001 MIMZ network fee. New tokens start at $0.00 until you add liquidity from your wallet! (MIMZ &amp; USDT are reserved).</div>
      <input id="tokSym" placeholder="Symbol (e.g. GOLD, GRAM, AI)" maxlength="8" />
      <input id="tokName" placeholder="Token Name (e.g. Gold Token)" />
      <input id="tokSupply" type="number" step="any" min="1" value="100000" placeholder="Initial Supply" />
      <div class="mono" style="margin-top:6px">Logo (optional): PNG, JPG or WebP, 64 KB max</div>
      <input id="tokLogo" type="file" accept="image/png,image/jpeg,image/webp" />
      <button class="btn-purple" style="width:100%;margin-top:10px" data-click="doCreateToken">Mint Sub-Token</button>

      <div class="swap-box" style="margin-top:14px">
        <b>Import token by contract</b>
        <div class="row" style="margin-top:6px">
          <input id="importAddr" placeholder="MCT..." style="flex:1;margin:0" />
          <button class="btn-blue" data-click="importToken">Import</button>
        </div>
        <div class="status" id="importStatus"></div>
      </div>

      <div class="swap-box" id="issuerBox" style="display:none;margin-top:14px">
        <b>Issuer Controls (only for tokens you created)</b>
        <select id="issuerTok" style="margin-top:6px"></select>
        <div class="row" style="margin-top:6px">
          <input id="issuerAmt" type="number" step="any" min="0" placeholder="Amount" style="flex:1;margin:0" />
          <button class="btn-green" data-click="doMintSub">Mint</button>
          <button class="btn-red" data-click="doBurnSub">Burn</button>
        </div>
        <div class="mono" style="margin-top:4px">Network fee: 0.0001 MIMZ per operation.</div>
      </div>
    </div>

    <div class="status" id="appStatus"></div>
  </div>
</div>

<div class="bottom-nav" id="bottomNav" style="display:none">
  <button class="bnav-btn active" id="bnHome" data-click="openSection" data-args="[&quot;home&quot;]"><span>&#128179;</span><span data-i18n="wallet">Wallet</span></button>
  <button class="bnav-btn" id="bnSwap" data-click="openSection" data-args="[&quot;swap&quot;]"><span>&#8646;</span><span data-i18n="swap">Swap</span></button>
  <button class="bnav-btn" id="bnLiq" data-click="openSection" data-args="[&quot;liq&quot;]"><span>&#128167;</span><span data-i18n="liquidity">Liquidity</span></button>
  <button class="bnav-btn" id="bnBridge" data-click="openSection" data-args="[&quot;bridge&quot;]"><span>&#127753;</span><span>Bridge</span></button>
  <button class="bnav-btn" id="bnTokens" data-click="openSection" data-args="[&quot;tokens&quot;]"><span>&#129689;</span><span data-i18n="create">Create Token</span></button>
  <a class="bnav-btn" href="/" target="_blank" rel="noopener" style="text-decoration:none"><span>&#128269;</span><span>MimzScan</span></a>
</div>

<!-- External CDN script removed for security; local SVG identicon fallback is used. -->
<script>
// Browser-side HD derivation, a port of MimzChain's Wallet.DeriveSubWallet.
// Same inputs give the same address and public key as the server.
(function (root) {
  const P = 0xFFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFFn;
  const A = P - 3n;
  const N = 0xFFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551n;
  const GX = 0x6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296n;
  const GY = 0x4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5n;
  const enc = new TextEncoder();

  const mod = v => { const r = v % P; return r < 0n ? r + P : r; };
  const modPow = (b, e, m) => { let r = 1n; b %= m; while (e > 0n) { if (e & 1n) r = r * b % m; b = b * b % m; e >>= 1n; } return r; };
  const inv = v => modPow(mod(v), P - 2n, P);

  function add(p1, p2) {
    if (!p1) return p2; if (!p2) return p1;
    if (p1.x === p2.x && mod(p1.y + p2.y) === 0n) return null;
    let s;
    if (p1.x === p2.x && p1.y === p2.y) s = mod((3n * p1.x * p1.x + A) * inv(2n * p1.y));
    else s = mod((p2.y - p1.y) * inv(p2.x - p1.x));
    const x = mod(s * s - p1.x - p2.x);
    const y = mod(s * (p1.x - x) - p1.y);
    return { x, y };
  }
  function mulG(k) {
    let res = null, addend = { x: GX, y: GY };
    while (k > 0n) { if (k & 1n) res = add(res, addend); addend = add(addend, addend); k >>= 1n; }
    return res;
  }
  const hex = u8 => Array.from(u8, b => b.toString(16).padStart(2, '0')).join('');
  const to32 = v => { let h = v.toString(16).padStart(64, '0'); return hex2bytes(h); };
  function hex2bytes(h) { const out = new Uint8Array(h.length / 2); for (let i = 0; i < out.length; i++) out[i] = parseInt(h.substr(i * 2, 2), 16); return out; }
  const bigFromBytes = u8 => BigInt('0x' + hex(u8));

  const WORDS = [
    'abandon', 'ability', 'able', 'about', 'above', 'absent', 'absorb', 'abstract', 'absurd', 'abuse', 'access', 'accident', 'account', 'accuse', 'achieve', 'acid',
    'acoustic', 'acquire', 'across', 'act', 'action', 'actor', 'actress', 'actual', 'adapt', 'add', 'addict', 'address', 'adjust', 'admit', 'adult', 'advance',
    'advice', 'aerobic', 'affair', 'afford', 'afraid', 'again', 'age', 'agent', 'agree', 'ahead', 'aim', 'air', 'airport', 'aisle', 'alarm', 'album',
    'alcohol', 'alert', 'alien', 'all', 'alley', 'allow', 'almost', 'alone', 'alpha', 'already', 'also', 'alter', 'always', 'amateur', 'amazing', 'among',
    'amount', 'amused', 'analyst', 'anchor', 'ancient', 'anger', 'angle', 'angry', 'animal', 'ankle', 'announce', 'annual', 'another', 'answer', 'antenna', 'antique',
    'anxiety', 'any', 'apart', 'apology', 'appear', 'apple', 'approve', 'april', 'arch', 'arctic', 'area', 'arena', 'argue', 'arm', 'armed', 'armor',
    'army', 'around', 'arrange', 'arrest', 'arrive', 'arrow', 'art', 'artefact', 'artist', 'artwork', 'ask', 'aspect', 'assault', 'asset', 'assist', 'assume',
    'asthma', 'athlete', 'atom', 'attack', 'attend', 'attitude', 'attract', 'auction', 'audit', 'august', 'aunt', 'author', 'auto', 'autumn', 'average', 'avocado',
    'avoid', 'awake', 'aware', 'away', 'awesome', 'awful', 'awkward', 'axis', 'baby', 'bachelor', 'bacon', 'badge', 'bag', 'balance', 'balcony', 'ball',
    'bamboo', 'banana', 'banner', 'bar', 'barely', 'bargain', 'barrel', 'base', 'basic', 'basket', 'battle', 'beach', 'bean', 'beauty', 'because', 'become',
    'beef', 'before', 'begin', 'behave', 'behind', 'believe', 'below', 'belt', 'bench', 'benefit', 'best', 'betray', 'better', 'between', 'beyond', 'bicycle',
    'bid', 'bike', 'bind', 'biology', 'bird', 'birth', 'bitter', 'black', 'blade', 'blame', 'blanket', 'blast', 'bleak', 'bless', 'blind', 'blood',
    'blossom', 'blouse', 'blue', 'blur', 'blush', 'board', 'boat', 'body', 'boil', 'bomb', 'bone', 'bonus', 'book', 'boost', 'border', 'boring',
    'borrow', 'boss', 'bottom', 'bounce', 'box', 'boy', 'bracket', 'brain', 'brand', 'brass', 'brave', 'bread', 'breeze', 'brick', 'bridge', 'brief',
    'bright', 'bring', 'brisk', 'broccoli', 'broken', 'bronze', 'broom', 'brother', 'brown', 'brush', 'bubble', 'buddy', 'budget', 'buffalo', 'build', 'bulb',
    'bulk', 'bullet', 'bundle', 'bunker', 'burden', 'burger', 'burst', 'bus', 'business', 'busy', 'butter', 'buyer', 'buzz', 'cabbage', 'cabin', 'cable',
    'cactus', 'cage', 'cake', 'call', 'calm', 'camera', 'camp', 'can', 'canal', 'cancel', 'candy', 'cannon', 'canoe', 'canvas', 'canyon', 'capable',
    'capital', 'captain', 'car', 'carbon', 'card', 'cargo', 'carpet', 'carry', 'cart', 'case', 'cash', 'casino', 'castle', 'casual', 'cat', 'catalog',
    'catch', 'category', 'cattle', 'caught', 'cause', 'caution', 'cave', 'ceiling', 'celery', 'cement', 'census', 'century', 'cereal', 'certain', 'chair', 'chalk',
    'champion', 'change', 'chaos', 'chapter', 'charge', 'chase', 'chat', 'cheap', 'check', 'cheese', 'chef', 'cherry', 'chest', 'chicken', 'chief', 'child',
    'chimney', 'choice', 'choose', 'chronic', 'chuckle', 'chunk', 'churn', 'cigar', 'cinnamon', 'circle', 'citizen', 'city', 'civil', 'claim', 'clap', 'clarify',
    'claw', 'clay', 'clean', 'clerk', 'clever', 'click', 'client', 'cliff', 'climb', 'clinic', 'clip', 'clock', 'clog', 'close', 'cloth', 'cloud',
    'clown', 'club', 'clump', 'cluster', 'clutch', 'coach', 'coast', 'coconut', 'code', 'coffee', 'coil', 'coin', 'collect', 'color', 'column', 'combine',
    'come', 'comfort', 'comic', 'common', 'company', 'concert', 'conduct', 'confirm', 'congress', 'connect', 'consider', 'control', 'convince', 'cook', 'cool', 'copper',
    'copy', 'coral', 'core', 'corn', 'correct', 'cost', 'cotton', 'couch', 'country', 'couple', 'course', 'cousin', 'cover', 'coyote', 'crack', 'cradle',
    'craft', 'cram', 'crane', 'crash', 'crater', 'crawl', 'crazy', 'cream', 'credit', 'creek', 'crew', 'cricket', 'crime', 'crisp', 'critic', 'crop',
    'cross', 'crouch', 'crowd', 'crucial', 'cruel', 'cruise', 'crumble', 'crunch', 'crush', 'cry', 'crystal', 'cube', 'culture', 'cup', 'cupboard', 'curious',
    'current', 'curtain', 'curve', 'cushion', 'custom', 'cute', 'cycle', 'dad', 'damage', 'damp', 'dance', 'danger', 'daring', 'dash', 'daughter', 'dawn',
    'day', 'deal', 'debate', 'debris', 'decade', 'december', 'decide', 'decline', 'decorate', 'decrease', 'deer', 'defense', 'define', 'defy', 'degree', 'delay',
    'deliver', 'demand', 'demise', 'denial', 'dentist', 'deny', 'depart', 'depend', 'deposit', 'depth', 'deputy', 'derive', 'describe', 'desert', 'design', 'desk',
    'despair', 'destroy', 'detail', 'detect', 'develop', 'device', 'devote', 'diagram', 'dial', 'diamond', 'diary', 'dice', 'diesel', 'diet', 'differ', 'digital',
    'dignity', 'dilemma', 'dinner', 'dinosaur', 'direct', 'dirt', 'disagree', 'discover', 'disease', 'dish', 'dismiss', 'disorder', 'display', 'distance', 'divert', 'divide',
    'divorce', 'dizzy', 'doctor', 'document', 'dog', 'doll', 'dolphin', 'domain', 'donate', 'donkey', 'donor', 'door', 'dose', 'double', 'dove', 'draft',
    'dragon', 'drama', 'drastic', 'draw', 'dream', 'dress', 'drift', 'drill', 'drink', 'drip', 'drive', 'drop', 'drum', 'dry', 'duck', 'dumb',
    'dune', 'during', 'dust', 'dutch', 'duty', 'dwarf', 'dynamic', 'eager', 'eagle', 'early', 'earn', 'earth', 'easily', 'east', 'easy', 'echo',
    'ecology', 'economy', 'edge', 'edit', 'educate', 'effort', 'egg', 'eight', 'either', 'elbow', 'elder', 'electric', 'elegant', 'element', 'elephant', 'elevator',
    'elite', 'else', 'embark', 'embody', 'embrace', 'emerge', 'emotion', 'employ', 'empower', 'empty', 'enable', 'enact', 'end', 'endless', 'endorse', 'enemy',
    'energy', 'enforce', 'engage', 'engine', 'enhance', 'enjoy', 'enlist', 'enough', 'enrich', 'enroll', 'ensure', 'enter', 'entire', 'entry', 'envelope', 'episode',
    'equal', 'equip', 'era', 'erase', 'erode', 'erosion', 'error', 'erupt', 'escape', 'essay', 'essence', 'estate', 'eternal', 'ethics', 'evidence', 'evil',
    'evoke', 'evolve', 'exact', 'example', 'excess', 'exchange', 'excite', 'exclude', 'excuse', 'execute', 'exercise', 'exhaust', 'exhibit', 'exile', 'exist', 'exit',
    'exotic', 'expand', 'expect', 'expire', 'explain', 'expose', 'express', 'extend', 'extra', 'eye', 'eyebrow', 'fabric', 'face', 'faculty', 'fade', 'faint',
    'faith', 'fall', 'false', 'fame', 'family', 'famous', 'fan', 'fancy', 'fantasy', 'farm', 'fashion', 'fat', 'fatal', 'father', 'fatigue', 'fault',
    'favorite', 'feature', 'february', 'federal', 'fee', 'feed', 'feel', 'female', 'fence', 'festival', 'fetch', 'fever', 'few', 'fiber', 'fiction', 'field',
    'figure', 'file', 'film', 'filter', 'final', 'find', 'fine', 'finger', 'finish', 'fire', 'firm', 'first', 'fiscal', 'fish', 'fit', 'fitness',
    'fix', 'flag', 'flame', 'flash', 'flat', 'flavor', 'flee', 'flight', 'flip', 'float', 'flock', 'floor', 'flower', 'fluid', 'flush', 'fly',
    'foam', 'focus', 'fog', 'foil', 'fold', 'follow', 'food', 'foot', 'force', 'forest', 'forget', 'fork', 'fortune', 'forum', 'forward', 'fossil',
    'foster', 'found', 'fox', 'fragile', 'frame', 'frequent', 'fresh', 'friend', 'fringe', 'frog', 'front', 'frost', 'frown', 'frozen', 'fruit', 'fuel',
    'fun', 'funny', 'furnace', 'fury', 'future', 'gadget', 'gain', 'galaxy', 'gallery', 'game', 'gap', 'garage', 'garbage', 'garden', 'garlic', 'garment',
    'gas', 'gasp', 'gate', 'gather', 'gauge', 'gaze', 'general', 'genius', 'genre', 'gentle', 'genuine', 'gesture', 'ghost', 'giant', 'gift', 'giggle',
    'ginger', 'giraffe', 'girl', 'give', 'glad', 'glance', 'glare', 'glass', 'glide', 'glimpse', 'globe', 'gloom', 'glory', 'glove', 'glow', 'glue',
    'goat', 'goddess', 'gold', 'good', 'goose', 'gorilla', 'gospel', 'gossip', 'govern', 'gown', 'grab', 'grace', 'grain', 'grant', 'grape', 'grass',
    'gravity', 'great', 'green', 'grid', 'grief', 'grit', 'grocery', 'group', 'grow', 'grunt', 'guard', 'guess', 'guide', 'guilt', 'guitar', 'gun',
    'gym', 'habit', 'hair', 'half', 'hammer', 'hamster', 'hand', 'happy', 'harbor', 'hard', 'harsh', 'harvest', 'hat', 'have', 'hawk', 'hazard',
    'head', 'health', 'heart', 'heavy', 'hedgehog', 'height', 'hello', 'helmet', 'help', 'hen', 'hero', 'hidden', 'high', 'hill', 'hint', 'hip',
    'hire', 'history', 'hobby', 'hockey', 'hold', 'hole', 'holiday', 'hollow', 'home', 'honey', 'hood', 'hope', 'horn', 'horror', 'horse', 'hospital',
    'host', 'hotel', 'hour', 'hover', 'hub', 'huge', 'human', 'humble', 'humor', 'hundred', 'hungry', 'hunt', 'hurdle', 'hurry', 'hurt', 'husband',
    'hybrid', 'ice', 'icon', 'idea', 'identify', 'idle', 'ignore', 'ill', 'illegal', 'illness', 'image', 'imitate', 'immense', 'immune', 'impact', 'impose',
    'improve', 'impulse', 'inch', 'include', 'income', 'increase', 'index', 'indicate', 'indoor', 'industry', 'infant', 'inflict', 'inform', 'inhale', 'inherit', 'initial',
    'inject', 'injury', 'inmate', 'inner', 'innocent', 'input', 'inquiry', 'insane', 'insect', 'inside', 'inspire', 'install', 'intact', 'interest', 'into', 'invest',
    'invite', 'involve', 'iron', 'island', 'isolate', 'issue', 'item', 'ivory', 'jacket', 'jaguar', 'jar', 'jazz', 'jealous', 'jeans', 'jelly', 'jewel',
    'job', 'join', 'joke', 'journey', 'joy', 'judge', 'juice', 'jump', 'jungle', 'junior', 'junk', 'just', 'kangaroo', 'keen', 'keep', 'ketchup',
    'key', 'kick', 'kid', 'kidney', 'kind', 'kingdom', 'kiss', 'kit', 'kitchen', 'kite', 'kitten', 'kiwi', 'knee', 'knife', 'knock', 'know',
    'lab', 'label', 'labor', 'ladder', 'lady', 'lake', 'lamp', 'language', 'laptop', 'large', 'later', 'latin', 'laugh', 'laundry', 'lava', 'law',
    'lawn', 'lawsuit', 'layer', 'lazy', 'leader', 'leaf', 'learn', 'leave', 'lecture', 'left', 'leg', 'legal', 'legend', 'leisure', 'lemon', 'lend',
    'length', 'lens', 'leopard', 'lesson', 'letter', 'level', 'liar', 'liberty', 'library', 'license', 'life', 'lift', 'light', 'like', 'limb', 'limit',
    'link', 'lion', 'liquid', 'list', 'little', 'live', 'lizard', 'load', 'loan', 'lobster', 'local', 'lock', 'logic', 'lonely', 'long', 'loop',
    'lottery', 'loud', 'lounge', 'love', 'loyal', 'lucky', 'luggage', 'lumber', 'lunar', 'lunch', 'luxury', 'lyrics', 'machine', 'mad', 'magic', 'magnet',
    'maid', 'mail', 'main', 'major', 'make', 'mammal', 'man', 'manage', 'mandate', 'mango', 'mansion', 'manual', 'maple', 'marble', 'march', 'margin',
    'marine', 'market', 'marriage', 'mask', 'mass', 'master', 'match', 'material', 'math', 'matrix', 'matter', 'maximum', 'maze', 'meadow', 'mean', 'measure',
    'meat', 'mechanic', 'medal', 'media', 'melody', 'melt', 'member', 'memory', 'mention', 'menu', 'mercy', 'merge', 'merit', 'merry', 'mesh', 'message',
    'metal', 'method', 'middle', 'midnight', 'milk', 'million', 'mimic', 'mind', 'minimum', 'minor', 'minute', 'miracle', 'mirror', 'misery', 'miss', 'mistake',
    'mix', 'mixed', 'mixture', 'mobile', 'model', 'modify', 'mom', 'moment', 'monitor', 'monkey', 'monster', 'month', 'moon', 'moral', 'more', 'morning',
    'mosquito', 'mother', 'motion', 'motor', 'mountain', 'mouse', 'move', 'movie', 'much', 'muffin', 'mule', 'multiply', 'muscle', 'museum', 'mushroom', 'music',
    'must', 'mutual', 'myself', 'mystery', 'myth', 'naive', 'name', 'napkin', 'narrow', 'nasty', 'nation', 'nature', 'near', 'neck', 'need', 'negative',
    'neglect', 'neither', 'nephew', 'nerve', 'nest', 'net', 'network', 'neutral', 'never', 'news', 'next', 'nice', 'night', 'noble', 'noise', 'nominee',
    'noodle', 'normal', 'north', 'nose', 'notable', 'note', 'nothing', 'notice', 'novel', 'now', 'nuclear', 'number', 'nurse', 'nut', 'oak', 'obey',
    'object', 'oblige', 'obscure', 'observe', 'obtain', 'obvious', 'occur', 'ocean', 'october', 'odor', 'off', 'offer', 'office', 'often', 'oil', 'okay',
    'old', 'olive', 'olympic', 'omit', 'once', 'one', 'onion', 'online', 'only', 'open', 'opera', 'opinion', 'oppose', 'option', 'orange', 'orbit',
    'orchard', 'order', 'ordinary', 'organ', 'orient', 'original', 'orphan', 'ostrich', 'other', 'outdoor', 'outer', 'output', 'outside', 'oval', 'oven', 'over',
    'own', 'owner', 'oxygen', 'oyster', 'ozone', 'pact', 'paddle', 'page', 'pair', 'palace', 'palm', 'panda', 'panel', 'panic', 'panther', 'paper',
    'parade', 'parent', 'park', 'parrot', 'party', 'pass', 'patch', 'path', 'patient', 'patrol', 'pattern', 'pause', 'pave', 'payment', 'peace', 'peanut',
    'pear', 'peasant', 'pelican', 'pen', 'penalty', 'pencil', 'people', 'pepper', 'perfect', 'permit', 'person', 'pet', 'phone', 'photo', 'phrase', 'physical',
    'piano', 'picnic', 'picture', 'piece', 'pig', 'pigeon', 'pill', 'pilot', 'pink', 'pioneer', 'pipe', 'pistol', 'pitch', 'pizza', 'place', 'planet',
    'plastic', 'plate', 'play', 'please', 'pledge', 'pluck', 'plug', 'plunge', 'poem', 'poet', 'point', 'polar', 'pole', 'police', 'pond', 'pony',
    'pool', 'popular', 'portion', 'position', 'possible', 'post', 'potato', 'pottery', 'poverty', 'powder', 'power', 'practice', 'praise', 'predict', 'prefer', 'prepare',
    'present', 'pretty', 'prevent', 'price', 'pride', 'primary', 'print', 'priority', 'prison', 'private', 'prize', 'problem', 'process', 'produce', 'profit', 'program',
    'project', 'promote', 'proof', 'property', 'prosper', 'protect', 'proud', 'provide', 'public', 'pudding', 'pull', 'pulp', 'pulse', 'pumpkin', 'punch', 'pupil',
    'puppy', 'purchase', 'purity', 'purpose', 'purse', 'push', 'put', 'puzzle', 'pyramid', 'quality', 'quantum', 'quarter', 'question', 'quick', 'quit', 'quiz',
    'quote', 'rabbit', 'raccoon', 'race', 'rack', 'radar', 'radio', 'rail', 'rain', 'raise', 'rally', 'ramp', 'ranch', 'random', 'range', 'rapid',
    'rare', 'rate', 'rather', 'raven', 'raw', 'razor', 'ready', 'real', 'reason', 'rebel', 'rebuild', 'recall', 'receive', 'recipe', 'record', 'recycle',
    'reduce', 'reflect', 'reform', 'refuse', 'region', 'regret', 'regular', 'reject', 'relax', 'release', 'relief', 'rely', 'remain', 'remember', 'remind', 'remove',
    'render', 'renew', 'rent', 'reopen', 'repair', 'repeat', 'replace', 'report', 'require', 'rescue', 'resemble', 'resist', 'resource', 'response', 'result', 'retire',
    'retreat', 'return', 'reunion', 'reveal', 'review', 'reward', 'rhythm', 'rib', 'ribbon', 'rice', 'rich', 'ride', 'ridge', 'rifle', 'right', 'rigid',
    'ring', 'riot', 'ripple', 'risk', 'ritual', 'rival', 'river', 'road', 'roast', 'robot', 'robust', 'rocket', 'romance', 'roof', 'rookie', 'room',
    'rose', 'rotate', 'rough', 'round', 'route', 'royal', 'rubber', 'rude', 'rug', 'rule', 'run', 'runway', 'rural', 'sad', 'saddle', 'sadness',
    'safe', 'sail', 'salad', 'salmon', 'salon', 'salt', 'salute', 'same', 'sample', 'sand', 'satisfy', 'satoshi', 'sauce', 'sausage', 'save', 'say',
    'scale', 'scan', 'scare', 'scatter', 'scene', 'scheme', 'school', 'science', 'scissors', 'scorpion', 'scout', 'scrap', 'screen', 'script', 'scrub', 'sea',
    'search', 'season', 'seat', 'second', 'secret', 'section', 'security', 'seed', 'seek', 'segment', 'select', 'sell', 'seminar', 'senior', 'sense', 'sentence',
    'series', 'service', 'session', 'settle', 'setup', 'seven', 'shadow', 'shaft', 'shallow', 'share', 'shed', 'shell', 'sheriff', 'shield', 'shift', 'shine',
    'ship', 'shiver', 'shock', 'shoe', 'shoot', 'shop', 'short', 'shoulder', 'shove', 'shrimp', 'shrug', 'shuffle', 'shy', 'sibling', 'sick', 'side',
    'siege', 'sight', 'sign', 'silent', 'silk', 'silly', 'silver', 'similar', 'simple', 'since', 'sing', 'siren', 'sister', 'situate', 'six', 'size',
    'skate', 'sketch', 'ski', 'skill', 'skin', 'skirt', 'skull', 'slab', 'slam', 'sleep', 'slender', 'slice', 'slide', 'slight', 'slim', 'slogan',
    'slot', 'slow', 'slush', 'small', 'smart', 'smile', 'smoke', 'smooth', 'snack', 'snake', 'snap', 'sniff', 'snow', 'soap', 'soccer', 'social',
    'sock', 'soda', 'soft', 'solar', 'soldier', 'solid', 'solution', 'solve', 'someone', 'song', 'soon', 'sorry', 'sort', 'soul', 'sound', 'soup',
    'source', 'south', 'space', 'spare', 'spatial', 'spawn', 'speak', 'special', 'speed', 'spell', 'spend', 'sphere', 'spice', 'spider', 'spike', 'spin',
    'spirit', 'split', 'spoil', 'sponsor', 'spoon', 'sport', 'spot', 'spray', 'spread', 'spring', 'spy', 'square', 'squeeze', 'squirrel', 'stable', 'stadium',
    'staff', 'stage', 'stairs', 'stamp', 'stand', 'start', 'state', 'stay', 'steak', 'steel', 'stem', 'step', 'stereo', 'stick', 'still', 'sting',
    'stock', 'stomach', 'stone', 'stool', 'story', 'stove', 'strategy', 'street', 'strike', 'strong', 'struggle', 'student', 'stuff', 'stumble', 'style', 'subject',
    'submit', 'subway', 'success', 'such', 'sudden', 'suffer', 'sugar', 'suggest', 'suit', 'summer', 'sun', 'sunny', 'sunset', 'super', 'supply', 'supreme',
    'sure', 'surface', 'surge', 'surprise', 'surround', 'survey', 'suspect', 'sustain', 'swallow', 'swamp', 'swap', 'swarm', 'swear', 'sweet', 'swift', 'swim',
    'swing', 'switch', 'sword', 'symbol', 'symptom', 'syrup', 'system', 'table', 'tackle', 'tag', 'tail', 'talent', 'talk', 'tank', 'tape', 'target',
    'task', 'taste', 'tattoo', 'taxi', 'teach', 'team', 'tell', 'ten', 'tenant', 'tennis', 'tent', 'term', 'test', 'text', 'thank', 'that',
    'theme', 'then', 'theory', 'there', 'they', 'thing', 'this', 'thought', 'three', 'thrive', 'throw', 'thumb', 'thunder', 'ticket', 'tide', 'tiger',
    'tilt', 'timber', 'time', 'tiny', 'tip', 'tired', 'tissue', 'title', 'toast', 'tobacco', 'today', 'toddler', 'toe', 'together', 'toilet', 'token',
    'tomato', 'tomorrow', 'tone', 'tongue', 'tonight', 'tool', 'tooth', 'top', 'topic', 'topple', 'torch', 'tornado', 'tortoise', 'toss', 'total', 'tourist',
    'toward', 'tower', 'town', 'toy', 'track', 'trade', 'traffic', 'tragic', 'train', 'transfer', 'trap', 'trash', 'travel', 'tray', 'treat', 'tree',
    'trend', 'trial', 'tribe', 'trick', 'trigger', 'trim', 'trip', 'trophy', 'trouble', 'truck', 'true', 'truly', 'trumpet', 'trust', 'truth', 'try',
    'tube', 'tuition', 'tumble', 'tuna', 'tunnel', 'turkey', 'turn', 'turtle', 'twelve', 'twenty', 'twice', 'twin', 'twist', 'two', 'type', 'typical',
    'ugly', 'umbrella', 'unable', 'unaware', 'uncle', 'uncover', 'under', 'undo', 'unfair', 'unfold', 'unhappy', 'uniform', 'unique', 'unit', 'universe', 'unknown',
    'unlock', 'until', 'unusual', 'unveil', 'update', 'upgrade', 'uphold', 'upon', 'upper', 'upset', 'urban', 'urge', 'usage', 'use', 'used', 'useful',
    'useless', 'usual', 'utility', 'vacant', 'vacuum', 'vague', 'valid', 'valley', 'valve', 'van', 'vanish', 'vapor', 'various', 'vast', 'vault', 'vehicle',
    'velvet', 'vendor', 'venture', 'venue', 'verb', 'verify', 'version', 'very', 'vessel', 'veteran', 'viable', 'vibrant', 'vicious', 'victory', 'video', 'view',
    'village', 'vintage', 'violin', 'virtual', 'virus', 'visa', 'visit', 'visual', 'vital', 'vivid', 'vocal', 'voice', 'void', 'volcano', 'volume', 'vote',
    'voyage', 'wage', 'wagon', 'wait', 'walk', 'wall', 'walnut', 'want', 'warfare', 'warm', 'warrior', 'wash', 'wasp', 'waste', 'water', 'wave',
    'way', 'wealth', 'weapon', 'wear', 'weasel', 'weather', 'web', 'wedding', 'weekend', 'weird', 'welcome', 'west', 'wet', 'whale', 'what', 'wheat',
    'wheel', 'when', 'where', 'whip', 'whisper', 'wide', 'width', 'wife', 'wild', 'will', 'win', 'window', 'wine', 'wing', 'wink', 'winner',
    'winter', 'wire', 'wisdom', 'wise', 'wish', 'witness', 'wolf', 'woman', 'wonder', 'wood', 'wool', 'word', 'work', 'world', 'worry', 'worth',
    'wrap', 'wreck', 'wrestle', 'wrist', 'write', 'wrong', 'yard', 'year', 'yellow', 'you', 'young', 'youth', 'zebra', 'zero', 'zone', 'zoo'
  ];
  const LEGACY_WORDS = ['aged', 'back', 'bail', 'bake', 'band', 'bank', 'bark', 'bath', 'beam', 'bear', 'beat', 'bell', 'bend', 'bill', 'bite', 'bold', 'bolt', 'bond', 'boom', 'boot', 'born', 'both', 'bowl', 'broad', 'broke', 'bull', 'burn', 'buy', 'byte', 'cane', 'cape', 'care', 'cast', 'cell', 'chain', 'charm', 'chart', 'cheek', 'cheer', 'chill', 'chin', 'chip', 'chord', 'chorus', 'chosen', 'chrome', 'cite', 'civic', 'clan', 'clash', 'clasp', 'class', 'clear', 'cling', 'clone', 'clue', 'coat', 'cold', 'collar', 'combat', 'comply', 'convert', 'corner', 'count', 'court', 'cow', 'crate', 'craze', 'creep', 'crest', 'crib', 'crown', 'crude', 'crust', 'cuff', 'curb', 'cure', 'curl', 'daily', 'dairy', 'dare', 'dark', 'data'];
  const WORD_SET = new Set([...WORDS, ...LEGACY_WORDS]);

  function normalizeMnemonic(m) {
    const parts = String(m || '').trim().toLowerCase().split(/\s+/).filter(Boolean);
    if (parts.length < 12) throw new Error('Recovery phrase must contain at least 12 words.');
    if (parts.some(w => !WORD_SET.has(w))) throw new Error('Recovery phrase contains a word that is not in the wordlist.');
    return parts.join(' ');
  }

  async function generateMnemonic12() {
    // Standard BIP39: 128-bit CSPRNG entropy + 4-bit SHA-256 checksum = 132 bits = 12 words (11 bits each).
    const entropy = new Uint8Array(16);
    crypto.getRandomValues(entropy);
    const hash = new Uint8Array(await crypto.subtle.digest('SHA-256', entropy));
    const bits = Array.from(entropy, b => b.toString(2).padStart(8, '0')).join('')
      + hash[0].toString(2).padStart(8, '0').slice(0, 4);
    const out = [];
    for (let i = 0; i < 12; i++) out.push(WORDS[parseInt(bits.slice(i * 11, (i + 1) * 11), 2)]);
    return out.join(' ');
  }

  // NOTE: This is a BIP39-inspired deterministic wallet, NOT standard BIP32.
  // The seed is PBKDF2(mnemonic, "mimzchain-hd-seed-v1", 2048, SHA-512) and the
  // child key is HMAC-SHA512(masterSeed, "m/44'/9440'/account'/0/0").
  // Standard BIP39/BIP32 wallets (MetaMask, Ledger) will derive DIFFERENT addresses.
  async function deriveSubWallet(mnemonic, accountIndex) {
    if (!Number.isInteger(accountIndex) || accountIndex < 0 || accountIndex > 1000) throw new RangeError('accountIndex');
    const clean = normalizeMnemonic(mnemonic);
    const baseKey = await crypto.subtle.importKey('raw', enc.encode(clean), 'PBKDF2', false, ['deriveBits']);
    const masterSeed = new Uint8Array(await crypto.subtle.deriveBits(
      { name: 'PBKDF2', hash: 'SHA-512', salt: enc.encode('mimzchain-hd-seed-v1'), iterations: 2048 }, baseKey, 64 * 8));
    const hmacKey = await crypto.subtle.importKey('raw', masterSeed, { name: 'HMAC', hash: 'SHA-512' }, false, ['sign']);
    const child = new Uint8Array(await crypto.subtle.sign('HMAC', hmacKey, enc.encode(`m/44'/9440'/${accountIndex}'/0/0`)));
    const d = (bigFromBytes(child.slice(0, 32)) % (N - 1n)) + 1n;
    const Q = mulG(d);
    const x = to32(Q.x), y = to32(Q.y);
    // SubjectPublicKeyInfo for P-256 (same bytes as .NET ExportSubjectPublicKeyInfo).
    const spkiHex = '3059301306072a8648ce3d020106082a8648ce3d030107034200' + '04' + hex(x) + hex(y);
    const pubHex = spkiHex;
    // Address = "MIMZ" + first 36 hex chars of SHA-256(pubHex as UTF-8 text).
    const addrHash = new Uint8Array(await crypto.subtle.digest('SHA-256', enc.encode(pubHex.toLowerCase())));
    const address = 'MIMZ' + hex(addrHash).slice(0, 36);
    // ECPrivateKey DER (RFC 5915), same layout as .NET ExportECPrivateKey.
    const privHex = '30770201010420' + hex(to32(d)) + 'a00a06082a8648ce3d030107' + 'a144034200' + '04' + hex(x) + hex(y);
    return { address, pubHex, privHex, accountIndex };
  }

  // Converts the ECPrivateKey DER hex (as returned by deriveSubWallet) to a WebCrypto signing key.
  async function importSigningKey(privHex, pubHex) {
    const der = hex2bytes(privHex);
    // Layout: 30 77 02 01 01 04 20 <d:32> ...  -> d starts at byte 7.
    const d = der.slice(7, 39);
    const spki = hex2bytes(pubHex);
    // Uncompressed point is the last 65 bytes: 04 || x || y.
    const pt = spki.slice(spki.length - 65);
    const b64u = u8 => btoa(String.fromCharCode(...u8)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
    const jwk = { kty: 'EC', crv: 'P-256', d: b64u(d), x: b64u(pt.slice(1, 33)), y: b64u(pt.slice(33, 65)), ext: true };
    return crypto.subtle.importKey('jwk', jwk, { name: 'ECDSA', namedCurve: 'P-256' }, false, ['sign']);
  }

  // Same canonical text the server signs: TxId|From|To|Asset|Amount(F6)|Action|Note|CreatedAt
  function canonicalPayload(t) {
    return `${t.txId}|${t.from}|${t.to}|${t.asset}|${Number(t.amount).toFixed(6)}|${t.action}|${t.note}|${t.createdAt}`;
  }

  async function signTx(wallet, t) {
    const key = await importSigningKey(wallet.privHex, wallet.pubHex);
    const sig = new Uint8Array(await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, key, enc.encode(canonicalPayload(t))));
    return hex(sig); // raw r||s (IEEE P1363), same as .NET SignData
  }

  function randomTxId() { const b = new Uint8Array(16); crypto.getRandomValues(b); return hex(b); }

  // Builds the signed transfer and its two network-fee transactions, all signed in the browser.
  async function buildSignedTransfer(wallet, { to, amount, asset, networkFee, validator, treasury }) {
    const now = Date.now();
    const mk = (toAddr, amt, action, note) => ({
      txId: randomTxId(), from: wallet.address, to: toAddr, asset: action === 'Transfer' ? asset : 'MIMZ',
      amount: amt, action, note, createdAt: now, senderPublicKey: wallet.pubHex
    });
    const tx = mk(to, amount, 'Transfer', `ECDSA Signed ${asset} Transfer`);
    const half = networkFee / 2;
    const fees = [mk(validator, half, 'Network Fee', 'Validator share (0.00005 MIMZ)'), mk(treasury, half, 'Network Fee', 'Treasury share (0.00005 MIMZ)')];
    for (const t of [tx, ...fees]) t.signature = await signTx(wallet, t);
    return { tx, fees };
  }

  // Market swap: payment from the user to the AMM vault, plus the two network-fee transactions. All signed here.
  async function buildSignedSwap(wallet, { fromAsset, toAsset, amountIn, minAmountOut, ammVault, networkFee, validator, treasury }) {
    const now = Date.now();
    const amtIn6 = Number(Number(amountIn).toFixed(6));
    const minOut6 = Number(Number(minAmountOut || 0).toFixed(6));
    const mk = (toAddr, amt, asset, action, note) => ({
      txId: randomTxId(), from: wallet.address, to: toAddr, asset, amount: Number(Number(amt).toFixed(6)), action, note, createdAt: now, senderPublicKey: wallet.pubHex
    });
    const tx = mk(ammVault, amtIn6, fromAsset, 'Swap', `${fromAsset}->${toAsset}|${minOut6.toFixed(6)}`);
    const half = networkFee / 2;
    const fees = [mk(validator, half, 'MIMZ', 'Network Fee', 'Validator share (0.00005 MIMZ)'), mk(treasury, half, 'MIMZ', 'Network Fee', 'Treasury share (0.00005 MIMZ)')];
    for (const t of [tx, ...fees]) t.signature = await signTx(wallet, t);
    return { tx, fees };
  }

  // Signs a short text message (used for the grant claim proof).
  async function signMessage(wallet, text) {
    const key = await importSigningKey(wallet.privHex, wallet.pubHex);
    const sig = new Uint8Array(await crypto.subtle.sign({ name: 'ECDSA', hash: 'SHA-256' }, key, enc.encode(text)));
    return hex(sig);
  }

  function mkTx(wallet, to, amount, asset, action, note, now) {
    return { txId: randomTxId(), from: wallet.address, to, asset, amount, action, note, createdAt: now, senderPublicKey: wallet.pubHex };
  }

  // Two network-fee transactions, signed here. Used by operations with no other payment (e.g. withdrawing liquidity).
  async function buildFeePair(wallet, { networkFee, validator, treasury }) {
    const now = Date.now();
    const half = networkFee / 2;
    const fees = [
      mkTx(wallet, validator, half, 'MIMZ', 'Network Fee', 'Validator share (0.00005 MIMZ)', now),
      mkTx(wallet, treasury, half, 'MIMZ', 'Network Fee', 'Treasury share (0.00005 MIMZ)', now)
    ];
    for (const t of fees) t.signature = await signTx(wallet, t);
    return fees;
  }

  // Limit order escrow: the user's payment to the limit account plus fee pair, signed here.
  async function buildSignedLimit(wallet, { fromAsset, amountIn, orderId, escrow, networkFee, validator, treasury }) {
    const amtIn6 = Number(Number(amountIn).toFixed(6));
    const tx = mkTx(wallet, escrow, amtIn6, fromAsset, 'Limit Order', `Escrow ${orderId}`, Date.now());
    tx.signature = await signTx(wallet, tx);
    const fees = await buildFeePair(wallet, { networkFee, validator, treasury });
    return { tx, fees };
  }

  // Liquidity deposit: two payments to the AMM vault plus the fee pair, all signed here.
  async function buildSignedLiqAdd(wallet, { assetA, assetB, amountA, amountB, ammVault, networkFee, validator, treasury }) {
    const now = Date.now();
    const tx1 = mkTx(wallet, ammVault, amountA, assetA, 'Add Liquidity', 'Add Liquidity', now);
    const tx2 = mkTx(wallet, ammVault, amountB, assetB, 'Add Liquidity', 'Add Liquidity', now);
    for (const t of [tx1, tx2]) t.signature = await signTx(wallet, t);
    const fees = await buildFeePair(wallet, { networkFee, validator, treasury });
    return { tx1, tx2, fees };
  }

  // One signed transaction for a token action (creation fee, burn). The note is not signed.
  async function buildSignedTokenTx(wallet, { to, amount, asset, action, note }) {
    const tx = mkTx(wallet, to, amount, asset, action, note, Date.now());
    tx.signature = await signTx(wallet, tx);
    return tx;
  }

  
  async function verifyBip39Checksum(mnemonic) {
    const parts = normalizeMnemonic(mnemonic).split(' ');
    if (parts.length !== 12) return false;
    const bitsArr = [];
    for (const w of parts) {
      const idx = WORDS.indexOf(w);
      if (idx < 0) return false;
      bitsArr.push(idx.toString(2).padStart(11, '0'));
    }
    const bits = bitsArr.join('');
    const entropy = new Uint8Array(16);
    for (let i = 0; i < 16; i++) entropy[i] = parseInt(bits.slice(i * 8, (i + 1) * 8), 2);
    const given = bits.slice(128, 132);
    const hash = new Uint8Array(await crypto.subtle.digest('SHA-256', entropy));
    const expected = hash[0].toString(2).padStart(8, '0').slice(0, 4);
    return given === expected;
  }

  root.MimzHD = { deriveSubWallet, normalizeMnemonic, verifyBip39Checksum, generateMnemonic12, signTx, canonicalPayload, buildSignedTransfer, buildSignedSwap, signMessage, buildFeePair, buildSignedLimit, buildSignedLiqAdd, buildSignedTokenTx };
  if (typeof module !== 'undefined') module.exports = root.MimzHD;
})(typeof globalThis !== 'undefined' ? globalThis : this);
</script>
<script>
const K_VAULT ='mimz_enc_vault_v3', K_IDX = 'mimz_hd_idx_v2', K_CNT = 'mimz_hd_cnt_v2', K_LANG = 'mimz_lang';
let sessionMnemonic = '', currentIndex = 0, subCount = 1, currentAddr = '', walletInfo = null, swapMode = 'market', lang = localStorage.getItem(K_LANG) || 'en', tempNewSeed = '';

const I18N = {
  en: { welcomeTitle:'Welcome to Mimzcoin', welcomeSub:'Your wallet is protected by a password, and you can always restore it with the recovery words.', btnCreate:'Create a new wallet', btnHaveWords:'I have recovery words', saveSeedTitle:'Save your 12 recovery words', saveSeedWarn:'Write these 12 words down safely. After entering the wallet, they will stay hidden.', copyWords:'Copy 12 Words', enterWallet:'Enter Wallet', back:'Back', restoreTitle:'Restore wallet', restoreSub:'Enter the 12 recovery words in order, then choose a new password for this device.', restoreBtn:'Restore', unlockTitle:'Unlock Mimzcoin Wallet', unlockBtn:'Unlock', switchWords:'Use different recovery words', send:'Send', receive:'Receive', swap:'Swap', miner:'Miner', tokens:'Tokens', activity:'Activity', latestBlocks:'Latest SuperBlocks', liqTitle:'Real Wallet Liquidity Pools', createTok:'Create Custom Sub-Token', wallet:'Wallet', liquidity:'Liquidity', create:'Create Token' },
  ar: { welcomeTitle:'\u0645\u0631\u062d\u0628\u0627\u064b \u0628\u0643 \u0641\u064a Mimzcoin', welcomeSub:'\u0645\u062d\u0641\u0638\u062a\u0643 \u0645\u062d\u0645\u064a\u0629 \u0628\u0643\u0644\u0645\u0629 \u0645\u0631\u0648\u0631\u060c \u0648\u064a\u0645\u0643\u0646\u0643 \u062f\u0627\u0626\u0645\u0627\u064b \u0627\u0633\u062a\u0639\u0627\u062f\u062a\u0647\u0627 \u0628\u0643\u0644\u0645\u0627\u062a \u0627\u0644\u0627\u0633\u062a\u0631\u062c\u0627\u0639.', btnCreate:'\u0625\u0646\u0634\u0627\u0621 \u0645\u062d\u0641\u0638\u0629 \u062c\u062f\u064a\u062f\u0629', btnHaveWords:'\u0644\u062f\u064a\u0651 \u0643\u0644\u0645\u0627\u062a \u0627\u0633\u062a\u0631\u062c\u0627\u0639', saveSeedTitle:'\u0627\u062d\u0641\u0638 \u0643\u0644\u0645\u0627\u062a \u0627\u0644\u0627\u0633\u062a\u0631\u062c\u0627\u0639 \u0627\u0644\u0640 12', saveSeedWarn:'\u0627\u0643\u062a\u0628 \u0647\u0630\u0647 \u0627\u0644\u0643\u0644\u0645\u0627\u062a \u0628\u0623\u0645\u0627\u0646. \u0628\u0639\u062f \u0627\u0644\u062f\u062e\u0648\u0644 \u0633\u062a\u0628\u0642\u0649 \u0645\u062e\u0641\u064a\u0629.', copyWords:'\u0646\u0633\u062e \u0627\u0644\u0643\u0644\u0645\u0627\u062a \u0627\u0644\u0640 12', enterWallet:'\u062f\u062e\u0648\u0644 \u0644\u0644\u0645\u062d\u0641\u0638\u0629', back:'\u0631\u062c\u0648\u0639', restoreTitle:'\u0627\u0633\u062a\u0639\u0627\u062f\u0629 \u0627\u0644\u0645\u062d\u0641\u0638\u0629', restoreSub:'\u0623\u062f\u062e\u0644 \u0643\u0644\u0645\u0627\u062a \u0627\u0644\u0627\u0633\u062a\u0631\u062c\u0627\u0639 \u0627\u0644\u0640 12 \u0628\u0627\u0644\u062a\u0631\u062a\u064a\u0628 \u062b\u0645 \u0627\u062e\u062a\u0631 \u0643\u0644\u0645\u0629 \u0645\u0631\u0648\u0631 \u062c\u062f\u064a\u062f\u0629.', restoreBtn:'\u0627\u0633\u062a\u0639\u0627\u062f\u0629', unlockTitle:'\u0641\u062a\u062d \u0645\u062d\u0641\u0638\u0629 Mimzcoin', unlockBtn:'\u0641\u062a\u062d', switchWords:'\u0627\u0633\u062a\u062e\u062f\u0627\u0645 \u0643\u0644\u0645\u0627\u062a \u0627\u0633\u062a\u0631\u062c\u0627\u0639 \u0623\u062e\u0631\u0649', send:'\u0625\u0631\u0633\u0627\u0644', receive:'\u0627\u0633\u062a\u0642\u0628\u0627\u0644', swap:'\u0645\u0628\u0627\u062f\u0644\u0629', miner:'\u062a\u0639\u062f\u064a\u0646', tokens:'\u0627\u0644\u0639\u0645\u0644\u0627\u062a', activity:'\u0627\u0644\u0646\u0634\u0627\u0637', latestBlocks:'\u0623\u062d\u062f\u062b \u0627\u0644\u0643\u062a\u0644', liqTitle:'\u0636\u062e \u0627\u0644\u0633\u064a\u0648\u0644\u0629 \u0627\u0644\u062d\u0642\u064a\u0642\u064a', createTok:'\u0625\u0646\u0634\u0627\u0621 \u0639\u0645\u0644\u0629 \u0641\u0631\u0639\u064a\u0629', wallet:'\u0645\u062d\u0641\u0638\u0629', liquidity:'\u0627\u0644\u0633\u064a\u0648\u0644\u0629', create:'\u0625\u0646\u0634\u0627\u0621 \u0639\u0645\u0644\u0629' }
};

function applyLang() {
  document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
  document.documentElement.lang = lang;
  langBtn.textContent = lang === 'ar' ? 'EN' : '\u0639\u0631\u0628\u064a';
  document.querySelectorAll('[data-i18n]').forEach(el => { const k = el.getAttribute('data-i18n'); if (I18N[lang][k]) el.textContent = I18N[lang][k]; });
}
function toggleLang() { lang = lang === 'en' ? 'ar' : 'en'; localStorage.setItem(K_LANG, lang); applyLang(); }

function sha256(str) {
  const bytes = Array.from(new TextEncoder().encode(str));
  const bitLen = bytes.length * 8;
  bytes.push(0x80);
  while ((bytes.length % 64) !== 56) bytes.push(0);
  const hi = Math.floor(bitLen / 0x100000000), lo = bitLen >>> 0;
  bytes.push((hi>>>24)&255,(hi>>>16)&255,(hi>>>8)&255,hi&255,(lo>>>24)&255,(lo>>>16)&255,(lo>>>8)&255,lo&255);
  const K = [0x428a2f98,0x71374491,0xb5c0fbcf,0xe9b5dba5,0x3956c25b,0x59f111f1,0x923f82a4,0xab1c5ed5,0xd807aa98,0x12835b01,0x243185be,0x550c7dc3,0x72be5d74,0x80deb1fe,0x9bdc06a7,0xc19bf174,0xe49b69c1,0xefbe4786,0x0fc19dc6,0x240ca1cc,0x2de92c6f,0x4a7484aa,0x5cb0a9dc,0x76f988da,0x983e5152,0xa831c66d,0xb00327c8,0xbf597fc7,0xc6e00bf3,0xd5a79147,0x06ca6351,0x14292967,0x27b70a85,0x2e1b2138,0x4d2c6dfc,0x53380d13,0x650a7354,0x766a0abb,0x81c2c92e,0x92722c85,0xa2bfe8a1,0xa81a664b,0xc24b8b70,0xc76c51a3,0xd192e819,0xd6990624,0xf40e3585,0x106aa070,0x19a4c116,0x1e376c08,0x2748774c,0x34b0bcb5,0x391c0cb3,0x4ed8aa4a,0x5b9cca4f,0x682e6ff3,0x748f82ee,0x78a5636f,0x84c87814,0x8cc70208,0x90befffa,0xa4506ceb,0xbef9a3f7,0xc67178f2];
  let H = [0x6a09e667,0xbb67ae85,0x3c6ef372,0xa54ff53a,0x510e527f,0x9b05688c,0x1f83d9ab,0x5be0cd19];
  const rotr = (x, n) => (x >>> n) | (x << (32 - n));
  for (let i = 0; i < bytes.length; i += 64) {
    const W = new Array(64);
    for (let t = 0; t < 16; t++) W[t] = (bytes[i+t*4]<<24)|(bytes[i+t*4+1]<<16)|(bytes[i+t*4+2]<<8)|bytes[i+t*4+3];
    for (let t = 16; t < 64; t++) {
      const s0 = rotr(W[t-15],7)^rotr(W[t-15],18)^(W[t-15]>>>3), s1 = rotr(W[t-2],17)^rotr(W[t-2],19)^(W[t-2]>>>10);
      W[t] = (W[t-16] + s0 + W[t-7] + s1) | 0;
    }
    let [a,b,c,d,e,f,g,h] = H;
    for (let t = 0; t < 64; t++) {
      const S1 = rotr(e,6)^rotr(e,11)^rotr(e,25), ch = (e&f)^((~e)&g), t1 = (h+S1+ch+K[t]+W[t])|0;
      const S0 = rotr(a,2)^rotr(a,13)^rotr(a,22), maj = (a&b)^(a&c)^(b&c), t2 = (S0+maj)|0;
      h=g; g=f; f=e; e=(d+t1)|0; d=c; c=b; b=a; a=(t1+t2)|0;
    }
    H = [H[0]+a|0,H[1]+b|0,H[2]+c|0,H[3]+d|0,H[4]+e|0,H[5]+f|0,H[6]+g|0,H[7]+h|0];
  }
  return H.map(v => (v>>>0).toString(16).padStart(8,'0')).join('');
}

// Vault: PBKDF2-SHA256 (600k iterations) -> AES-256-GCM, with random salt and IV from WebCrypto.
const bytesToB64 = b => btoa(String.fromCharCode(...new Uint8Array(b)));
const b64ToBytes = s => Uint8Array.from(atob(s), c => c.charCodeAt(0));
function esc(s) { return String(s).replace(/[&<>"']/g, c => ({ '&':'&amp;', '<':'&lt;', '>':'&gt;', '"':'&quot;', "'":'&#39;' }[c])); }
async function deriveVaultKey(pass, salt) {
  const base = await crypto.subtle.importKey('raw', new TextEncoder().encode(pass), 'PBKDF2', false, ['deriveKey']);
  return crypto.subtle.deriveKey({ name:'PBKDF2', salt, iterations:600000, hash:'SHA-256' }, base, { name:'AES-GCM', length:256 }, false, ['encrypt','decrypt']);
}
async function encryptVault(mnemonic, pass) {
  // Browsers expose crypto.subtle only on https:// or localhost. Plain http:// to an IP has no encryption.
  if (!window.crypto || !crypto.subtle) throw new Error('This page must be opened over https:// (or localhost) to encrypt the wallet on this device.');
  const salt = crypto.getRandomValues(new Uint8Array(16));
  const iv = crypto.getRandomValues(new Uint8Array(12));
  const key = await deriveVaultKey(pass, salt);
  const ct = await crypto.subtle.encrypt({ name:'AES-GCM', iv }, key, new TextEncoder().encode(mnemonic));
  return JSON.stringify({ v: 3, salt: bytesToB64(salt), iv: bytesToB64(iv), ct: bytesToB64(ct) });
}
async function decryptVault(jsonStr, pass) {
  const o = JSON.parse(jsonStr);
  const key = await deriveVaultKey(pass, b64ToBytes(o.salt));
  try {
    const pt = await crypto.subtle.decrypt({ name:'AES-GCM', iv: b64ToBytes(o.iv) }, key, b64ToBytes(o.ct));
    return new TextDecoder().decode(pt);
  } catch { throw new Error('Wrong password.'); }
}

function showView(id) {
  ['viewWelcome','viewCreate','viewRestore','viewUnlock','viewApp'].forEach(v => document.getElementById(v).style.display = v === id ? (v==='viewApp'?'flex':'block') : 'none');
  bottomNav.style.display = id === 'viewApp' ? 'flex' : 'none';
  lockBtn.style.display = id === 'viewApp' ? 'inline-block' : 'none';
}
function setStatus(msg, ok = true) { appStatus.textContent = msg; appStatus.className = 'status ' + (ok ? 'ok' : 'err'); }

async function startCreate() {
  tempNewSeed = await MimzHD.generateMnemonic12();
  newSeedText.textContent = tempNewSeed;
  createErr.textContent = '';
  showView('viewCreate');
}
function copyNewSeed() { navigator.clipboard.writeText(tempNewSeed); createErr.textContent = 'Copied 12 words!'; createErr.className = 'status ok'; }

async function finishCreate() {
  const p1 = createPass1.value, p2 = createPass2.value;
  if (p1.length < 12) { createErr.textContent = 'Password must be at least 12 characters.'; createErr.className = 'status err'; return; }
  if (p1 !== p2) { createErr.textContent = 'Passwords do not match.'; createErr.className = 'status err'; return; }
  sessionMnemonic = tempNewSeed; tempNewSeed = ''; newSeedText.textContent = '';
  localStorage.setItem(K_VAULT, await encryptVault(sessionMnemonic, p1));
  localStorage.setItem(K_IDX, '0'); localStorage.setItem(K_CNT, '1');
  currentIndex = 0; subCount = 1;
  showView('viewApp'); await loadWalletState();
}

async function finishRestore() {
  const words = restoreWords.value.trim(), p1 = restorePass1.value, p2 = restorePass2.value;
  const fail = msg => { restoreErr.textContent = msg; restoreErr.className = 'status err'; };
  if (!words) return fail('Enter the 12 recovery words first.');
  if (p1.length < 12) return fail('Password must be at least 12 characters.');
  if (p1 !== p2) return fail('Passwords do not match.');
  try {
    const clean = MimzHD.normalizeMnemonic(words);
    const chkOk = await MimzHD.verifyBip39Checksum(clean);
    if (!chkOk && !confirm('Warning: This recovery phrase failed the BIP39 checksum check.\nThis usually means a typo in a word (or a legacy pre-BIP39 wallet).\n\nContinue restoring anyway?')) {
      return fail('Restore cancelled: check the spelling and order of your 12 words.');
    }
    sessionMnemonic = clean;
    localStorage.setItem(K_VAULT, await encryptVault(sessionMnemonic, p1));
  } catch (e) {
    return fail(e.message || 'Recovery failed.');
  }
  localStorage.setItem(K_IDX, '0'); localStorage.setItem(K_CNT, '2');
  currentIndex = 0; subCount = 2;
  restoreWords.value = '';
  showView('viewApp'); await loadWalletState();
}

function lockWallet() { sessionMnemonic = ''; unlockPass.value = ''; unlockErr.textContent = ''; showView('viewUnlock'); }
async function doUnlock() {
  try {
    sessionMnemonic = await decryptVault(localStorage.getItem(K_VAULT), unlockPass.value);
    unlockPass.value = '';
    currentIndex = Number(localStorage.getItem(K_IDX) || 0);
    subCount = Number(localStorage.getItem(K_CNT) || 1);
    showView('viewApp'); await loadWalletState();
  } catch { unlockErr.textContent = 'Wrong password.'; unlockErr.className = 'status err'; }
}
function resetLocalVault() { localStorage.removeItem(K_VAULT); showView('viewWelcome'); }

function renderSubBar() {
  let html = '';
  for (let i = 0; i < subCount; i++) html += `<button class="sub-btn ${i===currentIndex?'active':''}" data-click="switchSub" data-args="[${i}]">Wallet ${i+1}</button>`;
  html += `<button class="sub-btn" data-click="addSub">+ New</button>`;
  subBar.innerHTML = html;
  accLabel.textContent = currentIndex === 0 ? 'Wallet 1 (Master)' : `Wallet ${currentIndex + 1} (Sub #${currentIndex})`;
}
async function switchSub(i) { currentIndex = i; localStorage.setItem(K_IDX, String(i)); await loadWalletState(); }
async function addSub() {
  if (subCount >= 100) { setStatus('Maximum 100 sub-wallets reached.', false); return; }
  currentIndex = subCount; subCount++;
  localStorage.setItem(K_CNT, String(subCount)); localStorage.setItem(K_IDX, String(currentIndex));
  await loadWalletState();
}

const detailViews = { send:'Send', recv:'Receive', miner:'Grant', swap:'Swap', liq:'Liquidity', bridge:'Bridge', tokens:'Create Token' };
function openSection(sec) {
  ['secHome','secSend','secRecv','secSwap','secMiner','secLiq','secBridge','secTokens'].forEach(s => document.getElementById(s).style.display = 'none');
  const map = { home:'secHome', send:'secSend', recv:'secRecv', swap:'secSwap', miner:'secMiner', liq:'secLiq', bridge:'secBridge', tokens:'secTokens' };
  document.getElementById(map[sec]).style.display = sec === 'home' ? 'flex' : 'block';
  // Send / Receive / Grant / Swap / Liquidity / Create Token each open as a full page, with a Back button.
  const isDetail = !!detailViews[sec];
  [heroPanel, subBar, actionsBar].forEach(el => el.style.display = isDetail ? 'none' : '');
  detailBar.style.display = isDetail ? 'flex' : 'none';
  if (isDetail) detailTitle.textContent = detailViews[sec];
  ['bnHome','bnSwap','bnLiq','bnBridge','bnTokens'].forEach(b => document.getElementById(b).classList.remove('active'));
  if (sec==='home') bnHome.classList.add('active');
  if (sec==='swap') { bnSwap.classList.add('active'); updateQuote(); }
  if (sec==='liq') { bnLiq.classList.add('active'); calcLiqB(); }
  if (sec==='bridge') { bnBridge.classList.add('active'); refreshBridge(); }
  if (sec==='tokens') bnTokens.classList.add('active');
  if (sec==='miner') refreshGrant();
}

// Draws a scannable QR code for the receive address. If the CDN script fails to load,
// falls back to a decorative block pattern so the panel is never empty.
function renderIdenticon(addr) {
  identicon.innerHTML = '';
  if (typeof QRCode !== 'undefined') {
    try {
      new QRCode(identicon, { text: addr, width: 180, height: 180, colorDark: '#000000', colorLight: '#ffffff', correctLevel: QRCode.CorrectLevel.M });
      return;
    } catch {}
  }
  let c = '';
  for (let i=0;i<25;i++) if (addr.charCodeAt((i*3)%addr.length)%2===0) c+=`<rect x="${(i%5)*18}" y="${Math.floor(i/5)*18}" width="16" height="16" rx="3" fill="#06b6d4"/>`;
  identicon.innerHTML = `<svg width="90" height="90" viewBox="0 0 90 90" style="background:#081022;padding:6px;border-radius:10px;border:1px solid #25355c">${c}</svg>`;
}
// navigator.clipboard only works on HTTPS or localhost, so fall back to execCommand on plain http.
function copyText(text) {
  if (navigator.clipboard && window.isSecureContext) return navigator.clipboard.writeText(text).then(() => true, () => false);
  const ta = document.createElement('textarea');
  ta.value = text; ta.setAttribute('readonly', ''); ta.style.position = 'fixed'; ta.style.opacity = '0';
  document.body.appendChild(ta); ta.select();
  let ok = false;
  try { ok = document.execCommand('copy'); } catch { ok = false; }
  document.body.removeChild(ta);
  return Promise.resolve(ok);
}
// Opens the explorer's page for a token contract in a new tab.
function openContract(contract) { window.open('/?contract=' + encodeURIComponent(contract), '_blank', 'noopener'); }
async function copyActiveAddr() {
  const ok = await copyText(currentAddr);
  setStatus(ok ? 'Copied: ' + currentAddr.slice(0,18) + '...' : 'Copy failed. Select the address and copy it manually.', ok);
}

async function loadWalletState() {
  renderSubBar();
  try {
    // Address is derived in the browser; the mnemonic was already validated at restore/unlock.
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    currentAddr = wallet.address;
    activeAddr.textContent = currentAddr; recvAddr.textContent = currentAddr; renderIdenticon(currentAddr);

    const iRes = await fetch('/api/wallet/info', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ address: currentAddr }) });
    walletInfo = await iRes.json();
    netPill.textContent = 'Online'; netPill.className = 'pill pill-ok';
  } catch {
    netPill.textContent = 'Offline'; netPill.className = 'pill pill-bad'; return;
  }

  masterBadge.style.display = walletInfo.isMasterFounder ? 'inline-block' : 'none';
  masterUsdtBox.style.display = walletInfo.isMasterFounder ? 'block' : 'none';
  masterMimzBox.style.display = walletInfo.isMasterFounder ? 'block' : 'none';
  heroMasterMint.style.display = walletInfo.isMasterFounder ? 'flex' : 'none';
  usdTotal.textContent = `$${Number(walletInfo.estimatedUsd).toFixed(2)}`;
  mimzBal.textContent = Number(walletInfo.balances['MIMZ'] || 0).toFixed(4);

  const syms = walletInfo.tokens.map(t => t.symbol);
  const keepSel = (el, fb) => { const p = el.value; el.innerHTML = syms.map(s=>`<option value="${esc(s)}">${esc(s)}</option>`).join(''); el.value = syms.includes(p)?p:(syms.includes(fb)?fb:syms[0]); };
  keepSel(sendAsset,'MIMZ'); keepSel(swapFrom,'MIMZ'); keepSel(swapTo,'USDT');
  if (swapFrom.value === swapTo.value && syms.length > 1) swapTo.value = syms.find(s => s !== swapFrom.value);
  // Liquidity: the first asset is MIMZ or USDT; the second is any token except USDT.
  const liqDepositSyms = ['MIMZ', 'USDT'].filter(x => syms.includes(x));
  const liqPairSyms = syms.filter(x => x !== 'USDT');
  const fillLiqSel = (el, opts, fb) => { const p = el.value; el.innerHTML = opts.map(x => `<option value="${esc(x)}">${esc(x)}</option>`).join(''); el.value = opts.includes(p) ? p : (opts.includes(fb) ? fb : opts[0]); };
  fillLiqSel(liqA, liqDepositSyms, 'MIMZ');
  fillLiqSel(liqB, liqPairSyms, 'MIMZ');
  const issuerList = walletInfo.tokens.filter(t => t.isIssuer);
  issuerBox.style.display = issuerList.length ? 'block' : 'none';
  issuerTok.innerHTML = issuerList.map(t => `<option value="${esc(t.symbol)}">${esc(t.symbol)}</option>`).join('');
  if (liqA.value === liqB.value && liqPairSyms.length > 1) liqB.value = liqPairSyms.find(x => x !== liqA.value) ?? liqB.value;

  // Sub-tokens appear only if the wallet holds them or issued them. MIMZ and USDT always show.
  const imported = getImported();
  const visibleTokens = walletInfo.tokens.filter(t => t.symbol === 'MIMZ' || t.symbol === 'USDT' || t.isIssuer || imported.includes(t.symbol) || Number(walletInfo.balances[t.symbol] || 0) > 0);
  const usdValue = t => Number(walletInfo.balances[t.symbol] || 0) * Number(t.usdPrice || 0);
  const rank = sym => sym === 'MIMZ' ? 0 : sym === 'USDT' ? 1 : 2;
  visibleTokens.sort((a, b) => rank(a.symbol) - rank(b.symbol) || usdValue(b) - usdValue(a));
  tokensList.innerHTML = visibleTokens.map(t => {
    const bal = Number(walletInfo.balances[t.symbol] || 0);
    const pr = Number(t.usdPrice || 0);
    const icon = t.symbol === 'MIMZ' ? '<img src="/assets/mimz.png" alt="MIMZ" width="34" height="34" style="border-radius:50%" />'
      : t.symbol === 'USDT' ? '<img src="/assets/usdt.png" alt="USDT" width="34" height="34" style="border-radius:50%" />'
      : t.logo ? `<img src="${esc(t.logo)}" alt="${esc(t.symbol)}" width="34" height="34" style="border-radius:50%;object-fit:cover" />`
      : `<div class="tok-ico">${esc(t.symbol.slice(0,3))}</div>`;
    const rowAttr = t.contract ? ` style="cursor:pointer" data-click="openContract" data-args="${esc(JSON.stringify([t.contract]))}"` : '';
    return `<div class="tok-row"${rowAttr}><div class="row">${icon}<div><b>${esc(t.symbol)}</b><div class="mono">${fmtPrice(pr)}</div></div></div><div style="text-align:right"><b>${bal.toFixed(4)}</b><div class="mono">$${(bal*pr).toFixed(2)}</div></div></div>`;
  }).join('');

  // Network fee rows are hidden from the wallet's activity list (they remain on-chain).
  const visibleHistory = walletInfo.history.filter(h => h.kind !== 'Network Fee');
  activityList.innerHTML = !visibleHistory.length ? '<div class="mono">No activity yet.</div>' :
    visibleHistory.slice(0, 5).map(h => `<div class="tok-row"><div><b>[${esc(h.kind)}]</b> <span class="mono">${esc(h.summary)}</span></div><span class="pill">#${h.blockIndex}</span></div>`).join('');

  latestBlocksList.innerHTML = walletInfo.latestBlocks.map(b =>
    `<div class="tok-row"><a class="mono" style="color:#60a5fa;text-decoration:none" href="/">SuperBlock #${b.index}</a><span class="mono">${esc(b.ageText)}</span></div>`).join('');

  // Show a pool card only to wallets that provided liquidity in it or issued one of its tokens.
  const issuedSyms = walletInfo.tokens.filter(t => t.isIssuer).map(t => t.symbol);
  const myPools = walletInfo.pools.filter(p => p.userSharePct > 0 || issuedSyms.includes(p.assetA) || issuedSyms.includes(p.assetB));
  poolsLiqList.innerHTML = !myPools.length ? '<div class="mono">No liquidity positions yet. Add liquidity above!</div>' :
    myPools.map(p => `<div class="swap-box"><b>${esc(p.pair)}</b>: ${p.reserveA} ${esc(p.assetA)} / ${p.reserveB} ${esc(p.assetB)}<div class="mono">Your Pool Share: ${p.userSharePct}%</div>${p.userSharePct > 0 ? `<div class="row" style="margin-top:6px;flex-wrap:wrap"><input id="rm_${p.pair.replace(/[^A-Za-z0-9]/g,'_')}" type="number" min="1" max="100" step="any" value="100" style="width:90px" /><span>%</span><button class="btn-red mini-btn" data-click="doRemoveLiq" data-args="${esc(JSON.stringify([p.pair, 'rm_' + p.pair.replace(/[^A-Za-z0-9]/g,'_')]))}">Withdraw</button></div>`:''}</div>`).join('');

  openOrdersBox.innerHTML = !walletInfo.limitOrders.length ? '' :
    '<div class="mono" style="margin-bottom:4px">Your Open Limit Orders:</div>' + walletInfo.limitOrders.map(o =>
      `<div class="swap-box row" style="justify-content:space-between"><span class="mono">${o.amountIn} ${esc(o.fromAsset)} &rarr; ${esc(o.toAsset)} @ ${o.targetRate}</span><button class="btn-red mini-btn" data-click="cancelLimit" data-args="${esc(JSON.stringify([o.orderId]))}">Cancel</button></div>`).join('');

  refreshGrant();
  updateQuote();
}

function setSwapMode(m) {
  swapMode = m;
  pillMarket.className = 'tab-pill' + (m==='market'?' active':'');
  pillLimit.className = 'tab-pill' + (m==='limit'?' active':'');
  limitControls.style.display = m === 'limit' ? 'block' : 'none';
  swapSubmitBtn.textContent = m === 'limit' ? 'Place Limit Order' : 'Swap';
  updateQuote();
}
function setSwapPct(pct) {
  if (!walletInfo) return;
  const b = Number(walletInfo.balances[swapFrom.value] || 0);
  swapAmt.value = (b * pct).toFixed(4);
  updateQuote();
}
function flipSwap() { const f = swapFrom.value; swapFrom.value = swapTo.value; swapTo.value = f; updateQuote(); }

async function updateQuote() {
  if (!walletInfo) return;
  const f = swapFrom.value, t = swapTo.value, amt = Number(swapAmt.value);
  swapFromBal.textContent = Number(walletInfo.balances[f] || 0).toFixed(4);
  swapToBal.textContent = Number(walletInfo.balances[t] || 0).toFixed(4);
  const fTok = walletInfo.tokens.find(x => x.symbol === f);
  const tTok = walletInfo.tokens.find(x => x.symbol === t);
  swapFromUsd.textContent = `~$${((amt || 0) * (fTok ? fTok.usdPrice : 0)).toFixed(2)}`;

  const pool = walletInfo.pools.find(p => (p.assetA===f && p.assetB===t) || (p.assetA===t && p.assetB===f));
  renderSwapChart(pool, f, t);

  if (amt <= 0) { swapOutPreview.value = '0'; quoteDetails.textContent = 'Enter amount.'; return; }
  const q = await (await fetch(`/api/swap/quote?from=${f}&to=${t}&amount=${amt}`)).json();
  if (!q.ok) { swapOutPreview.value = '0'; quoteDetails.innerHTML = `<span class="err">${esc(q.error)}</span>`; return; }
  swapOutPreview.value = q.amountOut;
  swapToUsd.textContent = `~$${(q.amountOut * (tTok ? tTok.usdPrice : 0)).toFixed(2)}`;
  const route = (q.path && q.path.length) ? q.path.join(' → ') : `${f} → ${t}`;
  quoteDetails.textContent = `Route: ${route} | 1 ${f} = ${q.effectiveRate} ${t} | Fee: ${q.feeAmount} ${f} | Impact: ${q.priceImpactPct}% | Network fee: 0.0001 MIMZ`;
  limPairLbl.textContent = `${t}/${f}`;
  limMarketRef.textContent = q.spotRate;
  const pairKey = `${f}>${t}`;
  if (limitRateInput.dataset.pair !== pairKey) { limitRateInput.value = q.spotRate; limitRateInput.dataset.pair = pairKey; }
}
function adjLimit(delta) { const base = Number(limMarketRef.textContent || 0); if (base > 0) limitRateInput.value = (base * (1 + delta)).toFixed(6); }

let chartRangeLimit = 1000, lastChartPool = null, lastChartF = '', lastChartT = '';
function setChartRange(n) {
  chartRangeLimit = Number(n) || 1000;
  [30, 100, 300, 1000].forEach(v => {
    const b = document.getElementById('ctBtn' + v);
    if (b) b.style.borderColor = (v === chartRangeLimit) ? '#38bdf8' : '';
    if (b) b.style.color = (v === chartRangeLimit) ? '#38bdf8' : '';
  });
  if (lastChartPool) renderSwapChart(lastChartPool, lastChartF, lastChartT);
}
function fmtChartPrice(v) {
  if (!isFinite(v)) return '0';
  if (v >= 100) return v.toFixed(2);
  if (v >= 1) return v.toFixed(4);
  if (v >= 0.01) return v.toFixed(5);
  return v.toFixed(7);
}
function renderSwapChart(pool, f, t) {
  lastChartPool = pool; lastChartF = f; lastChartT = t;
  chartPairTitle.textContent = `${f} / ${t}`;
  const lastEl = document.getElementById('chartLastPrice');
  const maEl = document.getElementById('chartMaLegend');
  if (!pool || !pool.history || pool.history.length < 2) {
    chartChange.textContent = '0.00%'; chartChange.className = 'ok';
    if (lastEl) lastEl.textContent = '';
    if (maEl) maEl.innerHTML = '';
    chartSvg.innerHTML = '<div class="mono" style="padding:18px 0;text-align:center;opacity:.7">No chart history yet (add liquidity &amp; swap).</div>';
    return;
  }

  const pts = pool.history.slice(-chartRangeLimit).filter(v => v > 0);
  if (pts.length < 2) {
    chartChange.textContent = '0.00%';
    if (lastEl) lastEl.textContent = '';
    if (maEl) maEl.innerHTML = '';
    chartSvg.innerHTML = '<div class="mono" style="padding:18px 0;text-align:center;opacity:.7">No chart history yet.</div>';
    return;
  }

  const base = pts[0], last = pts[pts.length - 1];
  const pct = ((last - base) / base) * 100;
  const up = pct >= 0;
  chartChange.textContent = `${up ? '\u25B2 +' : '\u25BC '}${pct.toFixed(2)}%`;
  chartChange.className = up ? 'ok' : 'err';
  if (lastEl) {
    lastEl.textContent = fmtChartPrice(last);
    lastEl.style.color = up ? '#10b981' : '#ef4444';
  }

  // Build connected OHLC candles (open = previous close) so every price move draws a real tall green/red body & wick!
  const targetCandles = pts.length <= 36 ? Math.min(pts.length, 32) : 42;
  const BUCKET = Math.max(1, Math.ceil(pts.length / targetCandles));
  const groups = [];
  const first = pts.length % BUCKET;
  if (first > 0) groups.push(pts.slice(0, first));
  for (let i = first; i < pts.length; i += BUCKET) groups.push(pts.slice(i, i + BUCKET));
  let prevClose = groups[0][0];
  const candles = groups.map(g => {
    const o = prevClose;
    const c = g[g.length - 1];
    const hi = Math.max(o, c, ...g);
    const lo = Math.min(o, c, ...g);
    const movePct = Math.abs(c - o) / (Math.max(o, 1e-12));
    prevClose = c;
    return { o, c, hi, lo, vol: Math.max(movePct * 100, 0.2), green: c >= o };
  });

  // Layout geometry (tall Bybit-style layout with right price axis + bottom activity bars)
  const W = 380, H = 250, axisW = 58, padL = 6, padT = 16, padB = 4;
  const plotW = W - axisW - padL;
  const priceTop = padT, priceH = 176;
  const volTop = priceTop + priceH + 14, volH = 38;

  const hiRaw = Math.max(...candles.map(x => x.hi));
  const loRaw = Math.min(...candles.map(x => x.lo));
  const spanRaw = (hiRaw - loRaw) || (hiRaw * 0.01) || 1;
  const hiP = hiRaw + spanRaw * 0.06;
  const loP = Math.max(0, loRaw - spanRaw * 0.06);
  const L = v => Math.log(Math.max(v, 1e-12));
  const hiL = L(hiP), loL = L(Math.max(loP, 1e-12));
  const yP = v => priceTop + priceH * (1 - (L(v) - loL) / ((hiL - loL) || 1));

  // Grid + right-side price axis (5 levels)
  let gridSvg = '';
  for (let g = 0; g <= 4; g++) {
    const frac = g / 4;
    const gy = priceTop + priceH * frac;
    const val = Math.exp(hiL - (hiL - loL) * frac);
    gridSvg += `<line x1="${padL}" x2="${padL + plotW}" y1="${gy.toFixed(1)}" y2="${gy.toFixed(1)}" stroke="rgba(148,163,184,0.14)" stroke-width="0.8"/>`;
    gridSvg += `<text x="${padL + plotW + 5}" y="${(gy + 3).toFixed(1)}" fill="#94a3b8" font-size="9" font-family="monospace">${fmtChartPrice(val)}</text>`;
  }
  for (let vx = 1; vx <= 3; vx++) {
    const gx = padL + plotW * (vx / 4);
    gridSvg += `<line x1="${gx.toFixed(1)}" x2="${gx.toFixed(1)}" y1="${priceTop}" y2="${volTop + volH}" stroke="rgba(148,163,184,0.08)" stroke-width="0.8"/>`;
  }

  // Candlesticks + Volume/Activity strip
  const slot = plotW / candles.length;
  const bodyW = Math.max(4, Math.min(13, slot * 0.68));
  const maxVol = Math.max(...candles.map(x => x.vol), 1);
  let hiIdx = 0, loIdx = 0;
  candles.forEach((k, i) => {
    if (k.hi >= candles[hiIdx].hi) hiIdx = i;
    if (k.lo <= candles[loIdx].lo) loIdx = i;
  });

  let candleSvg = '', volSvg = '';
  candles.forEach((k, i) => {
    const cx = padL + slot * i + slot / 2;
    const color = k.green ? '#0ecb81' : '#f6465d';
    const bTop = yP(Math.max(k.o, k.c)), bBot = yP(Math.min(k.o, k.c));
    const bH = Math.max(1.5, bBot - bTop);
    candleSvg += `<line x1="${cx.toFixed(1)}" x2="${cx.toFixed(1)}" y1="${yP(k.hi).toFixed(1)}" y2="${yP(k.lo).toFixed(1)}" stroke="${color}" stroke-width="1.15"/>`;
    candleSvg += `<rect x="${(cx - bodyW / 2).toFixed(1)}" y="${bTop.toFixed(1)}" width="${bodyW.toFixed(1)}" height="${bH.toFixed(1)}" fill="${color}" rx="0.4"/>`;

    const vh = Math.max(2, (k.vol / maxVol) * volH);
    const vy = volTop + volH - vh;
    volSvg += `<rect x="${(cx - bodyW / 2).toFixed(1)}" y="${vy.toFixed(1)}" width="${bodyW.toFixed(1)}" height="${vh.toFixed(1)}" fill="${color}" opacity="0.55"/>`;
  });

  // Moving averages: MA7 (amber), MA14 (cyan), MA28 (purple)
  const calcMa = (period) => {
    const d = [];
    let lastMa = null;
    for (let i = 0; i < candles.length; i++) {
      if (i + 1 < period) continue;
      let s = 0;
      for (let j = i - period + 1; j <= i; j++) s += candles[j].c;
      const avg = s / period;
      lastMa = avg;
      const cx = padL + slot * i + slot / 2;
      d.push(`${d.length === 0 ? 'M' : 'L'}${cx.toFixed(1)},${yP(avg).toFixed(1)}`);
    }
    return { path: d.join(' '), last: lastMa };
  };
  const ma7 = calcMa(7), ma14 = calcMa(14), ma28 = calcMa(28);
  let maSvg = '';
  if (ma7.path) maSvg += `<path d="${ma7.path}" fill="none" stroke="#f59e0b" stroke-width="1.15" opacity="0.85"/>`;

  if (maEl) {
    const parts = [];
    if (ma7.last !== null) parts.push(`<span style="color:#f59e0b">MA7: ${fmtChartPrice(ma7.last)}</span>`);
    if (ma14.last !== null) parts.push(`<span style="color:#38bdf8">MA14: ${fmtChartPrice(ma14.last)}</span>`);
    if (ma28.last !== null) parts.push(`<span style="color:#c084fc">MA28: ${fmtChartPrice(ma28.last)}</span>`);
    parts.push(`<span style="color:#64748b">Pts: ${pts.length}</span>`);
    maEl.innerHTML = parts.join('');
  }

  // High / Low callout markers (Bybit style)
  const hiX = padL + slot * hiIdx + slot / 2, hiY = yP(candles[hiIdx].hi);
  const loX = padL + slot * loIdx + slot / 2, loY = yP(candles[loIdx].lo);
  const hiAnchor = hiX > padL + plotW * 0.6 ? 'end' : 'start';
  const hiDx = hiAnchor === 'end' ? -14 : 14;
  const loAnchor = loX > padL + plotW * 0.6 ? 'end' : 'start';
  const loDx = loAnchor === 'end' ? -14 : 14;
  const markerSvg =
    `<text x="${hiX.toFixed(1)}" y="${(hiY - 4).toFixed(1)}" text-anchor="middle" fill="#cbd5e1" font-size="8.5" font-family="monospace">${fmtChartPrice(candles[hiIdx].hi)}</text>` +
    `<text x="${loX.toFixed(1)}" y="${(loY + 11).toFixed(1)}" text-anchor="middle" fill="#cbd5e1" font-size="8.5" font-family="monospace">${fmtChartPrice(candles[loIdx].lo)}</text>`;

  // Live current price dashed line + badge
  const curY = yP(last);
  const curColor = up ? '#0ecb81' : '#f6465d';
  const curLineSvg =
    `<rect x="${padL + plotW + 2}" y="${(curY - 7).toFixed(1)}" width="${axisW - 4}" height="14" rx="2" fill="${curColor}"/>` +
    `<text x="${padL + plotW + axisW / 2}" y="${(curY + 3).toFixed(1)}" text-anchor="middle" fill="#0b111d" font-size="8.5" font-weight="700" font-family="monospace">${fmtChartPrice(last)}</text>`;

  const volLabel = `<text x="${padL}" y="${(volTop + 8).toFixed(1)}" fill="#64748b" font-size="8.5" font-family="monospace">ACTIVITY</text>`;

  chartSvg.innerHTML = `<svg viewBox="0 0 ${W} ${H}" style="width:100%;height:260px;display:block;border-radius:6px">${gridSvg}${volLabel}${volSvg}${candleSvg}${maSvg}${markerSvg}${curLineSvg}</svg>`;
}

// Empties form fields once a request has been sent, so an address or amount does not stay on screen.
function clearFields(...els) { for (const el of els) { try { el.value = ''; } catch {} } }

const MAX_CLIENT_NETWORK_FEE = 0.001;
const EXPECTED_NETWORK_FEE = 0.0001;
function isValidMimzAddress(addr) {
  return typeof addr === 'string' && /^MIMZ[0-9a-fA-F]{36}$/.test(addr.trim());
}
async function getSafeFeeInfo() {
  const res = await fetch('/api/network/fee-addresses');
  const fee = await res.json();
  if (!res.ok) throw new Error(fee.error || 'Could not load network fee addresses.');
  const netFee = Number(fee.networkFee);
  if (!Number.isFinite(netFee) || netFee < 0 || netFee > MAX_CLIENT_NETWORK_FEE) {
    throw new Error(`Rejected unexpected network fee from server: ${fee.networkFee} MIMZ (max ${MAX_CLIENT_NETWORK_FEE}).`);
  }
  if (!isValidMimzAddress(fee.validator) || !isValidMimzAddress(fee.treasury)) {
    throw new Error('Rejected invalid fee destination address from server.');
  }
  const EXPECTED_CLIENT_NETWORK_FEE = 0.0001;
  if (Math.abs(netFee - EXPECTED_CLIENT_NETWORK_FEE) > 1e-9) {
    if (!confirm(`Warning: network fee changed from ${EXPECTED_CLIENT_NETWORK_FEE} MIMZ to ${netFee} MIMZ. Continue?`)) {
      throw new Error('Transaction cancelled due to changed network fee.');
    }
  }
  return { ...fee, networkFee: netFee };
}


async function submitSwap() {
  try {
    if (!sessionMnemonic) { setStatus('Unlock the wallet first.', false); return; }
    const fee = await getSafeFeeInfo();
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    if (swapMode === 'market') {
      const minAmountOut = Number(Math.max(0, Number(swapOutPreview.value) * (1 - Number(slippage.value) / 100)).toFixed(6));
      const { tx, fees } = await MimzHD.buildSignedSwap(wallet, {
        fromAsset: swapFrom.value, toAsset: swapTo.value, amountIn: Number(Number(swapAmt.value).toFixed(6)), minAmountOut,
        ammVault: fee.ammVault, networkFee: fee.networkFee, validator: fee.validator, treasury: fee.treasury
      });
      const res = await fetch('/api/swap/execute-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ tx, fees, fromAsset: swapFrom.value, toAsset: swapTo.value, minAmountOut }) });
      clearFields(swapAmt, limitRateInput); swapOutPreview.value = '0';
      const d = await res.json();
      if (!res.ok) { setStatus(d.error, false); return; }
      await loadWalletState(); setStatus(`Swapped -> ${d.amountOut} ${swapTo.value} in SuperBlock #${d.index}!`);
    } else {
      const outPerIn = Number(swapOutPreview.value) / Number(swapAmt.value);
      if (outPerIn >= Number(limitRateInput.value) && !confirm(`The target ${limitRateInput.value} is already met (current rate ${outPerIn.toFixed(6)}). This order will execute immediately. Continue?`)) return;
      const orderId = Array.from(crypto.getRandomValues(new Uint8Array(6)), b => b.toString(16).padStart(2, '0')).join('');
      const { tx, fees } = await MimzHD.buildSignedLimit(wallet, { fromAsset: swapFrom.value, amountIn: Number(Number(swapAmt.value).toFixed(6)), orderId, escrow: fee.limitEscrow, networkFee: fee.networkFee, validator: fee.validator, treasury: fee.treasury });
      const res = await fetch('/api/swap/limit-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ tx, fees, orderId, toAsset: swapTo.value, targetRate: Number(limitRateInput.value), expiresInHours: Number(limitExpiryHours.value || 168) }) });
      clearFields(swapAmt, limitRateInput); swapOutPreview.value = '0';
      const d = await res.json();
      if (!res.ok) { setStatus(d.error, false); return; }
      await loadWalletState();
      const stillOpen = (walletInfo.limitOrders || []).some(o => o.orderId === orderId);
      setStatus(stillOpen ? `Limit order placed in SuperBlock #${d.index}. It stays open until the target rate is reached.` : `Limit order executed immediately in SuperBlock #${d.index}.`);
    }
  } catch (e) {
    setStatus(e.message || 'Swap failed.', false);
  }
}
async function cancelLimit(id) {
  try {
    if (!sessionMnemonic) { setStatus('Unlock the wallet first.', false); return; }
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const createdAt = Date.now();
    const signature = await MimzHD.signMessage(wallet, `CANCEL|${id}|${createdAt}`);
    const res = await fetch('/api/swap/limit/cancel-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ orderId: id, address: wallet.address, senderPublicKey: wallet.pubHex, createdAt, signature }) });
    const d = await res.json();
    if (!res.ok) { setStatus(d.error, false); return; }
    await loadWalletState(); setStatus('Limit order cancelled & refunded.');
  } catch (e) {
    setStatus(e.message || 'Cancel failed.', false);
  }
}
async function doSend() {
  const to = sendTo.value.trim(), amount = Number(Number(sendAmt.value).toFixed(6)), asset = sendAsset.value;
  if (!sessionMnemonic) { setStatus('Unlock the wallet first.', false); return; }
  if (!isValidMimzAddress(to)) { setStatus('Invalid recipient address. Expected MIMZ followed by 36 hex characters.', false); return; }
  if (!(amount > 0)) { setStatus('Enter a valid amount greater than 0.', false); return; }
  try {
    const fee = await getSafeFeeInfo();
    const ok = confirm(`Confirm Transfer\n\nTo: ${to}\nAmount: ${amount} ${asset}\nNetwork Fee: ${fee.networkFee} MIMZ\n(Split 50/50 validator/treasury)`);
    if (!ok) return;
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const { tx, fees } = await MimzHD.buildSignedTransfer(wallet, {
      to, amount, asset, networkFee: fee.networkFee, validator: fee.validator, treasury: fee.treasury
    });
    const res = await fetch('/api/wallet/transfer-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ tx, fees }) });
    clearFields(sendTo, sendAmt);
    const d = await res.json();
    if (!res.ok) { setStatus(d.error, false); return; }
    await loadWalletState(); setStatus(`Sent ${amount} ${asset} in SuperBlock #${d.index}!`);
  } catch (e) {
    setStatus(e.message || 'Transfer failed.', false);
  }
}

// Small prices need more digits, otherwise $0.0004 shows as $0.0004 and $0.00000012 shows as $0.0000.
function fmtPrice(p) {
  if (!p) return '$0.0000';
  return p < 0.01 ? '$' + p.toFixed(8) : '$' + p.toFixed(4);
}

// Tokens the user imported by contract (stored on this device only; a display preference, not security).
const K_IMP = 'mimz_imported_tokens_v1';
function getImported() { try { return JSON.parse(localStorage.getItem(K_IMP) || '[]'); } catch { return []; } }
function setImported(list) { try { localStorage.setItem(K_IMP, JSON.stringify(list)); } catch {} }
async function importToken() {
  const addr = importAddr.value.trim();
  const res = await fetch('/api/tokens/by-contract?address=' + encodeURIComponent(addr));
  clearFields(importAddr);
  const d = await res.json();
  if (!res.ok) { importStatus.textContent = d.error; importStatus.className = 'status err'; return; }
  const list = getImported();
  if (!list.includes(d.symbol)) list.push(d.symbol);
  setImported(list);
  importAddr.value = '';
  importStatus.textContent = `Imported ${d.symbol}.`; importStatus.className = 'status ok';
  await loadWalletState();
}
function copyContract(addr) { copyText(addr).then(ok => setStatus(ok ? 'Contract copied.' : 'Copy failed.', ok)); }

// Burn address (server constant): MIMZ followed by 36 zeros.
const BURN_ADDRESS = 'MIMZ' + '0'.repeat(36);
// Signed body for a sub-token action. The browser signs the admin message and every transaction; no private key is sent.
async function buildTokenBody(kind, symbolRaw, amount) {
  if (!sessionMnemonic) throw new Error('Unlock the wallet first.');
  const symbol = String(symbolRaw || '').trim().toUpperCase();
  const actionName = { create:'CREATE_TOKEN', mint:'MINT_TOKEN', burn:'BURN_TOKEN' }[kind];
  const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
  const fee = await getSafeFeeInfo();
  const createdAt = Date.now();
  const signature = await MimzHD.signMessage(wallet, `ADMIN|${actionName}:${symbol}|${wallet.address}|${Number(amount).toFixed(6)}|${createdAt}`);
  let tx = null;
  if (kind === 'create') tx = await MimzHD.buildSignedTokenTx(wallet, { to: fee.treasury, amount: 10, asset: 'USDT', action: 'Creation Fee', note: `Create Token ${symbol}` });
  if (kind === 'burn') tx = await MimzHD.buildSignedTokenTx(wallet, { to: BURN_ADDRESS, amount: Number(amount), asset: symbol, action: 'Burn', note: `Issuer burned ${amount} ${symbol}` });
  const fees = await MimzHD.buildFeePair(wallet, { networkFee: fee.networkFee, validator: fee.validator, treasury: fee.treasury });
  return { address: wallet.address, senderPublicKey: wallet.pubHex, createdAt, signature, symbol, amount: Number(amount), tx, fees };
}
async function postTokenAction(kind, symbol, amount, extra) {
  const body = { ...(await buildTokenBody(kind, symbol, amount)), ...extra };
  const path = { create:'/api/admin/tokens/create-signed', mint:'/api/admin/tokens/mint-signed', burn:'/api/admin/tokens/burn-signed' }[kind];
  const res = await fetch(path, { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(body) });
  const d = await res.json();
  if (!res.ok) { setStatus(d.error, false); return null; }
  return d;
}
async function doMintSub() { await issuerSigned('mint'); }
async function doBurnSub() { await issuerSigned('burn'); }
async function issuerSigned(kind) {
  const symbol = issuerTok.value;
  const amount = Number(issuerAmt.value);
  try {
    const d = await postTokenAction(kind, symbol, amount, {});
    if (!d) return;
    await loadWalletState(); setStatus(`${kind === 'mint' ? 'Minted' : 'Burned'} ${amount} ${symbol.trim().toUpperCase()} in SuperBlock #${d.index}!`);
  } catch (e) { setStatus(e.message || 'Failed.', false); }
}

function calcLiqB() {
  if (!walletInfo) return;
  const a = liqA.value, b = liqB.value;
  const pool = walletInfo.pools.find(p => (p.assetA===a && p.assetB===b) || (p.assetA===b && p.assetB===a));
  if (pool && pool.reserveA > 0 && pool.reserveB > 0 && Number(liqAmtA.value) > 0) {
    const ratio = pool.assetA === a ? (pool.reserveB / pool.reserveA) : (pool.reserveA / pool.reserveB);
    liqAmtB.value = (Number(liqAmtA.value) * ratio).toFixed(6);
    liqHint.textContent = `Pool ratio locked: 1 ${a} = ${ratio.toFixed(6)} ${b}`;
  } else {
    liqHint.textContent = 'New pool! Your deposit sets the real market price.';
  }
}
async function doAddLiq() {
  try {
    if (!sessionMnemonic) { setStatus('Unlock the wallet first.', false); return; }
    const fee = await getSafeFeeInfo();
    const assetA = liqA.value, assetB = liqB.value, amountA = Number(liqAmtA.value), typedB = Number(liqAmtB.value);
    const qs = new URLSearchParams({ assetA, assetB, amountA: String(amountA) });
    if (typedB > 0) qs.set('amountB', String(typedB));
    const q = await (await fetch('/api/liquidity/quote?' + qs.toString())).json();
    if (q.error) { setStatus(q.error, false); return; }
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const { tx1, tx2, fees } = await MimzHD.buildSignedLiqAdd(wallet, {
      assetA, assetB, amountA, amountB: q.amountB, ammVault: fee.ammVault, networkFee: fee.networkFee, validator: fee.validator, treasury: fee.treasury
    });
    const res = await fetch('/api/liquidity/add-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ tx1, tx2, fee1: fees[0], fee2: fees[1], assetA, assetB, amountA, amountB: q.amountB }) });
    clearFields(liqAmtA, liqAmtB); liqHint.textContent = '';
    const d = await res.json();
    if (!res.ok) { setStatus(d.error, false); return; }
    await loadWalletState(); setStatus(`Added liquidity in SuperBlock #${d.index}!`);
  } catch (e) {
    setStatus(e.message || 'Add liquidity failed.', false);
  }
}
async function doRemoveLiq(pair, inputId) {
  try {
    if (!sessionMnemonic) { setStatus('Unlock the wallet first.', false); return; }
    const pct = Number(document.getElementById(inputId).value);
    if (!(pct > 0 && pct <= 100)) { setStatus('Enter a percentage between 1 and 100.', false); return; }
    const fee = await getSafeFeeInfo();
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const fees = await MimzHD.buildFeePair(wallet, { networkFee: fee.networkFee, validator: fee.validator, treasury: fee.treasury });
    const res = await fetch('/api/liquidity/remove-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ fee1: fees[0], fee2: fees[1], pairKey: pair, pct }) });
    const d = await res.json();
    if (!res.ok) { setStatus(d.error, false); return; }
    await loadWalletState(); setStatus(`Withdrew ${pct}% of liquidity in SuperBlock #${d.index}!`);
  } catch (e) {
    setStatus(e.message || 'Withdraw failed.', false);
  }
}
// Signs an admin action in the browser. The private key never leaves the page.
async function signAdminAction(action, amount) {
  if (!sessionMnemonic) throw new Error('Unlock the wallet first.');
  const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
  const createdAt = Date.now();
  const signature = await MimzHD.signMessage(wallet, `ADMIN|${action}|${wallet.address}|${Number(amount).toFixed(6)}|${createdAt}`);
  return { address: wallet.address, senderPublicKey: wallet.pubHex, createdAt, signature };
}
// SHA-256 (hex) of the trimmed note; the server computes the same value (MimzChain.NoteDigest).
async function noteDigest(note) {
  const d = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(String(note || '').trim()));
  return Array.from(new Uint8Array(d), b => b.toString(16).padStart(2, '0')).join('');
}
async function postSignedAdmin(path, action, amount, note) {
  // The note is part of what the wallet signs for ISSUE_MIMZ, so it cannot be swapped in transit.
  const signedAction = action === 'ISSUE_MIMZ' ? `ISSUE_MIMZ:${await noteDigest(note)}` : action;
  const signed = await signAdminAction(signedAction, amount);
  const body = { ...signed, amount, note };
  const res = await fetch(path, { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(body) });
  const d = await res.json();
  if (!res.ok) { setStatus(d.error, false); return null; }
  return d;
}
async function mintUsdt() {
  const amt = Number(mintUsdtAmt.value);
  try {
    const d = await postSignedAdmin('/api/admin/usdt/mint-signed', 'MINT_USDT', amt);
    if (!d) return;
    await loadWalletState(); setStatus(`Master minted ${mintUsdtAmt.value} USDT ($1.00) in SuperBlock #${d.index}!`);
  } catch (e) { setStatus(e.message || 'Mint failed.', false); }
}
async function issueMimz() {
  const amt = Number(issueMimzAmt.value);
  try {
    const d = await postSignedAdmin('/api/admin/mimz/issue-signed', 'ISSUE_MIMZ', amt, 'Master Founder issuance');
    if (!d) return;
    await loadWalletState(); setStatus(`Issued ${amt} MIMZ in SuperBlock #${d.index}!`);
  } catch (e) { setStatus(e.message || 'Issue failed.', false); }
}
async function mintUsdtQuick() {
  const amt = Number(heroUsdtAmt.value);
  try {
    const d = await postSignedAdmin('/api/admin/usdt/mint-signed', 'MINT_USDT', amt);
    if (!d) return;
    await loadWalletState(); setStatus(`Master minted ${amt} USDT ($1.00) in SuperBlock #${d.index}!`);
  } catch (e) { setStatus(e.message || 'Mint failed.', false); }
}
// Reads the optional logo file as a data URL. Returns '' when no file is selected.
async function readLogoFile() {
  const f = tokLogo.files && tokLogo.files[0];
  if (!f) return '';
  if (!['image/png', 'image/jpeg', 'image/webp'].includes(f.type)) throw new Error('Logo must be a PNG, JPG or WebP image.');
  if (f.size > 64 * 1024) throw new Error('Logo must be 64 KB or smaller.');
  return await new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(new Error('Could not read the logo file.'));
    reader.readAsDataURL(f);
  });
}
async function doCreateToken() {
  let logoDataUrl = '';
  try { logoDataUrl = await readLogoFile(); } catch (e) { setStatus(e.message, false); return; }
  try {
    const d = await postTokenAction('create', tokSym.value, Number(tokSupply.value), { name: tokName.value, logoDataUrl });
    if (!d) return;
    await loadWalletState(); setStatus(`Created ${d.symbol} ($0.00). Add liquidity in Liquidity tab to set price!`);
  } catch (e) { setStatus(e.message || 'Create failed.', false); }
}

// Public grant: shows how many wallets have claimed, and lets this wallet claim once.
async function refreshGrant() {
  try {
    const s = await (await fetch('/api/grant/status')).json();
    grantStatus.textContent = `${s.granted.toLocaleString('en-US')} of ${s.limit.toLocaleString('en-US')} (${s.remaining.toLocaleString('en-US')} left)`;
    // The grant belongs to the primary wallet only; sub-wallets cannot claim it.
    const isPrimary = currentIndex === 0;
    grantBtn.disabled = s.remaining <= 0 || !isPrimary;
    grantSubNote.style.display = isPrimary ? 'none' : 'block';
  } catch {}
}

async function claimGrant() {
  grantBtn.disabled = true;
  try {
    if (!sessionMnemonic) { setStatus('Unlock the wallet first.', false); return; }
    if (currentIndex !== 0) { setStatus('The grant is only for the primary wallet (Wallet 1), not for sub-wallets.', false); return; }
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, 0);
    const createdAt = Date.now();
    const signature = await MimzHD.signMessage(wallet, `GRANT|${wallet.address}|${createdAt}|0`);
    const res = await fetch('/api/grant/claim-signed', { method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({ address: wallet.address, senderPublicKey: wallet.pubHex, createdAt, signature, accountIndex: 0 }) });
    const d = await res.json();
    if (!res.ok) { setStatus(d.error, false); return; }
    await loadWalletState();
    setStatus(`Grant received in SuperBlock #${d.index}: +0.5 MIMZ`);
  } catch (e) {
    setStatus(e.message || 'Claim failed.', false);
  } finally {
    refreshGrant();
  }
}

applyLang();
if (localStorage.getItem(K_VAULT)) showView('viewUnlock');
else showView('viewWelcome');

// Inline on*="" handlers are blocked by the CSP (script-src nonce, no 'unsafe-inline').
// Elements name their action in data-click / data-change / data-input / data-keydown,
// with JSON arguments in data-args. One delegated listener runs them.

let bridgeInfo = null, bridgeTab = 'in', bridgeDepositAddress = '';
function setBridgeTab(t) {
  bridgeTab = t;
  brTabIn.className = 'tab-pill' + (t === 'in' ? ' active' : '');
  brTabOut.className = 'tab-pill' + (t === 'out' ? ' active' : '');
  brInBox.style.display = t === 'in' ? 'block' : 'none';
  brOutBox.style.display = t === 'out' ? 'block' : 'none';
}
async function refreshBridge() {
  try {
    const r = await fetch('/api/bridge/info');
    if (!r.ok) {
      brMeta.textContent = 'Bridge is not enabled on this server yet.';
      brStatus.textContent = '';
      return;
    }
    bridgeInfo = await r.json();
    const l = bridgeInfo.limits || {};
    brMeta.textContent = `Chain: ${bridgeInfo.chain} (ID ${bridgeInfo.chainId}) | Token: ${bridgeInfo.token.slice(0,10)}...${bridgeInfo.token.slice(-6)} | Confirmations: ${bridgeInfo.confirmations} | Limits: Deposit ${l.perDeposit}/tx (${l.perOwnerPerDay}/day), Withdraw ${l.perWithdrawal}/tx (${l.withdrawPerOwnerPerDay}/day)`;
    if (currentAddr) {
      const [depRes, wdRes, alRes] = await Promise.all([
        fetch('/api/bridge/deposits?address=' + encodeURIComponent(currentAddr)),
        fetch('/api/bridge/withdrawals?address=' + encodeURIComponent(currentAddr)),
        fetch('/api/bridge/allowance?address=' + encodeURIComponent(currentAddr))
      ]);
      const deps = depRes.ok ? await depRes.json() : [];
      const wds = wdRes.ok ? await wdRes.json() : [];
      if (alRes && alRes.ok) { const al = await alRes.json(); const el = document.getElementById('brAllow'); if (el) el.textContent = `Withdrawable from bridge: ${al.withdrawableUsdt} USDT`; }
      const rows = [
        ...deps.map(d => `<div class="tok-row"><div><b>+ ${esc(d.amount)} ${esc(d.asset)}</b> <span class="mono">(${esc((d.txHash||'').slice(0,10))}...)</span></div><span class="pill">${esc(d.status)}</span></div>`),
        ...wds.map(w => `<div class="tok-row"><div><b>- ${esc(w.amount)} ${esc(w.asset)}</b> <span class="mono">(&rarr; ${esc((w.evmRecipient||'').slice(0,10))}...)</span></div><span class="pill">${esc(w.status)}</span></div>`)
      ];
      brHistory.innerHTML = rows.length ? '<div class="mono" style="margin-bottom:4px">Bridge History:</div>' + rows.join('') : '<div class="mono" style="opacity:.7">No bridge deposits or withdrawals yet.</div>';
    }
  } catch (e) {
    brStatus.textContent = e.message || 'Failed to load bridge.';
    brStatus.className = 'status err';
  }
}
async function getBridgeDepositAddress() {
  try {
    if (!sessionMnemonic || !currentAddr) {
      brStatus.textContent = 'Unlock your MimzChain wallet first.';
      brStatus.className = 'status err';
      return;
    }
    brStatus.textContent = 'Signing request for your deposit address...';
    brStatus.className = 'status';
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const createdAt = Date.now();
    const payload = `BRIDGE_ADDRESS|${currentAddr}|${createdAt}`;
    const signature = await MimzHD.signMessage(wallet, payload);
    const res = await fetch('/api/bridge/deposit-address', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        address: currentAddr,
        senderPublicKey: wallet.pubHex,
        createdAt,
        signature
      })
    });
    const d = await res.json();
    if (!res.ok) {
      brStatus.textContent = d.error || 'Could not get deposit address.';
      brStatus.className = 'status err';
      return;
    }
    bridgeDepositAddress = d.depositAddress || '';
    brDepositAddr.textContent = bridgeDepositAddress;
    brAddrNote.textContent = d.note || '';
    brAddrCard.style.display = 'block';
    brStatus.textContent = 'Deposit address ready. Send test USDT and wait for confirmations.';
    brStatus.className = 'status ok';
    await refreshBridge();
  } catch (e) {
    brStatus.textContent = e.message || 'Failed to fetch deposit address.';
    brStatus.className = 'status err';
  }
}
function copyBridgeDepositAddr() {
  if (!bridgeDepositAddress) return;
  navigator.clipboard.writeText(bridgeDepositAddress).then(() => {
    brStatus.textContent = 'Deposit address copied!';
    brStatus.className = 'status ok';
  }).catch(() => {
    brStatus.textContent = 'Select and copy the address above.';
    brStatus.className = 'status';
  });
}
async function doBridgeWithdraw() {
  try {
    if (!sessionMnemonic || !currentAddr) {
      brStatus.textContent = 'Unlock the wallet first.';
      brStatus.className = 'status err';
      return;
    }
    const chainKey = (bridgeInfo && (bridgeInfo.chainKey || bridgeInfo.chain)) || 'bnb-testnet';
    const asset = 'USDT';
    const amt = Number(Number(brAmt.value).toFixed(6));
    const evmRec = brEvmAddr.value.trim().toLowerCase();
    if (!(amt > 0)) {
      brStatus.textContent = 'Enter a valid amount.';
      brStatus.className = 'status err';
      return;
    }
    if (!/^0x[0-9a-f]{40}$/.test(evmRec)) {
      brStatus.textContent = 'Enter a valid 0x address.';
      brStatus.className = 'status err';
      return;
    }
    brStatus.textContent = 'Signing withdrawal burn transaction...';
    brStatus.className = 'status';
    const fee = await getSafeFeeInfo();
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const tx = await MimzHD.buildSignedTokenTx(wallet, {
      to: BURN_ADDRESS,
      amount: amt,
      asset,
      action: 'Bridge Out',
      note: `${chainKey}|${evmRec}`
    });
    const fees = await MimzHD.buildFeePair(wallet, {
      networkFee: fee.networkFee,
      validator: fee.validator,
      treasury: fee.treasury
    });
    const res = await fetch('/api/bridge/withdraw-signed', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ tx, fees, chainKey, evmRecipient: evmRec })
    });
    const d = await res.json();
    if (!res.ok) {
      brStatus.textContent = d.error || 'Withdrawal failed.';
      brStatus.className = 'status err';
      return;
    }
    brAmt.value = '';
    await loadWalletState();
    await refreshBridge();
    brStatus.textContent = `Withdrawal #${d.withdrawalId} queued (SuperBlock #${d.blockIndex}) — status: ${d.status}.`;
    brStatus.className = 'status ok';
  } catch (e) {
    brStatus.textContent = e.message || 'Withdrawal failed.';
    brStatus.className = 'status err';
  }
}

async function doConvertMusdtToUsdt() {
  try {
    if (!sessionMnemonic || !currentAddr) {
      brStatus.textContent = 'Unlock the wallet first.';
      brStatus.className = 'status err';
      return;
    }
    const amt = Number(Number(brConvAmt.value).toFixed(6));
    if (!(amt > 0)) {
      brStatus.textContent = 'Enter a valid MUSDT amount.';
      brStatus.className = 'status err';
      return;
    }
    brStatus.textContent = 'Signing 1:1 conversion (MUSDT → USDT)...';
    brStatus.className = 'status';
    const fee = await getSafeFeeInfo();
    const wallet = await MimzHD.deriveSubWallet(sessionMnemonic, currentIndex);
    const tx = await MimzHD.buildSignedTokenTx(wallet, {
      to: BURN_ADDRESS,
      amount: amt,
      asset: 'MUSDT',
      action: 'Bridge Convert',
      note: '1:1|USDT'
    });
    const fees = await MimzHD.buildFeePair(wallet, {
      networkFee: fee.networkFee,
      validator: fee.validator,
      treasury: fee.treasury
    });
    const res = await fetch('/api/bridge/convert-musdt-to-usdt', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ tx, fees })
    });
    const d = await res.json();
    if (!res.ok) {
      brStatus.textContent = d.error || 'Conversion failed.';
      brStatus.className = 'status err';
      return;
    }
    brConvAmt.value = '';
    await loadWalletState();
    await refreshBridge();
    brStatus.textContent = `Converted ${d.amount} MUSDT → ${d.amount} USDT (1:1) in SuperBlock #${d.blockIndex}.`;
    brStatus.className = 'status ok';
  } catch (e) {
    brStatus.textContent = e.message || 'Conversion failed.';
    brStatus.className = 'status err';
  }
}

if ('serviceWorker' in navigator) {
  window.addEventListener('load', () => {
    navigator.serviceWorker.register('/sw.js').catch(() => {});
  });
}
const ACTIONS = {
  addSub,
  adjLimit,
  calcLiqB,
  cancelLimit,
  claimGrant,
  getBridgeDepositAddress,
  copyBridgeDepositAddr,
  doConvertMusdtToUsdt,
  doBridgeWithdraw,
  setChartRange,
  setBridgeTab,
  copyActiveAddr,
  copyNewSeed,
  doAddLiq,
  doBurnSub,
  doCreateToken,
  doMintSub,
  doRemoveLiq,
  doSend,
  doUnlock,
  finishCreate,
  finishRestore,
  flipSwap,
  importToken,
  issueMimz,
  lockWallet,
  mintUsdt,
  mintUsdtQuick,
  openContract,
  openSection,
  resetLocalVault,
  setSwapMode,
  setSwapPct,
  showView,
  startCreate,
  submitSwap,
  switchSub,
  toggleLang,
  updateQuote
};
function runAction(el, attr) {
  const fn = ACTIONS[el.getAttribute(attr)];
  if (fn) fn(...JSON.parse(el.getAttribute('data-args') || '[]'));
}
['click', 'change', 'input'].forEach(ev => document.addEventListener(ev, e => {
  const el = e.target.closest('[data-' + ev + ']');
  if (el) runAction(el, 'data-' + ev);
}));
document.addEventListener('keydown', e => {
  const el = e.target.closest('[data-keydown]');
  if (el && e.key === el.getAttribute('data-key')) runAction(el, 'data-keydown');
});
</script>
</body>
</html>
""";
    }
}