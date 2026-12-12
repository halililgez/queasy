import { afterEach, describe, expect, it } from 'vitest'

import { focusHeading } from '../focusHeading'

function screen(html: string) {
  const section = document.createElement('section')
  section.innerHTML = html
  document.body.append(section)
  return section
}

describe('focusHeading', () => {
  afterEach(() => {
    document.body.innerHTML = ''
  })

  it('focuses the first heading without adding it to the tab order', () => {
    const section = screen('<p>Waiting</p><h1>Correct</h1><h2>Rank</h2>')

    focusHeading(section)

    const heading = section.querySelector('h1')!
    expect(document.activeElement).toBe(heading)
    expect(heading.getAttribute('tabindex')).toBe('-1')
  })

  it('focuses the screen itself when it has no heading', () => {
    const section = screen('<p>#2</p>')

    focusHeading(section)

    expect(document.activeElement).toBe(section)
  })
})
