import { useRef, useState } from 'react'
import { createOrder } from './api.js'

const SIZES = ['10x15', '13x18', '20x30']
const EMPTY_PHOTO = { fileName: '', size: '10x15', copies: 1 }

export default function OrderForm({ onSent }) {
  const [customerName, setCustomerName] = useState('')
  const [photos, setPhotos] = useState([EMPTY_PHOTO])
  const [isSending, setIsSending] = useState(false)
  const [message, setMessage] = useState(null) // { text, isProblem }

  // One requestId per order. It stays the same until the service accepts the order,
  // so a double click, or sending again after a network problem, does not create a second order.
  const requestId = useRef(crypto.randomUUID())

  const totalCopies = photos.reduce((sum, photo) => sum + Number(photo.copies), 0)

  function changePhoto(index, field, value) {
    setPhotos(photos.map((photo, i) => (i === index ? { ...photo, [field]: value } : photo)))
  }

  async function handleSubmit(event) {
    event.preventDefault() // Do not reload the page.
    setIsSending(true)
    setMessage(null)

    try {
      const order = await createOrder({
        requestId: requestId.current,
        customerName,
        // The value of an input is text, and the service expects a number.
        photos: photos.map((photo) => ({ ...photo, copies: Number(photo.copies) })),
      })

      // The next order is a new one, so it needs a new requestId.
      requestId.current = crypto.randomUUID()
      setPhotos([EMPTY_PHOTO])
      setMessage({ text: `We received your order. Its number is ${order.id}.`, isProblem: false })
      onSent(order.id)
    } catch (error) {
      setMessage({ text: error.message, isProblem: true })
    } finally {
      setIsSending(false)
    }
  }

  return (
    <form onSubmit={handleSubmit}>
      <div className="photo-rows">
        {photos.map((photo, index) => (
          <fieldset key={index}>
            <legend>Photo {index + 1}</legend>

            <label className="file-name">
              File name
              <input
                required
                placeholder="beach.jpg"
                value={photo.fileName}
                onChange={(e) => changePhoto(index, 'fileName', e.target.value)}
              />
            </label>

            <label>
              Size
              <select value={photo.size} onChange={(e) => changePhoto(index, 'size', e.target.value)}>
                {SIZES.map((size) => (
                  <option key={size}>{size}</option>
                ))}
              </select>
            </label>

            <label>
              Copies
              <input
                type="number"
                min="1"
                required
                value={photo.copies}
                onChange={(e) => changePhoto(index, 'copies', e.target.value)}
              />
            </label>

            {photos.length > 1 && (
              <button
                type="button"
                className="text-button"
                aria-label={`Remove photo ${index + 1}`}
                onClick={() => setPhotos(photos.filter((_, i) => i !== index))}
              >
                Remove
              </button>
            )}
          </fieldset>
        ))}

        <button type="button" className="text-button" onClick={() => setPhotos([...photos, EMPTY_PHOTO])}>
          Add another photo
        </button>
      </div>

      <div className="summary">
        <h3>Your order</h3>

        <label>
          Your name
          <input dir="auto" required value={customerName} onChange={(e) => setCustomerName(e.target.value)} />
        </label>

        <p className="total">
          Prints in total <strong>{totalCopies}</strong>
        </p>

        <button type="submit" className="button" disabled={isSending}>
          {isSending ? 'Sending' : 'Send order'}
        </button>

        {message && (
          <p className={message.isProblem ? 'message problem' : 'message'} role="status">
            {message.text}
          </p>
        )}
      </div>
    </form>
  )
}
