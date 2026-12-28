import { useEffect, useState } from 'react'
import { getOrders } from './api.js'
import Hero from './Hero.jsx'
import OrderForm from './OrderForm.jsx'
import OrderList from './OrderList.jsx'
import OrderToast from './OrderToast.jsx'

// '' means all the orders.
const FILTERS = ['', 'Received', 'Printing', 'Ready', 'Failed']

export default function App() {
  const [orders, setOrders] = useState([])
  const [filter, setFilter] = useState('')
  const [isOffline, setIsOffline] = useState(false)
  const [watched, setWatched] = useState([]) // Orders sent or retried from this page: { key, orderId }

  // Asks the service for the orders every second, so the statuses change without a page refresh.
  // Runs again when the filter changes.
  useEffect(() => {
    let isCurrent = true

    async function loadOrders() {
      try {
        const result = await getOrders(filter)
        if (!isCurrent) return // An old answer, for a filter that is not selected anymore.
        setOrders(result)
        setIsOffline(false)
      } catch {
        if (isCurrent) setIsOffline(true)
      }
    }

    loadOrders()
    const timer = setInterval(loadOrders, 1000)

    // React calls this before the next run and when the page closes.
    return () => {
      isCurrent = false
      clearInterval(timer)
    }
  }, [filter])

  // The new key starts a new toast, also when the same order is tried again.
  function watchOrder(orderId) {
    setWatched((list) => [
      ...list.filter((item) => item.orderId !== orderId),
      { key: crypto.randomUUID(), orderId },
    ])
  }

  function closeToast(key) {
    setWatched((list) => list.filter((item) => item.key !== key))
  }

  return (
    <div id="top">
      <Hero />

      <main>
        {isOffline && (
          <p className="offline" role="alert">
            The print shop is not answering right now. Orders that were already received are safe.
          </p>
        )}

        <section id="order" className="page-width">
          <h2>Order prints</h2>
          <OrderForm onSent={watchOrder} />
        </section>

        <section id="orders" className="orders-section">
          <div className="page-width">
            <div className="section-header">
              <h2>Track orders</h2>
              <div className="filters" role="group" aria-label="Show orders by status">
                {FILTERS.map((status) => (
                  <button key={status} aria-pressed={filter === status} onClick={() => setFilter(status)}>
                    {status || 'All'}
                  </button>
                ))}
              </div>
            </div>
            <OrderList orders={orders} onRetry={watchOrder} />
          </div>
        </section>
      </main>

      <div className="toasts" role="status">
        {watched.map(({ key, orderId }) => (
          <OrderToast key={key} orderId={orderId} onClose={() => closeToast(key)} />
        ))}
      </div>

      <footer>
        <div className="page-width">
          <strong>Photo print shop</strong>
          <p>This is a demo. Only the file names are sent, and no real photos are printed.</p>
        </div>
      </footer>
    </div>
  )
}
