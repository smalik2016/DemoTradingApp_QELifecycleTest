# Business Rules

These rules define the simulated trading behavior. Values are demo defaults and shall be configurable; they are not financial advice or production risk controls.

## Order fields and validation

- Instrument must be present and enabled.
- Side is `Buy` or `Sell`.
- Order type is initially `Limit` only.
- Quantity must be greater than zero and respect the instrument's configured quantity precision.
- Limit price must be greater than zero and respect the instrument's configured price precision.
- A new order begins in `Pending` and becomes `Open` only after successful validation and persistence.
- A rejected request creates a rejection audit event but no active order.

## Order states

Allowed states are `Pending`, `Open`, `PartiallyFilled`, `Filled`, `Cancelled`, and `Rejected`.

| Current state | Action | Result |
| --- | --- | --- |
| Pending | accept | Open |
| Open | amend | Open |
| Open | partial fill | PartiallyFilled |
| Open | fill remainder | Filled |
| Open | cancel | Cancelled |
| PartiallyFilled | amend valid remaining quantity/price | PartiallyFilled |
| PartiallyFilled | further partial fill | PartiallyFilled |
| PartiallyFilled | fill remainder | Filled |
| PartiallyFilled | cancel remainder | Cancelled |
| Any terminal state | amend, fill, cancel | Reject transition |

`Filled`, `Cancelled`, and `Rejected` are terminal. Filled quantity is monotonic and may never exceed original order quantity. Remaining quantity is `OrderQuantity - FilledQuantity`.

## Amendment rules

- Only `Open` and `PartiallyFilled` orders may be amended.
- New total quantity must be greater than or equal to filled quantity.
- New total quantity must be greater than zero; setting it equal to filled quantity completes the remaining quantity only if the product explicitly supports that transition, otherwise reject and require cancellation. Initial implementation should reject zero remaining quantity as an amendment and require the fill/cancel flow.
- Every accepted amendment records old and new values in audit history.
- Invalid amendments do not alter the order.

## Fill simulation

- A fill quantity must be positive and no greater than remaining quantity.
- The fill price must be positive. The demo simulation may default to the order limit price; any alternative price behavior must be explicit in the API and UI.
- A fill may not execute at a worse price than the limit: a buy fill price must be at or below the limit, and a sell fill price must be at or above the limit.
- Each accepted fill is immutable and has a unique identifier and UTC timestamp.
- Filled quantity equals the sum of accepted fill quantities.
- Status becomes `PartiallyFilled` while remaining quantity is positive and `Filled` when it reaches zero.
- Fills, order state, position updates, and audit events must be persisted atomically.

## Positions

- Buys add to net quantity; sells subtract from net quantity.
- A positive net quantity is a long position; a negative net quantity is a short position; zero is flat.
- Position quantity is derived from accepted fills and must be reconcilable to fill history.
- PnL and mark-to-market are outside the initial POC unless later explicitly added with a defined pricing source.

## Trading limits

Initial configurable limits should include maximum order quantity and maximum gross notional per order. Notional is `quantity × limit price` using decimal arithmetic.

- Limits are checked before order acceptance and before amendments that increase exposure/notional.
- A limit breach rejects the action, preserves existing order state, and records the applicable limit and observed value in the audit trail.
- Demo defaults must be displayed to the user and documented. They must not be represented as real-world risk controls.

## Audit and idempotency

- Audit events are append-only and record UTC time, actor (initially `demo-user` or `system`), action, entity type/id, outcome, correlation ID, and structured details.
- Rejected actions are auditable, including validation and limit decisions.
- Client retries must not create duplicate fills. Fill submission should accept an idempotency key or enforce a unique client event identifier.
- Audit event creation must share the database transaction of the business action where the action succeeds; rejection audit persistence must not mutate business state.
