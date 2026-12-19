# Super Blockchain (mimzChain)

**Super Blockchain** (also called **mimzChain**) is a research prototype of a ledger that can detect
tampering and repair a limited amount of damaged data locally, without downloading a full replica.
It was built to explore how erasure coding and digital signatures can make stored data more resilient
against silent corruption and malicious edits, a concern in cyber defence.

The design, threat model, and measurements are described in the research paper in this repository:
[`mimzchain.pdf`](mimzchain.pdf) (source: [`mimzchain.tex`](mimzchain.tex)).

> **Status:** prototype. It runs as a single process, holds all keys in one place, and implements no
> distributed consensus. It is not production-ready and must not be used to secure real assets.

## Why it was built

A hash-linked ledger detects tampering, but it cannot repair damage. Restoring a corrupted block
usually means fetching a full copy from another node. Erasure codes can repair damage at lower
storage cost, but combining them with ledger integrity is easy to get wrong. If the integrity root
does not commit to the payload bytes, an attacker can change the payload and recompute only what the
root covers. Super Blockchain addresses this by committing every payload and signing the headers.

The goals are:

- **Detect** any modification of stored data.
- **Repair** up to two corrupted slots per block exactly, locally, with no replica.
- **Refuse** forged data that an attacker produces without the signing keys.
- **Make the boundaries explicit.** The paper states what the design does not protect against.

Relevance to cyber defence: the design targets silent corruption, accidental or malicious, of data
at rest, and it makes some forgeries detectable. It does not address denial of service, network
attacks, compromised endpoints that sign valid data, or adversaries that control every key and the
external anchor.

## How it works

### 1. Eight-slot blocks with dual parity

Each block stores eight payload slots, `D0` to `D7`. Two parity vectors are computed over
GF(2^8), using the primitive polynomial `x^8 + x^4 + x^3 + x^2 + 1` and generator `g = 2`:

- `P = XOR of all Di`
- `Q = XOR of g^i * Di`

With `P` and `Q`, the block can rebuild any one or two missing or corrupted slots. The parity
overhead is 25% of the payload. Each slot is zero-padded to the largest slot length in the block
before encoding.

### 2. Commitments and signatures

The block header contains:

- the block index and the hash of the previous header,
- the length of each slot,
- a SHA-256 commitment `c_i = SHA256(D_i)` for every slot,
- digests of `P` and `Q`.

The **block key** (Ed25519) signs the header hash. Each **node key** (Ed25519) signs
`(block index, slot index, c_i)` for its own slot. Verifiers hold only public keys.

Committing every payload is the key change from earlier drafts. Those drafts bound only the parity to
the block root, which let an attacker edit payloads silently.

### 3. Verification and repair

To verify block `m`:

1. Check the header signature and the link to the previous header.
2. Check each slot against its signed commitment and its node signature.
3. If one or two slots fail, rebuild them from parity. Accept the result only if each rebuilt slot
   matches its signed commitment.
4. Reject the block if three or more slots fail, or if the parity digests do not match.

Repairs are appended to a hash-chained, signed audit log. Its tip is a constant-size 256-bit digest.
Checking a specific repair still requires the log entries.

## Measured results

From the paper (prototype in Python with NumPy, one core):

| Measurement | Result |
|---|---|
| Parity overhead | 25% of payload (constant) |
| Total storage overhead, incl. headers and 9 signatures per block | 1.93x at 256 B slots, 1.42x at 1 KiB, 1.29x at 4 KiB, 1.26x at 16 KiB |
| Encode, 1 KiB slots (median, 95% CI) | 0.0427 ms (0.0426 to 0.0434 ms) |
| Recover 1 slot, 1 KiB | 0.0095 ms |
| Recover 2 slots, 1 KiB | 0.0441 ms |
| Full chain verification | 8.7 ms (10 blocks), 90 ms (100), 259 ms (300) |

Threat-model results, 200 randomized trials per scenario:

| Scenario | Outcome |
|---|---|
| Payload edit, no keys | Repaired exactly |
| Payload edit with commitment rewritten, no keys | Rejected |
| Header field edit, no keys | Rejected |
| One node key stolen | Repaired exactly (no data altered) |
| Block key stolen | Rejected |
| Block key and all node keys, no external anchor | **Accepted altered** (silent forgery) |
| Block key and all node keys, external tip anchor | Rejected |
| Three silent faults in one block | Rejected |
| Two silent faults in one block | Repaired exactly |

The only silent forgery observed occurred when the attacker held every signing key and the chain tip
was not anchored outside the system. Checking the tip against an external anchor detects it. This is
a boundary of the design: integrity against a party holding all keys requires publishing the tip
somewhere that party cannot alter.

## Limitations

- Single process, all keys in one place. Distributed fault tolerance is not tested.
- No Byzantine consensus. Quorum claims from earlier drafts are withdrawn.
- Without an external anchor, a party holding all keys can rewrite history.
- No transaction-level authentication or balance rules. Those are separate from storage integrity.
- Threat-model scenarios are a finite set. Combinations of a block key with partial node keys were
  not tested.
- Comparisons with other systems are qualitative. Timings are from one benchmark run on one machine.

## Repository contents

| Path | Contents |
|---|---|
| `mimzchain.tex`, `mimzchain.pdf` | Research paper: source and compiled version |
| `Program.cs`, `WalletPage.cs`, `ExplorerPage.cs`, `Wallet.cs`, `SwapEngine.cs`, `Logos.cs`, `Secrets.cs` | ASP.NET (.NET 10) minimal-API server, wallet page, and block explorer |
| `mimzChain.csproj`, `web.config` | Project and hosting configuration |

The C# server is a separate code base from the paper's Python prototype. The paper's experiments
(`codec`, `ledger`, `attacks`, `bench`) are not included in this repository.

## Citation

If you refer to this work, cite the paper in `mimzchain.pdf`. Its author fields are still placeholders
and should be completed before citing.
