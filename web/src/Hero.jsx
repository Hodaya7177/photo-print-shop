import beach from './pictures/beach.svg'
import garden from './pictures/garden.svg'
import mountains from './pictures/mountains.svg'

// The top of the page. It has no logic. The prints are drawn in their real proportions.
export default function Hero() {
  return (
    <div className="hero">
      <header className="page-width top-bar">
        <a href="#top" className="brand">Photo print shop</a>
        <nav>
          <a href="#order">Order prints</a>
          <a href="#orders">Track orders</a>
        </nav>
      </header>

      <div className="page-width hero-content">
        <div>
          <h1>Take your photos off your phone</h1>
          <p>
            Choose a size, tell us how many copies you want, and follow your order
            until it is ready.
          </p>
          <a href="#order" className="button">Order prints</a>
        </div>

        <div className="shelf">
          <figure style={{ '--width': 10, '--height': 15 }}>
            <img src={garden} alt="" />
            <figcaption>10x15</figcaption>
          </figure>
          <figure style={{ '--width': 20, '--height': 30 }}>
            <img src={mountains} alt="" />
            <figcaption>20x30</figcaption>
          </figure>
          <figure style={{ '--width': 13, '--height': 18 }}>
            <img src={beach} alt="" />
            <figcaption>13x18</figcaption>
          </figure>
        </div>
      </div>
    </div>
  )
}
