import { useEffect, useState } from 'react'
import { getOrder } from './api.js'

const SHOW_TIME = 8000

// Waits until one order is Ready or Failed, and then shows a message about it.
export default function OrderToast({ orderId, onClose }) {
  const [finishedOrder, setFinishedOrder] = useState(null)

  // Asks about the order every second. It does not use the list on the page,
  // because a filter can hide the order from the list.
  useEffect(() => {
    const timer = setInterval(async () => {
      try {
        const order = await getOrder(orderId)
        if (order.status === 'Ready' || order.status === 'Failed') {
          setFinishedOrder(order)
          clearInterval(timer)
        }
      } catch {
        // The service is not answering. The page already shows it, and we ask again in a second.
      }
    }, 1000)

    return () => clearInterval(timer)
  }, [orderId])

  // Closes the message by itself after a few seconds.
  useEffect(() => {
    if (!finishedOrder) return
    const timer = setTimeout(onClose, SHOW_TIME)
    return () => clearTimeout(timer)
  }, [finishedOrder])

  if (!finishedOrder) return null

  const isReady = finishedOrder.status === 'Ready'

  return (
    <div className={isReady ? 'toast' : 'toast failed'}>
      <div>
        <strong>{isReady ? `Order ${orderId} is ready` : `Order ${orderId} was not printed`}</strong>
        <p>{isReady ? 'All your prints are done.' : finishedOrder.failureReason}</p>
      </div>
      <button onClick={onClose}>Close</button>
    </div>
  )
}
