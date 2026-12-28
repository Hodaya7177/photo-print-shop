import { useState } from 'react'
import { retryOrder } from './api.js'
import beach from './pictures/beach.svg'
import city from './pictures/city.svg'
import garden from './pictures/garden.svg'
import mountains from './pictures/mountains.svg'

const STEPS = ['Received', 'Printing', 'Ready']
const SHORT_LIST = 5

// We have only file names and not real photos, so each photo gets one of these pictures.
const PICTURES = [beach, mountains, garden, city]

const EMPTY_TEXT = {
  '': ['No orders yet', 'Send your first photos, and you can follow them here.'],
  Received: ['Nobody is waiting', 'New orders appear here until we start to print them.'],
  Printing: ['Nothing is printing right now', 'An order appears here while we print its copies.'],
  Ready: ['No finished orders yet', 'An order appears here when all its prints are done.'],
  Failed: ['No failed orders', 'If we cannot print an order, it appears here with the reason.'],
}

export default function OrderList({ orders, filter, onRetry }) {
  const [retryError, setRetryError] = useState(null)
  const [showAll, setShowAll] = useState(false)

  async function handleRetry(id) {
    try {
      await retryOrder(id)
      setRetryError(null)
      onRetry(id)
    } catch (error) {
      setRetryError(error.message)
    }
  }

  if (orders.length === 0) {
    const [title, text] = EMPTY_TEXT[filter]
    return (
      <div className="empty">
        <svg viewBox="0 0 64 64" aria-hidden="true">
          <rect x="20" y="8" width="32" height="40" rx="3" transform="rotate(8 36 28)" />
          <rect x="12" y="14" width="32" height="40" rx="3" />
          <path d="m12 44 10-11 8 8 5-6 9 10" />
          <circle cx="34" cy="25" r="3" />
        </svg>
        <h3>{title}</h3>
        <p>{text}</p>
      </div>
    )
  }

  // The service returns the oldest order first. Here the newest is first.
  const newestFirst = [...orders].reverse()
  const visible = showAll ? newestFirst : newestFirst.slice(0, SHORT_LIST)

  return (
    <>
      {retryError && <p className="problem" role="alert">{retryError}</p>}

      <ul className="orders">
        {visible.map((order) => (
          // The name lets the browser follow the same order when the list changes.
          <li key={order.id} className={`${order.status} lift reveal`} style={{ viewTransitionName: `order-${order.id}` }}>
            <div className="order-title">
              <h3>Order {order.id}</h3>
              <span dir="auto">{order.customerName}</span>
            </div>

            <ul className="photos">
              {order.photos.map((photo, index) => (
                <li key={index}>
                  {/* "10x15" becomes the CSS ratio "10 / 15", so the print has the right shape. */}
                  <span className="print" style={{ aspectRatio: photo.size.replace('x', ' / ') }}>
                    <img src={PICTURES[(order.id + index) % PICTURES.length]} alt="" />
                  </span>
                  <span>
                    {photo.fileName}
                    <small>
                      {photo.size}, {photo.copies} {photo.copies === 1 ? 'copy' : 'copies'}
                    </small>
                  </span>
                </li>
              ))}
            </ul>

            <div className="progress">
              {order.status === 'Failed' ? (
                <strong className="problem">Failed</strong>
              ) : (
                <ol>
                  {STEPS.map((step, index) => (
                    <li
                      key={step}
                      className={index <= STEPS.indexOf(order.status) ? 'done' : ''}
                      aria-current={step === order.status ? 'step' : undefined}
                    >
                      <span className="bar" />
                      {step}
                    </li>
                  ))}
                </ol>
              )}

              {order.notice && <p className="problem">{order.notice}</p>}
              {order.failureReason && <p className="problem">{order.failureReason}</p>}
              {order.canRetry && (
                <button className="button" onClick={() => handleRetry(order.id)}>Try again</button>
              )}
            </div>
          </li>
        ))}
      </ul>

      {orders.length > SHORT_LIST && (
        <button className="button secondary" onClick={() => setShowAll(!showAll)}>
          {showAll ? 'Show fewer orders' : `Show all ${orders.length} orders`}
        </button>
      )}
    </>
  )
}
