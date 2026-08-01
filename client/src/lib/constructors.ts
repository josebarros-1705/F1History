/**
 * Short codes for constructors, keyed on Jolpica's stable `constructorId` slug rather than
 * the display name — names change with sponsors ("RB F1 Team", "Alpine F1 Team") while the
 * slug does not.
 *
 * Only the current grid is listed. Jolpica carries 200+ constructors across the sport's
 * history, so anything unlisted falls back to a derived code rather than being maintained
 * here by hand.
 */
const CONSTRUCTOR_CODES: Record<string, string> = {
  mercedes: 'MER',
  ferrari: 'FER',
  mclaren: 'MCL',
  red_bull: 'RBR',
  rb: 'RB',
  alpine: 'ALP',
  haas: 'HAA',
  audi: 'AUD',
  williams: 'WIL',
  aston_martin: 'AMR',
  cadillac: 'CAD',
}

export function constructorCode(constructorId: string, constructorName: string): string {
  const known = CONSTRUCTOR_CODES[constructorId]
  if (known) return known

  // Fall back to the first three letters of the slug's leading word: "brabham" -> BRA,
  // "team_lotus" -> TEA is wrong often enough that the name is preferred when it is a
  // single word, which covers most historical entries.
  const source = constructorName.split(/[\s-]/)[0] ?? constructorId
  return source.slice(0, 3).toUpperCase()
}
