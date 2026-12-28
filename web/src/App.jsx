import { useEffect, useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import { getOrders } from './api.js'
import Hero from './Hero.jsx'
import HowItWorks from './HowItWorks.jsx'
import OrderForm from './OrderForm.jsx'
import OrderList from './OrderList.jsx'
import OrderToast from './OrderToast.jsx'

// '' means all the orders.
const FILTERS = ['', 'Received', 'Printing', 'Ready', 'Failed']

export default function App() {
  const [list, setList] = useState(null) // { orders, filter }, or null before the first answer.
  const [filter, setFilter] = useState('')
  const [isOffline, setIsOffline] = useState(false)
  const [watched, setWatched] = useState([]) // Orders sent or retried from this page: { key, orderId }
  const shownIds = useRef(null)

  // Asks the service for the orders every second, so the statuses change without a page refresh.
  // Runs again when the filter changes.
  useEffect(() => {
    let isCurrent = true

    async function loadOrders() {
      try {
        const orders = await getOrders(filter)
        if (!isCurrent) return // An old answer, for a filter that is not selected anymore.

        // Animate only when orders were added or removed, and not on every answer.
        const ids = orders.map((order) => order.id).join()
        const isSameList = shownIds.current === null || shownIds.current === ids
        shownIds.current = ids

        if (isSameList) setList({ orders, filter })
        else animateChange(() => setList({ orders, filter }))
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
    setWatched((items) => [
      ...items.filter((item) => item.orderId !== orderId),
      { key: crypto.randomUUID(), orderId },
    ])
  }

  function closeToast(key) {
    setWatched((items) => items.filter((item) => item.key !== key))
  }

  return (
    <div id="top">
      {isOffline && (
        <p className="offline" role="alert">
          The print shop is not answering right now. Orders that were already received are safe.
        </p>
      )}

      <Hero />

      <main>
        <section id="order" className="page-width">
          <h2>Order prints</h2>
          <OrderForm onSent={watchOrder} />
        </section>

        <section id="orders" className="orders-section">
          <div className="page-width">
            <div className="section-header reveal">
              <h2>Follow your orders</h2>
              <div className="filters" role="group" aria-label="Show orders by status">
                {FILTERS.map((status) => (
                  <button key={status} aria-pressed={filter === status} onClick={() => setFilter(status)}>
                    {status || 'All'}
                  </button>
                ))}
              </div>
            </div>
            {list && <OrderList orders={list.orders} filter={list.filter} onRetry={watchOrder} />}
          </div>
        </section>

        <HowItWorks />
      </main>

      <div className="toasts" role="status">
        {watched.map(({ key, orderId }) => (
          <OrderToast key={key} orderId={orderId} onClose={() => closeToast(key)} />
        ))}
      </div>

      <footer>
        <div className="page-width">
          <strong>Photo print shop</strong>
          <p>Your best photos, on paper.</p>
          <a href="#order">Order prints</a>
        </div>
      </footer>
    </div>
  )
}

// The browser compares the page before and after the update, and moves the orders smoothly.
// flushSync makes React update the page immediately, because the browser needs the new page now.
function animateChange(update) {
  const wantsLessMotion = matchMedia('(prefers-reduced-motion: reduce)').matches
  if (wantsLessMotion || !document.startViewTransition) return update()

  const transition = document.startViewTransition(() => flushSync(update))
  transition.ready.catch(() => {}) // For example, the tab is hidden. The update itself still happens.
}
