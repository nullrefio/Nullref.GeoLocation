import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { useEffect, useRef } from 'react'
import type { ZipInfo } from '../lib/api'
import { coordinatesOf } from '../lib/geo'
import { useZipBoundary } from '../lib/queries'

interface ZipMapProps {
  zip: ZipInfo
  nearby?: ZipInfo[]
}

/** OpenStreetMap tiles with the ZIP's ZCTA outline and nearby ZIP centres. Loaded lazily. */
export default function ZipMap({ zip, nearby = [] }: ZipMapProps) {
  const el = useRef<HTMLDivElement>(null)
  const boundary = useZipBoundary(zip.name)
  const coords = coordinatesOf(zip)

  useEffect(() => {
    if (!el.current || !coords) return
    const map = L.map(el.current, { scrollWheelZoom: false }).setView(
      [coords.latitude, coords.longitude],
      11,
    )
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 18,
      attribution:
        '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
    }).addTo(map)
    const group = L.featureGroup().addTo(map)
    L.circleMarker([coords.latitude, coords.longitude], { radius: 7 })
      .bindTooltip(zip.name ?? '')
      .addTo(group)
    for (const other of nearby) {
      const c = coordinatesOf(other)
      if (!c || other.name === zip.name) continue
      L.circleMarker([c.latitude, c.longitude], { radius: 4, weight: 1, opacity: 0.7 })
        .bindTooltip(`${other.name} ${other.city ?? ''}`.trim())
        .addTo(group)
    }
    if (boundary.data) {
      const outline = L.geoJSON(boundary.data, { style: { weight: 2, fillOpacity: 0.12 } }).addTo(map)
      map.fitBounds(outline.getBounds(), { padding: [20, 20] })
    }
    return () => {
      map.remove()
    }
  }, [coords?.latitude, coords?.longitude, zip.name, nearby, boundary.data])

  if (!coords) return null
  return <div ref={el} className="zip-map" role="region" aria-label={`Map of ${zip.name}`} />
}
