type IconProps = { className?: string }

const strokeProps = {
  fill: 'none',
  stroke: 'currentColor',
  strokeWidth: 1.5,
  strokeLinecap: 'round' as const,
  strokeLinejoin: 'round' as const,
}

export function ArrowLeftIcon({ className }: IconProps) {
  return (
    <svg
      className={className}
      width="14"
      height="14"
      viewBox="0 0 16 16"
      aria-hidden="true"
      {...strokeProps}
    >
      <path d="M13 8H3M7 4 3 8l4 4" />
    </svg>
  )
}

export function ArrowRightIcon({ className }: IconProps) {
  return (
    <svg
      className={className}
      width="14"
      height="14"
      viewBox="0 0 16 16"
      aria-hidden="true"
      {...strokeProps}
    >
      <path d="M3 8h10M9 4l4 4-4 4" />
    </svg>
  )
}

export function ArrowExternalIcon({ className }: IconProps) {
  return (
    <svg
      className={className}
      width="12"
      height="12"
      viewBox="0 0 16 16"
      aria-hidden="true"
      {...strokeProps}
    >
      <path d="M6 4h6v6M12 4 4 12" />
    </svg>
  )
}
