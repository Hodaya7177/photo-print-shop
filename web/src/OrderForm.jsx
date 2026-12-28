import { useEffect, useRef, useState } from 'react'
import { createOrder } from './api.js'

// Width and height in centimeters. The size picker draws them in their real proportions.
const SIZES = [
  { name: '10x15', width: 10, height: 15 },
  { name: '13x18', width: 13, height: 18 },
  { name: '20x30', width: 20, height: 30 },
]

const CONFIRMATION_TIME = 6000

// The id is only for React: it keeps each card connected to its photo when another card is removed.
function newPhoto() {
  return { id: crypto.randomUUID(), fileName: '', size: '10x15', copies: 1 }
}

export default function OrderForm({ onSent }) {
  const [customerName, setCustomerName] = useState('')
  const [photos, setPhotos] = useState(() => [newPhoto()])
  const [isSending, setIsSending] = useState(false)
  const [error, setError] = useState(null)
  const [sentOrderId, setSentOrderId] = useState(null)

  // One requestId per order. It stays the same until the service accepts the order,
  // so a double click, or sending again after a network problem, does not create a second order.
  const requestId = useRef(crypto.randomUUID())

  const totalCopies = photos.reduce((sum, photo) => sum + Number(photo.copies), 0)

  // The confirmation disappears by itself.
  useEffect(() => {
    if (!sentOrderId) return
    const timer = setTimeout(() => setSentOrderId(null), CONFIRMATION_TIME)
    return () => clearTimeout(timer)
  }, [sentOrderId])

  function changePhoto(id, field, value) {
    setPhotos(photos.map((photo) => (photo.id === id ? { ...photo, [field]: value } : photo)))
  }

  async function handleSubmit(event) {
    event.preventDefault() // Do not reload the page.
    setIsSending(true)
    setError(null)
    setSentOrderId(null)

    try {
      const order = await createOrder({
        requestId: requestId.current,
        customerName,
        // The value of an input is text, and the service expects a number.
        photos: photos.map(({ fileName, size, copies }) => ({ fileName, size, copies: Number(copies) })),
      })

      // The next order is a new one, so it needs a new requestId and an empty form.
      requestId.current = crypto.randomUUID()
      setPhotos([newPhoto()])
      setCustomerName('')
      setSentOrderId(order.id)
      onSent(order.id)
    } catch (problem) {
      setError(problem.message)
    } finally {
      setIsSending(false)
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="photo-cards">
        {photos.map((photo, index) => (
          <fieldset key={photo.id} className="photo-card">
            <legend>Photo {index + 1}</legend>

            <button
              type="button"
              className="remove"
              aria-label={`Remove photo ${index + 1}`}
              disabled={photos.length === 1} // An order needs at least one photo.
              onClick={() => setPhotos(photos.filter((other) => other.id !== photo.id))}
            >
              Remove
            </button>

            <div className="photo-fields">
              <label>
                File name
                <input
                  required
                  placeholder="beach.jpg"
                  value={photo.fileName}
                  onChange={(e) => changePhoto(photo.id, 'fileName', e.target.value)}
                />
              </label>

              <label className="copies">
                Copies
                <input
                  type="number"
                  min="1"
                  required
                  value={photo.copies}
                  onChange={(e) => changePhoto(photo.id, 'copies', e.target.value)}
                />
              </label>
            </div>

            <div className="sizes" role="radiogroup" aria-label={`Size of photo ${index + 1}, in centimeters`}>
              {SIZES.map((size) => (
                <label key={size.name}>
                  <input
                    type="radio"
                    name={`size-${photo.id}`}
                    checked={photo.size === size.name}
                    onChange={() => changePhoto(photo.id, 'size', size.name)}
                  />
                  <span className="paper" style={{ '--width': size.width, '--height': size.height }} />
                  {size.name}
                </label>
              ))}
            </div>
          </fieldset>
        ))}

        <button type="button" className="button secondary" onClick={() => setPhotos([...photos, newPhoto()])}>
          Add another photo
        </button>
      </div>

      <div className="summary">
        <h3>Your order</h3>

        {/* A new key makes a new element, so its CSS animation plays again after each change. */}
        <ul>
          {photos.map((photo, index) => (
            <li key={photo.id}>
              <span className="summary-name">{photo.fileName || `Photo ${index + 1}`}</span>
              <span key={photo.size + photo.copies} className="pop">
                {photo.size}, {Number(photo.copies)} {Number(photo.copies) === 1 ? 'copy' : 'copies'}
              </span>
            </li>
          ))}
        </ul>

        <p className="total">
          Prints in total <strong key={totalCopies} className="pop">{totalCopies}</strong>
        </p>

        <label>
          Your name
          <input dir="auto" required value={customerName} onChange={(e) => setCustomerName(e.target.value)} />
        </label>

        <button type="submit" className="button" disabled={isSending}>
          {isSending && <span className="spinner" />}
          {isSending ? 'Sending' : 'Send order'}
        </button>

        {/* Always on the page, so the panel does not jump when a message appears. */}
        <div className="form-message" role="status">
          {error && <p className="pop error">{error}</p>}
          {sentOrderId && (
            <p className="pop">
              We received order {sentOrderId}. <a href="#orders">Follow it</a>
            </p>
          )}
        </div>
      </div>
    </form>
  )
}
