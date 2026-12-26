import type { CountyInfo } from '../lib/api'
import { RAMP, quantileBreaks } from '../lib/explore'
import type { Metric } from '../lib/explore'

/** The colour key for a CountyMap: each swatch is a quantile bin, labelled with its upper bound. */
export function MapLegend({ counties, metric }: { counties: CountyInfo[]; metric: Metric }) {
  const values = counties.map((c) => metric.value(c)).filter((v): v is number => v !== null)
  const breaks = quantileBreaks(values)
  if (breaks.length === 0)
    return <p className="muted">No {metric.label.toLowerCase()} data for these counties.</p>
  return (
    <div className="map-legend" role="group" aria-label={`${metric.label} colour key`}>
      <ul>
        {breaks.map((upper, i) => (
          <li key={i}>
            <span className="swatch" style={{ background: RAMP[i] }} aria-hidden="true" />
            {i === 0 ? 'up to ' : 'to '}
            {metric.format(upper)}
          </li>
        ))}
      </ul>
      <p className="fact-note">
        {metric.note} Colour shows {metric.label.toLowerCase()} in five groups of equal size; circle
        size is population.
      </p>
    </div>
  )
}
