import { useCallback, useEffect, useState } from 'react'

type Order = { id: string; symbol: string; side: 'Buy' | 'Sell'; quantity: number; filledQuantity: number; remainingQuantity: number; limitPrice: number; status: string; createdAt: string }
type Position = { symbol: string; netQuantity: number }
type Limit = { maxOrderQuantity: number; maxOrderNotional: number }
type Audit = { id: number; occurredAt: string; action: string; outcome: string; entityType: string; entityId: string; correlationId: string; detailsJson: string }
const API = import.meta.env.VITE_API_URL ?? 'http://localhost:8080'

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API}${path}`, { ...init, headers: { 'Content-Type': 'application/json', ...(init?.headers ?? {}) } })
  if (!response.ok) {
    const body = await response.json().catch(() => ({ message: response.statusText }))
    throw new Error(body.message ?? body.error ?? `Request failed (${response.status})`)
  }
  return response.json() as Promise<T>
}

export default function App() {
  const [orders, setOrders] = useState<Order[]>([])
  const [positions, setPositions] = useState<Position[]>([])
  const [audit, setAudit] = useState<Audit[]>([])
  const [limits, setLimits] = useState<Limit | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [symbol, setSymbol] = useState('DEMO')
  const [side, setSide] = useState<'Buy' | 'Sell'>('Buy')
  const [quantity, setQuantity] = useState('10')
  const [price, setPrice] = useState('100')

  const refresh = useCallback(async () => {
    try {
      const [nextOrders, nextPositions, nextAudit, nextLimits] = await Promise.all([
        request<Order[]>('/api/v1/orders'), request<Position[]>('/api/v1/positions'),
        request<Audit[]>('/api/v1/audit?take=30'), request<Limit>('/api/v1/limits'),
      ])
      setOrders(nextOrders); setPositions(nextPositions); setAudit(nextAudit); setLimits(nextLimits); setError('')
    } catch (e) { setError(e instanceof Error ? e.message : 'Could not connect to the API') }
  }, [])

  useEffect(() => {
    const initialRefresh = window.setTimeout(() => void refresh(), 0)
    const timer = window.setInterval(() => void refresh(), 5000)
    return () => {
      window.clearTimeout(initialRefresh)
      window.clearInterval(timer)
    }
  }, [refresh])

  async function perform(action: () => Promise<unknown>) {
    setBusy(true); setError('')
    try { await action(); await refresh() }
    catch (e) { setError(e instanceof Error ? e.message : 'Action failed'); await refresh() }
    finally { setBusy(false) }
  }

  function submitOrder(event: React.FormEvent) {
    event.preventDefault()
    void perform(() => request('/api/v1/orders', { method: 'POST', body: JSON.stringify({ symbol, side, quantity: Number(quantity), limitPrice: Number(price) }) }))
  }

  function fill(order: Order) {
    const amount = Number((order.remainingQuantity / 2).toFixed(4)) || order.remainingQuantity
    void perform(() => request(`/api/v1/orders/${order.id}/fills`, { method: 'POST', body: JSON.stringify({ quantity: amount, idempotencyKey: crypto.randomUUID() }) }))
  }

  function amend(order: Order) {
    const nextPrice = Number(window.prompt('New limit price', String(order.limitPrice)))
    if (!Number.isFinite(nextPrice) || nextPrice <= 0) return
    void perform(() => request(`/api/v1/orders/${order.id}`, { method: 'PUT', body: JSON.stringify({ quantity: order.quantity, limitPrice: nextPrice }) }))
  }

  return <div className="shell">
    <header className="topbar">
      <div className="brand"><span className="brand-mark">D</span><div><strong>Demo Trading</strong><small>QUALITY ENGINEERING SANDBOX</small></div></div>
      <div className="top-status"><span className="status-dot" /> SIMULATION MODE <span className="env-pill">LOCAL</span></div>
    </header>
    <main>
      <section className="hero"><div><p className="eyebrow">PAPER ENVIRONMENT · ACCOUNT DEMO</p><h1>Trading desk</h1><p className="subhead">Explore order lifecycles with deterministic simulated fills.</p></div><button className="refresh" onClick={() => void refresh()}>↻ <span>Refresh</span></button></section>
      <div className="notice"><span>ⓘ</span> Demo simulation only. No broker, exchange, or live market connection.</div>
      {error && <div className="error-banner" role="alert">{error}</div>}
      <section className="metrics">
        <article className="metric"><span className="metric-label">OPEN ORDERS</span><strong>{orders.filter(o => ['Open', 'PartiallyFilled'].includes(o.status)).length.toString().padStart(2, '0')}</strong><small>Across all instruments</small></article>
        <article className="metric"><span className="metric-label">POSITIONS</span><strong>{positions.filter(p => p.netQuantity !== 0).length.toString().padStart(2, '0')}</strong><small>Net quantity by instrument</small></article>
        <article className="metric"><span className="metric-label">MAX ORDER NOTIONAL</span><strong>{limits ? `$${limits.maxOrderNotional.toLocaleString()}` : '—'}</strong><small>Demo account limit</small></article>
        <article className="metric"><span className="metric-label">API CONNECTION</span><strong className="connected">{error ? 'OFFLINE' : 'READY'}</strong><small>Refreshes every 5 seconds</small></article>
      </section>
      <div className="content-grid">
        <section className="panel order-panel"><div className="panel-heading"><div><p className="eyebrow">ORDER ENTRY</p><h2>New limit order</h2></div><span className="simulation-tag">SIM</span></div>
          <form onSubmit={submitOrder}>
            <label>Instrument<select value={symbol} onChange={e => setSymbol(e.target.value)}><option>DEMO</option><option>SAMPLE</option></select></label>
            <div className="side-toggle"><button type="button" className={side === 'Buy' ? 'selected buy' : ''} onClick={() => setSide('Buy')}>Buy</button><button type="button" className={side === 'Sell' ? 'selected sell' : ''} onClick={() => setSide('Sell')}>Sell</button></div>
            <div className="form-row"><label>Quantity<input type="number" min="0.0001" step="0.0001" value={quantity} onChange={e => setQuantity(e.target.value)} required /></label><label>Limit price<input type="number" min="0.01" step="0.01" value={price} onChange={e => setPrice(e.target.value)} required /></label></div>
            <p className="limit-hint">Limit: {limits ? `${limits.maxOrderQuantity} units · $${limits.maxOrderNotional.toLocaleString()} notional` : 'Loading…'}</p>
            <button className={`primary ${side.toLowerCase()}`} disabled={busy}>{busy ? 'Submitting…' : `Place ${side.toLowerCase()} order`}</button>
          </form>
        </section>
        <section className="panel positions-panel"><div className="panel-heading"><div><p className="eyebrow">EXPOSURE</p><h2>Positions</h2></div><span className="count-pill">{positions.length} assets</span></div>
          {positions.length === 0 ? <div className="empty-state"><span>◎</span><strong>No positions yet</strong><small>Positions update when simulated fills are applied.</small></div> : <div className="position-list">{positions.map(p => <div className="position-row" key={p.symbol}><span className="ticker">{p.symbol.slice(0, 1)}</span><strong>{p.symbol}</strong><span className={p.netQuantity >= 0 ? 'positive' : 'negative'}>{p.netQuantity > 0 ? '+' : ''}{p.netQuantity}</span></div>)}</div>}
        </section>
      </div>
      <section className="panel table-panel"><div className="panel-heading"><div><p className="eyebrow">LIFECYCLE MANAGEMENT</p><h2>Orders <span className="heading-count">{orders.length}</span></h2></div><span className="count-pill">Live demo state</span></div>
        <div className="table-wrap"><table><thead><tr><th>Instrument</th><th>Side</th><th>Quantity</th><th>Filled</th><th>Limit price</th><th>Status</th><th>Actions</th></tr></thead><tbody>
          {orders.map(order => <tr key={order.id}><td><strong>{order.symbol}</strong><small className="order-id">{order.id.slice(0, 8)}</small></td><td><span className={`side-label ${order.side.toLowerCase()}`}>{order.side}</span></td><td>{order.quantity}</td><td>{order.filledQuantity} <small className="muted">/ {order.quantity}</small></td><td>${order.limitPrice.toFixed(2)}</td><td><span className={`state ${order.status.toLowerCase()}`}>{order.status}</span></td><td><div className="actions">{['Open', 'PartiallyFilled'].includes(order.status) && <><button disabled={busy} onClick={() => fill(order)} title="Apply a deterministic simulated partial fill">Fill</button><button disabled={busy} onClick={() => amend(order)}>Amend</button><button disabled={busy} onClick={() => void perform(() => request(`/api/v1/orders/${order.id}/cancel`, { method: 'POST' }))}>Cancel</button></>}</div></td></tr>)}
          {orders.length === 0 && <tr><td className="empty-cell" colSpan={7}>No orders yet. Submit a demo limit order to begin.</td></tr>}
        </tbody></table></div>
      </section>
      <section className="panel audit-panel"><div className="panel-heading"><div><p className="eyebrow">TRACEABILITY</p><h2>Recent audit events</h2></div><span className="count-pill">Append-only business history</span></div>
        <div className="audit-list">{audit.length === 0 ? <div className="empty-cell">No audit events recorded.</div> : audit.slice(0, 8).map(event => <div className="audit-row" key={event.id}><span className={event.outcome === 'Accepted' ? 'audit-marker accepted' : 'audit-marker rejected'} /><div><strong>{event.action}</strong><small>{event.entityType} {event.entityId.slice(0, 8)} · {event.correlationId.slice(0, 10)}</small></div><span className={`audit-outcome ${event.outcome.toLowerCase()}`}>{event.outcome}</span><time>{new Date(event.occurredAt).toLocaleTimeString()}</time></div>)}</div>
      </section>
    </main>
    <footer><span>DEMO TRADING POC</span><span>All orders and fills are simulated · No real funds involved</span></footer>
  </div>
}
