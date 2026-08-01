import { MoonIcon, SunIcon } from './icons'
import { useTheme } from '../theme'
import './ThemeToggle.css'

export function ThemeToggle() {
  const { theme, toggle } = useTheme()
  const target = theme === 'dark' ? 'light' : 'dark'

  return (
    <button
      type="button"
      className="theme-toggle"
      onClick={toggle}
      aria-label={`Switch to ${target} theme`}
      title={`Switch to ${target} theme`}
    >
      <span className="theme-toggle__icon theme-toggle__icon--moon">
        <MoonIcon size={15} />
      </span>
      <span className="theme-toggle__icon theme-toggle__icon--sun">
        <SunIcon size={15} />
      </span>
    </button>
  )
}
