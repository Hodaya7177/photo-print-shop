// All the calls to the .NET service are here.

export async function getOrders(status) {
  const response = await fetch(status ? `/orders?status=${status}` : '/orders')
  return readResponse(response)
}

export async function getOrder(id) {
  const response = await fetch(`/orders/${id}`)
  return readResponse(response)
}

export async function createOrder(order) {
  const response = await fetch('/orders', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(order),
  })
  return readResponse(response)
}

export async function retryOrder(id) {
  const response = await fetch(`/orders/${id}/retry`, { method: 'POST' })
  return readResponse(response)
}

// Returns the data, or throws an error with a message that we can show to the customer.
async function readResponse(response) {
  if (response.ok) return response.json()

  // 400: the service explains what is wrong with each field.
  if (response.status === 400) {
    const problem = await response.json()
    throw new Error(Object.values(problem.errors).flat().join(' '))
  }

  if (response.status === 409) throw new Error('This order cannot be printed again.')

  throw new Error('The print shop is not answering. Please try again in a moment.')
}
