import './TrackMap.css'

interface TrackMapProps {
  trackPath: string | null
  trackViewBox: string | null
  latitude: number
  longitude: number
  circuitName: string
}

/**
 * Draws the circuit outline when geometry was imported, and a coordinate locator when it
 * was not (spec FPL-002, AC-6/AC-7). The panel keeps the same footprint either way, so the
 * layout does not shift between circuits.
 */
export function TrackMap({ trackPath, trackViewBox, latitude, longitude, circuitName }: TrackMapProps) {
  if (trackPath && trackViewBox) {
    return (
      <div className="track-map">
        <svg
          className="track-map__outline"
          viewBox={trackViewBox}
          role="img"
          aria-label={`Track layout of ${circuitName}`}
          preserveAspectRatio="xMidYMid meet"
        >
          <path d={trackPath} />
        </svg>
      </div>
    )
  }

  return <TrackLocator latitude={latitude} longitude={longitude} circuitName={circuitName} />
}

/**
 * Abstract world locator: an equirectangular plate with the circuit plotted on it. No tile
 * provider, no mapping library, no external request — and no invented coastline that would
 * amount to placeholder content.
 */
function TrackLocator({
  latitude,
  longitude,
  circuitName,
}: {
  latitude: number
  longitude: number
  circuitName: string
}) {
  const x = ((longitude + 180) / 360) * 360
  const y = ((90 - latitude) / 180) * 180

  return (
    <div className="track-map">
      <svg
        className="track-map__locator"
        viewBox="0 0 360 180"
        role="img"
        aria-label={`Location of ${circuitName}: ${latitude.toFixed(3)}, ${longitude.toFixed(3)}`}
        preserveAspectRatio="xMidYMid meet"
      >
        <g className="track-map__grid">
          {[45, 90, 135].map((line) => (
            <line key={`h${line}`} x1="0" y1={line} x2="360" y2={line} />
          ))}
          {[90, 180, 270].map((line) => (
            <line key={`v${line}`} x1={line} y1="0" x2={line} y2="180" />
          ))}
        </g>
        <line className="track-map__equator" x1="0" y1="90" x2="360" y2="90" />
        <circle className="track-map__halo" cx={x} cy={y} r="14" />
        <circle className="track-map__pin" cx={x} cy={y} r="4" />
      </svg>
      <p className="track-map__coords">
        {latitude.toFixed(3)}, {longitude.toFixed(3)}
      </p>
    </div>
  )
}
