import { useState } from 'react'
import { retryOrder } from './api.js'
import beach from './pictures/beach.svg'
import city from './pictures/city.svg'
import garden from './pictures/garden.svg'
import mountains from './pictures/mountains.svg'

const STEPS = ['Received', 'Printing', 'Ready']

// We have only file names and not real photos, so each photo gets one of these pictures.
const PICTURES = [beach, mountains, garden, city]

export default function OrderList({ orders, onRetry }) {
  const [retryError, setRetryError] = useState(null)

  async function handleRetry(id) {
    try {
      await retryOrder(id)
      setRetryError(null)
      onRetry(id)
    } catch (error) {
      setRetryError(error.message)
    }
  }

  if (orders.length === 0) return <p className="empty">There are no orders to show.</p>

  // The service returns the oldest order first. Here the newest is first.
  const newestFirst = [...orders].reverse()

  return (
    <>
      {retryError && <p className="message problem" role="alert">{retryError}</p>}

      <ul className="orders">
        {newestFirst.map((order) => (
          <li key={order.id} className={order.status}>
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
    </>
  )
}
