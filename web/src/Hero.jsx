import beach from './pictures/beach.svg'
import city from './pictures/city.svg'
import garden from './pictures/garden.svg'
import mountains from './pictures/mountains.svg'

// The top of the page. It has no logic: styles.css moves the prints at different speeds on scroll.
export default function Hero() {
  return (
    <div className="hero">
      <header className="page-width top-bar">
        <a href="#top" className="brand">Photo print shop</a>
        <nav>
          <a href="#how">How it works</a>
          <a href="#orders">Follow your orders</a>
        </nav>
      </header>

      <div className="page-width hero-content">
        <div>
          <h1>Take your photos off your phone</h1>
          <p>Choose a size, send your order, and follow it until it is ready.</p>
          <a href="#order" className="button">Order prints</a>
        </div>

        <div className="floating-prints" aria-hidden="true">
          <span className="float city"><img src={city} alt="" /></span>
          <span className="float mountains"><img src={mountains} alt="" /></span>
          <span className="float garden"><img src={garden} alt="" /></span>
          <span className="float beach"><img src={beach} alt="" /></span>
        </div>
      </div>
    </div>
  )
}
