import { useCallback, useEffect, useRef, useState } from 'react'

export type Theme = 'light' | 'dark'

/** Keep in sync with the pre-paint script in index.html. */
const STORAGE_KEY = 'f1portal-theme'
const SWITCH_CLASS = 'theme-switching'
const SWITCH_DURATION = 260

function currentTheme(): Theme {
  return document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light'
}

function storedTheme(): Theme | null {
  try {
    const stored = localStorage.getItem(STORAGE_KEY)
    return stored === 'light' || stored === 'dark' ? stored : null
  } catch {
    return null
  }
}

export function useTheme() {
  const [theme, setTheme] = useState<Theme>(currentTheme)
  const switchTimer = useRef<number | undefined>(undefined)

  const apply = useCallback((next: Theme) => {
    const root = document.documentElement

    if (!window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      root.classList.add(SWITCH_CLASS)
      window.clearTimeout(switchTimer.current)
      switchTimer.current = window.setTimeout(
        () => root.classList.remove(SWITCH_CLASS),
        SWITCH_DURATION,
      )
    }

    root.setAttribute('data-theme', next)
    setTheme(next)
  }, [])

  // Follow the OS only until the user pins a preference of their own.
  useEffect(() => {
    const media = window.matchMedia('(prefers-color-scheme: dark)')
    const onChange = (event: MediaQueryListEvent) => {
      if (storedTheme() === null) apply(event.matches ? 'dark' : 'light')
    }

    media.addEventListener('change', onChange)
    return () => media.removeEventListener('change', onChange)
  }, [apply])

  useEffect(() => () => window.clearTimeout(switchTimer.current), [])

  const toggle = useCallback(() => {
    const next: Theme = currentTheme() === 'dark' ? 'light' : 'dark'
    try {
      localStorage.setItem(STORAGE_KEY, next)
    } catch {
      // Storage is unavailable (private mode); the choice just won't persist.
    }
    apply(next)
  }, [apply])

  return { theme, toggle }
}
