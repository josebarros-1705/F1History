import './TracksPage.css'

/**
 * Placeholder route. Spec FPL-002 puts the Tracks page itself out of scope — the header
 * links to it now so navigation is complete, and the page arrives in a later spec.
 */
export function TracksPage() {
  return (
    <main className="tracks">
      <h1 className="tracks__title">Tracks</h1>
      <p className="tracks__note">
        Circuit profiles are on the way — layouts, lap records, and every winner at each venue.
      </p>
    </main>
  )
}
