# mimzChain (Testnet — Audit Pending)

> **Status: Public Testnet / Security-Hardened Prototype (Audit Pending).**  
> Testnet balances and grants carry **no real monetary value**. Never enter a real wallet seed phrase or send real funds.

**mimzChain** consists of two clearly separated parts:

1. **Research Paper & Integrity Model (`mimzchain.pdf` / `mimzchain.tex`)** — Studies an 8-slot `SuperBlock` ledger with `GF(2^8)` dual-parity self-healing and SHA-256 commitments in isolation (storage integrity layer only).
2. **Live `.NET 10` Testnet Server (`Program.cs`, `WalletPage.cs`, `SwapEngine.cs`, `Bridge/`)** — Implements the full web/PWA testnet application running on top of a centralized **PostgreSQL-backed ledger** during the Testnet phase.

## Live URLs (Testnet Only)
- **Website:** https://mimzchain.wispbyte.org/
- **Wallet (PWA):** https://mimzchain.duckdns.org/wallet
- **Explorer (MimzScan):** https://mimzchain.duckdns.org/

## What the Live `.NET 10` Server Implements
- **Transaction Authentication & Replay Protection:** Every client-submitted transaction is verified via `VerifySignedTx` with canonical `Action|Note` signing, `128-bit TxId` (`TxIdPattern`), `_usedTxIds` replay guard, and a 5-minute signature freshness window.
- **Self-Custody Client Wallet (`MimzWallet`):** Standard **BIP39** (`2048` words, `128-bit` CSPRNG entropy, `4-bit` SHA-256 checksum) with local **AES-GCM** encryption and **P-256 ECDSA** WebCrypto signing inside the browser (zero external URLs or CDNs; `/qrcode.min.js` is self-hosted). *Note: P-256 keys are separate from BNB/Ethereum `secp256k1` keys.*
- **Server-Side Keys vs. User Keys:** User wallet mnemonics stay client-side in the browser. Server-side keys referenced in the research prototype refer to block/node signing keys stored via environment variables outside this repository.
- **Hardening Verified Live:**
  - Per-request rotating **CSP nonce** (`script-src 'self' 'nonce-...'`, no `unsafe-inline` or `unsafe-eval` in scripts).
  - Suppressed `Server: Kestrel` header, `HSTS (180d)`, `no-store`, `DENY`, `nosniff`, `no-referrer`.
  - `getSafeFeeInfo()` enforces a `0.001 MIMZ` hard cap, validates fee destination addresses, and warns if the fee deviates from `0.0001 MIMZ`.
  - `ValidateLogo()` verifies PNG/JPEG/WebP **magic bytes** and enforces a `64 KB` limit.
  - `SearchExplorer()` enforces a `100`-character query length cap.
  - Per-IP rate limiting (`2/hr` grant, `10/min` bridge writes, `240/min` general API).
  - Daily `03:00` PostgreSQL and runtime backups encrypted with **AES-256 GPG** before off-site upload to Google Drive.
- **BNB Smart Chain Testnet Bridge (`Bridge/`):** Watches the official BNB Testnet USDT contract (`0x337610d27c682E347C9cD60BD4b3b107C9d34dDd`, Chain ID `97`, `15` confirmations) using unique derived HD deposit addresses. Withdrawals enter **`pending_review`** (no automated hot-key payouts on the VPS). `BridgeMintAsset` is unused legacy code and is not exposed on any HTTP endpoint.

## Known Limitations (Testnet)
- **Centralized Testnet Ledger:** Runs a single `.NET 10` process backed by PostgreSQL with no Byzantine consensus yet.
- **Audit Pending:** External white-box auditing, `multisig + timelock` withdrawals, public Proof of Reserve, and Mainnet key isolation are scoped before Mainnet.
- **Not Included Here:** Live secrets, `.env` files, database dumps, and `Secrets.cs` are intentionally excluded.

## Roadmap
1. **Phase 1 · Testnet Live** (`LIVE`)
2. **Phase 2 · Server Audit** (`NEXT`)
3. **Phase 3 · Airdrop** (`UPCOMING`)
4. **Phase 4 · Mainnet Launch** (`PLANNED`)
5. **Phase 5 · Mobile & Ecosystem** (`FUTURE`)
