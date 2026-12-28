import beach from './pictures/beach.svg'
import garden from './pictures/garden.svg'
import mountains from './pictures/mountains.svg'

// Three steps that change while the user scrolls. It has no logic: story.css does the animation.
// In a browser without scroll animations, the three steps are simply shown one under the other.
export default function HowItWorks() {
  return (
    <section id="how" className="how">
      <div className="how-stage page-width">
        <h2>How it works</h2>

        <ol>
          <li>
            <div className="step-text">
              <h3>Send</h3>
              <p>Add your photos, and choose a size and a number of copies for each one.</p>
            </div>
            <div className="step-picture" aria-hidden="true">
              <img className="send-back" src={garden} alt="" />
              <img className="send-front" src={mountains} alt="" />
            </div>
          </li>

          <li>
            <div className="step-text">
              <h3>Print</h3>
              <p>We print your order copy by copy. You see its status on this page the whole time.</p>
            </div>
            <div className="step-picture" aria-hidden="true">
              <div className="printer" />
              <div className="printer-out"><img src={mountains} alt="" /></div>
            </div>
          </li>

          <li>
            <div className="step-text">
              <h3>Collect</h3>
              <p>A message tells you when the order is ready. Come and pick up your prints.</p>
            </div>
            <div className="step-picture" aria-hidden="true">
              <div className="envelope">
                <img src={garden} alt="" />
                <img src={mountains} alt="" />
                <img src={beach} alt="" />
              </div>
            </div>
          </li>
        </ol>
      </div>
    </section>
  )
}
