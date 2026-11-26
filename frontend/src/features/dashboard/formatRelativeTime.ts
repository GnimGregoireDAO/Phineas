const relativeFormat = new Intl.RelativeTimeFormat('fr-CA', { numeric: 'auto' })

const units: [Intl.RelativeTimeFormatUnit, number][] = [
  ['day', 86_400],
  ['hour', 3_600],
  ['minute', 60],
]

export function formatRelativeTime(isoDate: string, now: Date = new Date()): string {
  const elapsedSeconds = Math.round((new Date(isoDate).getTime() - now.getTime()) / 1000)

  for (const [unit, secondsPerUnit] of units) {
    if (Math.abs(elapsedSeconds) >= secondsPerUnit) {
      return relativeFormat.format(Math.trunc(elapsedSeconds / secondsPerUnit), unit)
    }
  }

  return relativeFormat.format(0, 'minute')
}
