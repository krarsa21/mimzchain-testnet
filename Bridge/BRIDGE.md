# Bridge: BNB testnet USDT <-> MUSDT on mimzChain (testnet only)

Phases 1 to 3 are implemented: deposit addresses, deposit watching, and minting. **Withdrawals (burn MUSDT, send USDT) are not implemented yet.**
Do not point this at a mainnet RPC.

## How a deposit flows
1. A wallet asks `POST /api/bridge/deposit-address` (signed with the MIMZ wallet key). The server returns **one stable EVM address per MIMZ owner**,
   derived from the bridge seed at `m/44'/60'/0'/0/{index}`.
2. The user sends BNB-testnet USDT (the configured token) to that address.
3. `DepositWatcher` scans blocks that already have `MIMZ_BRIDGE_BNB_CONFIRMATIONS` confirmations and stores each transfer as `confirmed`.
4. `DepositMinter` re-checks the transfer with the node (receipt status, block hash, the exact log), applies the limits, and mints **MUSDT**
   (18 decimals) to the owner with an idempotent ledger transaction. The row becomes `minted`.

Row statuses in `bridge_deposits`: `confirmed` -> `minting` -> `minted`; or `held` (needs a human) / `failed` (will never mint).

## Environment
| Variable | Meaning |
|---|---|
| `MIMZ_BRIDGE_ENABLED=1` | turns the bridge on (otherwise the routes do not exist) |
| `MIMZ_BRIDGE_MNEMONIC` **or** `MIMZ_BRIDGE_SEED_HEX` | **exactly one**: the single secret all deposit addresses come from (12/24 words, or 32 to 64 random bytes as hex) |
| `MIMZ_BRIDGE_BNB_RPC`, `_TOKEN`, `_CHAIN_ID`, `_CONFIRMATIONS`, `_START_BLOCK` | the chain, as before |
| `MIMZ_BRIDGE_TOKEN_DECIMALS` | default 18; checked against the token contract at startup (mismatch = no minting) |
| `MIMZ_BRIDGE_MAX_PER_DEPOSIT` | default 1000 MUSDT |
| `MIMZ_BRIDGE_MAX_PER_OWNER_PER_DAY` | default 5000 MUSDT |
| `MIMZ_BRIDGE_MAX_OUTSTANDING` | default 100000 MUSDT in circulation |

Bad or missing configuration stops the server at startup with a clear message (it fails closed).

## The seed is the money
USDT sent to deposit addresses stays **in those addresses**. Only the seed can move it. Losing the seed loses the funds.
- Generate it offline, write it down, keep two copies in different places. A mnemonic can be imported into MetaMask or any wallet to see/move the funds.
- Keep it out of shell history and logs; use a root-only environment file (mode 600) for the service.
- Nothing sweeps deposit addresses yet. Moving USDT to a hot wallet (and funding BNB gas) is part of the withdrawal phase.

## Safety properties (each has a test)
- A transfer is stored only after the required confirmations, so a reorg inside the window never creates a deposit.
- The minter asks the node again before minting; a changed block hash, a reverted transaction or a different amount means `failed`, never minted.
- The ledger transaction id is a hash of `chain:txHash:logIndex`. Minting twice, even after a crash or restart, credits once.
- Total MUSDT in circulation is capped inside the ledger lock. Per-deposit and per-owner daily limits park the deposit as `held`.
- `MUSDT` is a reserved symbol: users cannot create it, and the server refuses to start if a user already did.
- Address creation needs a signature from the owner's wallet and is rate-limited to 10 per hour per IP.

## Operating notes
Release a held deposit after review (raise the limit first if that was the reason), the minter picks it up within seconds:

    UPDATE bridge_deposits SET status = 'confirmed', reason = NULL, updated_at = now() WHERE id = <id>;

Look at what is waiting: `SELECT id, status, reason, to_address, amount FROM bridge_deposits WHERE status IN ('held','failed','minting') ORDER BY id;`

Known limits:
- A new deposit address is not back-filled: transfers to it in blocks the cursor already passed are not seen. The API registers the address before showing it, so this only matters for addresses inserted by hand.
- Many owners means many addresses in every `eth_getLogs` filter (sent in batches of 100). Fine for a testnet; for scale, scan all token transfers and filter locally.
- Single RPC endpoint. For anything real, use your own node or cross-check two providers.
- Key derivation is hand-written (Keccak, secp256k1, BIP32) and verified against 110 independent vectors, but it is not constant-time. It runs only on the server, never on untrusted input.

## Tests
`Bridge.Tests` runs without a database or network: a fake node, an in-memory store, the real ledger and the real HTTP routes.
