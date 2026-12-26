import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { useEffect, useRef } from 'react'
import type { CountyInfo } from '../lib/api'
import { RAMP, binOf, hasPoint, markerRadius, quantileBreaks } from '../lib/explore'
import type { Metric } from '../lib/explore'

interface CountyMapProps {
  counties: CountyInfo[]
  metric: Metric
  /** Called with the county's FIPS code when its marker is clicked. */
  onOpen: (fips: string) => void
  label: string
}

/** Contiguous states: where to look first when the map shows the whole country. */
const US_BOUNDS = L.latLngBounds([24.4, -125], [49.5, -66.8])

/**
 * One circle per county at its Census internal point: colour is the chosen metric (quantile bins, so skewed
 * data still reads), size is population. Drawn on a canvas, so thousands of counties stay fast. Loaded lazily.
 */
export default function CountyMap({ counties, metric, onOpen, label }: CountyMapProps) {
  const el = useRef<HTMLDivElement>(null)
  const map = useRef<L.Map | null>(null)
  const layer = useRef<L.LayerGroup | null>(null)
  const fitted = useRef('')
  const open = useRef(onOpen)

  useEffect(() => {
    open.current = onOpen
  }, [onOpen])

  useEffect(() => {
    if (!el.current) return
    const m = L.map(el.current, { scrollWheelZoom: false, preferCanvas: true }).fitBounds(US_BOUNDS)
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 12,
      attribution:
        '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
    }).addTo(m)
    layer.current = L.layerGroup().addTo(m)
    map.current = m
    return () => {
      m.remove()
      map.current = null
      layer.current = null
    }
  }, [])

  useEffect(() => {
    const m = map.current
    const group = layer.current
    if (!m || !group) return
    group.clearLayers()
    const drawable = counties.filter(hasPoint)
    const breaks = quantileBreaks(
      drawable.map((c) => metric.value(c)).filter((v): v is number => v !== null),
    )
    // Largest first, so small counties are drawn on top of the big circles around them.
    const ordered = [...drawable].sort((a, b) => (b.population ?? 0) - (a.population ?? 0))
    const points: L.LatLngTuple[] = []
    for (const c of ordered) {
      const value = metric.value(c)
      const color = value === null ? '#9aa3b2' : RAMP[binOf(value, breaks)]
      const marker = L.circleMarker([c.latitude, c.longitude], {
        radius: markerRadius(c.population),
        color: '#0f1b2d',
        weight: 0.5,
        fillColor: color,
        fillOpacity: value === null ? 0.35 : 0.8,
      })
      marker.bindTooltip(
        `${c.name}, ${c.state}: ${value === null ? 'no data' : `${metric.label} ${metric.format(value)}`}`,
      )
      marker.on('click', () => c.fips && open.current(c.fips))
      marker.addTo(group)
      points.push([c.latitude, c.longitude])
    }
    // Refit only when the set of places changes, not when the metric does, so the view stays put.
    const key = `${drawable.length}:${drawable[0]?.fips ?? ''}:${drawable.at(-1)?.fips ?? ''}`
    if (points.length > 0 && fitted.current !== key) {
      fitted.current = key
      const inUs = points.every(([lat, lng]) => lat > 24 && lat < 50 && lng > -125 && lng < -66)
      m.fitBounds(points.length > 200 && !inUs ? US_BOUNDS : L.latLngBounds(points).pad(0.15), {
        maxZoom: 9,
      })
    }
  }, [counties, metric])

  return <div ref={el} className="county-map" role="region" aria-label={label} />
}
